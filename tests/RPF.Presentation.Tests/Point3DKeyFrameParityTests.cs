// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Verifies point key frame interpolation and Freezable resource ownership.</summary>
public sealed class Point3DKeyFrameParityTests
{
    /// <summary>Defines quarter progress.</summary>
    private const double Quarter = .25D;

    /// <summary>Defines the initial progress.</summary>
    private const double Zero = 0D;

    /// <summary>Defines the final progress.</summary>
    private const double One = 1D;

    /// <summary>Defines the target horizontal coordinate.</summary>
    private const double TargetX = 16D;

    /// <summary>Defines the target vertical coordinate.</summary>
    private const double TargetY = -8D;

    /// <summary>Defines the starting horizontal coordinate.</summary>
    private const double StartX = 4D;

    /// <summary>Defines the starting vertical coordinate.</summary>
    private const double StartY = 12D;

    /// <summary>Defines the independent depth destination.</summary>
    private const double TargetZ = 28D;

    /// <summary>Defines the independent starting depth.</summary>
    private const double StartZ = -20D;

    /// <summary>Defines the target point.</summary>
    private static readonly Point3D Target = new(TargetX, TargetY, TargetZ);

    /// <summary>Defines the starting point.</summary>
    private static readonly Point3D Start = new(StartX, StartY, StartZ);

