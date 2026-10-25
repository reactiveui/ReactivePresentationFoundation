// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks primitive recording, conversion, and live clock ownership.</summary>
public sealed class DrawingPrimitiveCommandsTests
{
    /// <summary>The base ellipse radius.</summary>
    private const double BaseRadius = 2;

    /// <summary>The animated ellipse radius.</summary>
    private const double AnimatedRadius = 4;

    /// <summary>The base line endpoints and ellipse center.</summary>
    private static readonly Point Origin = new(6, 6);

    /// <summary>The animated line endpoint.</summary>
    private static readonly Point AnimatedPoint = new(12, 12);

    /// <summary>Missing paint skips clocks while closed contexts reject every operation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullResourcesAndClosedValidation()
    {
        using DrawingRecorder context = new();
        var incompatible = new DoubleAnimation().CreateClock();
        context.DrawLine(null, Origin, incompatible, Origin, incompatible);
        context.DrawEllipse(null, null, Origin, incompatible, BaseRadius, incompatible, BaseRadius, incompatible);
        await Assert.That(context.Commands.Count).IsEqualTo(0);
        context.Close();
        await Assert.That(() => context.DrawLine(null, Origin, Origin)).Throws<ObjectDisposedException>();
        await Assert.That(() => context.DrawEllipse(null, null, Origin, BaseRadius, BaseRadius)).Throws<ObjectDisposedException>();
    }

    /// <summary>Unanimated line recording retains the pen without creating clock state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinePreservesResourcesAndDrawingConversion()
    {
        var pen = new Pen(Brushes.Blue, BaseRadius);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawLine(pen, Origin, AnimatedPoint);
        }

        var drawing = (GeometryDrawing)visual.Drawing!.Children[0];
        var line = (LineGeometry)drawing.Geometry!;
        await Assert.That(ReferenceEquals(drawing.Pen, pen)).IsTrue();
        await Assert.That(line.StartPoint).IsEqualTo(Origin);
        await Assert.That(line.EndPoint).IsEqualTo(AnimatedPoint);
        await Assert.That(line.HasAnimatedProperties).IsFalse();
        await Assert.That(line.IsFrozen).IsTrue();
        var second = (GeometryDrawing)visual.Drawing.Children[0];
        await Assert.That(ReferenceEquals(line, second.Geometry)).IsFalse();
        await Assert.That(visual.ContentBounds.Contains(Origin)).IsTrue();
    }

    /// <summary>Ellipse conversion preserves the canonical absolute-radius geometry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NegativeRadiiHaveAbsoluteInkBounds()
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawEllipse(Brushes.Red, null, Origin, -AnimatedRadius, -BaseRadius);
        }

        var ellipse = (EllipseGeometry)((GeometryDrawing)visual.Drawing!.Children[0]).Geometry!;
        await Assert.That(ellipse.Bounds).IsEqualTo(new(Origin.X - AnimatedRadius, Origin.Y - BaseRadius, AnimatedRadius * BaseRadius, BaseRadius * BaseRadius));
        await Assert.That(ellipse.HasAnimatedProperties).IsFalse();
        await Assert.That(ellipse.IsFrozen).IsTrue();
    }

    /// <summary>Stopping a real point clock restores the base endpoint and invalidates retained ink.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnimatedLineRestoresBaseAfterClockStops()
    {
        var clock = new PointAnimation { From = AnimatedPoint, To = AnimatedPoint }.CreateClock();
        clock.Controller!.Begin();
        clock.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawLine(new(Brushes.Blue, BaseRadius), Origin, clock, AnimatedPoint, null);
        }

        var line = (LineGeometry)((GeometryDrawing)visual.Drawing!.Children[0]).Geometry!;
        var invalidations = 0;
        visual.Invalidated += (_, _) => invalidations++;
        await Assert.That(line.StartPoint).IsEqualTo(AnimatedPoint);
        clock.Controller.Stop();
        GradientAnimationClockTests.PumpAnimationTick();
        await Assert.That(line.StartPoint).IsEqualTo(Origin);
        await Assert.That(invalidations).IsGreaterThan(0);
    }

    /// <summary>Radius clocks remain live and incompatible clocks do not publish partial commands.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnimatedEllipseAndIncompatibleClock()
    {
        var radius = new DoubleAnimation { From = AnimatedRadius, To = AnimatedRadius }.CreateClock();
        radius.Controller!.Begin();
        radius.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        using DrawingRecorder context = new();
        context.DrawEllipse(Brushes.Red, null, Origin, null, BaseRadius, radius, BaseRadius, null);
        var ellipse = (EllipseGeometry)((GeometryDrawCommand)context.Commands[0]).Geometry;
        await Assert.That(ellipse.RadiusX).IsEqualTo(AnimatedRadius);
        radius.Controller.Stop();
        GradientAnimationClockTests.PumpAnimationTick();
        await Assert.That(ellipse.RadiusX).IsEqualTo(BaseRadius);
        await Assert.That(() => context.DrawEllipse(Brushes.Red, null, Origin, radius, BaseRadius, null, BaseRadius, null)).Throws<ArgumentException>();
        await Assert.That(context.Commands.Count).IsEqualTo(1);
    }
}
