// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace TextFormatterOracle;

/// <summary>Genuine WPF terminal-only line behavior with an explicit Arial fixture.</summary>
public sealed class TerminalTextLineTests
{
    /// <summary>Known fixture baseline ratio.</summary>
    private const double FixtureBaseline = 0.921630859375;

    /// <summary>Known fixture line spacing ratio.</summary>
    private const double FixtureLineSpacing = 1.14990234375;

    /// <summary>Known rounded height at the fixture size.</summary>
    private const double FixtureHeight = 13.8;

    /// <summary>Native ideal units per DIP.</summary>
    private const double IdealUnitsPerDip = 300;

    /// <summary>Finite paragraph width.</summary>
    private const double ParagraphWidth = 100;

    /// <summary>Default fixture em size.</summary>
    private const double FixtureSize = 12;

    /// <summary>Nonzero source offset.</summary>
    private const int StartIndex = 7;

    /// <summary>Native caret source index parameter.</summary>
    private const string CharacterIndexParameter = "cpFirst";

    /// <summary>Verifies every terminal line metric, including family metrics and ideal-unit rounding.</summary>
    /// <param name="index">Nonnegative source offset.</param>
    /// <param name="size">Rendering size in DIPs.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 12.0)]
    [Arguments(StartIndex, 12.0)]
    [Arguments(StartIndex, 13.123)]
    public async Task TerminalMetricsMatchFamilyAndIdealUnits(int index, double size)
    {
        using var formatter = TextFormatter.Create(TextFormattingMode.Ideal);
        var properties = new ParagraphProperties(size);
        var family = properties.DefaultTextRunProperties.Typeface.FontFamily;
        await Assert.That(properties.DefaultTextRunProperties.Typeface.TryGetGlyphTypeface(out var glyph)).IsTrue();
        await Assert.That(glyph!.FontUri.LocalPath.EndsWith("arial.ttf", StringComparison.OrdinalIgnoreCase)).IsTrue();
        await Assert.That(family.Baseline).IsEqualTo(FixtureBaseline);
        await Assert.That(family.LineSpacing).IsEqualTo(FixtureLineSpacing);
        using var line = formatter.FormatLine(new TerminalSource(), index, ParagraphWidth, properties, null);
        var height = Math.Round(family.LineSpacing * size * IdealUnitsPerDip) * (1.0 / IdealUnitsPerDip);
        var baseline = Math.Round(family.Baseline * size * IdealUnitsPerDip) * (1.0 / IdealUnitsPerDip);
        await Assert.That(line.PixelsPerDip).IsEqualTo(1.0);
        await Assert.That(line.HasOverflowed).IsFalse();
        await Assert.That(line.HasCollapsed).IsFalse();
        await Assert.That(line.IsTruncated).IsFalse();
        await Assert.That(line.Length).IsEqualTo(1);
        await Assert.That(line.TrailingWhitespaceLength).IsEqualTo(1);
        await Assert.That(line.DependentLength).IsEqualTo(0);
        await Assert.That(line.NewlineLength).IsEqualTo(1);
        await Assert.That(line.Start).IsEqualTo(0.0);
        await Assert.That(line.Width).IsEqualTo(0.0);
        await Assert.That(line.WidthIncludingTrailingWhitespace).IsEqualTo(0.0);
        await Assert.That(line.Height).IsEqualTo(height);
        await Assert.That(line.TextHeight).IsEqualTo(height);
        await Assert.That(line.MarkerHeight).IsEqualTo(height);
        await Assert.That(line.Baseline).IsEqualTo(baseline);
        await Assert.That(line.TextBaseline).IsEqualTo(baseline);
        await Assert.That(line.MarkerBaseline).IsEqualTo(baseline);
        await Assert.That(line.Extent).IsEqualTo(0.0);
        await Assert.That(line.OverhangLeading).IsEqualTo(0.0);
        await Assert.That(line.OverhangTrailing).IsEqualTo(0.0);
        await Assert.That(line.OverhangAfter).IsEqualTo(-height);
    }

