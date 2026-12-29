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
        list.dragEnabled = !java.awt.GraphicsEnvironment.isHeadless()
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

    private var supported: Set<String>? = null
    private var filterText = ""

    /** Hides controls the host cannot compile or render on its operating system; null shows everything. */
    fun applySupport(supported: Set<String>?) {
        if (supported == this.supported) return
        this.supported = supported
        fill(filterText)
    }

    /** Names of the controls currently offered, for tests. */
    val offered: List<String> get() = (0 until model.size()).mapNotNull { (model.getElementAt(it) as? ToolboxItem)?.name }

    private fun isSupported(item: ToolboxItem): Boolean {
        val allowed = supported ?: return true
        return Regex("<([A-Za-z0-9_]+)").findAll(item.snippet).all { it.groupValues[1] in allowed }
    }

    private fun fill(filter: String) {
        filterText = filter
        model.clear()
        val items = Catalog.toolbox.filter { it.name.contains(filter.trim(), ignoreCase = true) && isSupported(it) }
        for ((category, group) in items.groupBy { it.category }) {
            model.addElement(category)
            group.forEach(model::addElement)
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
