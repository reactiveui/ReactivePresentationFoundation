// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks the canonical line-to-path conversion and its independent data.</summary>
public sealed class LinePathConversionTests
{
    /// <summary>The base transform translation.</summary>
    private const double BaseTranslation = 5;

    /// <summary>The current animated translation.</summary>
    private const double AnimatedTranslation = 13;

    /// <summary>The source local start point.</summary>
    private static readonly Point Start = new(2, 3);

    /// <summary>The source local endpoint.</summary>
    private static readonly Point End = new(7, 11);

    /// <summary>The current animated start point.</summary>
    private static readonly Point AnimatedStart = new(13, 17);

    /// <summary>The source transformation.</summary>
    private static readonly Matrix SourceMatrix = new(2, 0, 0, 3, 5, 7);

    /// <summary>Conversion preserves local geometry and copies the separate transform.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeepsLocalEndpointsAndIndependentTransform()
    {
        MatrixTransform transform = new(SourceMatrix);
        LineGeometry line = new(Start, End, transform);
        PathGeometry path = PathGeometry.CreateFromGeometry(line);
        PathFigure figure = path.Figures[0];
        LineSegment segment = (LineSegment)figure.Segments[0];
        await Assert.That(path.Figures.Count).IsEqualTo(1);
        await Assert.That(figure.Segments.Count).IsEqualTo(1);
        await Assert.That(figure.StartPoint).IsEqualTo(Start);
        await Assert.That(segment.Point).IsEqualTo(End);
        await Assert.That(figure.IsFilled).IsTrue();
        await Assert.That(figure.IsClosed).IsFalse();
        await Assert.That(segment.IsStroked).IsTrue();
        await Assert.That(segment.IsSmoothJoin).IsFalse();
        await Assert.That(path.Transform!.Value).IsEqualTo(SourceMatrix);
        await Assert.That(ReferenceEquals(path.Transform, transform)).IsFalse();
        transform.Matrix = Matrix.Identity;
        line.StartPoint = AnimatedStart;
        await Assert.That(figure.StartPoint).IsEqualTo(Start);
        await Assert.That(path.Transform!.Value).IsEqualTo(SourceMatrix);
    }

    /// <summary>Current animated point values are copied without retaining their clocks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopiesCurrentAnimatedPointsWithoutClocks()
    {
        LineGeometry line = new(Start, End);
        AnimationClock clock = new PointAnimation { From = AnimatedStart, To = AnimatedStart }.CreateClock();
        line.ApplyAnimationClock(LineGeometry.StartPointProperty, clock);
        clock.Controller!.Begin();
        clock.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        PathGeometry path = PathGeometry.CreateFromGeometry(line);
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(AnimatedStart);
        await Assert.That(path.Figures[0].HasAnimatedProperties).IsFalse();
        line.ApplyAnimationClock(LineGeometry.StartPointProperty, null);
        await Assert.That(line.StartPoint).IsEqualTo(Start);
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(AnimatedStart);
    }

    /// <summary>The primitive path context copies transform base values, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopiesTransformBaseValuesWithoutClocks()
    {
        TranslateTransform transform = new(BaseTranslation, 0);
        AnimationClock clock = new DoubleAnimation { From = AnimatedTranslation, To = AnimatedTranslation }.CreateClock();
        transform.ApplyAnimationClock(TranslateTransform.XProperty, clock);
        clock.Controller!.Begin();
        clock.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        LineGeometry line = new(Start, End, transform);
        PathGeometry path = PathGeometry.CreateFromGeometry(line);
        await Assert.That(transform.Value.OffsetX).IsEqualTo(AnimatedTranslation);
        await Assert.That(path.Transform!.Value.OffsetX).IsEqualTo(BaseTranslation);
        await Assert.That(path.Transform.HasAnimatedProperties).IsFalse();
        transform.ApplyAnimationClock(TranslateTransform.XProperty, null);
    }

    /// <summary>Degenerate lines remain explicit open figures and null input remains null.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreservesDegenerateLineAndNullBehavior()
    {
        PathGeometry path = PathGeometry.CreateFromGeometry(new LineGeometry(Start, Start));
        await Assert.That(path.IsEmpty()).IsFalse();
        await Assert.That(path.Figures[0].IsClosed).IsFalse();
        await Assert.That(((LineSegment)path.Figures[0].Segments[0]).Point).IsEqualTo(Start);
        await Assert.That(PathGeometry.CreateFromGeometry(null!)).IsNull();
    }
}
