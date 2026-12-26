package com.chrispulman.rpf.designer.editor

import com.intellij.openapi.command.WriteCommandAction
import com.intellij.openapi.fileEditor.FileDocumentManager
import com.intellij.openapi.fileEditor.ex.FileEditorProviderManager
import com.intellij.openapi.command.undo.UndoManager
import com.intellij.openapi.roots.ModuleRootModificationUtil
import com.intellij.openapi.vfs.LocalFileSystem
import com.intellij.openapi.vfs.VirtualFile
import com.intellij.testFramework.PlatformTestUtil
import com.intellij.testFramework.fixtures.BasePlatformTestCase
import java.awt.event.InputEvent
import java.awt.event.MouseEvent
import java.nio.file.Files
import java.nio.file.Path
import java.nio.file.StandardCopyOption

/**
 * Opens the real RPF sample XAML files in the real editor stack (provider, split editor, design host process)
 * and drives the design surface the way a user would.
 */
class DesignerEditorIntegrationTest : BasePlatformTestCase() {
    private lateinit var samples: Path

    override fun setUp() {
        super.setUp()
        val source = Path.of(System.getProperty("rpf.samples"))
        samples = Files.createTempDirectory("rpf-samples")
        source.toFile().walkTopDown()
            .onEnter { it.name !in setOf("bin", "obj", ".idea", ".vs") }
            .filter { it.isFile }
            .forEach { f ->
                val target = samples.resolve(source.relativize(f.toPath()).toString())
                Files.createDirectories(target.parent)
                Files.copy(f.toPath(), target, StandardCopyOption.REPLACE_EXISTING)
            }
        val root = LocalFileSystem.getInstance().refreshAndFindFileByNioFile(samples)!!
        ModuleRootModificationUtil.addContentRoot(module, root)
    }

    override fun tearDown() {
        try {
            samples.toFile().deleteRecursively()
        } finally {
            super.tearDown()
        }
    }

    private val opened = ArrayList<RpfXamlEditor>()

    private fun open(relative: String): Pair<VirtualFile, RpfXamlEditor> {
        val vf = LocalFileSystem.getInstance().refreshAndFindFileByNioFile(samples.resolve(relative))!!
        // the platform must select our provider for RPF XAML ...
        val providers = FileEditorProviderManager.getInstance().getProviderList(project, vf)
        assertTrue("RPF provider not offered for $relative: ${providers.map { it.editorTypeId }}", providers.any { it is RpfXamlEditorProvider })
        // ... which then builds the split code/design editor (the test editor manager only creates text editors)
        val editor = RpfXamlEditorProvider().createEditor(project, vf) as RpfXamlEditor
        opened.add(editor)
        com.intellij.openapi.util.Disposer.register(testRootDisposable, editor)
        return vf to editor
    }

    private fun waitForRender(editor: RpfXamlEditor, after: Int = 0) {
        PlatformTestUtil.waitWithEventsDispatching("The design surface never rendered: ${editor.design.status.text}", { editor.design.renderedCount > after || editor.design.status.text.let { it.startsWith("Line ") || it.contains("not found") } }, 180)
        assertTrue("Render failed: ${editor.design.status.text}", editor.design.renderedCount > after)
    }

    fun testSampleViewsOpenAndRender() {
        val views = mapOf(
            "OperationsDashboard/OperationsDashboard.App/TaskBoard/MainWindow.xaml" to "Window",
            "OperationsDashboard/OperationsDashboard.App/TaskBoard/TaskCard.xaml" to "UserControl",
            "OperationsDashboard/OperationsDashboard.App/ControlGallery/MainWindow.xaml" to "Window",
            "OperationsDashboard/Compatibility/CompatibilityWindow.xaml" to "Window",
            "CompatibilityControls/CompatibilityCard.xaml" to "UserControl",
            "OperationsDashboard/OperationsDashboard.App/MainWindow.xaml" to "Window",
            "OperationsDashboard/OperationsDashboard.Controls/SensorTile.xaml" to "UserControl",
            "OperationsDashboard/OperationsDashboard.Controls/FleetList.xaml" to "UserControl",
            "OperationsDashboard/SdkSwitch/SdkSwitchWindow.xaml" to "Window",
        )
        for ((relative, rootType) in views) {
            val (_, editor) = open(relative)
            waitForRender(editor)
            val surface = editor.design.surface
            assertNotNull("$relative has no image", surface.image)
            assertTrue("$relative produced no elements", surface.elements.isNotEmpty())
            assertEquals(rootType, surface.elements.first().type)
            assertTrue("$relative: ${editor.design.status.text}", editor.design.status.text.contains(rootType))
            // every reported element must map back to XAML text
            assertEquals(surface.elements.size, editor.design.nodeByIndex.size)
        }
    }

