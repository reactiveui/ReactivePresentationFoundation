// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace TextFormatterOracle;

/// <summary>Records native WPF retained drawings for terminal-only text lines.</summary>
public sealed class TerminalDrawTests
{
    /// <summary>Nonzero source offset.</summary>
    private const int SourceIndex = 7;

    /// <summary>Number of baseline guidelines.</summary>
    private const int GuideCount = 2;

    /// <summary>Verifies inversion transforms and baseline guideline metadata.</summary>
    /// <param name="flags">Raw inversion flags, including unknown bits.</param>
    /// <param name="width">Paragraph width in DIPs.</param>
    /// <param name="x">Drawing origin X.</param>
    /// <param name="y">Drawing origin Y.</param>
    /// <param name="idealWidth">Expected width in Ideal mode.</param>
    /// <param name="displayWidth">Expected width in Display mode.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 100.0, 2.125, 3.375, 100.0, 100.0)]
    [Arguments(1, 100.0, 2.125, 3.375, 100.0, 100.0)]
    [Arguments(2, 100.0, 2.125, 3.375, 100.0, 100.0)]
    [Arguments(3, 100.0, 2.125, 3.375, 100.0, 100.0)]
    [Arguments(4, 100.0, 2.125, 3.375, 100.0, 100.0)]
    [Arguments(5, 100.0, 2.125, 3.375, 100.0, 100.0)]
    [Arguments(6, 100.0, 2.125, 3.375, 100.0, 100.0)]
    [Arguments(7, 100.0, 2.125, 3.375, 100.0, 100.0)]
    [Arguments(-1, 100.0, 2.125, 3.375, 100.0, 100.0)]
    [Arguments(3, 0.0, -7.25, -9.125, 0.0, 0.0)]
    [Arguments(3, 137.125, 50.5, -2.5, 137.12333333333333, 137.0)]
    public async Task TerminalDrawPreservesGuidelineAndInversion(int flags, double width, double x, double y, double idealWidth, double displayWidth)
    {
        foreach (var mode in new[] { TextFormattingMode.Ideal, TextFormattingMode.Display })
        {
            using var formatter = TextFormatter.Create(mode);
            using var line = formatter.FormatLine(new TerminalSource(), SourceIndex, width, new ParagraphProperties(), null);
            var drawing = new DrawingGroup();
            using (var context = drawing.Open())
            {
                line.Draw(context, new(x, y), (InvertAxes)flags);
            }

            await Assert.That(drawing.Bounds.IsEmpty).IsTrue();
            await Assert.That(drawing.Transform).IsNull();
            await Assert.That(drawing.GuidelineSet).IsNull();
            await Assert.That(drawing.Children.Count).IsEqualTo(1);
            var outer = await Assert.That(drawing.Children[0]).IsTypeOf<DrawingGroup>();
            var hasHorizontal = (flags & (int)InvertAxes.Horizontal) != 0;
            var hasVertical = (flags & (int)InvertAxes.Vertical) != 0;
            DrawingGroup baselineGroup;
            if (flags != 0)
            {
                await Assert.That(outer!.GuidelineSet).IsNull();
                await Assert.That(outer.Children.Count).IsEqualTo(1);
                await Assert.That(outer.Transform).IsNotNull();
                var expectedWidth = mode == TextFormattingMode.Ideal ? idealWidth : displayWidth;
                var expected = ExpectedMatrix(hasHorizontal, hasVertical, expectedWidth, line.Height);
                await Assert.That(outer.Transform!.Value).IsEqualTo(expected);
                baselineGroup = (await Assert.That(outer.Children[0]).IsTypeOf<DrawingGroup>())!;
            }
            else
            {
                baselineGroup = outer!;
            }

            await Assert.That(baselineGroup.Transform).IsNull();
            await Assert.That(baselineGroup.Children.Count).IsEqualTo(0);
            await Assert.That(baselineGroup.Bounds.IsEmpty).IsTrue();
            await Assert.That(baselineGroup.GuidelineSet).IsNotNull();
            var guidelines = baselineGroup.GuidelineSet!;
            await Assert.That(guidelines.GuidelinesX.Count).IsEqualTo(0);
            await Assert.That(guidelines.GuidelinesY.Count).IsEqualTo(GuideCount);
            await Assert.That(guidelines.GuidelinesY[0]).IsEqualTo(y + line.Baseline);
            await Assert.That(guidelines.GuidelinesY[1]).IsEqualTo(0.0);
        }
    }

