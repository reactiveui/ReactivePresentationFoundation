// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Specifies how <see cref="ScrollViewer" /> reacts to touch manipulation.</summary>
public enum PanningMode
{
    /// <summary>The <see cref="ScrollViewer" /> does not respond to touch input.</summary>
    None = 0,

    /// <summary>The <see cref="ScrollViewer" /> scrolls horizontally only.</summary>
    HorizontalOnly = 1,

    /// <summary>The <see cref="ScrollViewer" /> scrolls vertically only.</summary>
    VerticalOnly = 2,

    /// <summary>The <see cref="ScrollViewer" /> scrolls horizontally and vertically.</summary>
    Both = 3,

    /// <summary>The <see cref="ScrollViewer" /> scrolls when the user moves a finger horizontally first.  If the user moves the
    /// vertically first, the movement is treated as mouse events.  After the <see cref="ScrollViewer" /> begins to scroll, it
    /// will scroll horizontally and vertically.</summary>
    HorizontalFirst = 4,

    /// <summary>The <see cref="ScrollViewer" /> scrolls when the user moves a finger vertically first.  If the user moves the
    /// horizontally first, the movement is treated as mouse events.  After the <see cref="ScrollViewer" /> begins to scroll, it
    /// will scroll horizontally and vertically.</summary>
    VerticalFirst = 5,
}
