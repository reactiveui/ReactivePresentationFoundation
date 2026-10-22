// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies discrete object interpolation and owned Freezable resources.</summary>
public sealed class ObjectKeyFrameResourceTests
{
    /// <summary>The first collection position.</summary>
    private const int First = 0;

    /// <summary>The second collection position.</summary>
    private const int Second = 1;

    /// <summary>The normalized midpoint.</summary>
    private const double Half = .5D;

    /// <summary>The normalized endpoint.</summary>
    private const double Complete = 1D;

    /// <summary>A value with the wrong collection element type.</summary>
    private const string InvalidElement = "invalid";

    /// <summary>The animation base exposes a single object-valued entry point and accepts null defaults.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnimationBasePreservesObjectContract()
    {
        TestObjectAnimation animation = new() { BeginTime = null };
        var clock = animation.CreateClock();
        object destination = new();
        await Assert.That(animation.TargetPropertyType).IsEqualTo(typeof(object));
        await Assert.That(animation.GetCurrentValue(null!, destination, clock)).IsSameReferenceAs(destination);
        await Assert.That(animation.GetCurrentValue(null!, null!, clock)).IsNull();
        await Assert.That(() => animation.GetCurrentValue(null!, null!, null!)).Throws<ArgumentNullException>();
        await Assert.That(animation.Clone().GetType()).IsEqualTo(typeof(TestObjectAnimation));
    }

    /// <summary>Null values and object identity survive both value assignment routes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ObjectValuesPreserveNullAndIdentity()
    {
        DiscreteObjectKeyFrame frame = new();
        await Assert.That(frame.Value).IsNull();
        await Assert.That(frame.KeyTime).IsEqualTo(KeyTime.Uniform);
        object target = new();
        object origin = new();
        IKeyFrame untyped = frame;
        untyped.Value = target;
        await Assert.That(frame.InterpolateValue(origin, Half)).IsSameReferenceAs(origin);
        await Assert.That(frame.InterpolateValue(origin, Complete)).IsSameReferenceAs(target);
        await Assert.That(frame.InterpolateValue(origin, double.NaN)).IsSameReferenceAs(target);
        await Assert.That(() => frame.InterpolateValue(origin, -Half)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => frame.InterpolateValue(origin, Complete + Half)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => frame.InterpolateValue(origin, double.PositiveInfinity)).Throws<ArgumentOutOfRangeException>();
        untyped.Value = null!;
        await Assert.That(frame.InterpolateValue(origin, Complete)).IsNull();
        await Assert.That(frame.InterpolateValue(null!, Half)).IsNull();
        DiscreteObjectKeyFrame initialized = new(target, KeyTime.FromPercent(Half));
        await Assert.That(initialized.Value).IsSameReferenceAs(target);
        await Assert.That(initialized.KeyTime).IsEqualTo(KeyTime.FromPercent(Half));
    }

    /// <summary>Collection ownership propagates child changes and detaches removed children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionMutationsOwnAndDetachChildren()
    {
        ObjectKeyFrameCollection frames = new();
        DiscreteObjectKeyFrame frame = new("target");
        IList list = frames;
        var changes = First;
        frames.Changed += (_, _) => changes++;
        await Assert.That(frames.Add(frame)).IsEqualTo(First);
        var before = changes;
        frame.Value = null!;
        await Assert.That(changes > before).IsTrue();
        await Assert.That(() => list.Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => list.Add(InvalidElement)).Throws<ArgumentException>();
        await Assert.That(list.Contains(InvalidElement)).IsFalse();
        await Assert.That(list.IndexOf(InvalidElement)).IsEqualTo(-Second);
        var enumerator = frames.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        frames.Insert(First, new DiscreteObjectKeyFrame());
        await Assert.That(() => enumerator.MoveNext()).Throws<InvalidOperationException>();
        frames[Second] = new DiscreteObjectKeyFrame();
        before = changes;
        frame.Value = "detached";
        await Assert.That(changes).IsEqualTo(before);
        ObjectKeyFrame[] copy = new ObjectKeyFrame[frames.Count];
        frames.CopyTo(copy, First);
        await Assert.That(copy[First]).IsSameReferenceAs(frames[First]);
        object[] objects = new object[frames.Count];
        ((ICollection)frames).CopyTo(objects, First);
        await Assert.That(objects[Second]).IsSameReferenceAs(frames[Second]);
        frames.RemoveAt(Second);
        frames.Remove(frames[First]);
        await Assert.That(frames.Count).IsEqualTo(First);
    }

    /// <summary>All collection copy modes retain independent owned children and freeze recursively.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionCopiesAndFreezeRetainOwnedGraphs()
    {
        KeySpline value = new();
        ObjectKeyFrameCollection source = new() { new DiscreteObjectKeyFrame(value) };
        ObjectKeyFrameCollection[] copies =
        [
            source.Clone(),
            (ObjectKeyFrameCollection)source.CloneCurrentValue(),
            (ObjectKeyFrameCollection)source.GetAsFrozen(),
            (ObjectKeyFrameCollection)source.GetCurrentValueAsFrozen(),
        ];
        foreach (var copy in copies)
        {
            await Assert.That(ReferenceEquals(source[First], copy[First])).IsFalse();
            await Assert.That(ReferenceEquals(value, copy[First].Value)).IsFalse();
        }

        source.Freeze();
        await Assert.That(value.IsFrozen).IsTrue();
        await Assert.That(source[First].IsFrozen).IsTrue();
        await Assert.That(source.IsReadOnly).IsTrue();
        await Assert.That(source.IsFixedSize).IsTrue();
        await Assert.That(() => source.Clear()).Throws<InvalidOperationException>();
        await Assert.That(() => source[First].Value = null!).Throws<InvalidOperationException>();
        await Assert.That(ObjectKeyFrameCollection.Empty.IsFrozen).IsTrue();
        await Assert.That(ObjectKeyFrameCollection.Empty.Count).IsEqualTo(First);
        await Assert.That(Array.Exists(typeof(ObjectKeyFrameCollection).GetInterfaces(), static type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IList<>))).IsFalse();
    }

    /// <summary>Discrete short circuits still enforce mutable resource affinity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InterpolationChecksDispatcherAffinity()
    {
        DiscreteObjectKeyFrame mutable = new("target");
        var frozen = (DiscreteObjectKeyFrame)mutable.GetAsFrozen();
        var result = await Task.Factory.StartNew(
            static state =>
            {
                var (workerMutable, workerFrozen) = ((DiscreteObjectKeyFrame Mutable, DiscreteObjectKeyFrame Frozen))state!;
                var rejected = false;
                try
                {
                    _ = workerMutable.InterpolateValue(null!, Half);
                }
                catch (InvalidOperationException)
                {
                    rejected = true;
                }

                return (Rejected: rejected, Value: workerFrozen.InterpolateValue(null!, Half));
            },
            (mutable, frozen),
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);
        await Assert.That(result.Rejected).IsTrue();
        await Assert.That(result.Value).IsNull();
    }

    /// <summary>Supplies the object animation base's abstract operations.</summary>
    private sealed class TestObjectAnimation : ObjectAnimationBase
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new TestObjectAnimation();

        /// <inheritdoc/>
        protected override object GetCurrentValueCore(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock) => defaultOriginValue;
    }
}
