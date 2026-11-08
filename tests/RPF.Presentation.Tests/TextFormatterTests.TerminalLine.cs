// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks the bounded terminal-only line implementation.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>The source position used for terminal lines.</summary>
    private const int TerminalIndex = 7;

    /// <summary>The display scale used for terminal lines.</summary>
    private const double TerminalScale = 1.5;

    /// <summary>The explicit composite baseline in em units.</summary>
    private const double CompositeBaseline = 0.8;

    /// <summary>The explicit composite line spacing in em units.</summary>
    private const double CompositeSpacing = 1.2;

    /// <summary>The ideal coordinate scale.</summary>
    private const double IdealScale = 300;

    /// <summary>Checks real family metrics, source metadata and the absence of ink.</summary>
    /// <param name="paragraphTerminator">Whether the source terminates a paragraph instead of a line.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task TerminalLineUsesFamilyMetricsAndRetainsSourceRun(bool paragraphTerminator)
    {
        using var formatter = TextFormatter.Create();
        var source = new TerminalSource(paragraphTerminator) { PixelsPerDip = TerminalScale };
        var paragraph = TerminalParagraph();
        using var line = formatter.FormatLine(source, TerminalIndex, ParagraphWidth, paragraph, null);
        var family = paragraph.Run.Typeface.FontFamily;
        await Assert.That(line.Height).IsEqualTo(Math.Round(family.LineSpacing * FontSize * IdealScale) * (1.0 / IdealScale));
        await Assert.That(line.Baseline).IsEqualTo(Math.Round(family.Baseline * FontSize * IdealScale) * (1.0 / IdealScale));
        await Assert.That(line.TextHeight).IsEqualTo(line.Height);
        await Assert.That(line.MarkerHeight).IsEqualTo(line.Height);
        await Assert.That(line.TextBaseline).IsEqualTo(line.Baseline);
        await Assert.That(line.MarkerBaseline).IsEqualTo(line.Baseline);
        await Assert.That(line.PixelsPerDip).IsEqualTo(TerminalScale);
        await Assert.That(line.Length).IsEqualTo(1);
        await Assert.That(line.NewlineLength).IsEqualTo(1);
        await Assert.That(line.TrailingWhitespaceLength).IsEqualTo(1);
        await Assert.That(line.DependentLength).IsEqualTo(0);
        await Assert.That(line.Start + line.Width + line.WidthIncludingTrailingWhitespace + line.Extent + line.OverhangLeading + line.OverhangTrailing).IsEqualTo(0.0);
        await Assert.That(line.OverhangAfter).IsEqualTo(-line.Height);
        await Assert.That(line.HasOverflowed || line.HasCollapsed || line.IsTruncated).IsFalse();
        using var glyphs = line.GetIndexedGlyphRuns().GetEnumerator();
        await Assert.That(glyphs.MoveNext()).IsFalse();
        await Assert.That(line.GetTextRunSpans().Count).IsEqualTo(1);
        await Assert.That(line.GetTextRunSpans()[0].Value.GetType()).IsEqualTo(paragraphTerminator ? typeof(TextEndOfParagraph) : typeof(TextEndOfLine));
        await Assert.That(line.GetTextLineBreak()).IsNull();
        await Assert.That(line.GetTextCollapsedRanges()).IsNull();
        await Assert.That(ReferenceEquals(line.Collapse(null!), line)).IsTrue();
        var bounds = line.GetTextBounds(TerminalIndex, 1);
        await Assert.That(bounds.Count).IsEqualTo(1);
        await Assert.That(bounds[0].Rectangle).IsEqualTo(new(0, 0, 0, line.Height));
        await Assert.That(bounds[0].TextRunBounds).IsNull();
        await Assert.That(() => line.Draw(null!, default, InvertAxes.None)).Throws<ArgumentNullException>();
        var drawing = new DrawingGroup();
        using (var context = drawing.Open())
        {
            line.Draw(context, default, InvertAxes.None);
        }

        await Assert.That(drawing.Children.Count).IsEqualTo(1);
        var child = await Assert.That(drawing.Children[0]).IsTypeOf<DrawingGroup>();
        await Assert.That(child!.Children.Count).IsEqualTo(0);
        await Assert.That(child.Bounds.IsEmpty).IsTrue();
        await Assert.That(child.GuidelineSet!.IsFrozen).IsTrue();
        await Assert.That(child.GuidelineSet.GuidelinesY.Count).IsEqualTo(TerminalGuidelineCoordinateCount);
        await Assert.That(child.GuidelineSet.GuidelinesY[0]).IsEqualTo(line.Baseline);
        await Assert.That(child.GuidelineSet.GuidelinesY[1]).IsEqualTo(0.0);
    }

    /// <summary>Checks invisible terminator caret navigation and retained use after disposal.</summary>
    /// <param name="index">The caret source index.</param>
    /// <param name="trailing">The trailing edge length.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TerminalIndex, 0)]
    [Arguments(TerminalIndex, 1)]
    [Arguments(8, 0)]
    [Arguments(8, 9)]
    public async Task TerminalLineCaretNavigationPreservesWpfSemantics(int index, int trailing)
    {
        using var formatter = TextFormatter.Create();
        using var line = formatter.FormatLine(new TerminalSource(), TerminalIndex, ParagraphWidth, TerminalParagraph(), null);
        line.Dispose();
        var hit = new CharacterHit(index, trailing);
        await Assert.That(line.GetDistanceFromCharacterHit(hit)).IsEqualTo(0.0);
        await Assert.That(line.GetNextCaretCharacterHit(hit)).IsEqualTo(hit);
        await Assert.That(line.GetPreviousCaretCharacterHit(hit)).IsEqualTo(new(TerminalIndex, 0));
        await Assert.That(line.GetBackspaceCaretCharacterHit(hit)).IsEqualTo(new(TerminalIndex, 0));
        await Assert.That(line.GetCharacterHitFromDistance(double.NaN)).IsEqualTo(new(TerminalIndex, 0));
        await Assert.That(() => line.GetDistanceFromCharacterHit(new(TerminalIndex - 1, 0))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => line.GetNextCaretCharacterHit(new(TerminalIndex + MeasurementCalls, 0))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => line.GetPreviousCaretCharacterHit(new(TerminalIndex, -1))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => line.GetTextBounds(TerminalIndex, 0)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks shared caching across terminal formatting and paragraph measurement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TerminalLineAndParagraphMeasurementShareRunCache()
    {
        using var formatter = TextFormatter.Create();
        var source = new TerminalSource();
        var paragraph = TerminalParagraph();
        var cache = new TextRunCache();
        _ = formatter.FormatMinMaxParagraphWidth(source, TerminalIndex, paragraph, cache);
        using var line = formatter.FormatLine(source, TerminalIndex, ParagraphWidth, paragraph, null, cache);
        await Assert.That(source.RequestCount).IsEqualTo(1);
        cache.Invalidate();
        using var refreshed = formatter.FormatLine(source, TerminalIndex, ParagraphWidth, paragraph, null, cache);
        await Assert.That(source.RequestCount).IsEqualTo(MeasurementCalls);
        await Assert.That(ReferenceEquals(line.GetTextRunSpans()[0].Value, refreshed.GetTextRunSpans()[0].Value)).IsFalse();
    }

    /// <summary>Checks WPF's signed ranges, endpoint ranges and clipping of intersecting ranges.</summary>
    /// <param name="first">The requested source index.</param>
    /// <param name="length">The signed range length.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(6, 1)]
    [Arguments(6, 2)]
    [Arguments(TerminalIndex, -1)]
    [Arguments(TerminalIndex, 1)]
    [Arguments(TerminalIndex, 2)]
    [Arguments(8, -1)]
    [Arguments(8, 1)]
    [Arguments(8, 2)]
    [Arguments(9, -1)]
    public async Task TerminalLineBoundsClipSignedRanges(int first, int length)
    {
        using var formatter = TextFormatter.Create();
        using var line = formatter.FormatLine(new TerminalSource(), TerminalIndex, ParagraphWidth, TerminalParagraph(), null);
        var bounds = line.GetTextBounds(first, length);
        await Assert.That(bounds.Count).IsEqualTo(1);
        await Assert.That(bounds[0].Rectangle).IsEqualTo(new(0, 0, 0, line.Height));
        await Assert.That(bounds[0].FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
        await Assert.That(bounds[0].TextRunBounds).IsNull();
    }

    /// <summary>Checks that empty ranges take precedence over invalid positions, as in native WPF.</summary>
    /// <param name="first">The requested source index.</param>
    /// <param name="length">The signed range length.</param>
    /// <param name="parameter">The expected rejected parameter.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 0, "textLength")]
    [Arguments(TerminalIndex, 0, "textLength")]
    [Arguments(9, 0, "textLength")]
    [Arguments(0, 1, "cpFirst")]
    [Arguments(0, -1, "cpFirst")]
    [Arguments(6, -1, "cpFirst")]
    [Arguments(9, 1, "cpFirst")]
    public async Task TerminalLineBoundsValidateRangeBeforePositions(int first, int length, string parameter)
    {
        using var formatter = TextFormatter.Create();
        using var line = formatter.FormatLine(new TerminalSource(), TerminalIndex, ParagraphWidth, TerminalParagraph(), null);
        var exception = await Assert.That(() => line.GetTextBounds(first, length)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(exception!.ParamName).IsEqualTo(parameter);
    }

    /// <summary>Supplies explicit composite family metrics without requiring an installed font.</summary>
    /// <returns>The paragraph settings.</returns>
    private static ParagraphProperties TerminalParagraph() => new()
    {
        Run = new RunProperties { Face = new(new FontFamily { Baseline = CompositeBaseline, LineSpacing = CompositeSpacing }, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal) },
    };
}
