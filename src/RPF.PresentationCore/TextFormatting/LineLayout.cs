// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>The finished geometry of a formatted line, in ideal units unless stated otherwise.</summary>
internal sealed class LineLayout
{
    /// <summary>Gets or sets the unit conversion.</summary>
    internal LineUnits Units { get; set; }

    /// <summary>Gets or sets the paragraph properties.</summary>
    internal TextParagraphProperties Paragraph { get; set; } = null!;

    /// <summary>Gets or sets the segments of the line in logical order.</summary>
    internal List<LineSegment> Segments { get; init; } = [];

    /// <summary>Gets or sets the indexes of the segments in flow order.</summary>
    internal int[] FlowOrder { get; init; } = [];

    /// <summary>Gets or sets the text source index of the first character.</summary>
    internal int FirstIndex { get; set; }

    /// <summary>Gets or sets the number of text source positions of the line.</summary>
    internal int Length { get; set; }

    /// <summary>Gets or sets the number of positions of the newline that ends the line.</summary>
    internal int NewlineLength { get; set; }

    /// <summary>Gets or sets the number of characters after the line end whose class or hyphenation opportunity decided where the line ended.</summary>
    internal int DependentLength { get; set; }

    /// <summary>Gets or sets a value indicating whether an emergency break split the line.</summary>
    internal bool IsTruncated { get; set; }

    /// <summary>Gets or sets the number of positions of trailing white space, including the newline.</summary>
    internal int TrailingLength { get; set; }

    /// <summary>Gets or sets the paragraph width, or zero for an unlimited width.</summary>
    internal int ParagraphWidth { get; set; }

    /// <summary>Gets or sets the indentation of the first line.</summary>
    internal int TextStart { get; set; }

    /// <summary>Gets or sets the distance from the start edge of the paragraph to the first content.</summary>
    internal int ContentStart { get; set; }

    /// <summary>Gets or sets the width of the content without trailing white space and without the indentation.</summary>
    internal int ContentWidth { get; set; }

    /// <summary>Gets or sets the width of the trailing white space.</summary>
    internal int TrailingWidth { get; set; }

    /// <summary>Gets or sets the line height.</summary>
    internal int Height { get; set; }

    /// <summary>Gets or sets the distance from the top of the line to its baseline.</summary>
    internal int Baseline { get; set; }

    /// <summary>Gets or sets the height of the text of the line.</summary>
    internal int TextHeight { get; set; }

    /// <summary>Gets or sets the distance from the top of the text to its baseline.</summary>
    internal int TextBaseline { get; set; }

    /// <summary>Gets or sets a value indicating whether the content is wider than the paragraph.</summary>
    internal bool HasOverflowed { get; set; }

    /// <summary>Gets or sets the index of the first segment of the trailing white space, or the segment count when there is none.</summary>
    internal int TrailingSegment { get; set; }

    /// <summary>Gets or sets the display scale of the line.</summary>
    internal double PixelsPerDip { get; set; }

    /// <summary>Gets or sets the modifier scopes that continue onto the next line, or null.</summary>
    internal TextLineBreak? Break { get; set; }

    /// <summary>Gets or sets the context the line was formatted in, which collapsing uses to format it again.</summary>
    internal LineContext? Context { get; set; }

    /// <summary>Gets or sets the break of the previous line the line was formatted after, or null.</summary>
    internal TextLineBreak? PreviousBreak { get; set; }

    /// <summary>Gets or sets the formatted marker, or null.</summary>
    internal MarkerPlacement? Marker { get; set; }

    /// <summary>Gets or sets the shaped collapsing symbol that follows the content, or null.</summary>
    internal List<LineSegment>? Symbol { get; init; }

    /// <summary>Gets or sets the advance of the collapsing symbol in ideal units; the content width includes it.</summary>
    internal int SymbolWidth { get; set; }

    /// <summary>Gets or sets the range of the source text a collapsed line replaced with its symbol, or null.</summary>
    internal TextCollapsedRange? CollapsedRange { get; set; }

    /// <summary>Gets or sets a value indicating whether the line was collapsed.</summary>
    internal bool HasCollapsed { get; set; }

    /// <summary>Gets or sets a value indicating whether a collapsed line holds nothing but its symbol.</summary>
    internal bool IsSymbolOnly { get; set; }

    /// <summary>Gets a value indicating whether the paragraph flows from right to left.</summary>
    internal bool IsRightToLeft => Paragraph.FlowDirection == FlowDirection.RightToLeft;
}
