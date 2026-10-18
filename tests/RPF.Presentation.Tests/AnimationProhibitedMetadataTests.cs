// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks that metadata prohibits clocks and held snapshots before state changes.</summary>
public sealed class AnimationProhibitedMetadataTests
{
    /// <summary>Prohibited properties reject all entry paths without disturbing a separate animated property.</summary>
    [Test]
    public void ProhibitionRejectsClocksAndHeldSnapshotsBeforeMutation()
    {
        var property = DependencyProperty.Register("ProhibitedText", typeof(string), typeof(FrameworkElement), new UIPropertyMetadata(string.Empty, null, null, true));
        _ = property.AddOwner(typeof(Owner), new UIPropertyMetadata(string.Empty, null, null, true));
        var owner = new Owner();
        var timeline = new StringTimeline();
        var clock = timeline.CreateClock();
        Reject(() => owner.ApplyAnimationClock(property, clock));
        Reject(() => owner.ApplyAnimationClock(property, clock, HandoffBehavior.Compose));
        Reject(() => owner.BeginAnimation(property, timeline));
        timeline.BeginTime = null;
        Reject(() => owner.BeginAnimation(property, timeline));
        Reject(() => owner.BeginAnimation(property, timeline, HandoffBehavior.Compose));
        Reject(() => owner.BeginAnimation(property, null));
        Reject(() => owner.ApplyAnimationClock(property, null));
        Require(!owner.HasAnimatedProperties && Equals(owner.GetValue(property), string.Empty) && owner.CanFreeze);
        owner.BeginAnimation(Owner.AnimatedProperty, new StringTimeline { BeginTime = null });
        Require(owner.HasAnimatedProperties);
        Reject(() => owner.BeginAnimation(property, timeline));
        Require(owner.HasAnimatedProperties && Equals(owner.GetValue(Owner.AnimatedProperty), string.Empty));
        owner.BeginAnimation(Owner.AnimatedProperty, null);
        Require(!owner.HasAnimatedProperties && owner.CanFreeze);
        clock.Controller!.Remove();
    }

    /// <summary>Requires a prohibition exception.</summary>
    /// <param name="action">The animation application.</param>
    private static void Reject(Action action)
    {
        try
        {
            action();
        }
        catch (ArgumentException)
        {
            return;
        }

        throw new InvalidOperationException("A prohibited animation was accepted.");
    }

    /// <summary>Checks a public state observation.</summary>
    /// <param name="condition">Whether the requirement passed.</param>
    private static void Require(bool condition)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException("Animation rejection changed observable target state.");
    }

    /// <summary>Defines an animatable added owner.</summary>
    private sealed class Owner : Animatable
    {
        /// <summary>Identifies a control property which permits held snapshots.</summary>
        internal static readonly DependencyProperty AnimatedProperty = DependencyProperty.Register("Animated", typeof(string), typeof(Owner), new UIPropertyMetadata(string.Empty));

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new Owner();
    }

    /// <summary>Creates a real matching string animation so rejection cannot arise from a type mismatch.</summary>
    private sealed class StringTimeline : AnimationTimeline
    {
        /// <inheritdoc/>
        public override Type TargetPropertyType => typeof(string);

        /// <inheritdoc/>
        public override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock) => "AnimatedName";

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new StringTimeline();
    }
}