    /// <summary>Even discrete short-circuit interpolation verifies mutable resource affinity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InterpolationRespectsDispatcherAffinity()
    {
        var mutable = new DiscretePoint3DKeyFrame(Target);
        var frozen = (DiscretePoint3DKeyFrame)mutable.GetAsFrozen();
        var result = await Task.Factory.StartNew(
            static state =>
            {
                var (workerMutable, workerFrozen) = ((DiscretePoint3DKeyFrame Mutable, DiscretePoint3DKeyFrame Frozen))state!;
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
        var frame = new SplinePoint3DKeyFrame();
        await Assert.That(() => frame.KeySpline = null!).Throws<ArgumentNullException>();
        await Assert.That(static () => new SplinePoint3DKeyFrame(Target, KeyTime.Uniform, null!)).Throws<ArgumentNullException>();
        frame.SetValue(SplinePoint3DKeyFrame.KeySplineProperty, null);
        await Assert.That(frame.KeySpline).IsNull();
        frame.ClearValue(SplinePoint3DKeyFrame.KeySplineProperty);
        await Assert.That(frame.KeySpline.IsFrozen).IsTrue();
    }

    /// <summary>Checks constructor defaults, dependency properties, and untyped value access.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsAndConstructorsExposeKeyFrameProperties()
    {
        await Assert.That(Point3DKeyFrame.ValueProperty.PropertyType).IsEqualTo(typeof(Point3D));
        await Assert.That(Point3DKeyFrame.ValueProperty.OwnerType).IsEqualTo(typeof(Point3DKeyFrame));
        await Assert.That(Point3DKeyFrame.KeyTimeProperty.PropertyType).IsEqualTo(typeof(KeyTime));
        Point3DKeyFrame[] defaults = [new DiscretePoint3DKeyFrame(), new LinearPoint3DKeyFrame(), new SplinePoint3DKeyFrame(), new EasingPoint3DKeyFrame()];
        var time = KeyTime.FromPercent(Quarter);
        Point3DKeyFrame[] initialized =
        [
            new DiscretePoint3DKeyFrame(Target, time),
            new LinearPoint3DKeyFrame(Target, time),
            new SplinePoint3DKeyFrame(Target, time),
            new EasingPoint3DKeyFrame(Target, time),
        ];
        Point3DKeyFrame[] valued = [new DiscretePoint3DKeyFrame(Target), new LinearPoint3DKeyFrame(Target), new SplinePoint3DKeyFrame(Target), new EasingPoint3DKeyFrame(Target)];
        for (var index = 0; index < defaults.Length; index++)
        {
            await Assert.That(defaults[index].Value).IsEqualTo(default(Point3D));
            await Assert.That(defaults[index].KeyTime).IsEqualTo(KeyTime.Uniform);
            await Assert.That(initialized[index].Value).IsEqualTo(Target);
            await Assert.That(initialized[index].KeyTime).IsEqualTo(time);
            await Assert.That(valued[index].Value).IsEqualTo(Target);
            await Assert.That(valued[index].KeyTime).IsEqualTo(KeyTime.Uniform);
            IKeyFrame untyped = defaults[index];
            untyped.Value = Target;
            untyped.KeyTime = time;
            await Assert.That(defaults[index].GetValue(Point3DKeyFrame.ValueProperty)).IsEqualTo((object)Target);
            await Assert.That(defaults[index].GetValue(Point3DKeyFrame.KeyTimeProperty)).IsEqualTo((object)time);
            await Assert.That(() => untyped.Value = "invalid").Throws<InvalidCastException>();
        }
    }

    /// <summary>Checks each interpolation curve against an independently calculated result.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurvesInterpolateAndPreserveEndpoints()
    {
        var spline = new KeySpline(Zero, Zero, One, Zero);
        var easing = new QuadraticEase { EasingMode = EasingMode.EaseIn };
        Point3DKeyFrame[] frames =
        [
            new DiscretePoint3DKeyFrame(Target),
            new LinearPoint3DKeyFrame(Target),
            new SplinePoint3DKeyFrame(Target, KeyTime.Uniform, spline),
            new EasingPoint3DKeyFrame(Target, KeyTime.Uniform, easing),
        ];
        Point3D[] expected = [Start, Expected(Quarter), Expected(spline.GetSplineProgress(Quarter)), Expected(Quarter * Quarter)];
        for (var index = 0; index < frames.Length; index++)
        {
            await Assert.That(frames[index].InterpolateValue(Start, Zero)).IsEqualTo(Start);
            await Assert.That(frames[index].InterpolateValue(Start, One)).IsEqualTo(Target);
            await Assert.That(frames[index].InterpolateValue(Start, Quarter)).IsEqualTo(expected[index]);
            await Assert.That(() => frames[index].InterpolateValue(Start, -Quarter)).Throws<ArgumentOutOfRangeException>();
            await Assert.That(() => frames[index].InterpolateValue(Start, One + Quarter)).Throws<ArgumentOutOfRangeException>();
            await Assert.That(() => frames[index].InterpolateValue(Start, double.PositiveInfinity)).Throws<ArgumentOutOfRangeException>();
        }

        var linearEasing = new EasingPoint3DKeyFrame(Target);
        await Assert.That(linearEasing.EasingFunction).IsNull();
        await Assert.That(linearEasing.InterpolateValue(Start, Quarter)).IsEqualTo(Expected(Quarter));
    }

    /// <summary>Checks spline defaults and nested Freezable copy and freeze behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurvesHaveSharedFrozenDefaultsAndDeepClones()
    {
        var first = new SplinePoint3DKeyFrame(Target);
        var second = new SplinePoint3DKeyFrame(Target);
        await Assert.That(first.KeySpline).IsSameReferenceAs(second.KeySpline);
        await Assert.That(first.KeySpline.IsFrozen).IsTrue();
        first.KeySpline = new();
        first.KeySpline.ControlPoint1 = new(Quarter, Zero);
        await Assert.That(second.KeySpline.ControlPoint1).IsEqualTo(new(Zero, Zero));
        var clone = (SplinePoint3DKeyFrame)first.Clone();
        await Assert.That(ReferenceEquals(first.KeySpline, clone.KeySpline)).IsFalse();
        clone.KeySpline.ControlPoint1 = new(One, One);
        await Assert.That(first.KeySpline.ControlPoint1).IsEqualTo(new(Quarter, Zero));
        first.Freeze();
        await Assert.That(first.KeySpline.IsFrozen).IsTrue();
        await Assert.That(() => first.Value = Start).Throws<InvalidOperationException>();
        var eased = new EasingPoint3DKeyFrame(Target, KeyTime.Uniform, new PowerEase { Power = Target.X });
        var easedClone = (EasingPoint3DKeyFrame)eased.CloneCurrentValue();
        await Assert.That(ReferenceEquals(eased.EasingFunction, easedClone.EasingFunction)).IsFalse();
        eased.Freeze();
        await Assert.That(((PowerEase)eased.EasingFunction!).IsFrozen).IsTrue();
    }

    /// <summary>Checks collection mutation, child notifications, and enumerator invalidation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionOwnsChildrenAndValidatesUntypedMutations()
    {
        var collection = new Point3DKeyFrameCollection();
        IList list = collection;
        var frame = new LinearPoint3DKeyFrame(Target);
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
        collection.Insert(0, new DiscretePoint3DKeyFrame());
        await Assert.That(() => enumerator.MoveNext()).Throws<InvalidOperationException>();
        await Assert.That(() => list.Add("invalid")).Throws<ArgumentException>();
        await Assert.That(() => collection.Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => collection.Insert(-1, frame)).Throws<ArgumentOutOfRangeException>();
        var replacement = new SplinePoint3DKeyFrame();
        collection[1] = replacement;
        before = changes;
        frame.Value = Target;
        await Assert.That(changes).IsEqualTo(before);
        Point3DKeyFrame[] copy = new Point3DKeyFrame[collection.Count];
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
        var source = new Point3DKeyFrameCollection();
        _ = source.Add(new SplinePoint3DKeyFrame(Target) { KeySpline = new() });
        Point3DKeyFrameCollection[] copies =
        [
            source.Clone(),
            (Point3DKeyFrameCollection)source.CloneCurrentValue(),
            (Point3DKeyFrameCollection)source.GetAsFrozen(),
            (Point3DKeyFrameCollection)source.GetCurrentValueAsFrozen(),
        ];
        for (var index = 0; index < copies.Length; index++)
        {
            await Assert.That(ReferenceEquals(source[0], copies[index][0])).IsFalse();
            await Assert.That(ReferenceEquals(((SplinePoint3DKeyFrame)source[0]).KeySpline, ((SplinePoint3DKeyFrame)copies[index][0]).KeySpline)).IsFalse();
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
        await Assert.That(Point3DKeyFrameCollection.Empty.Count).IsEqualTo(0);
        await Assert.That(Point3DKeyFrameCollection.Empty.IsFrozen).IsTrue();
        await Assert.That(static () => Point3DKeyFrameCollection.Empty.Add(new LinearPoint3DKeyFrame())).Throws<InvalidOperationException>();
        await Assert.That(Array.Exists(typeof(Point3DKeyFrameCollection).GetInterfaces(), static type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IList<>))).IsFalse();
    }

    /// <summary>Frozen collection graphs can be read from a worker while mutable collections retain affinity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionAffinityFollowsItsFrozenState()
    {
        var mutable = new Point3DKeyFrameCollection();
        _ = mutable.Add(new LinearPoint3DKeyFrame(Target));
        var frozen = (Point3DKeyFrameCollection)mutable.GetAsFrozen();
        var result = await Task.Factory.StartNew(
            static state =>
            {
                var (workerMutable, workerFrozen) = ((Point3DKeyFrameCollection Mutable, Point3DKeyFrameCollection Frozen))state!;
                var rejected = false;
                try
                {
                    _ = workerMutable.Count;
                }
                catch (InvalidOperationException)
                {
                    rejected = true;
                }

                return (Rejected: rejected, workerFrozen[0].Value);
            },
            (mutable, frozen),
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);
        await Assert.That(result.Rejected).IsTrue();
        await Assert.That(result.Value).IsEqualTo(Target);
    }

    /// <summary>Calculates both coordinates independently for interpolation assertions.</summary>
    /// <param name="progress">The normalized interpolation amount.</param>
    /// <returns>The expected point.</returns>
    private static Point3D Expected(double progress) => new(Start.X + ((Target.X - Start.X) * progress), Start.Y + ((Target.Y - Start.Y) * progress), Start.Z + ((Target.Z - Start.Z) * progress));
}
