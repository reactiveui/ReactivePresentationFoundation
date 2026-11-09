// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace TextFormatterOracle;

/// <summary>Native WPF alignment behavior for terminal-only lines.</summary>
public sealed class TerminalAlignmentTests
{
    /// <summary>Nonzero text source index.</summary>
    private const int Index = 7;

    /// <summary>Wider paragraph.</summary>
    private const double WideWidth = 137.125;

    /// <summary>Integral paragraph width.</summary>
    private const double StandardWidth = 100;

    /// <summary>Tests at a point beyond either paragraph width.</summary>
    private const double FarDistance = 200;

    /// <summary>Horizontal drawing origin.</summary>
    private const double OriginX = 2.125;

    /// <summary>Vertical drawing origin.</summary>
    private const double OriginY = 3.375;

    /// <summary>Fractional width rounded to ideal units.</summary>
    private const double IdealWideWidth = 137.12333333333333;

    /// <summary>Fractional center rounded to ideal units.</summary>
    private const double IdealWideCenter = 68.56;

    /// <summary>Fractional width rounded to display pixels.</summary>
    private const double DisplayWideWidth = 137;

    /// <summary>Fractional center rounded to display pixels.</summary>
    private const double DisplayWideCenter = 69;

    /// <summary>Proportion of the paragraph width for centered alignment.</summary>
    private const double Half = 0.5;

    /// <summary>Ideal fixture height.</summary>
    private const double IdealHeight = 13.8;

    /// <summary>Ideal fixture baseline.</summary>
    private const double IdealBaseline = 11.06;

    /// <summary>Display fixture height.</summary>
    private const double DisplayHeight = 15;

    /// <summary>Display fixture baseline.</summary>
    private const double DisplayBaseline = 12;

    /// <summary>Checks ideal and physical-pixel midpoint rounding at non-unit DPI.</summary>
    /// <param name="dpi">Pixels per DIP.</param>
    /// <param name="width">Paragraph width.</param>
    /// <param name="idealRight">Ideal right-aligned start.</param>
    /// <param name="idealCenter">Ideal centered start.</param>
    /// <param name="displayRight">Display right-aligned start.</param>
    /// <param name="displayCenter">Display centered start.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(1.25, 0.001, 0.0033333333333333335, 0.0, 0.0033333333333333335, 0.0)]
    [Arguments(1.5, 0.001, 0.0033333333333333335, 0.0, 0.0033333333333333335, 0.0)]
    [Arguments(2.0, 0.001, 0.0033333333333333335, 0.0, 0.0033333333333333335, 0.0)]
    [Arguments(1.25, 1.0, 1.0, 0.5, 0.8, 0.8)]
    [Arguments(1.5, 1.0, 1.0, 0.5, 1.3333333333333333, 0.6666666666666666)]
    [Arguments(2.0, 1.0, 1.0, 0.5, 1.0, 0.5)]
    [Arguments(1.25, 1.5, 1.5, 0.75, 1.6, 0.8)]
    [Arguments(1.5, 1.5, 1.5, 0.75, 1.3333333333333333, 0.6666666666666666)]
    [Arguments(2.0, 1.5, 1.5, 0.75, 1.5, 1.0)]
    [Arguments(1.25, 3.0, 3.0, 1.5, 3.2, 1.6)]
    [Arguments(1.5, 3.0, 3.0, 1.5, 2.6666666666666665, 1.3333333333333333)]
    [Arguments(2.0, 3.0, 3.0, 1.5, 3.0, 1.5)]
    [Arguments(1.25, 137.125, 137.12333333333333, 68.56, 136.8, 68.8)]
    [Arguments(1.5, 137.125, 137.12333333333333, 68.56, 137.33333333333334, 68.66666666666667)]
    [Arguments(2.0, 137.125, 137.12333333333333, 68.56, 137.0, 68.5)]
    public async Task TerminalAlignmentDpiRounding(double dpi, double width, double idealRight, double idealCenter, double displayRight, double displayCenter)
    {
        foreach (var mode in new[] { TextFormattingMode.Ideal, TextFormattingMode.Display })
        {
            using var formatter = TextFormatter.Create(mode);
            var rightProperties = new ParagraphProperties(TextAlignment.Right, TextWrapping.NoWrap, FlowDirection.LeftToRight, true);
            var centerProperties = new ParagraphProperties(TextAlignment.Center, TextWrapping.NoWrap, FlowDirection.LeftToRight, true);
            using var right = formatter.FormatLine(new TerminalSource { PixelsPerDip = dpi }, Index, width, rightProperties, null);
            using var center = formatter.FormatLine(new TerminalSource { PixelsPerDip = dpi }, Index, width, centerProperties, null);
            await Assert.That(right.Start).IsEqualTo(mode == TextFormattingMode.Ideal ? idealRight : displayRight);
            await Assert.That(center.Start).IsEqualTo(mode == TextFormattingMode.Ideal ? idealCenter : displayCenter);
        }
    }

