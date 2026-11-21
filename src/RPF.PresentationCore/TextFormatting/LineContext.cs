// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>The settings of one line being formatted.</summary>
/// <param name="source">The text source.</param>
/// <param name="paragraph">The paragraph properties.</param>
/// <param name="cache">The run store.</param>
/// <param name="units">The unit conversion.</param>
/// <param name="firstIndex">The text source index of the first character.</param>
/// <param name="paragraphWidth">The paragraph width in ideal units, or zero for an unlimited width.</param>
internal sealed class LineContext(TextSource source, TextParagraphProperties paragraph, TextRunSpanCache cache, LineUnits units, int firstIndex, int paragraphWidth)
{
    /// <summary>Gets the text source.</summary>
    internal TextSource Source => source;

    /// <summary>Gets the paragraph properties.</summary>
    internal TextParagraphProperties Paragraph => paragraph;

    /// <summary>Gets the run store.</summary>
    internal TextRunSpanCache Cache => cache;

    /// <summary>Gets the unit conversion.</summary>
    internal LineUnits Units => units;

    /// <summary>Gets the text source index of the first character.</summary>
    internal int FirstIndex => firstIndex;

    /// <summary>Gets the paragraph width in ideal units, or zero for an unlimited width.</summary>
    internal int ParagraphWidth => paragraphWidth;

    /// <summary>Gets a value indicating whether the paragraph flows from right to left.</summary>
    internal bool IsRightToLeft => paragraph.FlowDirection == FlowDirection.RightToLeft;

    /// <summary>Gets the indentation of the first line in ideal units, which applies only to the first line of a paragraph.</summary>
    internal int TextIndent => paragraph.FirstLineInParagraph ? LineUnits.ToIdeal(paragraph.Indent) : 0;

    /// <summary>Gets the indentation of the whole paragraph in ideal units.</summary>
    internal int ParagraphIndent => LineUnits.ToIdeal(paragraph.ParagraphIndent);

    /// <summary>Gets the width available to text in ideal units, or <see cref="int.MaxValue"/> when the line does not wrap.</summary>
    internal int AvailableWidth =>
        paragraph.TextWrapping == TextWrapping.NoWrap || paragraphWidth <= 0 ? int.MaxValue : Math.Max(0, paragraphWidth - ParagraphIndent - TextIndent);
}
