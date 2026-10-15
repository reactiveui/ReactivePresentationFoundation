package com.chrispulman.rpf.designer.editor

import com.chrispulman.rpf.designer.host.DesignElement
import com.intellij.ui.JBColor
import com.intellij.util.ui.JBUI
import com.intellij.util.ui.UIUtil
import java.awt.AlphaComposite
import java.awt.BasicStroke
import java.awt.Color
import java.awt.Cursor
import java.awt.Dimension
import java.awt.Graphics
import java.awt.Graphics2D
import java.awt.Point
import java.awt.RenderingHints
import java.awt.datatransfer.DataFlavor
import java.awt.event.KeyAdapter
import java.awt.event.KeyEvent
import java.awt.event.MouseAdapter
import java.awt.event.MouseEvent
import java.awt.geom.Rectangle2D
import java.awt.image.BufferedImage
import javax.swing.JComponent
import javax.swing.TransferHandler

enum class Handle(val cursor: Int) {
    NW(Cursor.NW_RESIZE_CURSOR), N(Cursor.N_RESIZE_CURSOR), NE(Cursor.NE_RESIZE_CURSOR), E(Cursor.E_RESIZE_CURSOR),
    SE(Cursor.SE_RESIZE_CURSOR), S(Cursor.S_RESIZE_CURSOR), SW(Cursor.SW_RESIZE_CURSOR), W(Cursor.W_RESIZE_CURSOR),
}

interface DesignSurfaceListener {
    fun onSelect(index: Int)
    fun onMove(index: Int, dx: Double, dy: Double)
    fun onResize(index: Int, handle: Handle, dx: Double, dy: Double)
    fun onDropItem(itemName: String, x: Double, y: Double, targetIndex: Int)
    fun onDelete(index: Int)
    fun onContextMenu(index: Int, e: MouseEvent)
}

/** The interactive design canvas: shows the rendered image with selection, handles, drag-move/resize and toolbox drops. */
class DesignSurface(private val listener: DesignSurfaceListener) : JComponent() {
    var image: BufferedImage? = null
        set(value) {
            field = value
            revalidate()
            repaint()
        }
    var elements: List<DesignElement> = emptyList()
        set(value) {
            field = value
            repaint()
        }
    var selectedIndex: Int = -1
        set(value) {
            field = value
            repaint()
        }
    /** Pixels in [image] per design unit (the host renders at higher density when zoomed in). */
    var imageScale: Double = 1.0

    var zoom: Double = 1.0
        set(value) {
            field = value.coerceIn(0.1, 8.0)
            revalidate()
            repaint()
        }
    var showGrid: Boolean = false
        set(value) {
            field = value
            repaint()
        }
    var dark: Boolean = false
        set(value) {
            field = value
            repaint()
        }
    var message: String? = null
        set(value) {
            field = value
            repaint()
        }

    private val pad = JBUI.scale(24)
    private var hoverIndex = -1
    private var dropIndex = -1
    private var dragMode = DragMode.NONE
    private var dragHandle: Handle? = null
    private var dragStart = Point()
    private var dragDelta = Point()

    private enum class DragMode { NONE, MOVE, RESIZE }