    fun testClickSelectsElementAndMovesCaret() {
        val (_, editor) = open("OperationsDashboard/OperationsDashboard.App/TaskBoard/TaskCard.xaml")
        waitForRender(editor)
        val design = editor.design
        val target = design.surface.elements.first { it.type == "TextBox" }
        val point = design.surface.centerOf(target)
        val s = design.surface
        s.dispatchEvent(MouseEvent(s, MouseEvent.MOUSE_PRESSED, System.currentTimeMillis(), InputEvent.BUTTON1_DOWN_MASK, point.x, point.y, 1, false, MouseEvent.BUTTON1))
        s.dispatchEvent(MouseEvent(s, MouseEvent.MOUSE_RELEASED, System.currentTimeMillis(), 0, point.x, point.y, 1, false, MouseEvent.BUTTON1))
        assertEquals(target.index, s.selectedIndex)
        val node = design.nodeByIndex.getValue(target.index)
        assertEquals(node.start, editor.editor.caretModel.offset)
    }

    fun testEditsApplyToDocumentRerenderAndUndo() {
        val (vf, editor) = open("OperationsDashboard/OperationsDashboard.App/TaskBoard/TaskCard.xaml")
        waitForRender(editor)
        val design = editor.design
        val document = FileDocumentManager.getInstance().getDocument(vf)!!
        val original = document.text
        val textBox = design.surface.elements.first { it.type == "TextBox" }

        // property edit through the property grid path
        design.select(textBox.index, fromSurface = true)
        var rendered = design.renderedCount
        design.setProperty("Height", "50")
        assertTrue(document.text.contains("Height=\"50\""))
        waitForRender(editor, rendered)
        assertEquals(50.0, design.surface.elements.first { it.name == "TaskTitle" }.height, 0.5)

        // drag-resize
        rendered = design.renderedCount
        val grown = design.surface.elements.first { it.name == "TaskTitle" }
        design.resizeElement(grown.index, Handle.E, 30.0, 0.0)
        assertTrue(document.text.contains("Width=\"440\""))
        waitForRender(editor, rendered)

        // toolbox drop into the StackPanel
        rendered = design.renderedCount
        val before = design.surface.elements.size
        val panel = design.surface.elements.first { it.type == "StackPanel" }
        design.dropItem("Button", 5.0, 5.0, panel.index)
        assertTrue(document.text.contains("<Button"))
        waitForRender(editor, rendered)
        assertEquals(before + 1, design.surface.elements.size)

        // delete the new button again
        rendered = design.renderedCount
        val button = design.surface.elements.first { it.type == "Button" }
        design.deleteElement(button.index)
        waitForRender(editor, rendered)
        assertEquals(before, design.surface.elements.size)

        // everything above is plain document edits, so undo restores the original text
        WriteCommandAction.runWriteCommandAction(project) {
            val undo = UndoManager.getInstance(project)
            val fileEditor = editor
            var guard = 0
            while (undo.isUndoAvailable(fileEditor) && document.text != original && guard++ < 20) undo.undo(fileEditor)
        }
        assertEquals(original, document.text)
    }

    fun testSyntaxErrorKeepsLastGoodImageAndReportsLine() {
        val (vf, editor) = open("OperationsDashboard/OperationsDashboard.App/TaskBoard/TaskCard.xaml")
        waitForRender(editor)
        val document = FileDocumentManager.getInstance().getDocument(vf)!!
        val good = editor.design.surface.image
        WriteCommandAction.runWriteCommandAction(project) { document.insertString(document.textLength, "<Broken") }
        PlatformTestUtil.waitWithEventsDispatching("error status", { editor.design.status.text.startsWith("Line ") }, 120)
        assertSame(good, editor.design.surface.image)
    }

    private fun click(design: DesignerPreviewEditor, type: String): com.chrispulman.rpf.designer.host.DesignElement {
        val s = design.surface
        val target = s.elements.first { it.type == type }
        val point = s.centerOf(target)
        s.dispatchEvent(MouseEvent(s, MouseEvent.MOUSE_PRESSED, System.currentTimeMillis(), InputEvent.BUTTON1_DOWN_MASK, point.x, point.y, 1, false, MouseEvent.BUTTON1))
        s.dispatchEvent(MouseEvent(s, MouseEvent.MOUSE_RELEASED, System.currentTimeMillis(), 0, point.x, point.y, 1, false, MouseEvent.BUTTON1))
        assertEquals(target.index, s.selectedIndex)
        return target
    }

