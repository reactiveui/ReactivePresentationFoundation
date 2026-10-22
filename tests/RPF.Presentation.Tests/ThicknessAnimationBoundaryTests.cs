// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks Thickness endpoint validity and boundary dispatch.</summary>
public sealed class ThicknessAnimationBoundaryTests
{
    /// <summary>The interpolation midpoint.</summary>
    private const double Half = 0.5;

    /// <summary>The upper side value.</summary>
    private const int Upper = 8;

    /// <summary>The interpolated side value.</summary>
    private const int Middle = 4;

    /// <summary>The number of repeated iterations.</summary>
    private const double Repeats = 2;

    /// <summary>All four sides interpolate and accumulate at deterministic clock positions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoreClockAndCumulativeSides()
    {
        ThicknessAnimation animation = new(new(0), new(Upper), TimeSpan.FromSeconds(Upper))
        {
            IsCumulative = true,
            RepeatBehavior = new(Repeats),
        };
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(Middle), TimeSeekOrigin.BeginTime);
            await Assert.That(animation.GetCurrentValue(new(0), new(0), clock)).IsEqualTo(new(Middle));
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(Upper + Middle), TimeSeekOrigin.BeginTime);
            await Assert.That(animation.GetCurrentValue(new(0), new(0), clock)).IsEqualTo(new(Upper + Middle));
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }

    /// <summary>WPF accepts mixed finite sides but rejects entirely nonfinite endpoints.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MixedFiniteEndpointValidity()
    {
        Thickness mixed = new(0, double.NaN, double.PositiveInfinity, double.NegativeInfinity);
        ThicknessAnimation animation = new() { From = mixed };
        await Assert.That(animation.From!.Value.Left).IsEqualTo(0D);
        await Assert.That(double.IsNaN(animation.From.Value.Top)).IsTrue();
        await Assert.That(() => animation.To = new(double.NaN)).Throws<ArgumentException>();
        animation.To = new(Upper);
        await Assert.That(animation.To.Value.Bottom).IsEqualTo((double)Upper);
    }

    /// <summary>Exact boundaries retain the original struct instead of calculating a nonfinite blend.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinearEndpointsAndFourSides()
    {
        LinearThicknessKeyFrame frame = new(new(Upper));
        var middle = frame.InterpolateValue(new(0), Half);
        await Assert.That(middle).IsEqualTo(new(Middle));
        var origin = new Thickness(double.PositiveInfinity);
        await Assert.That(frame.InterpolateValue(origin, 0)).IsEqualTo(origin);
        await Assert.That(frame.InterpolateValue(origin, 1)).IsEqualTo(frame.Value);
        SplineThicknessKeyFrame spline = new(new(Upper));
        await Assert.That(spline.KeySpline.IsFrozen).IsTrue();
        await Assert.That(() => spline.KeySpline = null!).Throws<ArgumentNullException>();
    }

    /// <summary>Frozen copies share frozen resources while mutable copies remain independent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionCopyModes()
    {
        LinearThicknessKeyFrame frame = new(new(Upper));
        ThicknessKeyFrameCollection frames = new();
        _ = frames.Add(frame);
        var copy = frames.Clone();
        frame.Value = new(0);
        await Assert.That(copy[0].Value).IsEqualTo(new(Upper));
        frames.Freeze();
        var frozen = (ThicknessKeyFrameCollection)frames.GetAsFrozen();
        await Assert.That(ReferenceEquals(frozen[0], frame)).IsTrue();
        await Assert.That(frozen.IsFrozen).IsTrue();
    }
}
