// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland;

/// <summary>The X11 keysyms of the dead keys that have a spacing accent (<c>XK_dead_*</c> in X11/keysymdef.h).</summary>
internal enum DeadKeysym : uint
{
    /// <summary>The X11 keysym XK_dead_grave.</summary>
    Grave = 0xFE50,

    /// <summary>The X11 keysym XK_dead_acute.</summary>
    Acute = 0xFE51,

    /// <summary>The X11 keysym XK_dead_circumflex.</summary>
    Circumflex = 0xFE52,

    /// <summary>The X11 keysym XK_dead_tilde.</summary>
    Tilde = 0xFE53,

    /// <summary>The X11 keysym XK_dead_macron.</summary>
    Macron = 0xFE54,

    /// <summary>The X11 keysym XK_dead_breve.</summary>
    Breve = 0xFE55,

    /// <summary>The X11 keysym XK_dead_abovedot.</summary>
    AboveDot = 0xFE56,

    /// <summary>The X11 keysym XK_dead_diaeresis.</summary>
    Diaeresis = 0xFE57,

    /// <summary>The X11 keysym XK_dead_abovering.</summary>
    AboveRing = 0xFE58,

    /// <summary>The X11 keysym XK_dead_doubleacute.</summary>
    DoubleAcute = 0xFE59,

    /// <summary>The X11 keysym XK_dead_caron.</summary>
    Caron = 0xFE5A,

    /// <summary>The X11 keysym XK_dead_cedilla.</summary>
    Cedilla = 0xFE5B,

    /// <summary>The X11 keysym XK_dead_ogonek.</summary>
    Ogonek = 0xFE5C,
}
