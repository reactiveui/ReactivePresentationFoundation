// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies scRGB key frame interpolation and resource ownership.</summary>
public sealed class ColorKeyFrameTests
{
    /// <summary>The normalized midpoint.</summary>
    private const double Half = .5;

    /// <summary>An unbounded target channel.</summary>
    private const float Target = 4;

    /// <summary>The linear halfway channel.</summary>
    private const float Middle = 2;

    /// <summary>The origin across all channels.</summary>
    private static readonly Color Origin = Color.FromScRgb(0, 0, 0, 0);

    /// <summary>The target across all channels.</summary>
    private static readonly Color Destination = Color.FromScRgb(Target, Target, Target, Target);

    /// <summary>Every interpolator retains alpha and the three unbounded scRGB channels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InterpolationUsesScRgbChannels()
    {
        LinearColorKeyFrame linear = new(Destination);
        await Equal(linear.InterpolateValue(Origin, Half), Middle);
        await Equal(new SplineColorKeyFrame(Destination).InterpolateValue(Origin, Half), Middle);
        EasingColorKeyFrame easing = new(Destination, KeyTime.Uniform, new QuadraticEase { EasingMode = EasingMode.EaseIn });
        await Equal(easing.InterpolateValue(Origin, Half), 1);
        DiscreteColorKeyFrame discrete = new(Destination);
        await Assert.That(discrete.InterpolateValue(Origin, Half)).IsEqualTo(Origin);
        await Assert.That(discrete.InterpolateValue(Origin, 1)).IsEqualTo(Destination);
        IKeyFrame untyped = linear;
        await Assert.That((Color)untyped.Value).IsEqualTo(Destination);
        await Assert.That(() => linear.InterpolateValue(Origin, -1)).Throws<ArgumentOutOfRangeException>();
        linear.Value = Color.FromScRgb(float.NaN, float.PositiveInfinity, float.NegativeInfinity, -1);
        await Assert.That(float.IsNaN(linear.InterpolateValue(Origin, Half).ScA)).IsTrue();
        await Assert.That(float.IsPositiveInfinity(linear.Value.ScR)).IsTrue();
    }

    /// <summary>The default spline is shared and frozen while assigned mutable splines are copied.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SplineDefaultAndNullContracts()
    {
        SplineColorKeyFrame first = new();
        SplineColorKeyFrame second = new();
        await Assert.That(ReferenceEquals(first.KeySpline, second.KeySpline)).IsTrue();
        await Assert.That(first.KeySpline.IsFrozen).IsTrue();
        await Assert.That(() => first.KeySpline = null!).Throws<ArgumentNullException>();
        first.SetValue(SplineColorKeyFrame.KeySplineProperty, null);
        await Assert.That(first.KeySpline).IsNull();
        first.KeySpline = new();
        var clone = (SplineColorKeyFrame)first.Clone();
        await Assert.That(ReferenceEquals(first.KeySpline, clone.KeySpline)).IsFalse();
        first.Freeze();
        await Assert.That(first.KeySpline.IsFrozen).IsTrue();
    }

    /// <summary>Collections own their children and retain nongeneric list contracts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionOwnershipAndCopies()
    {
        ColorKeyFrameCollection frames = new();
        LinearColorKeyFrame frame = new(Destination);
        _ = frames.Add(frame);
        var changes = 0;
        frames.Changed += (_, _) => changes++;
        frame.Value = Origin;
        await Assert.That(changes).IsGreaterThan(0);
        var clone = frames.Clone();
        await Assert.That(ReferenceEquals(frame, clone[0])).IsFalse();
        await Assert.That(clone[0].Value).IsEqualTo(Origin);
        frames.Clear();
        var before = changes;
        frame.Value = Destination;
        await Assert.That(changes).IsEqualTo(before);
        IList untyped = clone;
        await Assert.That(() => untyped.Add(Origin)).Throws<ArgumentException>();
        var frozen = (ColorKeyFrameCollection)clone.GetAsFrozen();
        await Assert.That(frozen[0].IsFrozen).IsTrue();
        await Assert.That(ColorKeyFrameCollection.Empty.IsFrozen).IsTrue();
        await Assert.That(Array.Exists(typeof(ColorKeyFrameCollection).GetInterfaces(), static type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IList<>))).IsFalse();
    }

    /// <summary>Checks each channel independently.</summary>
    /// <param name="actual">The interpolated color.</param>
    /// <param name="channel">The expected channel value.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task Equal(Color actual, float channel)
    {
        await Assert.That(actual.ScA).IsEqualTo(channel);
        await Assert.That(actual.ScR).IsEqualTo(channel);
        await Assert.That(actual.ScG).IsEqualTo(channel);
        await Assert.That(actual.ScB).IsEqualTo(channel);
    }
}
