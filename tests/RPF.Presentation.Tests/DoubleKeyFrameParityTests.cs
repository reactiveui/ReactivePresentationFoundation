// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies double key frame interpolation and Freezable resource ownership.</summary>
public sealed class DoubleKeyFrameParityTests
{
    /// <summary>Defines the target value used to distinguish interpolation curves.</summary>
    private const double Target = 16D;

    /// <summary>Defines the starting value.</summary>
    private const double Start = 4D;

    /// <summary>Defines quarter progress.</summary>
    private const double Quarter = .25D;

    /// <summary>Even discrete short-circuit interpolation verifies mutable resource affinity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InterpolationRespectsDispatcherAffinity()
    {
        var mutable = new DiscreteDoubleKeyFrame(Target);
        var frozen = (DiscreteDoubleKeyFrame)mutable.GetAsFrozen();
        var result = await Task.Factory.StartNew(
            static state =>
            {
                var (workerMutable, workerFrozen) = ((DiscreteDoubleKeyFrame Mutable, DiscreteDoubleKeyFrame Frozen))state!;
                var rejected = false;
                try
                {
                    _ = workerMutable.InterpolateValue(Start, Quarter);
                }
                catch (InvalidOperationException)
                {
                    rejected = true;
                }

                return (Rejected: rejected, Value: workerFrozen.InterpolateValue(Start, Quarter));
            },
            (mutable, frozen),
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);
        await Assert.That(result.Rejected).IsTrue();
        await Assert.That(result.Value).IsEqualTo(Start);
    }

    /// <summary>Spline CLR assignment rejects null without adding a dependency-property validator.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SplineNullContractsMatchAssignmentRoute()
    {
        var frame = new SplineDoubleKeyFrame();
        await Assert.That(() => frame.KeySpline = null!).Throws<ArgumentNullException>();
        await Assert.That(static () => new SplineDoubleKeyFrame(Target, KeyTime.Uniform, null!)).Throws<ArgumentNullException>();
        frame.SetValue(SplineDoubleKeyFrame.KeySplineProperty, null);
        await Assert.That(frame.KeySpline).IsNull();
        frame.ClearValue(SplineDoubleKeyFrame.KeySplineProperty);
        await Assert.That(frame.KeySpline.IsFrozen).IsTrue();
    }

    /// <summary>Checks constructor defaults, dependency properties, and untyped value access.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsAndConstructorsExposeKeyFrameProperties()
    {
        DoubleKeyFrame[] defaults = [new DiscreteDoubleKeyFrame(), new LinearDoubleKeyFrame(), new SplineDoubleKeyFrame(), new EasingDoubleKeyFrame()];
        var time = KeyTime.FromPercent(Quarter);
        DoubleKeyFrame[] initialized =
        [
            new DiscreteDoubleKeyFrame(Target, time),
            new LinearDoubleKeyFrame(Target, time),
            new SplineDoubleKeyFrame(Target, time),
            new EasingDoubleKeyFrame(Target, time),
        ];
        DoubleKeyFrame[] valued = [new DiscreteDoubleKeyFrame(Target), new LinearDoubleKeyFrame(Target), new SplineDoubleKeyFrame(Target), new EasingDoubleKeyFrame(Target)];
        for (var index = 0; index < defaults.Length; index++)
        {
            await Assert.That(defaults[index].Value).IsEqualTo(0D);
            await Assert.That(defaults[index].KeyTime).IsEqualTo(KeyTime.Uniform);
            await Assert.That(initialized[index].Value).IsEqualTo(Target);
            await Assert.That(initialized[index].KeyTime).IsEqualTo(time);
            await Assert.That(valued[index].Value).IsEqualTo(Target);
            await Assert.That(valued[index].KeyTime).IsEqualTo(KeyTime.Uniform);
            IKeyFrame untyped = defaults[index];
            untyped.Value = Target;
            untyped.KeyTime = time;
            await Assert.That(defaults[index].GetValue(DoubleKeyFrame.ValueProperty)).IsEqualTo((object)Target);
            await Assert.That(defaults[index].GetValue(DoubleKeyFrame.KeyTimeProperty)).IsEqualTo((object)time);
            await Assert.That(() => untyped.Value = "invalid").Throws<InvalidCastException>();
        }
    }