    /// <summary>Checks native rounding of right and center alignment around fractional widths.</summary>
    /// <param name="width">Requested paragraph width.</param>
    /// <param name="idealRight">Ideal right-aligned start.</param>
    /// <param name="idealCenter">Ideal centered start.</param>
    /// <param name="displayRight">Display right-aligned start.</param>
    /// <param name="displayCenter">Display centered start.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0.001, 0.0033333333333333335, 0.0, 0.0033333333333333335, 0.0)]
    [Arguments(0.004, 0.0033333333333333335, 0.0, 0.0033333333333333335, 0.0)]
    [Arguments(1.234, 1.2333333333333334, 0.6166666666666667, 1.0, 1.0)]
    [Arguments(1.235, 1.2333333333333334, 0.6166666666666667, 1.0, 1.0)]
    [Arguments(1.236, 1.2333333333333334, 0.6166666666666667, 1.0, 1.0)]
    [Arguments(2.0, 2.0, 1.0, 2.0, 1.0)]
    [Arguments(3.0, 3.0, 1.5, 3.0, 2.0)]
    public async Task TerminalAlignmentRounding(double width, double idealRight, double idealCenter, double displayRight, double displayCenter)
    {
        foreach (var mode in new[] { TextFormattingMode.Ideal, TextFormattingMode.Display })
        {
            using var formatter = TextFormatter.Create(mode);
            using var right = formatter.FormatLine(new TerminalSource(), Index, width, new ParagraphProperties(TextAlignment.Right, TextWrapping.NoWrap, FlowDirection.LeftToRight, true), null);
            using var center = formatter.FormatLine(new TerminalSource(), Index, width, new ParagraphProperties(TextAlignment.Center, TextWrapping.NoWrap, FlowDirection.LeftToRight, true), null);
            await Assert.That(right.Start).IsEqualTo(mode == TextFormattingMode.Ideal ? idealRight : displayRight);
            await Assert.That(center.Start).IsEqualTo(mode == TextFormattingMode.Ideal ? idealCenter : displayCenter);
        }
    }

    /// <summary>Checks alignment, geometry, drawing, and cache effects for empty terminal paragraphs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TerminalAlignmentMatrix()
    {
        foreach (var mode in new[] { TextFormattingMode.Ideal, TextFormattingMode.Display })
        {
            foreach (var alignment in new[] { TextAlignment.Right, TextAlignment.Center, TextAlignment.Justify })
            {
                foreach (var wrapping in new[] { TextWrapping.NoWrap, TextWrapping.WrapWithOverflow })
                {
                    await VerifyLayoutCases(mode, alignment, wrapping);
                }
            }
        }
    }

    /// <summary>Checks direction, first-line, and paragraph width combinations.</summary>
    /// <param name="mode">Text formatting mode.</param>
    /// <param name="alignment">Paragraph alignment.</param>
    /// <param name="wrapping">Paragraph wrapping.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    private static async Task VerifyLayoutCases(TextFormattingMode mode, TextAlignment alignment, TextWrapping wrapping)
    {
        foreach (var flow in new[] { FlowDirection.LeftToRight, FlowDirection.RightToLeft })
        {
            foreach (var first in new[] { false, true })
            {
                foreach (var width in new[] { 0.0, StandardWidth, WideWidth })
                {
                    await VerifyLayoutCase(mode, alignment, wrapping, flow, first, width);
                }
            }
        }
    }

