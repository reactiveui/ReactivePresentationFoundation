package com.chrispulman.rpf.designer.editor

import com.chrispulman.rpf.designer.xaml.XNode
import com.chrispulman.rpf.designer.xaml.XamlEdits
import com.intellij.openapi.ui.ComboBox
import com.intellij.ui.ColoredListCellRenderer
import com.intellij.ui.DocumentAdapter
import com.intellij.ui.SearchTextField
import com.intellij.ui.SimpleTextAttributes
import com.intellij.ui.components.JBLabel
import com.intellij.ui.components.JBList
import com.intellij.ui.components.JBScrollPane
import com.intellij.ui.table.JBTable
import com.intellij.ui.treeStructure.Tree
import com.intellij.util.ui.JBUI
import java.awt.BorderLayout
import java.awt.datatransfer.StringSelection
import java.awt.datatransfer.Transferable
import java.awt.event.MouseAdapter
import java.awt.event.MouseEvent
import javax.swing.DefaultCellEditor
import javax.swing.DefaultComboBoxModel
import javax.swing.DefaultListModel
import javax.swing.JButton
import javax.swing.JComponent
import javax.swing.JList
import javax.swing.JPanel
import javax.swing.TransferHandler
import javax.swing.event.DocumentEvent
import javax.swing.table.AbstractTableModel
import javax.swing.tree.DefaultMutableTreeNode
import javax.swing.tree.DefaultTreeModel
import javax.swing.tree.TreePath

/** Draggable list of controls. Double-click inserts the control into the selected container. */
class ToolboxPanel(private val onInsert: (ToolboxItem) -> Unit) : JPanel(BorderLayout()) {
    private val model = DefaultListModel<Any>()
    private val list = JBList(model)
    private val search = SearchTextField(false)

    init {
        list.dragEnabled = true
        list.transferHandler = object : TransferHandler() {
            override fun getSourceActions(c: JComponent) = COPY

            override fun createTransferable(c: JComponent): Transferable? {
                val item = list.selectedValue as? ToolboxItem ?: return null
                return StringSelection(ToolboxTransfer.PREFIX + item.name)
            }
        }
        list.cellRenderer = object : ColoredListCellRenderer<Any>() {
            override fun customizeCellRenderer(list: JList<out Any>, value: Any?, index: Int, selected: Boolean, hasFocus: Boolean) {
                when (value) {
                    is String -> append(value, SimpleTextAttributes.GRAYED_BOLD_ATTRIBUTES)
                    is ToolboxItem -> {
                        ipad = JBUI.insetsLeft(12)
                        append(value.name)
                    }
                }
            }
        }
        list.addMouseListener(object : MouseAdapter() {
            override fun mouseClicked(e: MouseEvent) {
                if (e.clickCount == 2) (list.selectedValue as? ToolboxItem)?.let(onInsert)
            }
        })
        search.addDocumentListener(object : DocumentAdapter() {
            override fun textChanged(e: DocumentEvent) = fill(search.text)
        })
        add(search, BorderLayout.NORTH)
        add(JBScrollPane(list), BorderLayout.CENTER)
        fill("")
    }

    private fun fill(filter: String) {
        model.clear()
        val items = Catalog.toolbox.filter { it.name.contains(filter.trim(), ignoreCase = true) }
        for ((category, group) in items.groupBy { it.category }) {
            model.addElement(category)
            group.forEach(model::addElement)
        }
    }
}

/** Attribute grid for the selected element. */
class PropertiesPanel(private val onSet: (name: String, value: String?) -> Unit) : JPanel(BorderLayout()) {
    private val header = JBLabel(" ")
    private val rows = ArrayList<Pair<String, String>>()
    private val model = object : AbstractTableModel() {
        override fun getRowCount() = rows.size
        override fun getColumnCount() = 2
        override fun getColumnName(column: Int) = if (column == 0) "Property" else "Value"
        override fun getValueAt(row: Int, column: Int) = if (column == 0) rows[row].first else rows[row].second
        override fun isCellEditable(row: Int, column: Int) = column == 1
        override fun setValueAt(value: Any?, row: Int, column: Int) {
            val text = value?.toString() ?: return
            val name = rows[row].first
            if (text != rows[row].second) onSet(name, text)
        }
    }
    private val table = JBTable(model)
    private val addBox = ComboBox(DefaultComboBoxModel(Catalog.commonProperties.toTypedArray())).apply { isEditable = true }
    private var suppress = false

