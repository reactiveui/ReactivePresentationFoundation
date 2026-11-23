// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>A part of a laid out document that pagination moves as a whole: a line of a paragraph, a table row or a block container.</summary>
/// <param name="top">The top of the unit in document coordinates.</param>
/// <param name="bottom">The bottom of the unit in document coordinates.</param>
/// <param name="textStart">The first UTF-16 offset of the text of the unit.</param>
/// <param name="textEnd">The UTF-16 offset after the text of the unit.</param>
internal sealed class FlowPaginationUnit(double top, double bottom, int textStart, int textEnd)
{
    /// <summary>Stores the lines inside the unit.</summary>
    private double[]? _innerLines;

    /// <summary>Gets or sets the top of the unit.</summary>
    internal double Top { get; set; } = top;

    /// <summary>Gets or sets the bottom of the unit.</summary>
    internal double Bottom { get; set; } = bottom;

    /// <summary>Gets or sets the first UTF-16 offset of the text of the unit.</summary>
    internal int TextStart { get; set; } = textStart;

    /// <summary>Gets the UTF-16 offset after the text of the unit.</summary>
    internal int TextEnd { get; } = textEnd;

    /// <summary>Gets or sets the index of the first unit of the block the unit belongs to.</summary>
    internal int BlockFirst { get; set; }

    /// <summary>Gets or sets the number of units of the block the unit belongs to.</summary>
    internal int BlockCount { get; set; } = 1;

    /// <summary>Gets or sets what the block forces before this unit.</summary>
    internal FlowBreakKind BreakBefore { get; set; }

    /// <summary>Gets or sets a value indicating whether the block keeps its units on one page.</summary>
    internal bool KeepTogether { get; set; }

    /// <summary>Gets or sets a value indicating whether the block stays on the page of the next block.</summary>
    internal bool KeepWithNext { get; set; }

    /// <summary>Gets or sets the least number of lines of the block that stay at the end of a page.</summary>
    internal int MinOrphanLines { get; set; }

    /// <summary>Gets or sets the least number of lines of the block that move to the start of the next page.</summary>
    internal int MinWidowLines { get; set; }

    /// <summary>Gets the top, bottom and text range of every line inside the unit, as groups of four, when the unit may be split inside; otherwise null.</summary>
    internal double[]? InnerLines => _innerLines;

    /// <summary>Records the lines inside the unit, which decide where it may be split.</summary>
    /// <param name="lines">The top, bottom and text range of every line, as groups of four.</param>
    internal void SetInnerLines(double[] lines) => _innerLines = lines;
}
