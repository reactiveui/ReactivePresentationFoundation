// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks virtual admission, timing and inherited Freezable behavior.</summary>
public sealed partial class AnimationPublicationAuthorityTests
{
    /// <summary>A virtual type getter is inside the outer attempt for both public entry points.</summary>
    /// <param name="begin">Whether to enter through BeginAnimation.</param>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public void TypeGetterCannotOverwriteAcceptedInnerProducer(bool begin) => Run(() =>
    {
        var owner = new Owner();
        var animation = new TypeHookAnimation { Duration = TimeSpan.FromSeconds(1) };
        var clock = animation.CreateClock();
        SetTypeHook(() => owner.ApplyAnimationClock(Owner.ValueProperty, Clock(InnerValue)));
        if (begin)
        {
            owner.BeginAnimation(Owner.ValueProperty, animation);
        }
        else
        {
            owner.ApplyAnimationClock(Owner.ValueProperty, clock);
        }

        Check(Equal(owner.Value, InnerValue), "The outer request must not replace a producer accepted by its virtual type getter.");
    });

    /// <summary>Timing callbacks can replace or remove the owner before the original clock publishes an event.</summary>
    /// <param name="remove">Whether to remove the chain.</param>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public void NestedTimeGetterProducerRetainsAuthority(bool remove) => Run(() =>
    {
        var owner = new Owner();
        var clock = new TimeAnimation { Duration = TimeSpan.FromSeconds(1) }.CreateClock();
        owner.ApplyAnimationClock(Owner.ValueProperty, clock);
        SetTimeHook(() => owner.ApplyAnimationClock(Owner.ValueProperty, remove ? null : Clock(NewValue)));
        clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(HalfIterationMilliseconds), TimeSeekOrigin.BeginTime);
        Check(Equal(owner.Value, remove ? BaseValue : NewValue), "A later event from the detached timing source must not replace the accepted nested chain.");
    });

    /// <summary>Cloning keeps existing base/current snapshot behavior without copying live bindings.</summary>
    [Test]
    public void ClonesAndFreezePreserveAnimationOwnershipRules() => Run(static () =>
    {
        var owner = new Owner();
        owner.ApplyAnimationClock(Owner.ValueProperty, Clock(NewValue));
        var clone = (Owner)owner.Clone();
        var current = (Owner)owner.CloneCurrentValue();
        Check(!clone.HasAnimatedProperties && Equal(clone.Value, BaseValue), "A base clone must exclude animation bindings.");
        Check(!current.HasAnimatedProperties && Equal(current.Value, NewValue), "A current clone must retain only the effective snapshot.");
        Check(!owner.CanFreeze && clone.CanFreeze && current.CanFreeze, "Live bindings must prevent source freezing while independent snapshots remain freezable.");
        owner.BeginAnimation(Owner.ValueProperty, null);
        owner.Freeze();
        clone.Freeze();
        current.Freeze();
        Check(owner.IsFrozen && clone.IsFrozen && current.IsFrozen, "Removing the chain must restore normal freeze behavior.");
    });

    /// <summary>Exposes a public type getter that can accept nested work before returning.</summary>
    private sealed class TypeHookAnimation : AnimationTimeline
    {
        /// <inheritdoc/>
        public override Type TargetPropertyType
        {
            get
            {
                var hook = _typeHook;
                _typeHook = null;
                hook?.Invoke();
                return typeof(double);
            }
        }

        /// <inheritdoc/>
        public override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock) => NewValue;

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new TypeHookAnimation();
    }
}