    /// <summary>Checks each interpolation curve against an independently calculated result.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurvesInterpolateAndPreserveEndpoints()
    {
        var spline = new KeySpline(0D, 0D, 1D, 0D);
        var easing = new QuadraticEase { EasingMode = EasingMode.EaseIn };
        DoubleKeyFrame[] frames =
        [
            new DiscreteDoubleKeyFrame(Target),
            new LinearDoubleKeyFrame(Target),
            new SplineDoubleKeyFrame(Target, KeyTime.Uniform, spline),
            new EasingDoubleKeyFrame(Target, KeyTime.Uniform, easing),
        ];
        double[] expected = [Start, Start + ((Target - Start) * Quarter), Start + ((Target - Start) * spline.GetSplineProgress(Quarter)), Start + ((Target - Start) * Quarter * Quarter)];
        for (var index = 0; index < frames.Length; index++)
        {
            await Assert.That(frames[index].InterpolateValue(Start, 0D)).IsEqualTo(Start);
            await Assert.That(frames[index].InterpolateValue(Start, 1D)).IsEqualTo(Target);
            await Assert.That(frames[index].InterpolateValue(Start, Quarter)).IsEqualTo(expected[index]);
            await Assert.That(() => frames[index].InterpolateValue(Start, -Quarter)).Throws<ArgumentOutOfRangeException>();
            await Assert.That(() => frames[index].InterpolateValue(Start, 1D + Quarter)).Throws<ArgumentOutOfRangeException>();
            await Assert.That(() => frames[index].InterpolateValue(Start, double.PositiveInfinity)).Throws<ArgumentOutOfRangeException>();
        }

        var linearEasing = new EasingDoubleKeyFrame(Target);
        await Assert.That(linearEasing.EasingFunction).IsNull();
        await Assert.That(linearEasing.InterpolateValue(Start, Quarter)).IsEqualTo(Start + ((Target - Start) * Quarter));
    }

    /// <summary>Checks spline defaults and nested Freezable copy and freeze behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurvesHaveSharedFrozenDefaultsAndDeepClones()
    {
        var first = new SplineDoubleKeyFrame(Target);
        var second = new SplineDoubleKeyFrame(Target);
        await Assert.That(first.KeySpline).IsSameReferenceAs(second.KeySpline);
        await Assert.That(first.KeySpline.IsFrozen).IsTrue();
        first.KeySpline = new();
        first.KeySpline.ControlPoint1 = new(Quarter, 0D);
        await Assert.That(second.KeySpline.ControlPoint1).IsEqualTo(new(0D, 0D));
        var clone = (SplineDoubleKeyFrame)first.Clone();
        await Assert.That(ReferenceEquals(first.KeySpline, clone.KeySpline)).IsFalse();
        clone.KeySpline.ControlPoint1 = new(1D, 1D);
        await Assert.That(first.KeySpline.ControlPoint1).IsEqualTo(new(Quarter, 0D));
        first.Freeze();
        await Assert.That(first.KeySpline.IsFrozen).IsTrue();
        await Assert.That(() => first.Value = Start).Throws<InvalidOperationException>();
        var eased = new EasingDoubleKeyFrame(Target, KeyTime.Uniform, new PowerEase { Power = Target });
        var easedClone = (EasingDoubleKeyFrame)eased.CloneCurrentValue();
        await Assert.That(ReferenceEquals(eased.EasingFunction, easedClone.EasingFunction)).IsFalse();
        eased.Freeze();
        await Assert.That(((PowerEase)eased.EasingFunction!).IsFrozen).IsTrue();
    }