    init {
        isFocusable = true
        isOpaque = true
        val mouse = object : MouseAdapter() {
            override fun mousePressed(e: MouseEvent) {
                requestFocusInWindow()
                if (e.isPopupTrigger) return popup(e)
                if (e.button != MouseEvent.BUTTON1) return
                val handle = handleAt(e.point)
                if (handle != null && selectedIndex >= 0) {
                    dragMode = DragMode.RESIZE
                    dragHandle = handle
                } else {
                    val hit = hitTest(e.point)
                    if (hit != selectedIndex) {
                        selectedIndex = hit
                        listener.onSelect(hit)
                    }
                    dragMode = if (hit > 0) DragMode.MOVE else DragMode.NONE
                }
                dragStart = e.point
                dragDelta = Point()
            }

            override fun mouseDragged(e: MouseEvent) {
                if (dragMode == DragMode.NONE) return
                dragDelta = Point(e.x - dragStart.x, e.y - dragStart.y)
                repaint()
            }

            override fun mouseReleased(e: MouseEvent) {
                if (e.isPopupTrigger) return popup(e)
                val mode = dragMode
                dragMode = DragMode.NONE
                if (mode != DragMode.NONE && selectedIndex >= 0 && (kotlin.math.abs(dragDelta.x) > 2 || kotlin.math.abs(dragDelta.y) > 2)) {
                    val dx = dragDelta.x / zoom
                    val dy = dragDelta.y / zoom
                    if (mode == DragMode.MOVE) listener.onMove(selectedIndex, dx, dy) else listener.onResize(selectedIndex, dragHandle!!, dx, dy)
                }
                dragDelta = Point()
                repaint()
            }

            override fun mouseMoved(e: MouseEvent) {
                val handle = if (selectedIndex >= 0) handleAt(e.point) else null
                cursor = Cursor.getPredefinedCursor(handle?.cursor ?: Cursor.DEFAULT_CURSOR)
                val hit = hitTest(e.point)
                if (hit != hoverIndex) {
                    hoverIndex = hit
                    repaint()
                }
            }

            override fun mouseExited(e: MouseEvent) {
                hoverIndex = -1
                repaint()
            }

            private fun popup(e: MouseEvent) {
                val hit = hitTest(e.point)
                selectedIndex = hit
                listener.onSelect(hit)
                listener.onContextMenu(hit, e)
            }
        }
        addMouseListener(mouse)
        addMouseMotionListener(mouse)
        addKeyListener(object : KeyAdapter() {
            override fun keyPressed(e: KeyEvent) {
                if ((e.keyCode == KeyEvent.VK_DELETE || e.keyCode == KeyEvent.VK_BACK_SPACE) && selectedIndex > 0) listener.onDelete(selectedIndex)
                val step = if (e.isShiftDown) 10.0 else 1.0
                if (selectedIndex > 0) {
                    when (e.keyCode) {
                        KeyEvent.VK_LEFT -> listener.onMove(selectedIndex, -step, 0.0)
                        KeyEvent.VK_RIGHT -> listener.onMove(selectedIndex, step, 0.0)
                        KeyEvent.VK_UP -> listener.onMove(selectedIndex, 0.0, -step)
                        KeyEvent.VK_DOWN -> listener.onMove(selectedIndex, 0.0, step)
                    }
                }
            }
        })
        transferHandler = object : TransferHandler() {
            override fun canImport(support: TransferSupport): Boolean {
                val ok = support.isDataFlavorSupported(DataFlavor.stringFlavor) && image != null
                if (ok) {
                    val target = containerAt(support.dropLocation.dropPoint)
                    if (target != dropIndex) {
                        dropIndex = target
                        repaint()
                    }
                }
                return ok
            }

            override fun importData(support: TransferSupport): Boolean {
                if (!canImport(support)) return false
                val data = support.transferable.getTransferData(DataFlavor.stringFlavor) as? String ?: return false
                if (!data.startsWith(ToolboxTransfer.PREFIX)) return false
                val point = support.dropLocation.dropPoint
                val target = containerAt(point)
                dropIndex = -1
                listener.onDropItem(data.removePrefix(ToolboxTransfer.PREFIX), (point.x - pad) / zoom, (point.y - pad) / zoom, target)
                repaint()
                return true
            }
        }
    }

    override fun getPreferredSize(): Dimension {
        val img = image ?: return Dimension(400, 300)
        return Dimension((img.width / imageScale * zoom).toInt() + pad * 2, (img.height / imageScale * zoom).toInt() + pad * 2)
    }

    /** Centre of [e] in component coordinates. */
    internal fun centerOf(e: DesignElement): Point =
        Point((pad + (e.x + e.width / 2) * zoom).toInt(), (pad + (e.y + e.height / 2) * zoom).toInt())

    private fun toDesign(p: Point) = Pair((p.x - pad) / zoom, (p.y - pad) / zoom)

    private fun rectOf(e: DesignElement) = Rectangle2D.Double(pad + e.x * zoom, pad + e.y * zoom, e.width * zoom, e.height * zoom)

    /** Innermost element at [p], or -1 when outside the design. */
    fun hitTest(p: Point): Int {
        val (x, y) = toDesign(p)
        return elements.filter { it.contains(x, y) }.maxWithOrNull(compareBy<DesignElement> { it.depth }.thenBy { it.index })?.index ?: -1
    }

    /** The deepest element under the point that can host children; the root when none does. */
    private fun containerAt(p: Point): Int {
        val (x, y) = toDesign(p)
        val hits = elements.filter { it.contains(x, y) && (it.type in Catalog.panels || it.type in Catalog.contentHosts || it.type in Catalog.collectionHosts) }
        return hits.maxWithOrNull(compareBy<DesignElement> { it.depth }.thenBy { it.index })?.index ?: elements.firstOrNull()?.index ?: -1
    }

    private fun handleRects(r: Rectangle2D.Double): Map<Handle, Rectangle2D.Double> {
        val s = JBUI.scale(7).toDouble()
        fun at(cx: Double, cy: Double) = Rectangle2D.Double(cx - s / 2, cy - s / 2, s, s)
        val cx = r.x + r.width / 2
        val cy = r.y + r.height / 2
        return mapOf(
            Handle.NW to at(r.x, r.y), Handle.N to at(cx, r.y), Handle.NE to at(r.maxX, r.y), Handle.E to at(r.maxX, cy),
            Handle.SE to at(r.maxX, r.maxY), Handle.S to at(cx, r.maxY), Handle.SW to at(r.x, r.maxY), Handle.W to at(r.x, cy),
        )
    }

    private fun handleAt(p: Point): Handle? {
        val selected = elements.firstOrNull { it.index == selectedIndex } ?: return null
        if (selectedIndex <= 0) return null
        return handleRects(rectOf(selected)).entries.firstOrNull { it.value.contains(p) }?.key
    }

