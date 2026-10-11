// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Accessibility;

/// <summary>What is true of an element, in terms every platform backend can translate to its own state set.</summary>
[Flags]
internal enum AccessibleStates : ulong
{
    /// <summary>No state.</summary>
    None = 0,

    /// <summary>The element is enabled.</summary>
    Enabled = 1UL << 0,

    /// <summary>The element is on screen.</summary>
    Showing = 1UL << 1,

    /// <summary>The element can take keyboard focus.</summary>
    Focusable = 1UL << 2,

    /// <summary>The element has keyboard focus.</summary>
    Focused = 1UL << 3,

    /// <summary>The element can be checked.</summary>
    Checkable = 1UL << 4,

    /// <summary>The element is checked.</summary>
    Checked = 1UL << 5,

    /// <summary>The element is neither checked nor unchecked.</summary>
    Indeterminate = 1UL << 6,

    /// <summary>The element can be selected.</summary>
    Selectable = 1UL << 7,

    /// <summary>The element is selected.</summary>
    Selected = 1UL << 8,

    /// <summary>The element can open and close.</summary>
    Expandable = 1UL << 9,

    /// <summary>The element is open.</summary>
    Expanded = 1UL << 10,

    /// <summary>The element is closed.</summary>
    Collapsed = 1UL << 11,

    /// <summary>The element's text can be changed.</summary>
    Editable = 1UL << 12,

    /// <summary>The element's value cannot be changed.</summary>
    ReadOnly = 1UL << 13,

    /// <summary>The element holds several lines of text.</summary>
    MultiLine = 1UL << 14,

    /// <summary>The element holds one line of text.</summary>
    SingleLine = 1UL << 15,

    /// <summary>The element must be filled in.</summary>
    Required = 1UL << 16,

    /// <summary>The element blocks the rest of the application.</summary>
    Modal = 1UL << 17,

    /// <summary>The element lies horizontally.</summary>
    Horizontal = 1UL << 18,

    /// <summary>The element lies vertically.</summary>
    Vertical = 1UL << 19,

    /// <summary>The window is the active one.</summary>
    Active = 1UL << 20,

    /// <summary>The element allows more than one selected child.</summary>
    MultiSelectable = 1UL << 21,

    /// <summary>The element opens a popup.</summary>
    HasPopup = 1UL << 22,
}
