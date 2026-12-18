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

    /// <summary>Stores the top that the description of the layout gave the unit, which a plan may lower.</summary>
    private double _describedTop = top;

    /// <summary>Stores the first offset that the description of the layout gave the unit, which a plan may move.</summary>
    private int _describedTextStart = textStart;

    /// <summary>Stores the break that the description of the layout gave the unit, which a plan with hints may force.</summary>
    private FlowBreakKind _describedBreak;

    /// <summary>Gets or sets the top of the unit.</summary>
    internal double Top { get; set; } = top;

    /// <summary>Gets or sets the bottom of the unit.</summary>
    internal double Bottom { get; set; } = bottom;

    /// <summary>Gets or sets the first UTF-16 offset of the text of the unit.</summary>
    internal int TextStart { get; set; } = textStart;

    /// <summary>Gets the UTF-16 offset after the text of the unit.</summary>
    internal int TextEnd { get; private set; } = textEnd;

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

    /// <summary>Moves the text offsets of lines described as groups of four values: top, bottom, first offset and end offset.</summary>
    /// <param name="lines">The lines.</param>
    /// <param name="start">The index of the first value of the first line to move.</param>
    /// <param name="end">The index after the last value of the last line to move.</param>
    /// <param name="text">The number of characters that the text moved by.</param>
    internal static void ShiftLines(double[] lines, int start, int end, int text)
    {
        for (var index = start; index < end; index += FlowObstacle.LineStride)
        {
            lines[index + FlowObstacle.LineStartOffset] += text;
            lines[index + FlowObstacle.LineEndOffset] += text;
        }
    }

    /// <summary>Records the lines inside the unit, which decide where it may be split.</summary>
    /// <param name="lines">The top, bottom and text range of every line, as groups of four.</param>
    internal void SetInnerLines(double[] lines) => _innerLines = lines;

    /// <summary>Takes the values that the unit has now as the values of the description of the layout, which <see cref="Restore"/> gives back after a plan changed them.</summary>
    internal void Seal()
    {
        _describedTop = Top;
        _describedTextStart = TextStart;
        _describedBreak = BreakBefore;
    }

    /// <summary>Gives the unit back the values of the description of the layout, after a plan lowered its top, moved its first offset or forced a break before it.</summary>
    internal void Restore()
    {
        Top = _describedTop;
        TextStart = _describedTextStart;
        BreakBefore = _describedBreak;
    }

    /// <summary>Moves the unit, which is restored, to another place in the text and among the units, for a later layout that took its block over at the same height.</summary>
    /// <param name="text">The number of characters that the text of the unit moved by.</param>
    /// <param name="units">The number of units that the index of the unit moved by.</param>
    internal void Shift(int text, int units)
    {
        BlockFirst += units;
        if (text == 0)
        {
            return;
        }

        TextStart += text;
        _describedTextStart += text;
        TextEnd += text;
        if (_innerLines is { } lines)
        {
            ShiftLines(lines, 0, lines.Length, text);
        }
    }
}