    /// <summary>Terminal runs retain their identity, have no glyphs, and need no line break or collapse.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TerminalSpansCollapseAndDrawing()
    {
        using var formatter = TextFormatter.Create();
        var source = new TerminalSource();
        var properties = new ParagraphProperties(FixtureSize);
        using var line = formatter.FormatLine(source, StartIndex, ParagraphWidth, properties, null);
        await Assert.That(line.GetTextLineBreak()).IsNull();
        await Assert.That(line.GetTextCollapsedRanges()).IsNull();
        var glyphCount = 0;
        foreach (var glyphRun in line.GetIndexedGlyphRuns())
        {
            glyphCount++;
        }

        await Assert.That(glyphCount).IsEqualTo(0);
        var spans = line.GetTextRunSpans();
        await Assert.That(spans.Count).IsEqualTo(1);
        await Assert.That(spans[0].Length).IsEqualTo(1);
        await Assert.That(ReferenceEquals(spans[0].Value, source.Terminal)).IsTrue();
        await Assert.That(ReferenceEquals(line, line.Collapse(null!))).IsTrue();
        await Assert.That(ReferenceEquals(line, line.Collapse([]))).IsTrue();
        await Assert.That(ReferenceEquals(line, line.Collapse(new TextTrailingCharacterEllipsis(1, properties.DefaultTextRunProperties)))).IsTrue();
        await Assert.That(ReferenceEquals(line, line.Collapse(new TextTrailingWordEllipsis(1, properties.DefaultTextRunProperties)))).IsTrue();
        var exception = await Assert.That(() => line.Draw(null!, default, InvertAxes.None)).Throws<ArgumentNullException>();
        await Assert.That(exception!.ParamName).IsEqualTo("drawingContext");
        var drawing = new DrawingGroup();
        using (var context = drawing.Open())
        {
            line.Draw(context, default, InvertAxes.None);
        }

        await Assert.That(drawing.Children.Count).IsEqualTo(1);
        var child = await Assert.That(drawing.Children[0]).IsTypeOf<DrawingGroup>();
        await Assert.That(child!.Children.Count).IsEqualTo(0);
        await Assert.That(child!.Bounds.IsEmpty).IsTrue();
    }

    /// <summary>Every finite tested distance resolves to the leading terminal hit.</summary>
    /// <param name="distance">A safe finite distance from the line origin.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-1.0)]
    [Arguments(0.0)]
    [Arguments(1.0)]
    [Arguments(100.0)]
    public async Task TerminalDistanceAlwaysReturnsLeadingHit(double distance)
    {
        using var formatter = TextFormatter.Create();
        using var line = formatter.FormatLine(new TerminalSource(), StartIndex, ParagraphWidth, new ParagraphProperties(FixtureSize), null);
        await Assert.That(line.GetCharacterHitFromDistance(distance)).IsEqualTo(new(StartIndex, 0));
    }

    /// <summary>Caret movement preserves next hits but normalizes previous and backspace hits.</summary>
    /// <param name="first">The hit's source character index.</param>
    /// <param name="trailing">The hit's trailing length.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(StartIndex, 0)]
    [Arguments(StartIndex, 1)]
    [Arguments(8, 0)]
    [Arguments(8, 1)]
    public async Task TerminalCaretNavigation(int first, int trailing)
    {
        using var formatter = TextFormatter.Create();
        using var line = formatter.FormatLine(new TerminalSource(), StartIndex, ParagraphWidth, new ParagraphProperties(FixtureSize), null);
        var hit = new CharacterHit(first, trailing);
        await Assert.That(line.GetDistanceFromCharacterHit(hit)).IsEqualTo(0.0);
        await Assert.That(line.GetNextCaretCharacterHit(hit)).IsEqualTo(hit);
        await Assert.That(line.GetPreviousCaretCharacterHit(hit)).IsEqualTo(new(StartIndex, 0));
        await Assert.That(line.GetBackspaceCaretCharacterHit(hit)).IsEqualTo(new(StartIndex, 0));
    }

