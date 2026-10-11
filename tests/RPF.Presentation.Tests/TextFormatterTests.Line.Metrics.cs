// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks the metrics of lines that hold text.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>A short word of the test font.</summary>
    private const string Abc = "ABC";

    /// <summary>A word followed by trailing spaces.</summary>
    private const string Trailing = "AB  ";

    /// <summary>The number of trailing spaces of <see cref="Trailing"/>.</summary>
    private const int TrailingSpaces = 2;

    /// <summary>The first line indent.</summary>
    private const double FirstLineIndent = 7;

    /// <summary>The paragraph indent.</summary>
    private const double Hanging = 3;

    /// <summary>The display scale of the pixel rounding test.</summary>
    private const double RoundingScale = 1.5;

    /// <summary>A line of text has the width of its shaped advances and the metrics of its font.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextLineMeasuresShapedAdvancesAndFontMetrics()
    {
        var source = new ScriptSource().Add(Abc, new LineRun()).End();
        var paragraph = new LineParagraph();
        using var line = FormatTextLine(source, 0, WideParagraph, paragraph);
        var family = paragraph.Run.Typeface.FontFamily;
        await Assert.That(line.Width).IsEqualTo(LineAdvance(Abc)).Within(LineTolerance);
        await Assert.That(line.WidthIncludingTrailingWhitespace).IsEqualTo(line.Width).Within(LineTolerance);
        await Assert.That(line.Length).IsEqualTo(Abc.Length + EndLength);
        await Assert.That(line.NewlineLength).IsEqualTo(EndLength);
        await Assert.That(line.TrailingWhitespaceLength).IsEqualTo(EndLength);
        await Assert.That(line.DependentLength).IsEqualTo(0);
        await Assert.That(line.Start).IsEqualTo(0.0);
        await Assert.That(line.Height).IsEqualTo(LineMetric(family.LineSpacing)).Within(LineTolerance);
        await Assert.That(line.Baseline).IsEqualTo(LineMetric(family.Baseline)).Within(LineTolerance);
        await Assert.That(line.TextHeight).IsEqualTo(line.Height);
        await Assert.That(line.TextBaseline).IsEqualTo(line.Baseline);
        await Assert.That(line.MarkerHeight).IsEqualTo(line.Height);
        await Assert.That(line.HasOverflowed).IsFalse();
        await Assert.That(line.HasCollapsed).IsFalse();
        await Assert.That(line.GetTextLineBreak()).IsNull();
    }

    /// <summary>Trailing spaces count in the width including trailing white space and not in the width.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TrailingSpacesAreExcludedFromWidth()
    {
        var source = new ScriptSource().Add(Trailing, new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        await Assert.That(line.Width).IsEqualTo(LineAdvance(Trailing.TrimEnd())).Within(LineTolerance);
        await Assert.That(line.WidthIncludingTrailingWhitespace).IsEqualTo(LineAdvance(Trailing)).Within(LineTolerance);
        await Assert.That(line.TrailingWhitespaceLength).IsEqualTo(TrailingSpaces + EndLength);
        await Assert.That(line.Length).IsEqualTo(Trailing.Length + EndLength);
    }

    /// <summary>Alignment moves the start of the line inside the paragraph.</summary>
    /// <param name="alignment">The alignment.</param>
    /// <param name="fraction">The fraction of the free width before the line.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextAlignment.Left, 0.0)]
    [Arguments(TextAlignment.Right, 1.0)]
    [Arguments(TextAlignment.Center, 0.5)]
    public async Task AlignmentPlacesTheLine(TextAlignment alignment, double fraction)
    {
        const double Paragraph = 100;
        var source = new ScriptSource().Add(Abc, new LineRun()).End();
        using var line = FormatTextLine(source, 0, Paragraph, new() { Alignment = alignment });
        var free = Paragraph - LineAdvance(Abc);
        await Assert.That(line.Start).IsEqualTo(free * fraction).Within(1.0 / LineIdeal);
        await Assert.That(line.Start + line.Width).IsEqualTo(Paragraph - (free * (1 - fraction))).Within(1.0 / LineIdeal);
    }

    /// <summary>The indent is part of the line, also when the line is not the first of its paragraph as the formatter applies it, and the paragraph indent moves its start.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IndentsOffsetTheLine()
    {
        var source = new ScriptSource().Add(Abc, new LineRun()).End();
        var paragraph = new LineParagraph { FirstIndent = FirstLineIndent, ParagraphIndentation = Hanging };
        using var line = FormatTextLine(source, 0, WideParagraph, paragraph);
        await Assert.That(line.Start).IsEqualTo(Hanging).Within(LineTolerance);
        await Assert.That(line.Width).IsEqualTo(FirstLineIndent + LineAdvance(Abc)).Within(LineTolerance);
        using var later = FormatTextLine(source, 0, WideParagraph, new() { FirstIndent = FirstLineIndent, First = false });
        await Assert.That(later.Width).IsEqualTo(FirstLineIndent + LineAdvance(Abc)).Within(LineTolerance);
    }

    /// <summary>A requested line height replaces the height of the line and scales its baseline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LineHeightOverridesTheHeight()
    {
        const double Requested = 30;
        var source = new ScriptSource().Add(Abc, new LineRun()).End();
        var paragraph = new LineParagraph { Height = Requested };
        using var line = FormatTextLine(source, 0, WideParagraph, paragraph);
        var family = paragraph.Run.Typeface.FontFamily;
        await Assert.That(line.Height).IsEqualTo(Requested).Within(LineTolerance);
        await Assert.That(line.TextHeight).IsEqualTo(LineMetric(family.LineSpacing)).Within(LineTolerance);
        await Assert.That(line.Baseline).IsEqualTo(Requested * LineMetric(family.Baseline) / LineMetric(family.LineSpacing)).Within(1.0 / LineIdeal);
    }

    /// <summary>A line of several font sizes is as tall as its tallest run and has the largest ascent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MixedSizesTakeTheLargestAscentAndDescent()
    {
        const double Large = 20;
        var source = new ScriptSource().Add("A", new LineRun()).Add("B", new LineRun { Size = Large }).End();
        var paragraph = new LineParagraph();
        using var line = FormatTextLine(source, 0, WideParagraph, paragraph);
        var family = paragraph.Run.Typeface.FontFamily;
        await Assert.That(line.Height).IsEqualTo(LineMetric(family.LineSpacing, Large)).Within(LineTolerance);
        await Assert.That(line.Baseline).IsEqualTo(LineMetric(family.Baseline, Large)).Within(LineTolerance);
        await Assert.That(line.Width).IsEqualTo(LineAdvance("A") + LineAdvance("B", Large)).Within(LineTolerance);
    }

    /// <summary>Display mode rounds every advance to whole device pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisplayModeRoundsAdvancesToPixels()
    {
        var source = new ScriptSource { PixelsPerDip = RoundingScale }.Add(Abc, new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new(), null, TextFormattingMode.Display);
        var pixels = Math.Round(LineFont.Advance('A') * LineEm * RoundingScale);
        await Assert.That(line.Width).IsEqualTo(Abc.Length * pixels / RoundingScale).Within(LineTolerance);
        await Assert.That(line.PixelsPerDip).IsEqualTo(RoundingScale);
    }
}
