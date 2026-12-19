// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks the text markers of the first line of a paragraph.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>The characters of the marker text.</summary>
    private const string MarkerText = "AB";

    /// <summary>The text of the line the marker belongs to, in letters of the test font that draw without composite outlines.</summary>
    private const string MarkerBody = "BA";

    /// <summary>The indent of the marker tests, which is where the text starts.</summary>
    private const double MarkerIndent = 20;

    /// <summary>The offset of a marker that ends before the text: the distance from the start of the line to the end of the marker.</summary>
    private const double MarkerStart = 2;

    /// <summary>The offset of a marker that is not before the text.</summary>
    private const double MarkerLate = 30;

    /// <summary>A small indent that is less than the width of the marker.</summary>
    private const double MarkerNarrowIndent = 5;

    /// <summary>The location of a tab stop between the end of the marker and the indent.</summary>
    private const double MarkerStop = 12;

    /// <summary>A marker whose offset is before the indent ends at its offset, as TextMarkerProperties.Offset says, and the text starts at the indent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkerEndsAtItsOffsetAndTheTextStartsAtTheIndent()
    {
        var source = new ScriptSource().Add(MarkerBody, new LineRun()).End();
        var paragraph = new LineParagraph { FirstIndent = MarkerIndent, Marker = CreateMarker(MarkerStart) };
        using var line = FormatTextLine(source, 0, WideParagraph, paragraph);
        await Assert.That(line.Length).IsEqualTo(MarkerBody.Length + EndLength);
        await Assert.That(line.Start).IsEqualTo(0.0);
        await Assert.That(line.Width).IsEqualTo(MarkerIndent + LineAdvance(MarkerBody)).Within(LineTolerance);
        await Assert.That(line.MarkerBaseline).IsEqualTo(line.Baseline);
        await Assert.That(line.MarkerHeight).IsEqualTo(line.Height);
        var glyphs = DrawnGlyphs(line);
        await Assert.That(glyphs.Count).IsEqualTo(PairLength);
        await AssertInside(glyphs[0], OriginX + MarkerStart - LineAdvance(MarkerText), OriginX + MarkerStart);
        await AssertInside(glyphs[1], OriginX + MarkerIndent, OriginX + MarkerIndent + LineAdvance(MarkerBody));
        await Assert.That(GlyphBounds(glyphs[0]).Right).IsGreaterThan(OriginX + MarkerStart - LineAdvance(MarkerText));
    }

    /// <summary>A marker whose offset is not before the text ends where the text starts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkerWithALateOffsetEndsAtTheTextStart()
    {
        var source = new ScriptSource().Add(MarkerBody, new LineRun()).End();
        var paragraph = new LineParagraph { FirstIndent = MarkerIndent, Marker = CreateMarker(MarkerLate) };
        using var line = FormatTextLine(source, 0, WideParagraph, paragraph);
        var glyphs = DrawnGlyphs(line);
        await Assert.That(glyphs.Count).IsEqualTo(PairLength);
        await AssertInside(glyphs[0], OriginX + MarkerIndent - LineAdvance(MarkerText), OriginX + MarkerIndent);
        await AssertInside(glyphs[1], OriginX + MarkerIndent, OriginX + MarkerIndent + LineAdvance(MarkerBody));
        await Assert.That(line.Width).IsEqualTo(MarkerIndent + LineAdvance(MarkerBody)).Within(LineTolerance);
    }

    /// <summary>A marker wider than the gap before the indent hangs to the left of the line and does not move the text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkerWiderThanTheGapDoesNotMoveTheText()
    {
        var source = new ScriptSource().Add(MarkerBody, new LineRun()).End();
        var paragraph = new LineParagraph { FirstIndent = MarkerNarrowIndent, Marker = CreateMarker(MarkerStart) };
        using var line = FormatTextLine(source, 0, WideParagraph, paragraph);
        await Assert.That(line.Width).IsEqualTo(MarkerNarrowIndent + LineAdvance(MarkerBody)).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(0, 0))).IsEqualTo(MarkerNarrowIndent).Within(LineTolerance);
        var glyphs = DrawnGlyphs(line);
        await AssertInside(glyphs[0], OriginX + MarkerStart - LineAdvance(MarkerText), OriginX + MarkerStart);
    }

    /// <summary>The tab that follows the marker goes to the first tab stop after the end of the marker, which can be a stop of the paragraph before the indent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextStartsAtTheFirstTabStopAfterTheMarker()
    {
        var source = new ScriptSource().Add(MarkerBody, new LineRun()).End();
        List<TextTabProperties> stops = [new(TextTabAlignment.Left, MarkerStop, 0, 0)];
        var paragraph = new LineParagraph { FirstIndent = MarkerIndent, Marker = CreateMarker(MarkerStart), Stops = stops };
        using var line = FormatTextLine(source, 0, WideParagraph, paragraph);
        await Assert.That(line.GetDistanceFromCharacterHit(new(0, 0))).IsEqualTo(MarkerStop).Within(LineTolerance);
        stops[0] = new(TextTabAlignment.Left, MarkerStart, 0, 0);
        using var behind = FormatTextLine(source, 0, WideParagraph, paragraph);
        await Assert.That(behind.GetDistanceFromCharacterHit(new(0, 0))).IsEqualTo(MarkerIndent).Within(LineTolerance);
    }

    /// <summary>Hit testing, distances and text bounds ignore the marker.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HitTestingSkipsTheMarker()
    {
        var source = new ScriptSource().Add(MarkerBody, new LineRun()).End();
        var paragraph = new LineParagraph { FirstIndent = MarkerIndent, Marker = CreateMarker(MarkerStart) };
        using var line = FormatTextLine(source, 0, WideParagraph, paragraph);
        await Assert.That(line.GetCharacterHitFromDistance(MarkerStart + 1)).IsEqualTo(new(0, 0));
        await Assert.That(line.GetCharacterHitFromDistance(0)).IsEqualTo(new(0, 0));
        await Assert.That(line.GetDistanceFromCharacterHit(new(0, 0))).IsEqualTo(MarkerIndent).Within(LineTolerance);
        await Assert.That(line.GetDistanceFromCharacterHit(new(1, 0))).IsEqualTo(MarkerIndent + LineAdvance("A")).Within(LineTolerance);
        var bounds = line.GetTextBounds(0, 1);
        await Assert.That(bounds[0].Rectangle.X).IsEqualTo(MarkerIndent).Within(LineTolerance);
        await Assert.That(new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns()).Count).IsEqualTo(1);
        await Assert.That(line.GetTextRunSpans()[0].Length).IsEqualTo(MarkerBody.Length);
    }

    /// <summary>Only the first line of a paragraph has a marker, and the indent applies to every line as the formatter applies it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyTheFirstLineHasAMarker()
    {
        var source = new ScriptSource().Add(MarkerBody, new LineRun()).End();
        var paragraph = new LineParagraph { FirstIndent = MarkerIndent, Marker = CreateMarker(MarkerStart), First = false };
        using var line = FormatTextLine(source, 0, WideParagraph, paragraph);
        await Assert.That(DrawnGlyphs(line).Count).IsEqualTo(1);
        await Assert.That(line.Width).IsEqualTo(MarkerIndent + LineAdvance(MarkerBody)).Within(LineTolerance);
    }

    /// <summary>A numbered simple marker draws its generated text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SimpleMarkerDrawsItsNumber()
    {
        var source = new ScriptSource().Add(MarkerBody, new LineRun()).End();
        var marker = new TextSimpleMarkerProperties(TextMarkerStyle.UpperLatin, MarkerStart, 1, new LineParagraph());
        using var line = FormatTextLine(source, 0, WideParagraph, new() { FirstIndent = MarkerIndent, Marker = marker });
        var glyphs = DrawnGlyphs(line);
        await Assert.That(glyphs.Count).IsEqualTo(PairLength);
        await AssertInside(glyphs[0], OriginX + MarkerStart - LineAdvance(MarkerText), OriginX + MarkerStart);
    }

    /// <summary>Paragraph measurement includes the distance to the text start of a marker.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MinMaxIncludesTheTextStartOfAMarker()
    {
        var source = new ScriptSource().Add(Words, new LineRun()).End();
        using var formatter = TextFormatter.Create();
        var paragraph = new LineParagraph { FirstIndent = MarkerIndent, Marker = CreateMarker(MarkerStart) };
        var widths = formatter.FormatMinMaxParagraphWidth(source, 0, paragraph);
        await Assert.That(widths.MinWidth).IsEqualTo(MarkerIndent + LineAdvance("AAA")).Within(LineTolerance);
        await Assert.That(widths.MaxWidth).IsEqualTo(MarkerIndent + LineAdvance(Words)).Within(LineTolerance);
    }

    /// <summary>Creates a marker whose text is formatted from a script source.</summary>
    /// <param name="offset">The marker offset.</param>
    /// <returns>The marker properties.</returns>
    private static LineMarker CreateMarker(double offset) => new(offset, new ScriptSource().Add(MarkerText, new LineRun()).End());

    /// <summary>Collects the glyph runs a line draws, in drawing order, which a drawing group keeps as glyph run drawings as in WPF.</summary>
    /// <param name="line">The line.</param>
    /// <returns>The glyph run drawings.</returns>
    private static List<GlyphRunDrawing> DrawnGlyphs(TextLine line)
    {
        List<GlyphRunDrawing> glyphs = [];
        Collect(DrawLine(line), glyphs);
        return glyphs;
    }

    /// <summary>Asserts that a glyph drawing lies between two horizontal positions.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <param name="left">The smallest allowed left edge.</param>
    /// <param name="right">The largest allowed right edge.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertInside(GlyphRunDrawing drawing, double left, double right)
    {
        var bounds = GlyphBounds(drawing);
        await Assert.That(bounds.Left).IsGreaterThanOrEqualTo(left - GeometryTolerance);
        await Assert.That(bounds.Right).IsLessThanOrEqualTo(right + GeometryTolerance);
    }

    /// <summary>Gets the bounds of the outlines of a drawn glyph run.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <returns>The bounds.</returns>
    private static Rect GlyphBounds(GlyphRunDrawing drawing) => drawing.GlyphRun!.BuildGeometry().Bounds;

    /// <summary>The marker text of the tests.</summary>
    /// <param name="offset">The offset.</param>
    /// <param name="source">The source.</param>
    private sealed class LineMarker(double offset, TextSource source) : TextMarkerProperties
    {
        /// <inheritdoc/>
        public override double Offset => offset;

        /// <inheritdoc/>
        public override TextSource TextSource => source;
    }
}
