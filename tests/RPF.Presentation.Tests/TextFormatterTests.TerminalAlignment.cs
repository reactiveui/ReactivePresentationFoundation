// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks empty terminal alignment against WPF SimpleTextLine.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>Checks that alignment is rounded in ideal units before display pixels.</summary>
    /// <param name="mode">The formatter mode.</param>
    /// <param name="alignment">The requested alignment.</param>
    /// <param name="width">The requested paragraph width.</param>
    /// <param name="expected">The native alignment offset.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextFormattingMode.Ideal, TextAlignment.Right, 0.0, 0.0)]
    [Arguments(TextFormattingMode.Ideal, TextAlignment.Center, 0.0, 0.0)]
    [Arguments(TextFormattingMode.Ideal, TextAlignment.Right, 0.001, 1.0 / IdealScale)]
    [Arguments(TextFormattingMode.Ideal, TextAlignment.Center, 0.001, 0.0)]
    [Arguments(TextFormattingMode.Ideal, TextAlignment.Center, 0.01, 2.0 / IdealScale)]
    [Arguments(TextFormattingMode.Ideal, TextAlignment.Right, 137.125, 41137.0 / IdealScale)]
    [Arguments(TextFormattingMode.Ideal, TextAlignment.Center, 137.125, 20568.0 / IdealScale)]
    [Arguments(TextFormattingMode.Display, TextAlignment.Right, 0.0, 0.0)]
    [Arguments(TextFormattingMode.Display, TextAlignment.Center, 0.0, 0.0)]
    [Arguments(TextFormattingMode.Display, TextAlignment.Right, 0.001, 1.0 / IdealScale)]
    [Arguments(TextFormattingMode.Display, TextAlignment.Center, 0.001, 0.0)]
    [Arguments(TextFormattingMode.Display, TextAlignment.Center, 0.01, 1.0 / IdealScale)]
    [Arguments(TextFormattingMode.Display, TextAlignment.Right, 1.0, 4.0 / 3.0)]
    [Arguments(TextFormattingMode.Display, TextAlignment.Center, 1.0, 2.0 / 3.0)]
    [Arguments(TextFormattingMode.Display, TextAlignment.Right, 137.125, 137.33333333333334)]
    [Arguments(TextFormattingMode.Display, TextAlignment.Center, 137.125, 68.66666666666667)]
    public async Task TerminalAlignmentQuantizesBeforeDisplayRounding(TextFormattingMode mode, TextAlignment alignment, double width, double expected)
    {
        using var formatter = TextFormatter.Create(mode);
        var paragraph = new ParagraphProperties { Run = TerminalParagraph().Run, Alignment = alignment };
        using var line = formatter.FormatLine(new TerminalSource { PixelsPerDip = TerminalScale }, TerminalIndex, width, paragraph, null);
        await Assert.That(line.Start).IsEqualTo(expected);
        await Assert.That(line.GetDistanceFromCharacterHit(new(TerminalIndex, 0))).IsEqualTo(expected);
        await Assert.That(line.GetDistanceFromCharacterHit(new(TerminalIndex + 1, 1))).IsEqualTo(expected);
        await Assert.That(line.GetTextBounds(TerminalIndex, 1)[0].Rectangle).IsEqualTo(new(expected, 0, 0, line.Height));
        await Assert.That(line.GetCharacterHitFromDistance(double.NaN)).IsEqualTo(new(TerminalIndex, 0));
        await Assert.That(line.Width).IsEqualTo(0.0);
        await Assert.That(line.HasOverflowed).IsFalse();
    }

    /// <summary>Checks center alignment does not halve a paragraph width already snapped to pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TerminalCenterRoundsOffsetIndependentlyFromParagraphWidth()
    {
        const double Width = 1.235;
        using var formatter = TextFormatter.Create(TextFormattingMode.Display);
        var paragraph = new ParagraphProperties { Run = TerminalParagraph().Run, Alignment = TextAlignment.Center };
        using var line = formatter.FormatLine(new TerminalSource(), TerminalIndex, Width, paragraph, null);
        await Assert.That(line.Start).IsEqualTo(1.0);
        var drawing = new DrawingGroup();
        using (var context = drawing.Open())
        {
            line.Draw(context, default, InvertAxes.Horizontal);
        }

        var group = await Assert.That(drawing.Children[0]).IsTypeOf<DrawingGroup>();
        await Assert.That(group!.Transform!.Value.OffsetX).IsEqualTo(1.0);
    }

    /// <summary>Checks all supported wrapping modes retain source spans and cache state.</summary>
    /// <param name="wrapping">The requested wrapping mode.</param>
    /// <param name="paragraphTerminator">Whether the run ends the paragraph.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextWrapping.Wrap, true)]
    [Arguments(TextWrapping.Wrap, false)]
    [Arguments(TextWrapping.NoWrap, true)]
    [Arguments(TextWrapping.NoWrap, false)]
    [Arguments(TextWrapping.WrapWithOverflow, true)]
    [Arguments(TextWrapping.WrapWithOverflow, false)]
    public async Task TerminalWrappingPreservesCacheAndDrawing(TextWrapping wrapping, bool paragraphTerminator)
    {
        using var formatter = TextFormatter.Create();
        var source = new TerminalSource(paragraphTerminator);
        var cache = new TextRunCache();
        var paragraph = new ParagraphProperties { Run = TerminalParagraph().Run, Alignment = TextAlignment.Center, Wrapping = wrapping };
        using var first = formatter.FormatLine(source, TerminalIndex, ParagraphWidth, paragraph, null, cache);
        using var second = formatter.FormatLine(source, TerminalIndex, ParagraphWidth, paragraph, null, cache);
        await Assert.That(source.RequestCount).IsEqualTo(1);
        await Assert.That(ReferenceEquals(first.GetTextRunSpans()[0].Value, second.GetTextRunSpans()[0].Value)).IsTrue();
        await Assert.That(first.Length).IsEqualTo(1);
        await Assert.That(first.NewlineLength).IsEqualTo(1);
        await Assert.That(first.GetNextCaretCharacterHit(new(TerminalIndex, 0))).IsEqualTo(new(TerminalIndex, 0));
        var drawing = new DrawingGroup();
        using (var context = drawing.Open())
        {
            first.Draw(context, default, InvertAxes.Horizontal);
        }

        var group = await Assert.That(drawing.Children[0]).IsTypeOf<DrawingGroup>();
        await Assert.That(group!.Transform!.Value.OffsetX).IsEqualTo(ParagraphWidth);
        await Assert.That(group.Bounds.IsEmpty).IsTrue();
    }

    /// <summary>Checks unsupported enum values fail before source access and justification is formatted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TerminalAlignmentRetainsUnsupportedLayoutBoundary()
    {
        using var formatter = TextFormatter.Create();
        var source = new TerminalSource();
        var justified = new ParagraphProperties { Run = TerminalParagraph().Run, Alignment = TextAlignment.Justify };
        var invalidWrapping = new ParagraphProperties { Run = TerminalParagraph().Run, Wrapping = (TextWrapping)(-1) };
        await Assert.That(() => formatter.FormatLine(source, TerminalIndex, ParagraphWidth, invalidWrapping, null)).Throws<NotSupportedException>();
        await Assert.That(source.RequestCount).IsEqualTo(0);
        using var line = formatter.FormatLine(source, TerminalIndex, ParagraphWidth, justified, null);
        await Assert.That(line.Length).IsEqualTo(1);
    }
}