    /// <summary>Caret methods reject source positions outside the inclusive terminal endpoints.</summary>
    /// <param name="first">The out-of-line source character index.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(6)]
    [Arguments(9)]
    public async Task TerminalCaretOutsideLineThrows(int first)
    {
        using var formatter = TextFormatter.Create();
        using var line = formatter.FormatLine(new TerminalSource(), StartIndex, ParagraphWidth, new ParagraphProperties(FixtureSize), null);
        var hit = new CharacterHit(first, 0);
        var distance = await Assert.That(() => line.GetDistanceFromCharacterHit(hit)).Throws<ArgumentOutOfRangeException>();
        var next = await Assert.That(() => line.GetNextCaretCharacterHit(hit)).Throws<ArgumentOutOfRangeException>();
        var previous = await Assert.That(() => line.GetPreviousCaretCharacterHit(hit)).Throws<ArgumentOutOfRangeException>();
        var backspace = await Assert.That(() => line.GetBackspaceCaretCharacterHit(hit)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(distance!.ParamName).IsEqualTo(CharacterIndexParameter);
        await Assert.That(next!.ParamName).IsEqualTo(CharacterIndexParameter);
        await Assert.That(previous!.ParamName).IsEqualTo(CharacterIndexParameter);
        await Assert.That(backspace!.ParamName).IsEqualTo(CharacterIndexParameter);
    }

    /// <summary>Bounds clamp intersecting ranges and support backward text lengths.</summary>
    /// <param name="first">Requested first source character index.</param>
    /// <param name="length">Requested signed text length.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(6, 1)]
    [Arguments(6, 2)]
    [Arguments(StartIndex, -1)]
    [Arguments(StartIndex, 1)]
    [Arguments(StartIndex, 2)]
    [Arguments(8, -1)]
    [Arguments(8, 1)]
    [Arguments(8, 2)]
    [Arguments(9, -1)]
    public async Task TerminalBounds(int first, int length)
    {
        using var formatter = TextFormatter.Create();
        using var line = formatter.FormatLine(new TerminalSource(), StartIndex, ParagraphWidth, new ParagraphProperties(FixtureSize), null);
        var bounds = line.GetTextBounds(first, length);
        await Assert.That(bounds.Count).IsEqualTo(1);
        await Assert.That(bounds[0].Rectangle).IsEqualTo(new(0, 0, 0, line.Height));
        await Assert.That(bounds[0].FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
        await Assert.That(bounds[0].TextRunBounds).IsNull();
    }

    /// <summary>Empty bounds ranges are rejected before source position validation.</summary>
    /// <param name="first">Requested source index.</param>
    /// <param name="length">Requested signed length.</param>
    /// <param name="parameter">The rejected parameter name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 0, "textLength")]
    [Arguments(StartIndex, 0, "textLength")]
    [Arguments(9, 0, "textLength")]
    [Arguments(0, 1, CharacterIndexParameter)]
    [Arguments(0, -1, CharacterIndexParameter)]
    [Arguments(6, -1, CharacterIndexParameter)]
    [Arguments(9, 1, CharacterIndexParameter)]
    public async Task TerminalBoundsValidation(int first, int length, string parameter)
    {
        using var formatter = TextFormatter.Create();
        using var line = formatter.FormatLine(new TerminalSource(), StartIndex, ParagraphWidth, new ParagraphProperties(FixtureSize), null);
        var exception = await Assert.That(() => line.GetTextBounds(first, length)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(exception!.ParamName).IsEqualTo(parameter);
    }

    /// <summary>Disposal is repeatable and terminal line queries and formatter reuse remain available.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TerminalDisposalAndFormatterReuse()
    {
        using var formatter = TextFormatter.Create();
        using var line = formatter.FormatLine(new TerminalSource(), StartIndex, ParagraphWidth, new ParagraphProperties(FixtureSize), null);
        line.Dispose();
        line.Dispose();
        await Assert.That(line.Width).IsEqualTo(0.0);
        await Assert.That(line.Height).IsEqualTo(FixtureHeight);
        await Assert.That(line.GetCharacterHitFromDistance(0)).IsEqualTo(new(StartIndex, 0));
        await Assert.That(line.GetTextRunSpans().Count).IsEqualTo(1);
        using var reused = formatter.FormatLine(new TerminalSource(), 0, ParagraphWidth, new ParagraphProperties(FixtureSize), null);
        await Assert.That(reused.Length).IsEqualTo(1);
        await Assert.That(reused.Height).IsEqualTo(line.Height);
    }

    /// <summary>Supplies one source-controlled terminal object.</summary>
    private sealed class TerminalSource : TextSource
    {
        /// <summary>Gets the terminal returned to WPF.</summary>
        internal TextEndOfParagraph Terminal { get; } = new(1);

        public override TextRun GetTextRun(int textSourceCharacterIndex) => Terminal;

        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) =>
            new(0, new(CultureInfo.InvariantCulture, new CharacterBufferRange(string.Empty, 0, 0)));

        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }

    /// <summary>Supplies default left-to-right layout without markers or indentation.</summary>
    /// <param name="size">Font size in DIPs.</param>
    private sealed class ParagraphProperties(double size) : TextParagraphProperties
    {
        public override FlowDirection FlowDirection => FlowDirection.LeftToRight;

        public override TextAlignment TextAlignment => TextAlignment.Left;

        public override double LineHeight => 0;

        public override bool FirstLineInParagraph => true;

        public override TextRunProperties DefaultTextRunProperties { get; } = new RunProperties(size);

        public override TextWrapping TextWrapping => TextWrapping.Wrap;

        public override TextMarkerProperties TextMarkerProperties => null!;

        public override double Indent => 0;
    }

    /// <summary>Uses the installed Arial regular fixture and invariant culture.</summary>
    /// <param name="size">Rendering and hinting size in DIPs.</param>
    private sealed class RunProperties(double size) : TextRunProperties
    {
        public override Typeface Typeface { get; } = new("Arial");

        public override double FontRenderingEmSize => size;

        public override double FontHintingEmSize => size;

        public override TextDecorationCollection TextDecorations => null!;

        public override Brush ForegroundBrush => Brushes.Black;

        public override Brush BackgroundBrush => null!;

        public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;

        public override TextEffectCollection TextEffects => null!;
    }
}