    fun testClickingAComponentShowsItsFullPropertyEditor() {
        val (vf, editor) = open("OperationsDashboard/OperationsDashboard.App/TaskBoard/TaskCard.xaml")
        waitForRender(editor)
        val design = editor.design
        val document = FileDocumentManager.getInstance().getDocument(vf)!!
        click(design, "TextBox")
        val rows = design.properties.rowNames
        // typed property coverage from the runtime, not just attributes already in the XAML
        for (expected in listOf("Width", "Height", "Margin", "Padding", "Background", "Foreground", "FontSize", "FontWeight", "HorizontalAlignment", "Visibility", "IsEnabled", "Text", "Panel.ZIndex")) {
            assertTrue("missing $expected in $rows", expected in rows)
        }
        shoot(editor, "properties-textbox")
        // existing XAML values are shown, defaults are not written
        assertEquals("410", design.properties.valueForTest("Width"))
        assertEquals("TaskTitle", design.properties.valueForTest("Name"))
        assertFalse(document.text.contains("Opacity="))

        // text/number editor
        var rendered = design.renderedCount
        design.properties.commitForTest("Height", "60")
        assertTrue(document.text.contains("Height=\"60\""))
        waitForRender(editor, rendered)
        assertEquals(60.0, design.surface.elements.first { it.name == "TaskTitle" }.height, 0.5)

        // enum editor and brush editor, selection survives the re-render
        rendered = design.renderedCount
        design.properties.commitForTest("HorizontalAlignment", "Left")
        assertTrue(document.text.contains("HorizontalAlignment=\"Left\""))
        waitForRender(editor, rendered)
        rendered = design.renderedCount
        design.properties.commitForTest("Background", "#FFCC00")
        assertTrue(document.text.contains("Background=\"#FFCC00\""))
        waitForRender(editor, rendered)
        assertEquals("TextBox", design.surface.elements.first { it.index == design.surface.selectedIndex }.type)
        assertEquals("#FFCC00", design.properties.valueForTest("Background"))

        // clearing removes the attribute
        rendered = design.renderedCount
        design.properties.commitForTest("Height", "")
        assertFalse(document.text.contains("Height=\"60\""))
        waitForRender(editor, rendered)
    }

    fun testTypingInTheXamlUpdatesTheLiveView() {
        val (vf, editor) = open("OperationsDashboard/OperationsDashboard.App/TaskBoard/TaskCard.xaml")
        waitForRender(editor)
        val design = editor.design
        val document = FileDocumentManager.getInstance().getDocument(vf)!!
        val before = design.surface.elements.size
        val at = document.text.indexOf("</StackPanel>")
        // character by character, as a user types; the half-typed states must not break the view
        val typed = "<Button Content=\"Typed\" Width=\"70\" />"
        var offset = at
        for (ch in typed) {
            WriteCommandAction.runWriteCommandAction(project) { document.insertString(offset, ch.toString()) }
            offset++
        }
        PlatformTestUtil.waitWithEventsDispatching("final render", { design.surface.elements.size == before + 1 }, 120)
        assertEquals(before + 1, design.surface.elements.size)
        assertTrue(design.surface.elements.any { it.type == "Button" })
        // and deleting it again brings the view back
        WriteCommandAction.runWriteCommandAction(project) { document.deleteString(at, at + typed.length) }
        PlatformTestUtil.waitWithEventsDispatching("render after delete", { design.surface.elements.size == before }, 120)
    }

    fun testUnsupportedControlsAreNotOffered() {
        val (_, editor) = open("OperationsDashboard/OperationsDashboard.App/TaskBoard/TaskCard.xaml")
        waitForRender(editor)
        val toolbox = editor.design.toolbox
        val capabilities = checkNotNull(project.getService(com.chrispulman.rpf.designer.host.DesignerHost::class.java).capabilities)
        // host reports only what the compiler accepts and the OS supports; no Win32 interop on non-Windows
        assertTrue(capabilities.supported.containsAll(listOf("Grid", "Button", "TextBox")))
        assertTrue(capabilities.supported.none { it.startsWith("Hwnd") } || capabilities.platform == "windows")
        assertTrue(toolbox.offered.all { name -> Catalog.toolbox.first { it.name == name }.snippet.let { s -> Regex("<([A-Za-z0-9_]+)").findAll(s).all { it.groupValues[1] in capabilities.supported } } })
        // unsupported entries are filtered out, supported ones stay
        toolbox.applySupport(setOf("Grid", "Button"))
        assertEquals(listOf("Grid", "Button"), toolbox.offered)
        toolbox.applySupport(null)
        assertEquals(Catalog.toolbox.size, toolbox.offered.size)
    }

    /** Paints the design editor offscreen so a human can look at the real UI (build/ui-shots). */
    private fun shoot(editor: RpfXamlEditor, name: String) {
        val c = editor.design.component
        c.setSize(1200, 760)
        c.doLayout()
        fun layoutAll(x: java.awt.Component) { (x as? java.awt.Container)?.let { it.doLayout(); it.components.forEach(::layoutAll) } }
        layoutAll(c)
        val img = java.awt.image.BufferedImage(1200, 760, java.awt.image.BufferedImage.TYPE_INT_RGB)
        val g = img.createGraphics()
        c.paint(g)
        g.dispose()
        val dir = java.io.File(System.getProperty("rpf.shots") ?: "build/ui-shots").also { it.mkdirs() }
        javax.imageio.ImageIO.write(img, "png", java.io.File(dir, "$name.png"))
    }
}
