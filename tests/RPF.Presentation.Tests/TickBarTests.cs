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

    /// <summary>The fraction of the length of the end ticks that the other ticks have.</summary>
    private const double SecondaryRatio = 0.75;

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

    /// <summary>The ticks at the ends of the range and the tick of each frequency step between them are drawn as lines from the edge of the bar, the inner ones shorter.</summary>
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
        var first = Line(drawing.Commands[0]);
        var second = Line(drawing.Commands[MiddleTickIndex]);
        var middle = Line(drawing.Commands[LastTickIndex]);
        await Assert.That(first.StartPoint).IsEqualTo(new(0, ProbeHeight));
        await Assert.That(first.EndPoint).IsEqualTo(new(0, 0));
        await Assert.That(second.StartPoint).IsEqualTo(new(ProbeWidth, ProbeHeight));
        await Assert.That(middle.StartPoint).IsEqualTo(new(ProbeWidth / HalfDivisor, ProbeHeight));
        await Assert.That(middle.EndPoint).IsEqualTo(new(ProbeWidth / HalfDivisor, ProbeHeight - (ProbeHeight * SecondaryRatio)));
    }

    /// <summary>Gets the line a draw command draws.</summary>
    /// <param name="command">The command.</param>
    /// <returns>The line.</returns>
    private static LineGeometry Line(DrawCommand command) => (LineGeometry)((GeometryDrawCommand)command).Geometry;
}
