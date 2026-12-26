// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>A figure with the place the layout gave it.</summary>
/// <param name="AnchorOffset">The UTF-16 offset of the anchor of the figure.</param>
/// <param name="AnchorTop">The top of the line that holds the anchor.</param>
/// <param name="Area">The margin box of the figure in the coordinates of the column it was laid out in.</param>
/// <param name="CanDelay">Whether the figure may move to the next column when it does not fit.</param>
/// <param name="VerticalAnchor">What the figure is anchored to vertically.</param>
/// <param name="HorizontalAnchor">What the figure is anchored to horizontally.</param>
/// <param name="OffsetY">The vertical offset of the figure.</param>
/// <param name="Column">The zero based index of the column of its page that the layout assumed the figure sits in.</param>
internal readonly record struct FlowFigureInfo(
    int AnchorOffset,
    double AnchorTop,
    FlowExclusion Area,
    bool CanDelay,
    FigureVerticalAnchor VerticalAnchor,
    FigureHorizontalAnchor HorizontalAnchor,
    double OffsetY,
    int Column)
{
    /// <summary>Gets the offset of the first clipped line relative to the anchor, or zero when all lines fit.</summary>
    internal int ClipStart { get; init; }

    /// <summary>Gets the exclusive end of the clipped content relative to the anchor.</summary>
    internal int ClipEnd { get; init; }

    /// <summary>Gets the top of the last line of the paragraph containing the figure.</summary>
    internal double LastLineTop { get; init; }

    /// <summary>Gets the height of the margin box of the figure.</summary>
    internal double Height => Area.Bottom - Area.Top;
}
