// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks rectangle interpolation, validation, graph ownership, and markup.</summary>
public sealed class RectAnimationParityTests
{
    /// <summary>The duration in seconds.</summary>
    private const int DurationSeconds = 2;

    /// <summary>The smaller coordinate and extent.</summary>
    private const double Start = 2;

    /// <summary>The larger coordinate and extent.</summary>
    private const double End = 6;

    /// <summary>The midpoint progress.</summary>
    private const double Halfway = 0.5;

    /// <summary>The midpoint coordinate and extent.</summary>
    private const double Middle = 4;

    /// <summary>Linear interpolation includes location and size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InterpolationIncludesEveryComponent()
    {
        LinearRectKeyFrame frame = new(Box(End));
        await Assert.That(frame.InterpolateValue(Box(Start), Halfway)).IsEqualTo(Box(Middle));
        RectAnimation animation = new(Box(Start), Box(End), TimeSpan.FromSeconds(DurationSeconds));
        await Assert.That(Evaluate(animation)).IsEqualTo(Box(Middle));
        await Assert.That(animation.TargetPropertyType).IsEqualTo(typeof(Rect));
    }

    /// <summary>Explicit endpoints reject empty and nonfinite rectangles.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidEndpointsAndUnusedDefaults()
    {
        RectAnimation animation = new(Box(Start), Box(End), TimeSpan.FromSeconds(DurationSeconds));
        await Assert.That(() => animation.From = Rect.Empty).Throws<ArgumentException>();
        await Assert.That(() => animation.To = new Rect(0, 0, double.PositiveInfinity, End)).Throws<ArgumentException>();
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(1), TimeSeekOrigin.BeginTime);
            await Assert.That(animation.GetCurrentValue(Rect.Empty, Rect.Empty, clock)).IsEqualTo(Box(Middle));
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }

    /// <summary>Repeating a shrinking rectangle retains WPF size subtraction constraints.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShrinkingCumulativeSizesThrow()
    {
        RectAnimation animation = new(Box(End), Box(Start), TimeSpan.FromSeconds(DurationSeconds))
        {
            IsCumulative = true,
            RepeatBehavior = new(DurationSeconds),
        };
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(DurationSeconds + 1), TimeSeekOrigin.BeginTime);
            await Assert.That(() => animation.GetCurrentValue(default(Rect), default(Rect), clock)).Throws<ArgumentException>();
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }

    /// <summary>Collection cloning copies children and freezing freezes the owned graph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionGraphAndDuplicateBoundaries()
    {
        RectAnimationUsingKeyFrames animation = new() { Duration = TimeSpan.FromSeconds(DurationSeconds) };
        _ = animation.KeyFrames.Add(new LinearRectKeyFrame(Box(Start), KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1))));
        _ = animation.KeyFrames.Add(new DiscreteRectKeyFrame(Box(End), KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1))));
        var copy = animation.Clone();
        copy.KeyFrames[0].Value = Box(Middle);
        await Assert.That(animation.KeyFrames[0].Value).IsEqualTo(Box(Start));
        await Assert.That(Evaluate(animation)).IsEqualTo(Box(End));
        animation.Freeze();
        await Assert.That(animation.KeyFrames.IsFrozen).IsTrue();
        await Assert.That(animation.KeyFrames[0].IsFrozen).IsTrue();
        await Assert.That(animation.KeyFrames is IList).IsTrue();
    }

    /// <summary>Markup rejects whitespace and guards null before virtual dispatch.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkupValidationAndFrozenMutation()
    {
        RectAnimationUsingKeyFrames animation = new();
        var markup = (IAddChild)animation;
        await Assert.That(() => markup.AddText(" ")).Throws<InvalidOperationException>();
        await Assert.That(() => markup.AddText(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => markup.AddChild(null!)).Throws<ArgumentNullException>();
        animation.Freeze();
        await Assert.That(() => markup.AddChild(new LinearRectKeyFrame())).Throws<InvalidOperationException>();
    }

    /// <summary>Creates an equal-component rectangle.</summary>
    /// <param name="value">The coordinate and extent.</param>
    /// <returns>The rectangle.</returns>
    private static Rect Box(double value) => new(value, value, value, value);

    /// <summary>Samples an animation halfway through its forward duration.</summary>
    /// <param name="animation">The animation.</param>
    /// <returns>The current rectangle.</returns>
    private static Rect Evaluate(RectAnimationBase animation)
    {
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(1), TimeSeekOrigin.BeginTime);
            return animation.GetCurrentValue(default(Rect), default(Rect), clock);
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }
}
