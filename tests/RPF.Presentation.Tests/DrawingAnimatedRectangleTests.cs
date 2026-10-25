// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks retained rectangle clocks and independent query geometry.</summary>
public sealed class DrawingAnimatedRectangleTests
{
    /// <summary>The retained rectangle dimension.</summary>
    private const int Size = 8;

    /// <summary>The base rectangle origin.</summary>
    private const int BaseOrigin = 2;

    /// <summary>The animated rectangle origin.</summary>
    private const int AnimatedOrigin = 12;

    /// <summary>The animated radius and query mutation size.</summary>
    private const int Radius = 4;

    /// <summary>The query mutation origin.</summary>
    private const int MutatedOrigin = 40;

    /// <summary>The unanimated rectangle.</summary>
    private static readonly Rect BaseRectangle = new(BaseOrigin, BaseOrigin, Size, Size);

    /// <summary>The animated rectangle.</summary>
    private static readonly Rect AnimatedRectangle = new(AnimatedOrigin, AnimatedOrigin, Size, Size);

    /// <summary>The animated overloads retain canonical abstract flags and parameter names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnimatedOverloadsMatchCanonicalMetadata()
    {
        var rectangle = typeof(DrawingContext).GetMethod(
            nameof(DrawingContext.DrawRectangle),
            [typeof(Brush), typeof(Pen), typeof(Rect), typeof(AnimationClock)])!;
        var rounded = typeof(DrawingContext).GetMethod(
            nameof(DrawingContext.DrawRoundedRectangle),
            [typeof(Brush), typeof(Pen), typeof(Rect), typeof(AnimationClock), typeof(double), typeof(AnimationClock), typeof(double), typeof(AnimationClock)])!;
        await Assert.That(rectangle.IsAbstract && rectangle.IsVirtual && rectangle.IsPublic && !rectangle.IsFinal).IsTrue();
        await Assert.That(rounded.IsAbstract && rounded.IsVirtual && rounded.IsPublic && !rounded.IsFinal).IsTrue();
        await Assert.That(string.Join(",", Array.ConvertAll(rectangle.GetParameters(), static parameter => parameter.Name)))
            .IsEqualTo("brush,pen,rectangle,rectangleAnimations");
        await Assert.That(string.Join(",", Array.ConvertAll(rounded.GetParameters(), static parameter => parameter.Name)))
            .IsEqualTo("brush,pen,rectangle,rectangleAnimations,radiusX,radiusXAnimations,radiusY,radiusYAnimations");
        await Assert.That(Array.TrueForAll(rectangle.GetParameters(), static parameter => parameter.Attributes == ParameterAttributes.None)).IsTrue();
        await Assert.That(Array.TrueForAll(rounded.GetParameters(), static parameter => parameter.Attributes == ParameterAttributes.None)).IsTrue();
    }

    /// <summary>No paint ignores incompatible clocks; closed operations still validate.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullPaintAndClosedContexts()
    {
        using DrawingRecorder context = new();
        var wrong = new DoubleAnimation().CreateClock();
        context.DrawRectangle(null, null, BaseRectangle, wrong);
        context.DrawRoundedRectangle(null, null, BaseRectangle, wrong, 0, wrong, 0, wrong);
        await Assert.That(context.Commands.Count).IsEqualTo(0);
        context.DrawRectangle(Brushes.Red, null, BaseRectangle, null);
        await Assert.That(context.Commands[0] is RectangleDrawCommand).IsTrue();
        await Assert.That(() => context.DrawRectangle(Brushes.Red, null, BaseRectangle, wrong)).Throws<ArgumentException>();
        await Assert.That(context.Commands.Count).IsEqualTo(1);
        context.Close();
        await Assert.That(() => context.DrawRectangle(null, null, BaseRectangle, null)).Throws<ObjectDisposedException>();
        await Assert.That(() => context.DrawRoundedRectangle(null, null, BaseRectangle, null, 0, null, 0, null)).Throws<ObjectDisposedException>();
    }

    /// <summary>A real rectangle clock controls bounds, hits and isolated query copies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RectangleClockUpdatesRetainedInkAndRestoresBase()
    {
        var clock = new RectAnimation { From = AnimatedRectangle, To = AnimatedRectangle }.CreateClock();
        clock.Controller!.Begin();
        clock.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        var brush = new SolidColorBrush(Colors.Red);
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(brush, null, BaseRectangle, clock);
        }

        var drawing = (GeometryDrawing)visual.Drawing!.Children[0];
        var geometry = (RectangleGeometry)drawing.Geometry!;
        var second = (RectangleGeometry)((GeometryDrawing)visual.Drawing.Children[0]).Geometry!;
        var invalidations = 0;
        visual.Invalidated += (_, _) => invalidations++;
        await Assert.That(ReferenceEquals(drawing.Brush, brush)).IsTrue();
        await Assert.That(ReferenceEquals(geometry, second)).IsFalse();
        await Assert.That(geometry.Rect).IsEqualTo(AnimatedRectangle);
        await Assert.That(visual.ContentBounds).IsEqualTo(AnimatedRectangle);
        await Assert.That(VisualTreeHelper.HitTest(visual, new(AnimatedOrigin + Radius, AnimatedOrigin + Radius))?.VisualHit).IsSameReferenceAs(visual);
        geometry.Rect = new(MutatedOrigin, MutatedOrigin, Radius, Radius);
        await Assert.That(second.Rect).IsEqualTo(AnimatedRectangle);
        clock.Controller.Stop();
        GradientAnimationClockTests.PumpAnimationTick();
        await Assert.That(second.Rect).IsEqualTo(BaseRectangle);
        await Assert.That(visual.ContentBounds).IsEqualTo(BaseRectangle);
        await Assert.That(VisualTreeHelper.HitTest(visual, new(AnimatedOrigin + Radius, AnimatedOrigin + Radius))).IsNull();
        await Assert.That(invalidations).IsGreaterThan(0);
    }

    /// <summary>Independent typed radius clocks alter rounded hits and reject incompatible types atomically.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RadiusClocksRemainLive()
    {
        var radius = new DoubleAnimation { From = -Radius, To = -Radius }.CreateClock();
        radius.Controller!.Begin();
        radius.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.DrawRoundedRectangle(Brushes.Red, null, BaseRectangle, null, 0, radius, 0, radius);
        }

        var geometry = (RectangleGeometry)((GeometryDrawing)visual.Drawing!.Children[0]).Geometry!;
        await Assert.That(geometry.RadiusX).IsEqualTo(-Radius);
        await Assert.That(geometry.RadiusY).IsEqualTo(-Radius);
        await Assert.That(VisualTreeHelper.HitTest(visual, new(BaseOrigin, BaseOrigin))).IsNull();
        radius.Controller.Stop();
        GradientAnimationClockTests.PumpAnimationTick();
        await Assert.That(geometry.RadiusX).IsEqualTo(0);
        await Assert.That(geometry.RadiusY).IsEqualTo(0);
        await Assert.That(VisualTreeHelper.HitTest(visual, new(BaseOrigin + 1, BaseOrigin + 1))?.VisualHit).IsSameReferenceAs(visual);
        using DrawingRecorder recorder = new();
        var wrong = new RectAnimation().CreateClock();
        await Assert.That(() => recorder.DrawRoundedRectangle(Brushes.Red, null, BaseRectangle, null, 0, wrong, 0, null)).Throws<ArgumentException>();
        await Assert.That(recorder.Commands.Count).IsEqualTo(0);
    }
}
