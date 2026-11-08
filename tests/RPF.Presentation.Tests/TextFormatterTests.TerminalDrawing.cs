// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks retained terminal drawing state against WPF.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>The number of retained coordinates in a baseline guideline pair.</summary>
    private const int TerminalGuidelineCoordinateCount = 2;

    /// <summary>Checks paragraph width quantization in both formatting modes.</summary>
    /// <param name="mode">The formatting mode.</param>
    /// <param name="width">The requested width.</param>
    /// <param name="expected">The retained transform offset.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextFormattingMode.Ideal, 0.0, 0.0)]
    [Arguments(TextFormattingMode.Ideal, 0.001, 1.0 / IdealScale)]
    [Arguments(TextFormattingMode.Ideal, 1.235, 370.0 / IdealScale)]
    [Arguments(TextFormattingMode.Display, 0.001, 1.0 / IdealScale)]
    [Arguments(TextFormattingMode.Display, 137.125, 137.33333333333334)]
    public async Task TerminalDrawingQuantizesParagraphWidth(TextFormattingMode mode, double width, double expected)
    {
        using var formatter = TextFormatter.Create(mode);
        using var line = formatter.FormatLine(new TerminalSource { PixelsPerDip = TerminalScale }, TerminalIndex, width, TerminalParagraph(), null);
        DrawingGroup drawing = new();
        using (var context = drawing.Open())
        {
            line.Draw(context, default, InvertAxes.Horizontal);
        }

        var group = await Assert.That(drawing.Children[0]).IsTypeOf<DrawingGroup>();
        await Assert.That(group!.Transform!.Value.OffsetX).IsEqualTo(expected);
    }

    /// <summary>Checks recognized and unknown inversion flag combinations.</summary>
    /// <param name="flags">The inversion flags.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    [Arguments(7)]
    [Arguments(-1)]
    public async Task TerminalDrawingRetainsInversionAndBaseline(int flags)
    {
        const double width = 137.125;
        const double originX = 5;
        const double originY = 11;
        const int idealWidth = 41_137;
        const int retainedDrawingCount = 2;
        using var formatter = TextFormatter.Create();
        using var line = formatter.FormatLine(new TerminalSource(), TerminalIndex, width, TerminalParagraph(), null);
        DrawingGroup drawing = new();
        using (var context = drawing.Open())
        {
            line.Draw(context, new(originX, originY), (InvertAxes)flags);
            context.DrawRectangle(Brushes.Red, null!, new(0, 0, 1, 1));
        }

        await Assert.That(drawing.Children.Count).IsEqualTo(retainedDrawingCount);
        var group = await Assert.That(drawing.Children[0]).IsTypeOf<DrawingGroup>();
        if (flags != 0)
        {
            var transform = await Assert.That(group!.Transform).IsTypeOf<MatrixTransform>();
            var horizontal = (flags & (int)InvertAxes.Horizontal) != 0;
            var vertical = (flags & (int)InvertAxes.Vertical) != 0;
            await Assert.That(transform!.Matrix).IsEqualTo(new(horizontal ? -1 : 1, 0, 0, vertical ? -1 : 1, horizontal ? idealWidth * (1.0 / IdealScale) : 0, vertical ? line.Height : 0));
            group = await Assert.That(group.Children[0]).IsTypeOf<DrawingGroup>();
        }

        await Assert.That(group!.Children.Count).IsEqualTo(0);
        await Assert.That(group.GuidelineSet!.IsFrozen).IsTrue();
        await Assert.That(group.GuidelineSet.GuidelinesY[0]).IsEqualTo(originY + line.Baseline);
        await Assert.That(group.GuidelineSet.GuidelinesY[1]).IsEqualTo(0.0);
        foreach (var copy in (GuidelineSet[])
        [
            group.GuidelineSet.Clone(),
            group.GuidelineSet.CloneCurrentValue(),
            (GuidelineSet)group.GuidelineSet.GetAsFrozen(),
            (GuidelineSet)group.GuidelineSet.GetCurrentValueAsFrozen(),
        ])
        {
            var values = copy.GetLocalValueEnumerator();
            var dynamic = false;
            while (values.MoveNext())
            {
                if (values.Current.Property.Name == "IsDynamic")
                {
                    dynamic = values.Current.Value is true;
                }
            }

            await Assert.That(dynamic).IsTrue();
        }
    }
}
