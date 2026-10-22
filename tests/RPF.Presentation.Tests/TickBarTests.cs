// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies tick bar defaults and the tick positions generated from the range.</summary>
public sealed class TickBarTests
{
    /// <summary>The default maximum of the tick range.</summary>
    private const double DefaultMaximum = 100;

    /// <summary>The range maximum used by the rendering probe.</summary>
    private const double ProbeMaximum = 10;

    /// <summary>The tick frequency used by the rendering probe.</summary>
    private const double ProbeFrequency = 5;

    /// <summary>The index of the last tick command in the rendering probe.</summary>
    private const int LastTickIndex = 2;

    /// <summary>The index of the middle tick command in the rendering probe.</summary>
    private const int MiddleTickIndex = 1;

    /// <summary>The divisor that finds the midpoint of the rendering probe.</summary>
    private const double HalfDivisor = 2;

    /// <summary>The width of the rendering probe.</summary>
    private const double ProbeWidth = 100;

    /// <summary>The height of the rendering probe.</summary>
    private const double ProbeHeight = 20;

    /// <summary>The tick bar uses the WPF defaults for its range and placement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HasWpfRangeAndPlacementDefaults()
    {
        var bar = new TickBar();
        await Assert.That(bar.Minimum).IsEqualTo(0);
        await Assert.That(bar.Maximum).IsEqualTo(DefaultMaximum);
        await Assert.That(bar.TickFrequency).IsEqualTo(1);
        await Assert.That(bar.Placement).IsEqualTo(TickBarPlacement.Top);
        await Assert.That(bar.IsDirectionReversed).IsFalse();
        await Assert.That(bar.Ticks is { Count: 0 }).IsTrue();
    }

    /// <summary>Ticks are drawn at each frequency step across the range.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DrawsTicksAtEachFrequencyStep()
    {
        var bar = new TickBar { Fill = Brushes.Black, Maximum = ProbeMaximum, TickFrequency = ProbeFrequency };
        bar.Measure(new(ProbeWidth, ProbeHeight));
        bar.Arrange(new(0, 0, ProbeWidth, ProbeHeight));

        using var drawing = new DrawingRecorder();
        bar.RenderDrawing(drawing);

        await Assert.That(drawing.Commands.Count).IsEqualTo(LastTickIndex + 1);
        var first = (RectangleDrawCommand)drawing.Commands[0];
        var middle = (RectangleDrawCommand)drawing.Commands[MiddleTickIndex];
        var last = (RectangleDrawCommand)drawing.Commands[LastTickIndex];
        await Assert.That(first.Rect.X).IsEqualTo(0);
        await Assert.That(middle.Rect.X).IsEqualTo(ProbeWidth / HalfDivisor);
        await Assert.That(last.Rect.X).IsEqualTo(ProbeWidth);
    }
}
