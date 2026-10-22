// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies matrix key frame defaults, graph ownership and discrete timing.</summary>
public sealed class MatrixKeyFrameTests
{
    /// <summary>The normalized midpoint.</summary>
    private const double Half = .5;

    /// <summary>The timeline duration.</summary>
    private const int EndSeconds = 4;

    /// <summary>The intermediate transition.</summary>
    private const int MiddleSeconds = 2;

    /// <summary>The translated target coordinate.</summary>
    private const double TargetOffset = 12;

    /// <summary>The alternative translated coordinate.</summary>
    private const double OtherOffset = 24;

    /// <summary>Gets the origin matrix.</summary>
    private static Matrix Origin => Matrix.Identity;

    /// <summary>Gets the target matrix.</summary>
    private static Matrix Target => new(1, 0, 0, 1, TargetOffset, 0);

    /// <summary>Gets another target matrix.</summary>
    private static Matrix Other => new(1, 0, 0, 1, OtherOffset, 0);

    /// <summary>Matrix metadata defaults to identity and discrete interpolation preserves values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsAndInterpolation()
    {
        DiscreteMatrixKeyFrame empty = new();
        await Assert.That(empty.Value).IsEqualTo(Matrix.Identity);
        await Assert.That(empty.KeyTime).IsEqualTo(KeyTime.Uniform);
        DiscreteMatrixKeyFrame frame = new(Target);
        await Assert.That(frame.InterpolateValue(Origin, Half)).IsEqualTo(Origin);
        await Assert.That(frame.InterpolateValue(Origin, 1)).IsEqualTo(Target);
        IKeyFrame untyped = frame;
        untyped.Value = Other;
        await Assert.That(frame.Value).IsEqualTo(Other);
        await Assert.That(() => frame.InterpolateValue(Origin, -Half)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => frame.InterpolateValue(Origin, 1 + Half)).Throws<ArgumentOutOfRangeException>();
        MatrixAnimationUsingKeyFrames animation = new();
        await Assert.That(animation.TargetPropertyType).IsEqualTo(typeof(Matrix));
        await Assert.That(Evaluate(animation, 0)).IsEqualTo(Target);
    }

    /// <summary>Nongeneric collection operations retain Freezable ownership and isolated copies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionAndGraphCopies()
    {
        MatrixKeyFrameCollection frames = new();
        DiscreteMatrixKeyFrame frame = new(Target);
        IList list = frames;
        _ = list.Add(frame);
        await Assert.That(list.Contains(frame)).IsTrue();
        await Assert.That(list.IndexOf(frame)).IsEqualTo(0);
        await Assert.That(list.Contains(new())).IsFalse();
        MatrixKeyFrame[] copied = new MatrixKeyFrame[1];
        frames.CopyTo(copied, 0);
        await Assert.That(ReferenceEquals(frame, copied[0])).IsTrue();
        var clone = frames.Clone();
        frame.Value = Other;
        await Assert.That(clone[0].Value).IsEqualTo(Target);
        await Assert.That(ReferenceEquals(frame, clone[0])).IsFalse();
        frames.Freeze();
        await Assert.That(frame.IsFrozen).IsTrue();
        await Assert.That(list.IsReadOnly).IsTrue();
        await Assert.That(MatrixKeyFrameCollection.Empty.IsFrozen).IsTrue();
        await Assert.That(((MatrixKeyFrameCollection)clone.GetAsFrozen())[0].IsFrozen).IsTrue();
    }

    /// <summary>Equal matrices contribute no paced distance and copies preserve the owned graph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PacedTimelineAndCopies()
    {
        MatrixAnimationUsingKeyFrames animation = new() { Duration = TimeSpan.FromSeconds(EndSeconds) };
        _ = animation.KeyFrames.Add(new DiscreteMatrixKeyFrame(Origin, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new DiscreteMatrixKeyFrame(Origin, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new DiscreteMatrixKeyFrame(Target, KeyTime.Paced));
        _ = animation.KeyFrames.Add(new DiscreteMatrixKeyFrame(Origin, KeyTime.Paced));
        await Assert.That(Evaluate(animation, 0)).IsEqualTo(Origin);
        await Assert.That(Evaluate(animation, 1)).IsEqualTo(Origin);
        await Assert.That(Evaluate(animation, MiddleSeconds)).IsEqualTo(Target);
        await Assert.That(Evaluate(animation, EndSeconds)).IsEqualTo(Origin);
        var clone = animation.Clone();
        var currentClone = animation.CloneCurrentValue();
        animation.KeyFrames.Clear();
        await Assert.That(Evaluate(clone, MiddleSeconds)).IsEqualTo(Target);
        await Assert.That(Evaluate(currentClone, MiddleSeconds)).IsEqualTo(Target);
        clone.Freeze();
        await Assert.That(clone.KeyFrames.IsFrozen).IsTrue();
        await Assert.That(((MatrixAnimationUsingKeyFrames)currentClone.GetCurrentValueAsFrozen()).KeyFrames[0].IsFrozen).IsTrue();
    }

    /// <summary>Duplicate boundaries select the final frame, graph mutations invalidate timing and markup rejects text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundariesMutationAndMarkup()
    {
        MatrixAnimationUsingKeyFrames animation = new() { Duration = TimeSpan.FromSeconds(EndSeconds) };
        KeyTime boundary = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(MiddleSeconds));
        DiscreteMatrixKeyFrame first = new(Target, boundary);
        DiscreteMatrixKeyFrame last = new(Other, boundary);
        IAddChild markup = animation;
        await Assert.That(() => markup.AddText(" \t\r\n")).Throws<InvalidOperationException>();
        markup.AddChild(first);
        markup.AddChild(last);
        await Assert.That(animation.ShouldSerializeKeyFrames()).IsTrue();
        await Assert.That(Evaluate(animation, MiddleSeconds - Half)).IsEqualTo(Origin);
        await Assert.That(Evaluate(animation, MiddleSeconds)).IsEqualTo(Other);
        last.KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(EndSeconds));
        await Assert.That(Evaluate(animation, MiddleSeconds)).IsEqualTo(Target);
        await Assert.That(() => markup.AddText("text")).Throws<InvalidOperationException>();
        await Assert.That(() => markup.AddChild(new())).Throws<ArgumentException>();
    }

    /// <summary>Samples a paused timeline without elapsed wall time.</summary>
    /// <param name="animation">The description to sample.</param>
    /// <param name="seconds">The local time.</param>
    /// <returns>The current value.</returns>
    private static Matrix Evaluate(MatrixAnimationUsingKeyFrames animation, double seconds)
    {
        var clock = animation.CreateClock();
        try
        {
            clock.Controller!.Pause();
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(seconds), TimeSeekOrigin.BeginTime);
            return ((MatrixAnimationBase)clock.Timeline).GetCurrentValue(Origin, Target, clock);
        }
        finally
        {
            clock.Controller!.Remove();
        }
    }
}