    init {
        table.setShowGrid(true)
        table.putClientProperty("terminateEditOnFocusLost", true)
        table.setDefaultEditor(Any::class.java, null)
        table.columnModel.getColumn(1).cellEditor = object : DefaultCellEditor(ComboBox<String>().apply { isEditable = true }) {
            override fun getTableCellEditorComponent(t: javax.swing.JTable, value: Any?, isSelected: Boolean, row: Int, column: Int): java.awt.Component {
                @Suppress("UNCHECKED_CAST")
                val box = component as ComboBox<String>
                val values = Catalog.enumValues[rows[row].first].orEmpty()
                box.model = DefaultComboBoxModel(values.toTypedArray())
                box.selectedItem = value?.toString().orEmpty()
                return box
            }
        }
        val add = JButton("Add").apply {
            addActionListener {
                val name = (addBox.editor.item as? String)?.trim().orEmpty()
                if (name.isNotEmpty() && !suppress) onSet(name, defaultFor(name))
            }
        }
        val remove = JButton("Remove").apply {
            addActionListener {
                val row = table.selectedRow
                if (row >= 0 && !suppress) onSet(rows[row].first, null)
            }
        }
        val bottom = JPanel(BorderLayout(4, 0))
        bottom.add(addBox, BorderLayout.CENTER)
        val buttons = JPanel(java.awt.FlowLayout(java.awt.FlowLayout.RIGHT, 4, 0))
        buttons.add(add)
        buttons.add(remove)
        bottom.add(buttons, BorderLayout.EAST)
        bottom.border = JBUI.Borders.empty(4)
        header.border = JBUI.Borders.empty(4, 6)
        add(header, BorderLayout.NORTH)
        add(JBScrollPane(table), BorderLayout.CENTER)
        add(bottom, BorderLayout.SOUTH)
    }

    private fun defaultFor(name: String): String = when (name) {
        "Width", "Height", "MinWidth", "MinHeight", "MaxWidth", "MaxHeight", "FontSize" -> "100"
        "Margin", "Padding" -> "0"
        "Opacity" -> "1"
        "Grid.Row", "Grid.Column", "Canvas.Left", "Canvas.Top" -> "0"
        "Grid.RowSpan", "Grid.ColumnSpan" -> "1"
        else -> Catalog.enumValues[name]?.firstOrNull() ?: ""
    }

    fun show(node: XNode?, type: String?) {
        suppress = true
        try {
            rows.clear()
            if (node != null) {
                node.attrs.filter { !it.name.startsWith("xmlns") }.forEach { rows.add(it.name to XamlEdits.unescape(it.value)) }
            }
            header.text = if (node == null) "No selection" else "${type ?: node.localName}  (${rows.size} properties)"
            model.fireTableDataChanged()
        } finally {
            suppress = false
        }
    }
}

/** Tree of the document's elements. */
class OutlinePanel(private val onSelect: (List<Int>) -> Unit) : JPanel(BorderLayout()) {
    private class Entry(val path: List<Int>, val label: String) {
        override fun toString() = label
    }

    private val tree = Tree(DefaultTreeModel(DefaultMutableTreeNode("")))
    private var suppress = false

    init {
        tree.isRootVisible = false
        tree.addTreeSelectionListener {
            if (suppress) return@addTreeSelectionListener
            val entry = (tree.lastSelectedPathComponent as? DefaultMutableTreeNode)?.userObject as? Entry ?: return@addTreeSelectionListener
            onSelect(entry.path)
        }
        add(JBScrollPane(tree), BorderLayout.CENTER)
    }

    fun update(root: XNode?, selected: List<Int>?) {
        suppress = true
        try {
            val top = DefaultMutableTreeNode("")
            var selectedNode: DefaultMutableTreeNode? = null
            fun build(node: XNode, into: DefaultMutableTreeNode) {
                if (node.isPropertyElement || node.localName.let { it == "ResourceDictionary" }) {
                    // Property elements are shown through their object children.
                    node.children.forEach { build(it, into) }
                    return
                }
                val name = node.attr("x:Name")?.value ?: node.attr("Name")?.value
                val tn = DefaultMutableTreeNode(Entry(node.path(), if (name != null) "${node.localName} · $name" else node.localName))
                into.add(tn)
                if (node.path() == selected) selectedNode = tn
                node.children.forEach { build(it, tn) }
            }
            root?.let { build(it, top) }
            (tree.model as DefaultTreeModel).setRoot(top)
            for (i in 0 until tree.rowCount) tree.expandRow(i)
            selectedNode?.let { tree.selectionPath = TreePath(it.path) }
        } finally {
            suppress = false
        }
    }
}
