package com.chrispulman.rpf.designer.host

import java.awt.image.BufferedImage

/** A designable element reported by the host: its XAML start position and rectangle in design-surface pixels. */
data class DesignElement(
    val index: Int,
    val type: String,
    val name: String?,
    val line: Int,
    val column: Int,
    val x: Double,
    val y: Double,
    val width: Double,
    val height: Double,
    val depth: Int,
    val parent: Int,
    /** Current runtime values of the editable properties, as XAML text. */
    val values: Map<String, String> = emptyMap(),
) {
    fun contains(px: Double, py: Double) = px >= x && py >= y && px < x + width && py < y + height
    val area get() = width * height
}

/** An editable property. [kind] is one of string, bool, number, enum, brush, thickness. */
data class PropInfo(val name: String, val kind: String, val category: String, val values: List<String> = emptyList())

/** What the host supports on its operating system: element types the compiler accepts and that work there. */
data class HostCapabilities(val platform: String, val supported: Set<String>)

data class HostDiagnostic(val severity: String, val message: String, val line: Int, val column: Int)

data class RenderResult(
    val id: Int,
    val ok: Boolean,
    val image: BufferedImage?,
    val width: Int,
    val height: Int,
    val rootType: String?,
    val elements: List<DesignElement>,
    val diagnostics: List<HostDiagnostic>,
    val types: Map<String, List<PropInfo>> = emptyMap(),
)

data class RenderRequest(
    val xaml: String,
    val filePath: String?,
    val projectDirectory: String?,
    val width: Int,
    val height: Int,
    val scale: Double,
    val dark: Boolean,
)
