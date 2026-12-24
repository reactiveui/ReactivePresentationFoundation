package com.chrispulman.rpf.designer.editor

import com.chrispulman.rpf.designer.host.DesignElement
import com.chrispulman.rpf.designer.icons.RpfIcons
import com.chrispulman.rpf.designer.host.DesignerHost
import com.chrispulman.rpf.designer.host.PropInfo
import com.chrispulman.rpf.designer.host.RenderRequest
import com.chrispulman.rpf.designer.host.RenderResult
import com.chrispulman.rpf.designer.settings.RpfDesignerSettings
import com.chrispulman.rpf.designer.xaml.XNode
import com.chrispulman.rpf.designer.xaml.XamlEdits
import com.chrispulman.rpf.designer.xaml.XamlScanner
import com.intellij.icons.AllIcons
import com.intellij.openapi.Disposable
import com.intellij.openapi.actionSystem.ActionManager
import com.intellij.openapi.actionSystem.ActionUpdateThread
import com.intellij.openapi.actionSystem.AnActionEvent
import com.intellij.openapi.actionSystem.DefaultActionGroup
import com.intellij.openapi.actionSystem.ToggleAction
import com.intellij.openapi.application.ApplicationManager
import com.intellij.openapi.application.ModalityState
import com.intellij.openapi.editor.event.CaretEvent
import com.intellij.openapi.editor.event.CaretListener
import com.intellij.openapi.editor.event.DocumentEvent
import com.intellij.openapi.editor.event.DocumentListener
import com.intellij.openapi.editor.ScrollType
import com.intellij.openapi.fileEditor.FileDocumentManager
import com.intellij.openapi.fileEditor.FileEditor
import com.intellij.openapi.fileEditor.FileEditorLocation
import com.intellij.openapi.fileEditor.FileEditorState
import com.intellij.openapi.fileEditor.TextEditor
import com.intellij.openapi.project.DumbAwareAction
import com.intellij.openapi.project.Project
import com.intellij.openapi.util.UserDataHolderBase
import com.intellij.openapi.vfs.VirtualFile
import com.intellij.ui.JBSplitter
import com.intellij.ui.components.JBLabel
import com.intellij.ui.components.JBScrollPane
import com.intellij.ui.components.JBTabbedPane
import com.intellij.util.Alarm
import com.intellij.util.ui.JBUI
import java.awt.BorderLayout
import java.awt.event.MouseEvent
import java.beans.PropertyChangeListener
import javax.swing.JComponent
import javax.swing.JMenuItem
import javax.swing.JPanel
import javax.swing.JPopupMenu
import kotlin.math.roundToInt

/**
 * The design half of the split XAML editor: a live render of the document with selection, drag/resize, toolbox drop,
 * outline and a property grid. Every edit is a text edit on the document, so undo, VCS and the code view stay the source of truth.
 */
