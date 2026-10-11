// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Linux.AtSpi;

/// <summary>The AT-SPI state numbers, as bits of a 64 bit set. The numbers come from <c>atspi-constants.h</c>.</summary>
internal static class AtSpiStates
{
    /// <summary>The window is active.</summary>
    internal const ulong Active = 1UL << 1;

    /// <summary>The element is busy.</summary>
    internal const ulong Busy = 1UL << 3;

    /// <summary>The element is checked.</summary>
    internal const ulong Checked = 1UL << 4;

    /// <summary>The element is closed.</summary>
    internal const ulong Collapsed = 1UL << 5;

    /// <summary>The element's text can be changed.</summary>
    internal const ulong Editable = 1UL << 7;

    /// <summary>The element is enabled.</summary>
    internal const ulong Enabled = 1UL << 8;

    /// <summary>The element can open.</summary>
    internal const ulong Expandable = 1UL << 9;

    /// <summary>The element is open.</summary>
    internal const ulong Expanded = 1UL << 10;

    /// <summary>The element can take focus.</summary>
    internal const ulong Focusable = 1UL << 11;

    /// <summary>The element has focus.</summary>
    internal const ulong Focused = 1UL << 12;

    /// <summary>The element lies horizontally.</summary>
    internal const ulong Horizontal = 1UL << 14;

    /// <summary>The element blocks the application.</summary>
    internal const ulong Modal = 1UL << 16;

    /// <summary>The element has many lines.</summary>
    internal const ulong MultiLine = 1UL << 17;

    /// <summary>The element allows more than one selected child.</summary>
    internal const ulong MultiSelectable = 1UL << 18;

    /// <summary>The element paints every pixel of its area.</summary>
    internal const ulong Opaque = 1UL << 19;

    /// <summary>The button is held down.</summary>
    internal const ulong Pressed = 1UL << 20;

    /// <summary>The element can be selected.</summary>
    internal const ulong Selectable = 1UL << 22;

    /// <summary>The element is selected.</summary>
    internal const ulong Selected = 1UL << 23;

    /// <summary>The element reacts to input.</summary>
    internal const ulong Sensitive = 1UL << 24;

    /// <summary>The element is on screen.</summary>
    internal const ulong Showing = 1UL << 25;

    /// <summary>The element has one line.</summary>
    internal const ulong SingleLine = 1UL << 26;

    /// <summary>The element lies vertically.</summary>
    internal const ulong Vertical = 1UL << 29;

    /// <summary>The element is visible.</summary>
    internal const ulong Visible = 1UL << 30;

    /// <summary>The element is neither on nor off.</summary>
    internal const ulong Indeterminate = 1UL << 32;

    /// <summary>The element must be filled in.</summary>
    internal const ulong Required = 1UL << 33;

    /// <summary>The element can be checked.</summary>
    internal const ulong Checkable = 1UL << 41;

    /// <summary>The element opens a popup.</summary>
    internal const ulong HasPopup = 1UL << 42;

    /// <summary>The element cannot be changed.</summary>
    internal const ulong ReadOnly = 1UL << 43;
}
