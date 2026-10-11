package com.chrispulman.rpf.designer.xaml

import com.intellij.openapi.command.WriteCommandAction
import com.intellij.openapi.editor.Document
import com.intellij.openapi.project.Project
import java.util.Locale

/** Text edits applied to the XAML document; each public call is one undoable command. */
object XamlEdits {
    private fun lineStart(text: CharSequence, offset: Int): Int {
        var i = offset
        while (i > 0 && text[i - 1] != '\n') i--
        return i
    }

    /** Leading whitespace of the line holding [offset]. */
    fun indentAt(text: CharSequence, offset: Int): String {
        val start = lineStart(text, offset)
        var end = start
        while (end < text.length && (text[end] == ' ' || text[end] == '\t')) end++
        return text.subSequence(start, end).toString()
    }

    private fun run(project: Project, document: Document, name: String, action: () -> Unit) {
        WriteCommandAction.runWriteCommandAction(project, name, null, { action() })
        // Keeps the document in step for the scanner that runs straight after the edit.
        com.intellij.psi.PsiDocumentManager.getInstance(project).commitDocument(document)
    }

    fun setAttribute(project: Project, document: Document, node: XNode, name: String, value: String?) {
        run(project, document, if (value == null) "Remove $name" else "Set $name") {
            val existing = node.attr(name)
            when {
                existing != null && value == null -> {
                    var from = existing.start
                    val text = document.charsSequence
                    while (from > 0 && text[from - 1].isWhitespace() && text[from - 1] != '\n') from--
                    document.deleteString(from, existing.end)
                }
                existing != null -> document.replaceString(existing.valueStart, existing.valueEnd, escape(value!!))
                value != null -> document.insertString(node.nameEnd, " $name=\"${escape(value)}\"")
            }
        }
    }

    /** Sets several attributes in one command (right-to-left so earlier offsets stay valid). */
    fun setAttributes(project: Project, document: Document, node: XNode, values: Map<String, String?>) {
        run(project, document, "Edit ${node.localName}") {
            val text = document.charsSequence
            val edits = ArrayList<Triple<Int, Int, String>>()
            var insertion = ""
            for ((name, value) in values) {
                val existing = node.attr(name)
                when {
                    existing != null && value == null -> {
                        var from = existing.start
                        while (from > 0 && text[from - 1].isWhitespace() && text[from - 1] != '\n') from--
                        edits.add(Triple(from, existing.end, ""))
                    }
                    existing != null -> edits.add(Triple(existing.valueStart, existing.valueEnd, escape(value!!)))
                    value != null -> insertion += " $name=\"${escape(value)}\""
                }
            }
            if (insertion.isNotEmpty()) edits.add(Triple(node.nameEnd, node.nameEnd, insertion))
            for ((from, to, replacement) in edits.sortedByDescending { it.first }) {
                if (from == to) document.insertString(from, replacement) else document.replaceString(from, to, replacement)
            }
        }
    }

    /** Appends [snippet] as the last child of [parent], expanding a self-closing tag when necessary. */
    fun insertChild(project: Project, document: Document, parent: XNode, snippet: String, extraAttributes: Map<String, String> = emptyMap()) {
        run(project, document, "Add control") {
            val text = document.charsSequence
            val baseIndent = indentAt(text, parent.start)
            val childIndent = "$baseIndent    "
            val body = withAttributes(snippet, extraAttributes).lines().joinToString("\n") { childIndent + it }
            if (parent.selfClosing) {
                val slash = text.lastIndexOf('/', parent.openEnd - 1)
                document.replaceString(slash, parent.openEnd, ">\n$body\n$baseIndent</${parent.name}>")
            } else {
                val close = parent.closeStart
                val before = text.subSequence(lineStart(text, close), close)
                if (before.isBlank()) {
                    document.insertString(lineStart(text, close), "$body\n")
                } else {
                    document.insertString(close, "\n$body\n$baseIndent")
                }
            }
        }
    }

    /** Inserts [snippet] as the sibling immediately after [node]. */
    fun insertAfter(project: Project, document: Document, node: XNode, snippet: String) {
        run(project, document, "Add control") {
            val text = document.charsSequence
            val indent = indentAt(text, node.start)
            val body = snippet.lines().joinToString("\n") { indent + it }
            val lineEnd = text.indexOf('\n', node.end).let { if (it < 0) text.length else it }
            val rest = text.subSequence(node.end, lineEnd)
            if (rest.isBlank()) document.insertString(lineEnd, "\n$body") else document.insertString(node.end, "\n$body")
        }
    }

    fun deleteNode(project: Project, document: Document, node: XNode) {
        run(project, document, "Delete ${node.localName}") {
            val text = document.charsSequence
            val ls = lineStart(text, node.start)
            val aloneBefore = text.subSequence(ls, node.start).isBlank()
            val nl = text.indexOf('\n', node.end).let { if (it < 0) text.length else it }
            val aloneAfter = text.subSequence(node.end, nl).isBlank()
            if (aloneBefore && aloneAfter) {
                document.deleteString(ls, minOf(nl + 1, text.length))
            } else {
                document.deleteString(node.start, node.end)
            }
        }
    }

    /** Wraps [node] in a new element, re-indenting nothing so the diff stays minimal. */
    fun wrap(project: Project, document: Document, node: XNode, wrapperName: String) {
        run(project, document, "Wrap in $wrapperName") {
            val text = document.charsSequence
            val indent = indentAt(text, node.start)
            val inner = text.subSequence(node.start, node.end).toString().lines().joinToString("\n") { if (it.isBlank()) it else "    $it" }
            val replacement = "<$wrapperName>\n$indent    ${inner.trimStart()}\n$indent</$wrapperName>"
            document.replaceString(node.start, node.end, replacement)
        }
    }

    private fun withAttributes(snippet: String, extra: Map<String, String>): String {
        if (extra.isEmpty()) return snippet
        val insertAt = snippet.indexOfFirst { it.isWhitespace() || it == '>' || it == '/' }.let { if (it < 0) snippet.length else it }
        val attrs = extra.entries.joinToString("") { " ${it.key}=\"${escape(it.value)}\"" }
        return snippet.substring(0, insertAt) + attrs + snippet.substring(insertAt)
    }

    fun escape(value: String) = value.replace("&", "&amp;").replace("\"", "&quot;").replace("<", "&lt;")

    fun unescape(value: String) = value.replace("&lt;", "<").replace("&quot;", "\"").replace("&amp;", "&")

    fun format(value: Double): String {
        val rounded = Math.round(value).toDouble()
        return if (kotlin.math.abs(value - rounded) < 0.05) rounded.toLong().toString() else String.format(Locale.ROOT, "%.1f", value)
    }
}
