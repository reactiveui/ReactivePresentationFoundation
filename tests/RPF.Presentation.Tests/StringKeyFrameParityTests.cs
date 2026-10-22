// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies string key frame values and owned Freezable resources.</summary>
public sealed class StringKeyFrameParityTests
{
    /// <summary>The intermediate progress used by discrete interpolation.</summary>
    private const double Half = .5D;

    /// <summary>The underlying property string.</summary>
    private const string Origin = "origin";

    /// <summary>The target property string.</summary>
    private const string Target = "target";

    /// <summary>Checks null strings and discrete boundary behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullValuesAndDiscreteBoundariesArePreserved()
    {
        DiscreteStringKeyFrame frame = new();
        await Assert.That(frame.Value).IsEqualTo(string.Empty);
        await Assert.That(frame.KeyTime).IsEqualTo(KeyTime.Uniform);
        frame.Value = null!;
        await Assert.That(frame.InterpolateValue(Origin, Half)).IsEqualTo(Origin);
        await Assert.That(frame.InterpolateValue(Origin, 1D)).IsNull();
        await Assert.That(frame.InterpolateValue(null!, Half)).IsNull();
        IKeyFrame untyped = frame;
        untyped.Value = Target;
        await Assert.That(frame.InterpolateValue(null!, 1D)).IsEqualTo(Target);
        untyped.Value = null!;
        await Assert.That(frame.Value).IsNull();
        await Assert.That(() => untyped.Value = new()).Throws<InvalidCastException>();
        await Assert.That(() => frame.InterpolateValue(Origin, -Half)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => frame.InterpolateValue(Origin, 1D + Half)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks change propagation and child removal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionOwnsAndDetachesChildren()
    {
        StringKeyFrameCollection collection = new();
        DiscreteStringKeyFrame child = new("initial");
        var changes = 0;
        collection.Changed += (_, _) => changes++;
        await Assert.That(collection.Add(child)).IsEqualTo(0);
        var before = changes;
        child.Value = "changed";
        await Assert.That(changes > before).IsTrue();
        DiscreteStringKeyFrame replacement = new("replacement");
        collection[0] = replacement;
        before = changes;
        child.Value = "detached";
        await Assert.That(changes).IsEqualTo(before);
        collection.Clear();
        before = changes;
        replacement.Value = "detached";
        await Assert.That(changes).IsEqualTo(before);
        IList list = collection;
        await Assert.That(() => list.Add("invalid")).Throws<ArgumentException>();
        await Assert.That(() => collection.Add(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Checks deep copying and recursive freezing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionCopiesAndFreezesChildren()
    {
        StringKeyFrameCollection collection = new();
        _ = collection.Add(new DiscreteStringKeyFrame(null!, KeyTime.FromPercent(Half)));
        var clone = collection.Clone();
        await Assert.That(ReferenceEquals(collection[0], clone[0])).IsFalse();
        await Assert.That(clone[0].Value).IsNull();
        clone[0].Value = "clone";
        await Assert.That(collection[0].Value).IsNull();
        var current = (StringKeyFrameCollection)collection.CloneCurrentValue();
        await Assert.That(ReferenceEquals(collection[0], current[0])).IsFalse();
        var frozen = (StringKeyFrameCollection)collection.GetAsFrozen();
        var currentFrozen = (StringKeyFrameCollection)collection.GetCurrentValueAsFrozen();
        await Assert.That(frozen.IsFrozen).IsTrue();
        await Assert.That(frozen[0].IsFrozen).IsTrue();
        await Assert.That(currentFrozen[0].IsFrozen).IsTrue();
        collection.Freeze();
        await Assert.That(collection[0].IsFrozen).IsTrue();
        await Assert.That(() => collection[0].Value = "invalid").Throws<InvalidOperationException>();
        await Assert.That(StringKeyFrameCollection.Empty.IsFrozen).IsTrue();
    }

    /// <summary>Checks that the discrete early return still verifies thread affinity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DiscreteInterpolationVerifiesDispatcherAccess()
    {
        DiscreteStringKeyFrame mutable = new(Target);
        var frozen = (DiscreteStringKeyFrame)mutable.GetAsFrozen();
        var result = await Task.Factory.StartNew(
            static state =>
            {
                var (workerMutable, workerFrozen) = ((DiscreteStringKeyFrame Mutable, DiscreteStringKeyFrame Frozen))state!;
                var rejected = false;
                try
                {
                    _ = workerMutable.InterpolateValue(Origin, Half);
                }
                catch (InvalidOperationException)
                {
                    rejected = true;
                }

                return (Rejected: rejected, Value: workerFrozen.InterpolateValue(Origin, Half));
            },
            (mutable, frozen),
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);
        await Assert.That(result.Rejected).IsTrue();
        await Assert.That(result.Value).IsEqualTo(Origin);
    }

    /// <summary>Checks the typed animation facade and null clock validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnimationBaseExposesStringContract()
    {
        TestStringAnimation animation = new();
        await Assert.That(animation.TargetPropertyType).IsEqualTo(typeof(string));
        await Assert.That(animation.Clone() is TestStringAnimation).IsTrue();
        await Assert.That(() => animation.GetCurrentValue((string)null!, (string)null!, null!)).Throws<ArgumentNullException>();
        AnimationTimeline untyped = animation;
        await Assert.That(() => untyped.GetCurrentValue(null!, null!, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => untyped.GetCurrentValue(new(), "destination", null!)).Throws<InvalidCastException>();
    }

    /// <summary>Supplies a concrete string animation for facade checks.</summary>
    private sealed class TestStringAnimation : StringAnimationBase
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new TestStringAnimation();

        /// <inheritdoc/>
        protected override string GetCurrentValueCore(string defaultOriginValue, string defaultDestinationValue, AnimationClock animationClock) => defaultDestinationValue;
    }
}
