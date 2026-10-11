// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Specifies the direction that <c>System.Windows.Controls.Primitives.SelectiveScrollingGrid</c> panels can scroll.</summary>
public enum SelectiveScrollingOrientation
{
    /// <summary>The panel does not scroll.</summary>
    None = 0,

    /// <summary>The panel scrolls in the horizontal direction only.</summary>
    Horizontal = 1,

    /// <summary>The panel scrolls in the vertical direction only.</summary>
    Vertical = 2,

    /// <summary>The panel scrolls in both the horizontal and vertical direction.</summary>
    Both = 3,
}
