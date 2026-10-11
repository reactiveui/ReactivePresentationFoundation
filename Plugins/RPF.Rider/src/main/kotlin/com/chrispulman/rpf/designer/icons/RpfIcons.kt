package com.chrispulman.rpf.designer.icons

import com.intellij.openapi.util.IconLoader
import javax.swing.Icon

/** The RPF product mark (assets/branding/rpf-icon.svg), 16x16. */
object RpfIcons {
    @JvmField
    val Logo: Icon = IconLoader.getIcon("/icons/rpf.svg", RpfIcons::class.java)
}
