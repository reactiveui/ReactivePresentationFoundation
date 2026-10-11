package com.chrispulman.rpf.designer.editor

import com.chrispulman.rpf.designer.host.DesignElement
import com.chrispulman.rpf.designer.host.PropInfo
import com.chrispulman.rpf.designer.xaml.XNode
import com.chrispulman.rpf.designer.xaml.XamlEdits
import com.intellij.openapi.ui.ComboBox
import com.intellij.ui.ColorChooser
import com.intellij.ui.DocumentAdapter
import com.intellij.ui.SearchTextField
import com.intellij.ui.components.JBCheckBox
import com.intellij.ui.components.JBLabel
import com.intellij.ui.components.JBScrollPane
import com.intellij.ui.components.JBTextField
import com.intellij.util.ui.JBUI
import java.awt.BorderLayout
import java.awt.Color
import java.awt.Component
import java.awt.Font
import java.awt.GridBagConstraints
import java.awt.GridBagLayout
import java.awt.event.FocusAdapter
import java.awt.event.FocusEvent
import javax.swing.DefaultComboBoxModel
import javax.swing.JButton
import javax.swing.JComponent
import javax.swing.JPanel
import javax.swing.event.DocumentEvent
import javax.swing.text.JTextComponent

/**
 * Property editor for the selected element: every property the RPF runtime exposes for its type (filtered for the
 * host operating system), grouped by category, with typed editors. Values already written in the XAML are shown in
 * bold; unset properties show the runtime default as a hint. Editing writes the attribute straight into the document.
 */
class PropertySheet(private val onSet: (name: String, value: String?) -> Unit) : JPanel(BorderLayout()) {
    private class Row(val info: PropInfo, val label: JBLabel, val editor: JComponent, val refresh: (String?, String?) -> Unit)

    private val header = JBLabel(" ")
    private val search = SearchTextField(false)
    private val setOnly = JBCheckBox("Set only")
    private val body = object : JPanel(GridBagLayout()), javax.swing.Scrollable {
        override fun getPreferredScrollableViewportSize() = preferredSize
        override fun getScrollableUnitIncrement(r: java.awt.Rectangle, o: Int, d: Int) = JBUI.scale(16)
        override fun getScrollableBlockIncrement(r: java.awt.Rectangle, o: Int, d: Int) = JBUI.scale(64)
        override fun getScrollableTracksViewportWidth() = true
        override fun getScrollableTracksViewportHeight() = false
    }
    private val custom = ComboBox(DefaultComboBoxModel(Catalog.commonProperties.toTypedArray())).apply { isEditable = true }
    private var rows = ArrayList<Row>()
    private var key: String? = null
    private var node: XNode? = null
    private var element: DesignElement? = null
    private var suppress = false

    /** Names of the rows currently built, for tests. */
    val rowNames: List<String> get() = rows.map { it.info.name }

    init {
        header.border = JBUI.Borders.empty(4, 6)
        val top = JPanel(BorderLayout(4, 0))
        top.add(search, BorderLayout.CENTER)
        top.add(setOnly, BorderLayout.EAST)
        top.border = JBUI.Borders.empty(0, 4, 4, 4)
        val north = JPanel(BorderLayout())
        north.add(header, BorderLayout.NORTH)
        north.add(top, BorderLayout.SOUTH)
        add(north, BorderLayout.NORTH)
        add(JBScrollPane(body).apply { border = JBUI.Borders.empty() }, BorderLayout.CENTER)

        val add = JButton("Add").apply {
            addActionListener {
                val name = (custom.editor.item as? String)?.trim().orEmpty()
                if (name.isNotEmpty() && !suppress) onSet(name, defaultFor(name))
            }
        }
        val bottom = JPanel(BorderLayout(4, 0))
        bottom.add(JBLabel("Attribute:"), BorderLayout.WEST)
        bottom.add(custom, BorderLayout.CENTER)
        bottom.add(add, BorderLayout.EAST)
        bottom.border = JBUI.Borders.empty(4)
        add(bottom, BorderLayout.SOUTH)

        search.addDocumentListener(object : DocumentAdapter() {
            override fun textChanged(e: DocumentEvent) = applyFilter()
        })
        setOnly.addActionListener { applyFilter() }
    }

    /** Looks up the XAML attribute for a property; `Name` may be written as `x:Name`. */
    private fun attrKey(node: XNode, name: String): String =
        if (name == "Name" && node.attr("Name") == null && node.attr("x:Name") != null) "x:Name" else name