class DesignerPreviewEditor(
    private val project: Project,
    private val file: VirtualFile,
    private val textEditor: TextEditor,
) : UserDataHolderBase(), FileEditor, Disposable {
    private val document = FileDocumentManager.getInstance().getDocument(file)!!
    private val settings = RpfDesignerSettings.getInstance()
    private val host = project.getService(DesignerHost::class.java)
    private val alarm = Alarm(Alarm.ThreadToUse.SWING_THREAD, this)

    internal val surface: DesignSurface
    internal val properties: PropertySheet
    private val outline: OutlinePanel
    internal val toolbox: ToolboxPanel
    internal val status = JBLabel(" ")
    private val root = JPanel(BorderLayout())

    private var renderedText: String = ""
    internal var scanRoot: XNode? = null
    internal val nodeByIndex = HashMap<Int, XNode>()
    internal val elementByIndex = HashMap<Int, DesignElement>()
    private var selectedPath: List<Int>? = null
    internal var renderToken = 0
    internal var renderedCount = 0
    private var lastDiagnosticLine = 1
    private var movingCaret = false
    private var renderedScale = 1
    private var disposed = false
    private var lastViewport = java.awt.Dimension()
    private var lastTypes: Map<String, List<PropInfo>> = emptyMap()

    init {
        surface = DesignSurface(
            object : DesignSurfaceListener {
                override fun onSelect(index: Int) = select(index, fromSurface = true)
                override fun onMove(index: Int, dx: Double, dy: Double) = moveElement(index, dx, dy)
                override fun onResize(index: Int, handle: Handle, dx: Double, dy: Double) = resizeElement(index, handle, dx, dy)
                override fun onDropItem(itemName: String, x: Double, y: Double, targetIndex: Int) = dropItem(itemName, x, y, targetIndex)
                override fun onDelete(index: Int) = deleteElement(index)
                override fun onContextMenu(index: Int, e: MouseEvent) = showContextMenu(index, e)
            },
        )
        surface.dark = settings.darkSurface
        surface.showGrid = settings.showGrid
        properties = PropertySheet { name, value -> setProperty(name, value) }
        outline = OutlinePanel { path -> selectPath(path) }
        toolbox = ToolboxPanel { item -> insertItem(item) }

        val tabs = JBTabbedPane()
        tabs.addTab("Toolbox", toolbox)
        tabs.addTab("Outline", outline)
        val side = JBSplitter(true, 0.5f)
        side.firstComponent = tabs
        side.secondComponent = properties
        val main = JBSplitter(false, 0.7f)
        val scroll = JBScrollPane(surface).apply { border = JBUI.Borders.empty() }
        // The design area follows the editor size, like the WPF designer's artboard.
        scroll.viewport.addComponentListener(object : java.awt.event.ComponentAdapter() {
            override fun componentResized(e: java.awt.event.ComponentEvent) {
                val size = scroll.viewport.size
                if (size.width > 50 && size.height > 50 && (kotlin.math.abs(size.width - lastViewport.width) > 24 || kotlin.math.abs(size.height - lastViewport.height) > 24)) {
                    lastViewport = size
                    scheduleRender(300)
                }
            }
        })
        main.firstComponent = scroll
        main.secondComponent = side

        status.border = JBUI.Borders.empty(3, 8)
        status.icon = RpfIcons.Logo
        status.addMouseListener(object : java.awt.event.MouseAdapter() {
            override fun mouseClicked(e: MouseEvent) = jumpTo(lastDiagnosticLine, 1)
        })
        root.add(createToolbar(), BorderLayout.NORTH)
        root.add(main, BorderLayout.CENTER)
        root.add(status, BorderLayout.SOUTH)

        document.addDocumentListener(
            object : DocumentListener {
                override fun documentChanged(event: DocumentEvent) = scheduleRender()
            },
            this,
        )
        textEditor.editor.caretModel.addCaretListener(
            object : CaretListener {
                override fun caretPositionChanged(event: CaretEvent) {
                    if (!movingCaret) selectFromCaret()
                }
            },
            this,
        )
        scheduleRender(0)
    }

    private fun createToolbar(): JComponent {
        val group = DefaultActionGroup()
        group.add(action("Zoom In", AllIcons.General.ZoomIn) { setZoom(surface.zoom * 1.25) })
        group.add(action("Zoom Out", AllIcons.General.ZoomOut) { setZoom(surface.zoom / 1.25) })
        group.add(action("Actual Size (100%)", AllIcons.General.ActualZoom) { setZoom(1.0) })
        group.addSeparator()
        group.add(
            object : ToggleAction("Show Grid", "Overlay an 8px grid", AllIcons.Graph.Grid) {
                override fun isSelected(e: AnActionEvent) = surface.showGrid
                override fun setSelected(e: AnActionEvent, state: Boolean) {
                    surface.showGrid = state
                    settings.showGrid = state
                }
                override fun getActionUpdateThread() = ActionUpdateThread.EDT
            },
        )
        group.add(
            object : ToggleAction("Dark Surface", "Render on a dark background", AllIcons.Actions.ToggleVisibility) {
                override fun isSelected(e: AnActionEvent) = surface.dark
                override fun setSelected(e: AnActionEvent, state: Boolean) {
                    surface.dark = state
                    settings.darkSurface = state
                    scheduleRender(0)
                }
                override fun getActionUpdateThread() = ActionUpdateThread.EDT
            },
        )
        group.addSeparator()
        group.add(action("Refresh Preview", AllIcons.Actions.Refresh) { scheduleRender(0) })
        group.add(action("Go to XAML", AllIcons.Actions.EditSource) { goToSelectedSource() })
        val toolbar = ActionManager.getInstance().createActionToolbar("RpfXamlDesigner", group, true)
        toolbar.targetComponent = root
        return toolbar.component
    }

    private fun action(text: String, icon: javax.swing.Icon, run: () -> Unit) = object : DumbAwareAction(text, text, icon) {
        override fun actionPerformed(e: AnActionEvent) = run()
        override fun getActionUpdateThread() = ActionUpdateThread.EDT
    }

    private fun setZoom(value: Double) {
        surface.zoom = value
        val wanted = kotlin.math.ceil(surface.zoom).toInt().coerceIn(1, 3)
        if (wanted != renderedScale) scheduleRender(150)
    }

    // ---- rendering -------------------------------------------------------------------------------------------------

    private fun scheduleRender(delay: Int = settings.renderDelayMs) {
        alarm.cancelAllRequests()
        alarm.addRequest({ render() }, delay, ModalityState.any())
    }

    internal fun render() {
        val text = document.text
        val token = ++renderToken
        val size = (surface.parent as? javax.swing.JViewport)?.size?.takeIf { it.width > 50 && it.height > 50 }
        val scale = kotlin.math.ceil(surface.zoom).toInt().coerceIn(1, 3)
        val request = RenderRequest(
            xaml = text,
            filePath = file.path,
            projectDirectory = findProjectDirectory()?.path,
            width = ((size?.width ?: 800) / surface.zoom).roundToInt().coerceIn(200, 4000),
            height = ((size?.height ?: 600) / surface.zoom).roundToInt().coerceIn(150, 4000),
            scale = scale.toDouble(),
            dark = surface.dark,
        )
        status.text = "Rendering…"
        host.render(request).thenAccept { result ->
            ApplicationManager.getApplication().invokeLater({
                if (token == renderToken && !disposed) apply(result, text, scale)
            }, ModalityState.any())
        }
    }

    private fun apply(result: RenderResult, text: String, scale: Int) {
        if (!result.ok || result.image == null) {
            val d = result.diagnostics.firstOrNull()
            lastDiagnosticLine = d?.line ?: 1
            status.foreground = JBUI.CurrentTheme.Label.errorForeground()
            status.text = d?.let { "Line ${it.line}: ${it.message}" } ?: "Render failed"
            status.toolTipText = result.diagnostics.joinToString("\n") { "${it.severity}: ${it.message}" }
            if (surface.image == null) surface.message = d?.message ?: "Render failed"
            return
        }
        renderedText = text
        renderedCount++
        renderedScale = scale
        scanRoot = XamlScanner.scan(text)
        nodeByIndex.clear()
        elementByIndex.clear()
        val flat = XamlScanner.flatten(scanRoot).associateBy { it.start }
        for (element in result.elements) {
            val offset = XamlScanner.lineColumnToOffset(text, element.line, element.column) - 1
            val node = flat[offset] ?: flat[offset + 1] ?: continue
            nodeByIndex[element.index] = node
            elementByIndex[element.index] = element
        }
        lastTypes = result.types
        host.capabilities?.let { toolbox.applySupport(it.supported) }
        surface.imageScale = scale.toDouble()
        surface.image = result.image
        surface.elements = result.elements
        surface.message = null
        status.foreground = JBUI.CurrentTheme.Label.foreground()
        status.toolTipText = null
        status.text = "${result.rootType} · ${result.width}×${result.height} · ${result.elements.size} elements"
        val index = selectedPath?.let { path -> nodeByIndex.entries.firstOrNull { it.value.path() == path }?.key } ?: -1
        surface.selectedIndex = index
        outline.update(scanRoot, selectedPath)
        showProperties(index)
    }

    private fun findProjectDirectory(): VirtualFile? {
        var dir: VirtualFile? = file.parent
        var depth = 0
        while (dir != null && depth < 8) {
            if (dir.children.any { it.extension.equals("csproj", true) || it.extension.equals("fsproj", true) }) return dir
            dir = dir.parent
            depth++
        }
        return RpfProjectDetector.linkedDirectory(project, file) ?: file.parent
    }

    // ---- selection -------------------------------------------------------------------------------------------------

    internal fun select(index: Int, fromSurface: Boolean) {
        val node = nodeByIndex[index]
        selectedPath = node?.path()
        surface.selectedIndex = index
        outline.update(scanRoot, selectedPath)
        showProperties(index)
        if (fromSurface && node != null) moveCaret(node.start)
    }

    internal fun selectPath(path: List<Int>) {
        val node = XamlScanner.resolve(scanRoot, path) ?: return
        // A property element selects its owner so the surface always highlights something.
        var target: XNode? = node
        while (target != null && nodeByIndex.values.none { it === target }) target = target.parent
        val index = nodeByIndex.entries.firstOrNull { it.value === target }?.key ?: -1
        selectedPath = target?.path()
        surface.selectedIndex = index
        showProperties(index)
        moveCaret(node.start)
    }

    private fun selectFromCaret() {
        val offset = textEditor.editor.caretModel.offset
        if (document.text != renderedText) return
        var node = XamlScanner.findAt(scanRoot, offset)
        while (node != null && nodeByIndex.values.none { it === node }) node = node.parent
        val index = nodeByIndex.entries.firstOrNull { it.value === node }?.key ?: return
        selectedPath = node?.path()
        surface.selectedIndex = index
        outline.update(scanRoot, selectedPath)
        showProperties(index)
    }

    /** Shows the property editor for the element at [index] (or clears it for -1). */
    private fun showProperties(index: Int) {
        val node = nodeByIndex[index] ?: selectedPath?.let { XamlScanner.resolve(scanRoot, it) }
        val element = elementByIndex[index]
        properties.show(node, element, element?.let { lastTypes[it.type] }.orEmpty())
    }

    private fun moveCaret(offset: Int) {
        movingCaret = true
        try {
            textEditor.editor.caretModel.moveToOffset(offset.coerceIn(0, document.textLength))
            textEditor.editor.scrollingModel.scrollToCaret(ScrollType.MAKE_VISIBLE)
        } finally {
            movingCaret = false
        }
    }

    private fun jumpTo(line: Int, column: Int) {
        val l = (line - 1).coerceIn(0, (document.lineCount - 1).coerceAtLeast(0))
        moveCaret(document.getLineStartOffset(l) + (column - 1).coerceAtLeast(0))
    }

    private fun goToSelectedSource() {
        XamlScanner.resolve(scanRoot, selectedPath ?: return)?.let { moveCaret(it.start) }
    }

    // ---- edits -----------------------------------------------------------------------------------------------------

    /** Edits are only valid while the preview matches the text; otherwise the node offsets are stale. */
    private fun editable(): Boolean {
        if (document.text == renderedText) return true
        status.text = "Preview is updating — try again in a moment"
        return false
    }

    internal fun setProperty(name: String, value: String?) {
        if (!editable()) return
        val node = XamlScanner.resolve(scanRoot, selectedPath ?: return) ?: return
        XamlEdits.setAttribute(project, document, node, name, value)
        scheduleRender(0)
    }

    internal fun deleteElement(index: Int) {
        if (!editable()) return
        val node = nodeByIndex[index] ?: return
        if (node.parent == null) return
        selectedPath = node.parent?.path()
        XamlEdits.deleteNode(project, document, node)
    }

    private fun containerFor(start: XNode?): XNode? {
        var n = start
        while (n != null) {
            val name = n.localName
            if (name in Catalog.panels || name in Catalog.collectionHosts) return n
            if (name in Catalog.contentHosts) {
                val kids = n.objectChildren
                if (kids.isEmpty()) return n
                kids.firstOrNull { it.localName in Catalog.panels }?.let { return it }
            }
            n = n.parent
        }
        return scanRoot
    }

    internal fun insertItem(item: ToolboxItem) {
        if (!editable()) return
        val selected = selectedPath?.let { XamlScanner.resolve(scanRoot, it) }
        val container = containerFor(selected ?: scanRoot) ?: return
        XamlEdits.insertChild(project, document, container, item.snippet)
    }

    internal fun dropItem(name: String, x: Double, y: Double, targetIndex: Int) {
        if (!editable()) return
        val item = Catalog.toolbox.firstOrNull { it.name == name } ?: return
        val container = containerFor(nodeByIndex[targetIndex] ?: scanRoot) ?: return
        val bounds = elementByIndex.values.firstOrNull { nodeByIndex[it.index] === container }
        val left = (x - (bounds?.x ?: 0.0)).coerceAtLeast(0.0)
        val top = (y - (bounds?.y ?: 0.0)).coerceAtLeast(0.0)
        val extra = when (container.localName) {
            "Canvas" -> linkedMapOf("Canvas.Left" to XamlEdits.format(left), "Canvas.Top" to XamlEdits.format(top))
            "Grid" -> linkedMapOf(
                "HorizontalAlignment" to "Left",
                "VerticalAlignment" to "Top",
                "Margin" to "${XamlEdits.format(left)},${XamlEdits.format(top)},0,0",
            )
            else -> linkedMapOf()
        }
        XamlEdits.insertChild(project, document, container, item.snippet, extra)
    }

    private fun parentContainerName(node: XNode) = node.parent?.localName

    internal fun moveElement(index: Int, dx: Double, dy: Double) {
        if (!editable()) return
        val node = nodeByIndex[index] ?: return
        val element = elementByIndex[index] ?: return
        val parent = node.parent ?: return
        val parentElement = elementByIndex.values.firstOrNull { nodeByIndex[it.index] === parent }
        val edits = linkedMapOf<String, String?>()
        if (parent.localName == "Canvas") {
            val left = node.attr("Canvas.Left")?.value?.toDoubleOrNull() ?: (element.x - (parentElement?.x ?: 0.0))
            val top = node.attr("Canvas.Top")?.value?.toDoubleOrNull() ?: (element.y - (parentElement?.y ?: 0.0))
            edits["Canvas.Left"] = XamlEdits.format(left + dx)
            edits["Canvas.Top"] = XamlEdits.format(top + dy)
        } else {
            val margin = parseMargin(node.attr("Margin")?.value)
            val right = node.attr("HorizontalAlignment")?.value == "Right"
            val bottom = node.attr("VerticalAlignment")?.value == "Bottom"
            if (right) margin[2] -= dx else margin[0] += dx
            if (bottom) margin[3] -= dy else margin[1] += dy
            edits["Margin"] = formatMargin(margin)
        }
        XamlEdits.setAttributes(project, document, node, edits)
    }

    internal fun resizeElement(index: Int, handle: Handle, dx: Double, dy: Double) {
        if (!editable()) return
        val node = nodeByIndex[index] ?: return
        val element = elementByIndex[index] ?: return
        val parent = node.parent ?: return
        val parentElement = elementByIndex.values.firstOrNull { nodeByIndex[it.index] === parent }
        val west = handle == Handle.W || handle == Handle.NW || handle == Handle.SW
        val east = handle == Handle.E || handle == Handle.NE || handle == Handle.SE
        val north = handle == Handle.N || handle == Handle.NW || handle == Handle.NE
        val south = handle == Handle.S || handle == Handle.SW || handle == Handle.SE
        val edits = linkedMapOf<String, String?>()
        if (west || east) edits["Width"] = XamlEdits.format((element.width + if (west) -dx else dx).coerceAtLeast(1.0))
        if (north || south) edits["Height"] = XamlEdits.format((element.height + if (north) -dy else dy).coerceAtLeast(1.0))
        // Dragging the leading edge also moves the element.
        val shiftX = if (west) dx else 0.0
        val shiftY = if (north) dy else 0.0
        if (shiftX != 0.0 || shiftY != 0.0) {
            if (parent.localName == "Canvas") {
                val left = node.attr("Canvas.Left")?.value?.toDoubleOrNull() ?: (element.x - (parentElement?.x ?: 0.0))
                val top = node.attr("Canvas.Top")?.value?.toDoubleOrNull() ?: (element.y - (parentElement?.y ?: 0.0))
                if (shiftX != 0.0) edits["Canvas.Left"] = XamlEdits.format(left + shiftX)
                if (shiftY != 0.0) edits["Canvas.Top"] = XamlEdits.format(top + shiftY)
            } else {
                val margin = parseMargin(node.attr("Margin")?.value)
                margin[0] += shiftX
                margin[1] += shiftY
                edits["Margin"] = formatMargin(margin)
            }
        }
        XamlEdits.setAttributes(project, document, node, edits)
    }

    private fun parseMargin(text: String?): DoubleArray {
        val parts = text?.split(',', ' ')?.filter { it.isNotBlank() }?.mapNotNull { it.toDoubleOrNull() } ?: emptyList()
        return when (parts.size) {
            1 -> DoubleArray(4) { parts[0] }
            2 -> doubleArrayOf(parts[0], parts[1], parts[0], parts[1])
            4 -> parts.toDoubleArray()
            else -> DoubleArray(4)
        }
    }

    private fun formatMargin(m: DoubleArray) = m.joinToString(",") { XamlEdits.format(it) }

    private fun showContextMenu(index: Int, e: MouseEvent) {
        val node = nodeByIndex[index] ?: return
        val menu = JPopupMenu()
        fun item(text: String, enabled: Boolean = true, run: () -> Unit) = JMenuItem(text).apply {
            isEnabled = enabled
            addActionListener { run() }
            menu.add(this)
        }
        item("Go to XAML") { moveCaret(node.start) }
        item("Select Parent", node.parent != null) {
            val p = generateSequence(node.parent) { it.parent }.firstOrNull { c -> nodeByIndex.values.any { it === c } }
            p?.let { select(nodeByIndex.entries.first { entry -> entry.value === it }.key, fromSurface = true) }
        }
        menu.addSeparator()
        for (wrapper in listOf("Grid", "StackPanel", "Border")) {
            item("Wrap in $wrapper", node.parent != null) {
                if (editable()) XamlEdits.wrap(project, document, node, wrapper)
            }
        }
        menu.addSeparator()
        item("Delete", node.parent != null) { deleteElement(index) }
        menu.show(surface, e.x, e.y)
    }

    // ---- FileEditor ------------------------------------------------------------------------------------------------

    override fun getComponent(): JComponent = root

    override fun getPreferredFocusedComponent(): JComponent = surface

    override fun getName(): String = "Design"

    override fun setState(state: FileEditorState) {}

    override fun isModified(): Boolean = false

    override fun isValid(): Boolean = file.isValid

    override fun addPropertyChangeListener(listener: PropertyChangeListener) {}

    override fun removePropertyChangeListener(listener: PropertyChangeListener) {}

    override fun getFile(): VirtualFile = file

    override fun getCurrentLocation(): FileEditorLocation? = null

    override fun dispose() {
        disposed = true
    }
}
