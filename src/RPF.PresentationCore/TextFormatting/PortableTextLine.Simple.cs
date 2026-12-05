// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/SimpleTextLine.cs.

namespace System.Windows.Media.TextFormatting;

/// <summary>Recognizes the lines that WPF formats as a simple text line.</summary>
internal sealed partial class PortableTextLine
{
    /// <summary>The first character that may need shaping beyond nominal glyphs (combining marks start here).</summary>
    private const int FirstShapedCharacter = 0x0300;

    /// <summary>The first character after the combining marks of the Latin script block that is nominal again (Greek).</summary>
    private const int FirstNominalAfterMarks = 0x0370;

    /// <summary>The first character of the scripts that need shaping or reordering (Hebrew).</summary>
    private const int FirstComplexScript = 0x0590;

    /// <summary>Gets whether the properties of the paragraph allow a simple line.</summary>
    /// <param name="paragraph">The paragraph properties.</param>
    /// <param name="layout">The layout of the line.</param>
    /// <returns>True when the paragraph is left to right, not justified, and has no marker, indent, line height, collapsibility or decorations.</returns>
    private static bool IsSimpleParagraph(TextParagraphProperties paragraph, LineLayout layout) =>
        paragraph.FlowDirection != FlowDirection.RightToLeft
        && paragraph.TextAlignment != TextAlignment.Justify
        && layout.Marker is null
        && layout.TextStart == 0
        && paragraph.Indent == 0
        && paragraph.ParagraphIndent == 0
        && paragraph.LineHeight == 0
        && !paragraph.AlwaysCollapsible
        && paragraph.TextDecorations is null or { Count: 0 };

    /// <summary>Gets whether the state of the line allows a simple line.</summary>
    /// <param name="layout">The layout of the line.</param>
    /// <returns>True when the line starts a paragraph or follows a break without modifiers, has no forced length, and was not collapsed.</returns>
    private static bool IsSimpleLine(LineLayout layout) =>
        layout.PreviousBreak is null
        && layout.Context?.ForcedLength is not > 0
        && !layout.HasCollapsed
        && layout.Symbol is null;

    /// <summary>Gets whether the segments of a line allow a simple line.</summary>
    /// <param name="segments">The segments.</param>
    /// <param name="paragraph">The paragraph properties.</param>
    /// <returns>True when every segment is text, a tab or an end of line made of simple characters and plain properties.</returns>
    private static bool AreSegmentsSimple(List<LineSegment> segments, TextParagraphProperties paragraph)
    {
        for (var index = 0; index < segments.Count; index++)
        {
            if (!IsSegmentSimple(segments[index], paragraph))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets whether one segment allows a simple line: a line end, or text or a tab with plain run properties.</summary>
    /// <param name="segment">The segment.</param>
    /// <param name="paragraph">The paragraph properties.</param>
    /// <returns>True when the segment qualifies.</returns>
    private static bool IsSegmentSimple(LineSegment segment, TextParagraphProperties paragraph) => segment.Kind switch
    {
        LineSegmentKind.EndOfLine => true,
        LineSegmentKind.Tab => paragraph.Tabs is not { Count: > 0 } && paragraph.DefaultIncrementalTab > 0 && AreRunPropertiesSimple(segment),
        LineSegmentKind.Text => AreCharactersSimple(segment.Text) && AreRunPropertiesSimple(segment) && IsNominal(segment),
        _ => false,
    };

    /// <summary>Gets whether the properties of a run allow a simple line.</summary>
    /// <param name="segment">The segment.</param>
    /// <returns>True when the run is on the baseline, has no effects or number substitution, and no decoration other than one underline.</returns>
    private static bool AreRunPropertiesSimple(LineSegment segment)
    {
        var properties = segment.Properties;
        if (properties is null)
        {
            return true;
        }

        var decorations = properties.TextDecorations;
        var simpleDecorations = decorations is null || decorations.Count == 0
            || (decorations.Count == 1 && decorations[0].Location == TextDecorationLocation.Underline);
        return properties.BaselineAlignment == BaselineAlignment.Baseline
            && segment.Effects is null or { Count: 0 }
            && properties.NumberSubstitution is null
            && simpleDecorations;
    }

    /// <summary>Gets whether a text segment shows its characters with their nominal glyphs; a segment without glyphs is left to the test of its characters.</summary>
    /// <param name="segment">The segment.</param>
    /// <returns>False when the shaper changed the glyphs: a ligature, a substitution, or a character the font has no glyph for.</returns>
    private static bool IsNominal(LineSegment segment) => segment.Shaped?.Glyphs is not { Length: > 0 } || LineGlyphRuns.HasNominalGlyphs(segment);

    /// <summary>Gets whether every character has a nominal glyph.</summary>
    /// <param name="text">The text.</param>
    /// <returns>False for combining marks, surrogates and the scripts that need shaping or reordering.</returns>
    private static bool AreCharactersSimple(string text)
    {
        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            if (character is >= (char)FirstShapedCharacter and < (char)FirstNominalAfterMarks || character >= (char)FirstComplexScript)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets whether WPF would format this line as a <c>SimpleTextLine</c>, whose glyph runs all have their origin at the top left of the line.</summary>
    /// <returns>True when the paragraph, line, runs and characters qualify; characters are tested by range and the glyphs by what the sources show.</returns>
    private bool IsSimpleTextLine() =>
        IsSimpleParagraph(_layout.Paragraph, _layout)
        && IsSimpleLine(_layout)
        && AreSegmentsSimple(_layout.Segments, _layout.Paragraph);
}
