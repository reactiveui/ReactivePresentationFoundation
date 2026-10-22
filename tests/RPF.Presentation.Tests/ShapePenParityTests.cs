// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shapes;

namespace RPF.Presentation.Tests;

/// <summary>Verifies shape stroke configuration and cached resource lifetime.</summary>
public sealed class ShapePenParityTests
{
    /// <summary>The initial stroke thickness.</summary>
    private const double Thickness = 4;

    /// <summary>The changed stroke thickness.</summary>
    private const double ChangedThickness = 6;

    /// <summary>The line endpoint.</summary>
    private const double LineLength = 20;

    /// <summary>The miter ratio used by the test.</summary>
    private const double MiterRatio = 8;

    /// <summary>The length of one dash.</summary>
    private const double DashLength = 3;

    /// <summary>Every stroke dependency property reaches the retained pen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StrokePropertiesConfigureRetainedPen()
    {
        var line = new Line
        {
            X2 = LineLength,
            Stroke = Brushes.Black,
            StrokeThickness = -Thickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Triangle,
            StrokeDashCap = PenLineCap.Square,
            StrokeLineJoin = PenLineJoin.Bevel,
            StrokeMiterLimit = MiterRatio,
            StrokeDashOffset = 1,
            StrokeDashArray = new([DashLength, 1]),
        };
        var pen = Capture(line).Pen!;
        await Assert.That(pen.Thickness).IsEqualTo(Thickness);
        await Assert.That(pen.StartLineCap).IsEqualTo(PenLineCap.Round);
        await Assert.That(pen.EndLineCap).IsEqualTo(PenLineCap.Triangle);
        await Assert.That(pen.DashCap).IsEqualTo(PenLineCap.Square);
        await Assert.That(pen.LineJoin).IsEqualTo(PenLineJoin.Bevel);
        await Assert.That(pen.MiterLimit).IsEqualTo(MiterRatio);
        await Assert.That(pen.DashStyle.Offset).IsEqualTo(1);
        await Assert.That(pen.DashStyle.Dashes[0]).IsEqualTo(DashLength);
    }

    /// <summary>Repeated rendering reuses a pen until a scalar or collection stroke input changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PenCacheTracksScalarAndCollectionChanges()
    {
        var line = new Line { X2 = LineLength, Stroke = Brushes.Black, StrokeThickness = Thickness };
        var first = Capture(line).Pen!;
        await Assert.That(Capture(line).Pen).IsSameReferenceAs(first);
        line.StrokeThickness = ChangedThickness;
        var second = Capture(line).Pen!;
        await Assert.That(second).IsNotSameReferenceAs(first);
        await Assert.That(second.Thickness).IsEqualTo(ChangedThickness);
        await Assert.That(first.Thickness).IsEqualTo(Thickness);
        line.StrokeDashArray!.Add(DashLength);
        var dashed = Capture(line).Pen!;
        await Assert.That(dashed).IsNotSameReferenceAs(second);
        await Assert.That(dashed.DashStyle.Dashes[0]).IsEqualTo(DashLength);
    }

    /// <summary>Captures a shape's current retained geometry command.</summary>
    /// <param name="shape">The shape to render.</param>
    /// <returns>The geometry command.</returns>
    private static GeometryDrawCommand Capture(Shape shape)
    {
        using var drawing = new DrawingRecorder();
        shape.RenderDrawing(drawing);
        return (GeometryDrawCommand)drawing.Commands[0];
    }
}
