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

    /// <summary>Gets the distance from the start of the line to the main text in ideal units: the indent applied to every line, or where the marker leaves room for the text.</summary>
    internal int TextIndent => Marker?.TextStart ?? LineUnits.ToIdeal(paragraph.Indent);

    /// <summary>Gets the indentation of the whole paragraph in ideal units.</summary>
    internal int ParagraphIndent => LineUnits.ToIdeal(paragraph.ParagraphIndent);

    /// <summary>Gets a value indicating whether the line wraps although the paragraph asks otherwise, as a collapsed line does.</summary>
    internal bool ForceWrap { get; init; }

    /// <summary>Gets a value indicating whether the line breaks between any two clusters instead of at word boundaries.</summary>
    internal bool BreakAlways { get; init; }

    /// <summary>Gets the number of characters the line must have (the line is broken there whatever its width), or null.</summary>
    internal int? ForcedLength { get; init; }

    /// <summary>Gets the lexical service that hyphenates the text of lines that wrap, or null.</summary>
    internal TextLexicalService? Hyphenator => ForceWrap || BreakAlways || CollapsingSymbol is not null ? null : paragraph.Hyphenator;

    /// <summary>Gets the width in ideal units that replaces the paragraph width when breaking the line, or null.</summary>
    internal int? FormatWidth { get; init; }

    /// <summary>Gets the formatted marker of the line, or null.</summary>
    internal MarkerPlacement? Marker { get; init; }

    /// <summary>Gets the shaped collapsing symbol that follows the content of the line, or null.</summary>
    internal List<LineSegment>? CollapsingSymbol { get; init; }

    /// <summary>Gets a value indicating whether a line that did not overflow can still be collapsed: the paragraph is always collapsible or has a tab leader.</summary>
    internal bool KeepsState => paragraph.AlwaysCollapsible || HasTabLeader();

    /// <summary>Gets the wrapping that applies to the line.</summary>
    internal TextWrapping Wrapping => ForceWrap ? TextWrapping.Wrap : paragraph.TextWrapping;

    /// <summary>Gets the width available to text in ideal units, or <see cref="int.MaxValue"/> when the line does not wrap.</summary>
    internal int AvailableWidth
    {
        get
        {
            var width = FormatWidth ?? paragraphWidth;
            return Wrapping == TextWrapping.NoWrap || width <= 0 ? int.MaxValue : Math.Max(0, width - ParagraphIndent - TextIndent);
        }
    }

    /// <summary>Checks whether a tab stop of the paragraph has a leader, which makes FullTextLine keep its state.</summary>
    /// <returns>True when a tab stop has a leader character.</returns>
    private bool HasTabLeader()
    {
        if (paragraph.Tabs is not { } tabs)
        {
            return false;
        }

        for (var index = 0; index < tabs.Count; index++)
        {
            if (tabs[index].TabLeader != 0)
            {
                return true;
            }
        }

        return false;
    }
}