    override fun paintComponent(g: Graphics) {
        val g2 = g.create() as Graphics2D
        try {
            g2.setRenderingHint(RenderingHints.KEY_ANTIALIASING, RenderingHints.VALUE_ANTIALIAS_ON)
            g2.color = if (dark) Color(0x2b, 0x2d, 0x30) else JBColor(Color(0xf0, 0xf1, 0xf3), Color(0x2b, 0x2d, 0x30))
            g2.fillRect(0, 0, width, height)
            val img = image
            if (img == null) {
                g2.color = UIUtil.getInactiveTextColor()
                g2.drawString(message ?: "Nothing to display", pad, pad + g2.fontMetrics.ascent)
                return
            }
            val w = (img.width / imageScale * zoom).toInt()
            val h = (img.height / imageScale * zoom).toInt()
            g2.color = Color(0, 0, 0, 40)
            g2.fillRect(pad + 2, pad + 3, w, h)
            g2.setRenderingHint(RenderingHints.KEY_INTERPOLATION, if (zoom >= 2) RenderingHints.VALUE_INTERPOLATION_NEAREST_NEIGHBOR else RenderingHints.VALUE_INTERPOLATION_BILINEAR)
            g2.drawImage(img, pad, pad, w, h, null)
            if (showGrid) paintGrid(g2, w, h)

            elements.firstOrNull { it.index == dropIndex }?.let {
                g2.color = Color(0x35, 0x92, 0xc4, 60)
                g2.fill(rectOf(it))
                g2.color = Color(0x35, 0x92, 0xc4)
                g2.stroke = BasicStroke(2f)
                g2.draw(rectOf(it))
            }
            if (hoverIndex >= 0 && hoverIndex != selectedIndex) {
                elements.firstOrNull { it.index == hoverIndex }?.let {
                    g2.color = Color(0x35, 0x92, 0xc4, 150)
                    g2.stroke = BasicStroke(1f, BasicStroke.CAP_BUTT, BasicStroke.JOIN_MITER, 10f, floatArrayOf(4f, 3f), 0f)
                    g2.draw(rectOf(it))
                }
            }
            elements.firstOrNull { it.index == selectedIndex }?.let { paintSelection(g2, it) }
        } finally {
            g2.dispose()
        }
    }

    private fun paintGrid(g2: Graphics2D, w: Int, h: Int) {
        g2.color = Color(128, 128, 128, 50)
        g2.stroke = BasicStroke(1f)
        val step = 8 * zoom
        var x = 0.0
        while (x <= w) {
            g2.drawLine((pad + x).toInt(), pad, (pad + x).toInt(), pad + h)
            x += step
        }
        var y = 0.0
        while (y <= h) {
            g2.drawLine(pad, (pad + y).toInt(), pad + w, (pad + y).toInt())
            y += step
        }
    }

    private fun paintSelection(g2: Graphics2D, element: DesignElement) {
        var r = rectOf(element)
        if (dragMode == DragMode.MOVE) r = Rectangle2D.Double(r.x + dragDelta.x, r.y + dragDelta.y, r.width, r.height)
        if (dragMode == DragMode.RESIZE) r = resized(r, dragHandle!!, dragDelta.x.toDouble(), dragDelta.y.toDouble())
        val accent = Color(0x35, 0x74, 0xf0)
        g2.composite = AlphaComposite.SrcOver
        g2.color = Color(accent.red, accent.green, accent.blue, 40)
        g2.fill(r)
        g2.color = accent
        g2.stroke = BasicStroke(2f)
        g2.draw(r)
        if (element.index > 0) {
            for (hr in handleRects(r).values) {
                g2.color = Color.WHITE
                g2.fill(hr)
                g2.color = accent
                g2.stroke = BasicStroke(1.5f)
                g2.draw(hr)
            }
        }
        val label = element.name?.let { "${element.type} · $it" } ?: element.type
        val fm = g2.fontMetrics
        val tw = fm.stringWidth(label) + 10
        val th = fm.height + 2
        val ty = if (r.y - th >= 0) r.y - th else r.y
        g2.color = accent
        g2.fillRect(r.x.toInt(), ty.toInt(), tw, th)
        g2.color = Color.WHITE
        g2.drawString(label, r.x.toInt() + 5, (ty + fm.ascent + 1).toInt())
    }

    private fun resized(r: Rectangle2D.Double, h: Handle, dx: Double, dy: Double): Rectangle2D.Double {
        var x = r.x
        var y = r.y
        var w = r.width
        var hh = r.height
        if (h == Handle.W || h == Handle.NW || h == Handle.SW) {
            x += dx
            w -= dx
        }
        if (h == Handle.E || h == Handle.NE || h == Handle.SE) w += dx
        if (h == Handle.N || h == Handle.NW || h == Handle.NE) {
            y += dy
            hh -= dy
        }
        if (h == Handle.S || h == Handle.SW || h == Handle.SE) hh += dy
        return Rectangle2D.Double(x, y, w.coerceAtLeast(2.0), hh.coerceAtLeast(2.0))
    }
}

object ToolboxTransfer {
    const val PREFIX = "rpf-toolbox:"
}