    /// <summary>Verifies one paragraph.</summary>
    /// <param name="mode">Text formatting mode.</param>
    /// <param name="alignment">Paragraph alignment.</param>
    /// <param name="wrapping">Paragraph wrapping.</param>
    /// <param name="flow">Paragraph direction.</param>
    /// <param name="first">Whether the line starts the paragraph.</param>
    /// <param name="width">Paragraph width.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    private static async Task VerifyLayoutCase(TextFormattingMode mode, TextAlignment alignment, TextWrapping wrapping, FlowDirection flow, bool first, double width)
    {
        using var formatter = TextFormatter.Create(mode);
        var source = new TerminalSource();
        var cache = new TextRunCache();
        var properties = new ParagraphProperties(alignment, wrapping, flow, first);
        using var line = formatter.FormatLine(source, Index, width, properties, null, cache);
        var callbacks = source.Requests.Count;
        using var cached = formatter.FormatLine(source, Index, width, properties, null, cache);
        var hit = line.GetCharacterHitFromDistance(-1);
        var hitFar = line.GetCharacterHitFromDistance(FarDistance);
        var distance = line.GetDistanceFromCharacterHit(new(Index, 0));
        var bounds = line.GetTextBounds(Index, 1)[0];
        var drawing = new DrawingGroup();
        using (var context = drawing.Open())
        {
            line.Draw(context, new(OriginX, OriginY), InvertAxes.Both);
        }

        var outer = (DrawingGroup)drawing.Children[0];
        var transform = outer.Transform.Value;
        var layoutWidth = width;
        var center = width * Half;
        if (width > StandardWidth)
        {
            layoutWidth = mode == TextFormattingMode.Ideal ? IdealWideWidth : DisplayWideWidth;
            center = mode == TextFormattingMode.Ideal ? IdealWideCenter : DisplayWideCenter;
        }

        var expectedStart = alignment switch
        {
            TextAlignment.Right => layoutWidth,
            TextAlignment.Center => center,
            _ => 0,
        };
        var height = mode == TextFormattingMode.Ideal ? IdealHeight : DisplayHeight;
        var baseline = mode == TextFormattingMode.Ideal ? IdealBaseline : DisplayBaseline;
        await Assert.That(line.Length).IsEqualTo(1);
        await Assert.That(line.NewlineLength).IsEqualTo(1);
        await Assert.That(line.TrailingWhitespaceLength).IsEqualTo(1);
        await Assert.That(line.Start).IsEqualTo(expectedStart);
        await Assert.That(line.Width).IsEqualTo(0.0);
        await Assert.That(line.WidthIncludingTrailingWhitespace).IsEqualTo(0.0);
        await Assert.That(line.Height).IsEqualTo(height);
        await Assert.That(line.Baseline).IsEqualTo(baseline);
        await Assert.That(distance).IsEqualTo(expectedStart);
        await Assert.That(hit).IsEqualTo(new(Index, 0));
        await Assert.That(hitFar).IsEqualTo(new(Index, 0));
        await Assert.That(bounds.Rectangle).IsEqualTo(new(expectedStart, 0, 0, height));
        await Assert.That(bounds.FlowDirection).IsEqualTo(flow);
        await Assert.That(bounds.TextRunBounds).IsNull();
        await Assert.That(transform).IsEqualTo(new(-1, 0, 0, -1, layoutWidth, height));
        await Assert.That(drawing.Bounds.IsEmpty).IsTrue();
        await Assert.That(callbacks).IsEqualTo(1);
        await Assert.That(source.Requests.Count).IsEqualTo(1);
        await Assert.That(source.Requests[0]).IsEqualTo(Index);
        await Assert.That(cached.Start).IsEqualTo(line.Start);
    }

    /// <summary>Supplies and records terminal runs.</summary>
    private sealed class TerminalSource : TextSource
    {
        /// <summary>Gets the requested source offsets.</summary>
        internal List<int> Requests { get; } = [];

        public override TextRun GetTextRun(int textSourceCharacterIndex)
        {
            Requests.Add(textSourceCharacterIndex);
            return new TextEndOfParagraph(1);
        }

        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) =>
            new(0, new(CultureInfo.InvariantCulture, new CharacterBufferRange(string.Empty, 0, 0)));

        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }

    /// <summary>Supplies the chosen paragraph layout.</summary>
    /// <param name="alignment">Alignment.</param>
    /// <param name="wrapping">Wrapping.</param>
    /// <param name="flow">Flow direction.</param>
    /// <param name="first">Whether the line starts the paragraph.</param>
    private sealed class ParagraphProperties(TextAlignment alignment, TextWrapping wrapping, FlowDirection flow, bool first) : TextParagraphProperties
    {
        public override FlowDirection FlowDirection => flow;

        public override TextAlignment TextAlignment => alignment;

        public override double LineHeight => 0;

        public override bool FirstLineInParagraph => first;

        public override TextRunProperties DefaultTextRunProperties { get; } = new RunProperties();

        public override TextWrapping TextWrapping => wrapping;

        public override TextMarkerProperties TextMarkerProperties => null!;

        public override double Indent => 0;
    }

    /// <summary>Uses Arial at twelve DIPs.</summary>
    private sealed class RunProperties : TextRunProperties
    {
        /// <summary>Rendering size.</summary>
        private const double FontSize = 12;

        public override Typeface Typeface { get; } = new("Arial");

        public override double FontRenderingEmSize => FontSize;

        public override double FontHintingEmSize => FontSize;

        public override TextDecorationCollection TextDecorations => null!;

        public override Brush ForegroundBrush => Brushes.Black;

        public override Brush BackgroundBrush => null!;

        public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;

        public override TextEffectCollection TextEffects => null!;
    }
}