    /// <summary>Checks collection mutation, child notifications, and enumerator invalidation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionOwnsChildrenAndValidatesUntypedMutations()
    {
        var collection = new DoubleKeyFrameCollection();
        IList list = collection;
        var frame = new LinearDoubleKeyFrame(Target);
        var changes = 0;
        collection.Changed += (_, _) => changes++;
        await Assert.That(collection.Add(frame)).IsEqualTo(0);
        var before = changes;
        frame.Value = Start;
        await Assert.That(changes > before).IsTrue();
        await Assert.That(collection.Contains(frame)).IsTrue();
        await Assert.That(collection.IndexOf(frame)).IsEqualTo(0);
        var enumerator = collection.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        collection.Insert(0, new DiscreteDoubleKeyFrame());
        await Assert.That(() => enumerator.MoveNext()).Throws<InvalidOperationException>();
        await Assert.That(() => list.Add("invalid")).Throws<ArgumentException>();
        await Assert.That(() => collection.Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => collection.Insert(-1, frame)).Throws<ArgumentOutOfRangeException>();
        var replacement = new SplineDoubleKeyFrame();
        collection[1] = replacement;
        before = changes;
        frame.Value = Target;
        await Assert.That(changes).IsEqualTo(before);
        DoubleKeyFrame[] copy = new DoubleKeyFrame[collection.Count];
        collection.CopyTo(copy, 0);
        await Assert.That(ReferenceEquals(copy[1], replacement)).IsTrue();
        object[] untypedCopy = new object[collection.Count];
        ((ICollection)collection).CopyTo(untypedCopy, 0);
        await Assert.That(ReferenceEquals(untypedCopy[1], replacement)).IsTrue();
        collection.Remove(replacement);
        collection.RemoveAt(0);
        await Assert.That(collection.Count).IsEqualTo(0);
        _ = collection.Add(frame);
        collection.Clear();
        before = changes;
        frame.Value = Start;
        await Assert.That(changes).IsEqualTo(before);
    }

    /// <summary>Checks independent child cloning for each collection copy mode and frozen mutation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionCopyModesAndEmptyFreezeTheOwnedGraph()
    {
        var source = new DoubleKeyFrameCollection { new SplineDoubleKeyFrame(Target) { KeySpline = new() } };
        DoubleKeyFrameCollection[] copies =
        [
            source.Clone(),
            (DoubleKeyFrameCollection)source.CloneCurrentValue(),
            (DoubleKeyFrameCollection)source.GetAsFrozen(),
            (DoubleKeyFrameCollection)source.GetCurrentValueAsFrozen(),
        ];
        for (var index = 0; index < copies.Length; index++)
        {
            await Assert.That(ReferenceEquals(source[0], copies[index][0])).IsFalse();
            await Assert.That(ReferenceEquals(((SplineDoubleKeyFrame)source[0]).KeySpline, ((SplineDoubleKeyFrame)copies[index][0]).KeySpline)).IsFalse();
            await Assert.That(copies[index][0].Value).IsEqualTo(Target);
        }

        copies[0][0].Value = Start;
        await Assert.That(source[0].Value).IsEqualTo(Target);
        await Assert.That(copies[0].IsFrozen).IsFalse();
        await Assert.That(copies[2][0].IsFrozen).IsTrue();
        await Assert.That(copies[3][0].IsFrozen).IsTrue();
        source.Freeze();
        await Assert.That(source[0].IsFrozen).IsTrue();
        await Assert.That(source.IsReadOnly).IsTrue();
        await Assert.That(source.IsFixedSize).IsTrue();
        await Assert.That(() => source.Clear()).Throws<InvalidOperationException>();
        await Assert.That(() => source[0].Value = Start).Throws<InvalidOperationException>();
        await Assert.That(DoubleKeyFrameCollection.Empty.Count).IsEqualTo(0);
        await Assert.That(DoubleKeyFrameCollection.Empty.IsFrozen).IsTrue();
        await Assert.That(static () => DoubleKeyFrameCollection.Empty.Add(new LinearDoubleKeyFrame())).Throws<InvalidOperationException>();
        await Assert.That(Array.Exists(typeof(DoubleKeyFrameCollection).GetInterfaces(), static type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IList<>))).IsFalse();
    }
}