    /// <summary>Checks inversion offsets around ideal-unit rounding boundaries at multiple DPIs.</summary>
    /// <param name="width">Input width.</param>
    /// <param name="ideal">Ideal mode offset.</param>
    /// <param name="display1">Display mode offset at one pixel per DIP.</param>
    /// <param name="display125">Display mode offset at 1.25 pixels per DIP.</param>
    /// <param name="display15">Display mode offset at 1.5 pixels per DIP.</param>
    /// <param name="display2">Display mode offset at two pixels per DIP.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0.0, 0.0, 0.0, 0.0, 0.0, 0.0)]
    [Arguments(0.001, 0.0033333333333333335, 0.0033333333333333335, 0.0033333333333333335, 0.0033333333333333335, 0.0033333333333333335)]
    [Arguments(0.004, 0.0033333333333333335, 0.0033333333333333335, 0.0033333333333333335, 0.0033333333333333335, 0.0033333333333333335)]
    [Arguments(1.234, 1.2333333333333334, 1.0, 1.6, 1.3333333333333333, 1.0)]
    [Arguments(1.235, 1.2333333333333334, 1.0, 1.6, 1.3333333333333333, 1.0)]
    [Arguments(1.236, 1.2333333333333334, 1.0, 1.6, 1.3333333333333333, 1.0)]
    [Arguments(137.125, 137.12333333333333, 137.0, 136.8, 137.33333333333334, 137.0)]
    public async Task TerminalDrawWidthQuantization(double width, double ideal, double display1, double display125, double display15, double display2)
    {
        double[] dpis = [1, 1.25, 1.5, 2];
        double[] display = [display1, display125, display15, display2];
        foreach (var mode in new[] { TextFormattingMode.Ideal, TextFormattingMode.Display })
        {
            for (var i = 0; i < dpis.Length; i++)
            {
                using var formatter = TextFormatter.Create(mode);
                using var line = formatter.FormatLine(new TerminalSource { PixelsPerDip = dpis[i] }, SourceIndex, width, new ParagraphProperties(), null);
                var drawing = new DrawingGroup();
                using (var context = drawing.Open())
                {
                    line.Draw(context, default, InvertAxes.Horizontal);
                }

                var group = await Assert.That(drawing.Children[0]).IsTypeOf<DrawingGroup>();
                await Assert.That(group!.Transform!.Value.OffsetX).IsEqualTo(mode == TextFormattingMode.Ideal ? ideal : display[i]);
            }
        }
    }

    /// <summary>Creates the expected inversion transform.</summary>
    /// <param name="horizontal">Whether to invert horizontally.</param>
    /// <param name="vertical">Whether to invert vertically.</param>
    /// <param name="width">Paragraph width.</param>
    /// <param name="height">Line height.</param>
    /// <returns>The expected matrix.</returns>
    private static Matrix ExpectedMatrix(bool horizontal, bool vertical, double width, double height) =>
        new(horizontal ? -1 : 1, 0, 0, vertical ? -1 : 1, horizontal ? width : 0, vertical ? height : 0);

    /// <summary>Supplies a terminal run.</summary>
    private sealed class TerminalSource : TextSource
    {
        public override TextRun GetTextRun(int textSourceCharacterIndex) => new TextEndOfParagraph(1);

        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) =>
            new(0, new(CultureInfo.InvariantCulture, new CharacterBufferRange(string.Empty, 0, 0)));

        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }

    /// <summary>Supplies default paragraph properties.</summary>
    private sealed class ParagraphProperties : TextParagraphProperties
    {
        public override FlowDirection FlowDirection => FlowDirection.LeftToRight;

        public override TextAlignment TextAlignment => TextAlignment.Left;

        public override double LineHeight => 0;

        public override bool FirstLineInParagraph => true;

        public override TextRunProperties DefaultTextRunProperties { get; } = new RunProperties();

        public override TextWrapping TextWrapping => TextWrapping.Wrap;

        public override TextMarkerProperties TextMarkerProperties => null!;

        public override double Indent => 0;
    }

    /// <summary>Supplies the Arial fixture.</summary>
    private sealed class RunProperties : TextRunProperties
    {
        /// <summary>Fixture font size in DIPs.</summary>
        private const double FixtureSize = 12;

        public override Typeface Typeface { get; } = new("Arial");

        public override double FontRenderingEmSize => FixtureSize;

        public override double FontHintingEmSize => FixtureSize;

        public override TextDecorationCollection TextDecorations => null!;

        public override Brush ForegroundBrush => Brushes.Black;

        public override Brush BackgroundBrush => null!;

        public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;

        public override TextEffectCollection TextEffects => null!;
    }
}