    private fun setValue(node: XNode, name: String): String? = node.attr(attrKey(node, name))?.value?.let { XamlEdits.unescape(it) }

    private fun attachedFor(parentType: String?): List<PropInfo> = buildList {
        when (parentType) {
            "Grid" -> {
                add(PropInfo("Grid.Row", "number", "Layout"))
                add(PropInfo("Grid.Column", "number", "Layout"))
                add(PropInfo("Grid.RowSpan", "number", "Layout"))
                add(PropInfo("Grid.ColumnSpan", "number", "Layout"))
            }
            "Canvas" -> listOf("Left", "Top", "Right", "Bottom").forEach { add(PropInfo("Canvas.$it", "number", "Layout")) }
            "DockPanel" -> add(PropInfo("DockPanel.Dock", "enum", "Layout", listOf("Left", "Top", "Right", "Bottom")))
        }
        if (parentType in Catalog.panels) add(PropInfo("Panel.ZIndex", "number", "Layout"))
    }

    fun show(node: XNode?, element: DesignElement?, props: List<PropInfo>) {
        this.node = node
        this.element = element
        if (node == null) {
            clear("No selection")
            return
        }
        val parentType = node.parent?.localName
        val all = props + attachedFor(parentType)
        val newKey = "${node.path()}|${element?.type}|${all.size}"
        if (newKey == key) {
            refreshValues(node)
            return
        }
        key = newKey
        build(node, element, all)
    }

    private fun clear(text: String) {
        key = null
        rows = ArrayList()
        body.removeAll()
        header.text = text
        body.revalidate()
        body.repaint()
    }

    private fun build(node: XNode, element: DesignElement?, all: List<PropInfo>) {
        suppress = true
        try {
            body.removeAll()
            rows = ArrayList()
            header.text = element?.let { e -> e.name?.let { "${e.type} · $it" } ?: e.type } ?: node.localName
            val known = all.map { it.name }.toSet()
            val extras = node.attrs
                .filter { !it.name.startsWith("xmlns") && !it.name.startsWith("x:") && it.name !in known && !(it.name == "Name") }
                .map { PropInfo(it.name, "string", "Other attributes") }
            val gc = GridBagConstraints().apply { gridx = 0; gridy = 0; anchor = GridBagConstraints.NORTHWEST; fill = GridBagConstraints.HORIZONTAL; weightx = 1.0; insets = JBUI.insets(1, 6) }
            val categories = (all + extras).groupBy { it.category }
            val order = listOf("Common", "Text", "Brush", "Layout", "Other", "Other attributes")
            for (category in order.filter { it in categories }) {
                gc.gridx = 0
                gc.gridwidth = 2
                gc.insets = JBUI.insets(8, 6, 2, 6)
                val label = JBLabel(category).apply { font = font.deriveFont(Font.BOLD) }
                body.add(label, gc)
                gc.gridy++
                for (info in categories.getValue(category)) {
                    val row = createRow(node, info)
                    rows.add(row)
                    gc.gridwidth = 1
                    gc.gridx = 0
                    gc.weightx = 0.45
                    gc.insets = JBUI.insets(1, 14, 1, 6)
                    body.add(row.label, gc)
                    gc.gridx = 1
                    gc.weightx = 0.55
                    gc.insets = JBUI.insets(1, 0, 1, 6)
                    body.add(row.editor, gc)
                    gc.gridy++
                }
            }
            gc.gridx = 0
            gc.gridwidth = 2
            gc.weighty = 1.0
            gc.fill = GridBagConstraints.BOTH
            body.add(JPanel(), gc)
            applyFilter()
        } finally {
            suppress = false
        }
        body.revalidate()
        body.repaint()
    }

