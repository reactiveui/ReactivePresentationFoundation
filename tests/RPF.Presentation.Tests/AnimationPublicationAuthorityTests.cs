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
    /// <returns>The asynchronous assertions after owner-thread cleanup.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FirstAnimationOwnsItsColdInitialization(bool begin)
    {
        var coldAccepted = false;
        var activeAccepted = false;
        Run(() =>
        {
            var owner = new Owner();
            if (begin)
            {
                owner.BeginAnimation(Owner.ValueProperty, Animation(NewValue));
                coldAccepted = Equal(owner.Value, BaseValue) && owner.HasAnimatedProperties;
                return;
            }

            var clock = Animation(NewValue).CreateClock();
            owner.ApplyAnimationClock(Owner.ValueProperty, clock);
            coldAccepted = Equal(owner.Value, BaseValue) && owner.HasAnimatedProperties;
            clock.Controller!.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
            activeAccepted = Equal(owner.Value, NewValue) && owner.HasAnimatedProperties;
        });
        await Assert.That(coldAccepted).IsTrue();
        if (begin)
        {
            return;
        }

        await Assert.That(activeAccepted).IsTrue();
    }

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

    /// <summary>Accepted timing remains authoritative when a public time notification throws.</summary>
    /// <returns>The asynchronous assertions after owner-thread cleanup.</returns>
    [Test]
    public async Task ClockAcceptancePrecedesThrowingTimeNotification()
    {
        var notifications = 0;
        double? progress = null;
        var publishedSentinel = false;
        var refreshedAcceptedValue = false;
        Exception? notificationFailure = null;
        Run(() =>
        {
            var owner = new Owner();
            var clock = new TimeAnimation { Duration = TimeSpan.FromSeconds(1) }.CreateClock();
            owner.ApplyAnimationClock(Owner.ValueProperty, clock);
            EventHandler failure = (_, _) =>
            {
                notifications++;
                throw new ProbeFailure();
            };
            clock.CurrentTimeInvalidated += failure;
            owner.CoerceHook = _ =>
            {
                try
                {
                    clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(HalfIterationMilliseconds), TimeSeekOrigin.BeginTime);
                }
                catch (Exception exception)
                {
                    notificationFailure = exception;
                }

                return OuterSentinel;
            };
            owner.CoerceValue(Owner.ValueProperty);
            clock.CurrentTimeInvalidated -= failure;
            progress = clock.CurrentProgress;
            publishedSentinel = Equal(owner.Value, OuterSentinel);
            owner.InvalidateProperty(Owner.ValueProperty);
            refreshedAcceptedValue = Equal(owner.Value, HalfValue);
        });
        await Assert.That(notificationFailure).IsTypeOf<ProbeFailure>();
        await Assert.That(notifications).IsEqualTo(1);
        await Assert.That(progress).IsEqualTo(HalfProgress);
        await Assert.That(publishedSentinel).IsFalse();
        await Assert.That(refreshedAcceptedValue).IsTrue();
    }

    /// <summary>Public seeking does not invoke the optional protected clock time extension.</summary>
    /// <returns>The asynchronous assertions after owner-thread cleanup.</returns>
    [Test]
    public async Task PublicSeekingDoesNotInvokeProtectedTimeGetter()
    {
        var calls = 0;
        double? progress = null;
        Run(() =>
        {
            var clock = new TimeAnimation { Duration = TimeSpan.FromSeconds(1) }.CreateClock();
            SetTimeHook(() => calls++);
            SetTimeFailure(true);
            clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(HalfIterationMilliseconds), TimeSeekOrigin.BeginTime);
            progress = clock.CurrentProgress;
        });
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(progress).IsEqualTo(HalfProgress);
    }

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
