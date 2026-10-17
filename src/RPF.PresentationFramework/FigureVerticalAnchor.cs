// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Describes the point of reference of a figure in the vertical direction.</summary>
public enum FigureVerticalAnchor
{
    /// <summary>Anchor the figure to the top of the page area.</summary>
    PageTop = 0,

    /// <summary>Anchor the figure to the center of the page area.</summary>
    PageCenter = 1,

    /// <summary>Anchor the figure to the bottom of the page area.</summary>
    PageBottom = 2,

    /// <summary>Anchor the figure to the top of the page content area.</summary>
    ContentTop = 3,

    /// <summary>Anchor the figure to the center of the page content area.</summary>
    ContentCenter = 4,

    /// <summary>Anchor the figure to the bottom of the page content area.</summary>
    ContentBottom = 5,

    /// <summary>Anchor the figure to the top of the current paragraph.</summary>
    ParagraphTop = 6,
}