    private fun createRow(node: XNode, info: PropInfo): Row {
        val label = JBLabel(info.name)
        fun commit(text: String) {
            if (suppress) return
            val current = this.node?.let { setValue(it, info.name) }
            val value = text.trim()
            if (value.isEmpty()) {
                if (current != null) onSet(attrKey(this.node ?: return, info.name), null)
            } else if (value != current) {
                onSet(attrKey(this.node ?: return, info.name), value)
            }
        }
        val isChoice = info.kind == "bool" || info.kind == "enum"
        val editor: JComponent
        val refresh: (String?, String?) -> Unit
        if (isChoice) {
            val box = ComboBox(DefaultComboBoxModel((listOf("") + info.values).toTypedArray())).apply { isEditable = true }
            box.addActionListener { commit((box.selectedItem as? String).orEmpty()) }
            (box.editor.editorComponent as JTextComponent).addFocusListener(object : FocusAdapter() {
                override fun focusLost(e: FocusEvent) = commit((box.editor.item as? String).orEmpty())
            })
            editor = box
            refresh = { set, current ->
                if (!(box.editor.editorComponent as Component).hasFocus()) box.selectedItem = set ?: ""
                (box.editor.editorComponent as? JBTextField)?.emptyText?.text = current ?: ""
            }
        } else {
            val field = JBTextField()
            field.addActionListener { commit(field.text) }
            field.addFocusListener(object : FocusAdapter() {
                override fun focusLost(e: FocusEvent) = commit(field.text)
            })
            refresh = { set, current ->
                if (!field.hasFocus()) field.text = set ?: ""
                field.emptyText.text = current ?: ""
            }
            if (info.kind == "brush") {
                val pick = JButton("…").apply {
                    margin = JBUI.emptyInsets()
                    toolTipText = "Choose a colour"
                    addActionListener {
                        val initial = parseColor(field.text.ifBlank { field.emptyText.text })
                        ColorChooser.chooseColor(this, "Choose ${info.name}", initial, true)?.let { c ->
                            commit(if (c.alpha == 255) String.format("#%02X%02X%02X", c.red, c.green, c.blue) else String.format("#%02X%02X%02X%02X", c.alpha, c.red, c.green, c.blue))
                        }
                    }
                }
                val panel = JPanel(BorderLayout(2, 0))
                panel.add(field, BorderLayout.CENTER)
                panel.add(pick, BorderLayout.EAST)
                editor = panel
            } else {
                editor = field
            }
        }
        val set = setValue(node, info.name)
        refresh(set, element?.values?.get(info.name))
        label.font = label.font.deriveFont(if (set != null) Font.BOLD else Font.PLAIN)
        label.toolTipText = "${info.name} (${info.kind})"
        return Row(info, label, editor, refresh)
    }

    private fun refreshValues(node: XNode) {
        suppress = true
        try {
            for (row in rows) {
                val set = setValue(node, row.info.name)
                row.refresh(set, element?.values?.get(row.info.name))
                row.label.font = row.label.font.deriveFont(if (set != null) Font.BOLD else Font.PLAIN)
            }
        } finally {
            suppress = false
        }
        applyFilter()
    }

    private fun applyFilter() {
        val text = search.text.trim()
        val node = node
        for (row in rows) {
            val matches = text.isEmpty() || row.info.name.contains(text, ignoreCase = true)
            val isSet = node != null && setValue(node, row.info.name) != null
            val visible = matches && (!setOnly.isSelected || isSet)
            row.label.isVisible = visible
            row.editor.isVisible = visible
        }
        body.revalidate()
    }

    private fun parseColor(text: String): Color? = try {
        val t = text.trim().removePrefix("#")
        when (t.length) {
            6 -> Color(t.toInt(16))
            8 -> Color(t.substring(2).toInt(16)).let { Color(it.red, it.green, it.blue, t.substring(0, 2).toInt(16)) }
            else -> null
        }
    } catch (_: NumberFormatException) {
        null
    }

    private fun defaultFor(name: String): String = when (name) {
        "Width", "Height", "MinWidth", "MinHeight", "MaxWidth", "MaxHeight", "FontSize" -> "100"
        "Margin", "Padding" -> "0"
        "Opacity" -> "1"
        "Grid.Row", "Grid.Column", "Canvas.Left", "Canvas.Top" -> "0"
        "Grid.RowSpan", "Grid.ColumnSpan" -> "1"
        else -> Catalog.enumValues[name]?.firstOrNull() ?: ""
    }

    /** Sets the text of a row's editor and commits it as if typed (tests and keyboard automation). */
    fun commitForTest(name: String, text: String) {
        val row = rows.first { it.info.name == name }
        when (val c = row.editor) {
            is ComboBox<*> -> {
                c.editor.item = text
                (c.editor.editorComponent as JTextComponent).let { f -> f.text = text; (f as? javax.swing.JTextField)?.postActionEvent() }
                c.selectedItem = text
            }
            is JPanel -> (c.getComponent(0) as JBTextField).let { f -> f.text = text; f.postActionEvent() }
            is JBTextField -> { c.text = text; c.postActionEvent() }
        }
    }

    /** The text currently displayed by a row's editor, for tests. */
    fun valueForTest(name: String): String = when (val c = rows.first { it.info.name == name }.editor) {
        is ComboBox<*> -> (c.editor.item as? String).orEmpty()
        is JPanel -> (c.getComponent(0) as JBTextField).text
        is JBTextField -> c.text
        else -> ""
    }
}
