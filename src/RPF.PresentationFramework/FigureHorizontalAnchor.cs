// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Describes a position reference for a figure in a horizontal direction.</summary>
public enum FigureHorizontalAnchor
{
    /// <summary>Anchor the figure to the left of the page area.</summary>
    PageLeft = 0,

    /// <summary>Anchor the figure in the center of the page area.</summary>
    PageCenter = 1,

    /// <summary>Anchor the figure to the right of the page area.</summary>
    PageRight = 2,

    /// <summary>Anchor the figure to the left of the page content area.</summary>
    ContentLeft = 3,

    /// <summary>Anchor the figure in the center of the page content area.</summary>
    ContentCenter = 4,

    /// <summary>Anchor the figure to the right of the page content area.</summary>
    ContentRight = 5,

    /// <summary>Anchor the figure to the left of the column content area.</summary>
    ColumnLeft = 6,

    /// <summary>Anchor the figure in the center of the column content area.</summary>
    ColumnCenter = 7,

    /// <summary>Anchor the figure to the right of the column content area.</summary>
    ColumnRight = 8,
}
