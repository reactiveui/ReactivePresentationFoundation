// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Tests accepted animation authority independently of eventual effective refresh success.</summary>
[NotInParallel]
public sealed partial class AnimationPublicationAuthorityTests
{
    /// <summary>Cold initialization must borrow its caller's phase rather than obsolete itself.</summary>
    /// <param name="begin">Whether to enter through BeginAnimation.</param>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public void FirstAnimationOwnsItsColdInitialization(bool begin) => Run(() =>
    {
        var owner = new Owner();
        if (begin)
        {
            owner.BeginAnimation(Owner.ValueProperty, Animation(NewValue));
        }
        else
        {
            owner.ApplyAnimationClock(Owner.ValueProperty, Clock(NewValue));
        }

        Check(Equal(owner.Value, NewValue) && owner.HasAnimatedProperties, "A normal first animation must survive its own initialization.");
    });

    /// <summary>A cold held snapshot also retains its own initialization authority.</summary>
    [Test]
    public void FirstHeldSnapshotSurvivesInitialization() => Run(static () =>
    {
        var owner = new Owner();
        owner.BeginAnimation(Owner.ValueProperty, new DoubleAnimation { BeginTime = null });
        Check(Equal(owner.Value, BaseValue) && owner.HasAnimatedProperties, "A cold held snapshot must be accepted.");
        owner.SetValue(Owner.ValueProperty, NewValue);
        Check(Equal(owner.Value, BaseValue), "A held snapshot must remain above a new raw base.");
        owner.BeginAnimation(Owner.ValueProperty, null);
        Check(Equal(owner.Value, NewValue), "Removing the held snapshot must reveal the new raw base.");
    });

    /// <summary>Origin callbacks must be covered before the first read returns.</summary>
    [Test]
    public void AcceptedNestedOriginObsoletesFirstOuterApplication() => Run(static () =>
    {
        var owner = new Owner();
        owner.ReadHook = () => owner.ApplyAnimationClock(Owner.ValueProperty, Clock(InnerValue));
        owner.ApplyAnimationClock(Owner.ValueProperty, Clock(NewValue));
        Check(Equal(owner.Value, InnerValue), "An inner producer accepted by the origin getter must retain its chain.");
    });

    /// <summary>Accepted nested custom-value work wins, while a rejected request leaves outer authority intact.</summary>
    /// <param name="reject">Whether the nested request fails its type check.</param>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public void CustomValueDistinguishesAcceptedAndRejectedInnerWork(bool reject) => Run(() =>
    {
        var owner = new Owner();
        owner.ApplyAnimationClock(Owner.ValueProperty, Clock(OldValue));
        var inner = reject ? new StringAnimation().CreateClock() : Clock(InnerValue);
        var outer = Clock(NewValue);
        SetValueHook(() =>
        {
            if (reject)
            {
                Expect<ArgumentException>(() => owner.ApplyAnimationClock(Owner.ValueProperty, inner));
            }
            else
            {
                owner.ApplyAnimationClock(Owner.ValueProperty, inner);
            }
        });
        owner.ApplyAnimationClock(Owner.ValueProperty, outer);
        Check(Equal(owner.Value, reject ? NewValue : InnerValue), "Only accepted nested work may obsolete the outer chain.");
    });

    /// <summary>Accepted source changes invalidate older coercion even when their own refresh fails.</summary>
    /// <param name="remove">Whether the nested producer removes its old chain.</param>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public void AcceptedSourceSurvivesThrowingRefresh(bool remove) => Run(() =>
    {
        var owner = new Owner();
        owner.ApplyAnimationClock(Owner.ValueProperty, Clock(OldValue));
        var next = Clock(NewValue);
        owner.CoerceHook = _ =>
        {
            owner.ThrowCoercion = true;
            try
            {
                Expect<ProbeFailure>(() => owner.ApplyAnimationClock(Owner.ValueProperty, remove ? null : next));
            }
            finally
            {
                owner.ThrowCoercion = false;
            }

            Check(Equal(owner.Value, OldValue), "Failed refresh may retain old effective storage.");
            return OuterSentinel;
        };
        owner.CoerceValue(Owner.ValueProperty);
        Check(Equal(owner.Value, OldValue), "An obsolete outer coercer must not publish its unique sentinel.");
        Check(owner.HasAnimatedProperties != remove, "Actual accepted chain/removal must remain after failure.");
        owner.CoerceValue(Owner.ValueProperty);
        Check(Equal(owner.Value, remove ? BaseValue : NewValue), "A later explicit refresh must consume the accepted source.");
    });

    /// <summary>Accepted timing must invalidate outer work before a virtual time callback throws.</summary>
    [Test]
    public void ClockAcceptancePrecedesThrowingTimeCallback() => Run(static () =>
    {
        var owner = new Owner();
        var clock = new TimeAnimation { Duration = TimeSpan.FromSeconds(1) }.CreateClock();
        owner.ApplyAnimationClock(Owner.ValueProperty, clock);
        var notifications = 0;
        clock.CurrentTimeInvalidated += (_, _) => notifications++;
        owner.CoerceHook = _ =>
        {
            SetTimeFailure(true);
            try
            {
                Expect<ProbeFailure>(() => clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(HalfIterationMilliseconds), TimeSeekOrigin.BeginTime));
            }
            finally
            {
                SetTimeFailure(false);
            }

            return OuterSentinel;
        };
        owner.CoerceValue(Owner.ValueProperty);
        var acceptedProgress = clock.CurrentProgress is { } progress && Equal(progress, HalfProgress);
        Check(!Equal(owner.Value, OuterSentinel) && notifications == 0 && acceptedProgress, "Accepted timing must precede the absent time notification.");
        owner.InvalidateProperty(Owner.ValueProperty);
        Check(Equal(owner.Value, HalfValue), "Invalidation must evaluate the already accepted timing state.");
    });

    /// <summary>Animation attachment consumes a preexisting current modifier.</summary>
    [Test]
    public void RemovingAnimationRestoresBaseAfterConsumingCurrentValue() => Run(static () =>
    {
        var owner = new Owner();
        owner.SetCurrentValue(Owner.ValueProperty, InnerValue);
        owner.ApplyAnimationClock(Owner.ValueProperty, Clock(NewValue));
        Check(Equal(owner.Value, NewValue), "Animation must remain above current.");
        owner.BeginAnimation(Owner.ValueProperty, null);
        Check(Equal(owner.Value, BaseValue), "Removing animation must restore the raw base after consuming current.");
    });

    /// <summary>A callback that freezes a previously unanimated owner must prevent late attachment.</summary>
    [Test]
    public void ReentrantFreezeRejectsLateAttachment() => Run(static () =>
    {
        var owner = new Owner();
        var clock = Clock(NewValue);
        SetValueHook(owner.Freeze);
        Expect<InvalidOperationException>(() => owner.ApplyAnimationClock(Owner.ValueProperty, clock));
        Check(owner.IsFrozen && !owner.HasAnimatedProperties, "Late attachment must not mutate a newly frozen owner.");
    });
}
