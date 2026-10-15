package com.chrispulman.rpf.designer.xaml

/** An attribute with absolute document offsets. [valueStart]/[valueEnd] exclude the quotes. */
class XAttr(val name: String, val start: Int, val end: Int, val valueStart: Int, val valueEnd: Int, val value: String)

/**
 * An element in the XAML text. Offsets are absolute: [start] is the '<', [openEnd] is just past the '>' of the open tag,
 * [closeStart] is the '<' of the end tag (-1 when self-closing) and [end] is just past the element.
 */
class XNode(val name: String, val start: Int, val nameEnd: Int) {
    var openEnd: Int = start
    var closeStart: Int = -1
    var end: Int = start
    var selfClosing: Boolean = false
    var parent: XNode? = null
    val children = ArrayList<XNode>()
    val attrs = ArrayList<XAttr>()

    val localName: String get() = name.substringAfter(':')
    val isPropertyElement: Boolean get() = localName.contains('.')

    fun attr(name: String): XAttr? = attrs.firstOrNull { it.name == name }

    /** Child elements that are objects (not `Type.Property` elements). */
    val objectChildren: List<XNode> get() = children.filter { !it.isPropertyElement }

    fun contains(offset: Int) = offset in start until end

    /** Path of child indices from the root, stable across edits that do not reorder earlier siblings. */
    fun path(): List<Int> {
        val result = ArrayList<Int>()
        var node: XNode = this
        while (true) {
            val p = node.parent ?: break
            result.add(0, p.children.indexOf(node))
            node = p
        }
        return result
    }
}

object XamlScanner {
    /** Scans [text] leniently so a half-typed document still yields a tree for the part that parses. */
    fun scan(text: String): XNode? {
        var i = 0
        val n = text.length
        var root: XNode? = null
        var current: XNode? = null
        while (i < n) {
            val lt = text.indexOf('<', i)
            if (lt < 0) break
            when {
                text.startsWith("<!--", lt) -> i = text.indexOf("-->", lt + 4).let { if (it < 0) n else it + 3 }
                text.startsWith("<![CDATA[", lt) -> i = text.indexOf("]]>", lt + 9).let { if (it < 0) n else it + 3 }
                text.startsWith("<?", lt) -> i = text.indexOf("?>", lt + 2).let { if (it < 0) n else it + 2 }
                text.startsWith("<!", lt) -> i = text.indexOf('>', lt + 2).let { if (it < 0) n else it + 1 }
                text.startsWith("</", lt) -> {
                    val gt = text.indexOf('>', lt)
                    val close = if (gt < 0) n else gt + 1
                    var node = current
                    val name = text.substring(lt + 2, if (gt < 0) n else gt).trim()
                    // Tolerate mismatched tags by unwinding to the nearest matching open element.
                    while (node != null && node.name != name) node = node.parent
                    if (node != null) {
                        node.closeStart = lt
                        node.end = close
                        current = node.parent
                    }
                    i = close
                }
                else -> {
                    var p = lt + 1
                    while (p < n && !text[p].isWhitespace() && text[p] != '>' && text[p] != '/') p++
                    val node = XNode(text.substring(lt + 1, p), lt, p)
                    p = readAttributes(text, p, node)
                    if (p < n && text[p] == '/') {
                        node.selfClosing = true
                        p = text.indexOf('>', p).let { if (it < 0) n else it + 1 }
                    } else if (p < n && text[p] == '>') {
                        p++
                    }
                    node.openEnd = p
                    if (node.selfClosing) node.end = p
                    if (current != null) {
                        node.parent = current
                        current.children.add(node)
                    } else if (root == null) {
                        root = node
                    }
                    if (!node.selfClosing) current = node
                    i = p
                }
            }
        }
        // Unterminated elements extend to the end of the text.
        var open = current
        while (open != null) {
            if (open.end <= open.start) open.end = n
            open = open.parent
        }
        return root
    }

    private fun readAttributes(text: String, from: Int, node: XNode): Int {
        var p = from
        val n = text.length
        while (p < n) {
            while (p < n && text[p].isWhitespace()) p++
            if (p >= n || text[p] == '>' || text[p] == '/') return p
            val nameStart = p
            while (p < n && !text[p].isWhitespace() && text[p] != '=' && text[p] != '>' && text[p] != '/') p++
            val name = text.substring(nameStart, p)
            while (p < n && text[p].isWhitespace()) p++
            if (p < n && text[p] == '=') {
                p++
                while (p < n && text[p].isWhitespace()) p++
                if (p < n && (text[p] == '"' || text[p] == '\'')) {
                    val quote = text[p]
                    val close = text.indexOf(quote, p + 1)
                    val end = if (close < 0) n else close
                    node.attrs.add(XAttr(name, nameStart, minOf(end + 1, n), p + 1, end, text.substring(p + 1, end)))
                    p = minOf(end + 1, n)
                } else {
                    // Unquoted value: not valid XAML; skip it so scanning continues.
                    while (p < n && !text[p].isWhitespace() && text[p] != '>' && text[p] != '/') p++
                }
            } else if (p == nameStart) {
                p++
            }
        }
        return p
    }

    /** All elements in document order. */
    fun flatten(root: XNode?): List<XNode> {
        val list = ArrayList<XNode>()
        fun walk(node: XNode) {
            list.add(node)
            node.children.forEach(::walk)
        }
        root?.let(::walk)
        return list
    }

    fun resolve(root: XNode?, path: List<Int>): XNode? {
        var node = root ?: return null
        for (index in path) node = node.children.getOrNull(index) ?: return node
        return node
    }

    /** Innermost element whose range contains [offset]. */
    fun findAt(root: XNode?, offset: Int): XNode? {
        var node = root?.takeIf { it.contains(offset) } ?: return null
        while (true) node = node.children.firstOrNull { it.contains(offset) } ?: return node
    }

    fun lineColumnToOffset(text: String, line: Int, column: Int): Int {
        var offset = 0
        var currentLine = 1
        while (currentLine < line) {
            val nl = text.indexOf('\n', offset)
            if (nl < 0) return text.length
            offset = nl + 1
            currentLine++
        }
        return minOf(offset + column - 1, text.length)
    }
}
