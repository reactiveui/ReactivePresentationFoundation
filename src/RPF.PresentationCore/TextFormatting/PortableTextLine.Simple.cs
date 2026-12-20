// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/SimpleTextLine.cs.

namespace System.Windows.Media.TextFormatting;

/// <summary>Recognizes the lines that WPF formats as a simple text line.</summary>
internal sealed partial class PortableTextLine
{
    /// <summary>The state of <see cref="_simpleState"/> before the line was asked whether WPF would format it as a simple text line.</summary>
    private const byte SimpleStateUnknown = 0;

    /// <summary>The state of <see cref="_simpleState"/> of a line that WPF would format as a simple text line.</summary>
    private const byte SimpleStateYes = 1;

    /// <summary>The state of <see cref="_simpleState"/> of a line that WPF would not format as a simple text line.</summary>
    private const byte SimpleStateNo = 2;

    /// <summary>Whether the line is a simple text line, decided on first use as WPF decides it when it formats the line; the characters are checked against the face only once.</summary>
    private byte _simpleState;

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
        LineSegmentKind.Text => AreRunPropertiesSimple(segment) && IsNominal(segment),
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

    /// <summary>Gets whether a text segment shows its characters with nominal glyphs, as <c>Typeface.CheckFastPathNominalGlyphs</c> decides.</summary>
    /// <param name="segment">The segment.</param>
    /// <returns>
    /// False when a character is complex (unless the face is a symbol face), when the typeface has no glyph typeface of its own (a composite font),
    /// or when its face lacks a glyph or has typography for the text. As in WPF, the face of the typeface is tested, not the face that font
    /// fallback chose for the run.
    /// </returns>
    private static bool IsNominal(LineSegment segment)
    {
        GlyphTypeface? face;
        if (segment.Properties?.Typeface is { } typeface)
        {
            if (!typeface.TryGetGlyphTypeface(out face))
            {
                return false;
            }
        }
        else
        {
            face = segment.Shaped?.Face;
        }

        return face is null
            ? NominalGlyphs.AreSimple(segment.Text)
            : face.Symbol || (NominalGlyphs.AreSimple(segment.Text) && NominalGlyphs.Check(face, segment.Text, segment.Properties?.CultureInfo));
    }

    /// <summary>Gets whether WPF would format this line as a <c>SimpleTextLine</c>, whose glyph runs all have their origin at the top left of the line.</summary>
    /// <returns>True when the paragraph, line, runs and characters qualify; characters are tested by range and the glyphs by what the sources show.</returns>
    private bool IsSimpleTextLine()
    {
        if (_simpleState == SimpleStateUnknown)
        {
            _simpleState = IsSimpleParagraph(_layout.Paragraph, _layout) && IsSimpleLine(_layout) && AreSegmentsSimple(_layout.Segments, _layout.Paragraph)
                ? SimpleStateYes
                : SimpleStateNo;
        }

        return _simpleState == SimpleStateYes;
    }
}
