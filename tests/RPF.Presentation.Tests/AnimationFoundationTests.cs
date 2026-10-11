// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Tests real leaf-clock timing, property precedence, ownership, and lifetime with manual time.</summary>
public sealed class AnimationFoundationTests
{
    /// <summary>The number of collections tried before an object of an ended thread counts as retained.</summary>
    private const int CollectionAttempts = 50;

    /// <summary>The pause between two collection attempts, in milliseconds.</summary>
    private const int CollectionRetryMilliseconds = 20;

    /// <summary>Defines the untouched metadata value.</summary>
    private const double DefaultValue = 10D;

    /// <summary>Defines a base assignment made independently of clocks.</summary>
    private const double UpdatedBaseValue = 20D;

    /// <summary>Defines the expected quarter-iteration output.</summary>
    private const double QuarterValue = 25D;

    /// <summary>Defines a base update made while a snapshot is held.</summary>
    private const double HeldUpdatedBaseValue = 30D;

    /// <summary>Defines the coercion ceiling.</summary>
    private const double CoercionLimit = 40D;

    /// <summary>Defines the expected midpoint output.</summary>
    private const double HalfwayValue = 50D;

    /// <summary>Defines the midpoint from the default origin to the explicit endpoint.</summary>
    private const double UpdatedBaseHalfwayValue = 60D;

    /// <summary>Defines the expected three-quarter output.</summary>
    private const double ThreeQuarterValue = 75D;

    /// <summary>Defines the expected composed output after one quarter of the second clock.</summary>
    private const double ComposedThreeQuarterValue = 80D;

    /// <summary>Defines the fundamental scalar animation endpoint.</summary>
    private const double AnimationEndpoint = 100D;

    /// <summary>Defines the expected cumulative second-iteration quarter output.</summary>
    private const double CumulativeQuarterValue = 125D;

    /// <summary>Defines the description edit excluded from an immutable clock snapshot.</summary>
    private const double UpdatedAnimationEndpoint = 200D;

    /// <summary>Defines the relative displacement in the composed clock.</summary>
    private const double CompositionDisplacement = 20D;

    /// <summary>Defines the interactive playback rate.</summary>
    private const double InteractiveSpeedMultiplier = 2D;

    /// <summary>Defines forward and reverse fractional repetitions.</summary>
    private const double FractionalRepeatCount = 1.5D;

    /// <summary>Defines the cumulative animation repeat count.</summary>
    private const double FullRepeatCount = 2D;

    /// <summary>Defines progress after subtracting the begin delay.</summary>
    private const double InitialDelayedProgress = .1D;

    /// <summary>Defines progress after the deferred seek is published.</summary>
    private const double DeferredSeekProgress = .2D;

    /// <summary>Defines progress after the resumed speed step.</summary>
    private const double ResumedProgress = .3D;

    /// <summary>Defines progress halfway through a forward or reverse interval.</summary>
    private const double HalfProgress = .5D;

    /// <summary>Defines progress after seeking back one quarter from iteration duration.</summary>
    private const double ThreeQuarterProgress = .75D;

    /// <summary>Defines progress at the immediate seek position.</summary>
    private const double AlignedSeekProgress = .8D;

    /// <summary>Defines the permitted interpolation rounding error.</summary>
    private const double InterpolationTolerance = 1e-9;

    /// <summary>Defines the shared scheduler batch size.</summary>
    private const int SchedulerClockCount = 128;

    /// <summary>Defines the final fractional-repetition iteration.</summary>
    private const int ExpectedFinalIteration = 2;

    /// <summary>Defines the short tick used to prune weak scheduler entries in milliseconds.</summary>
    private const int SchedulerTickMilliseconds = 20;

    /// <summary>Defines the real dispatcher frame that commits queued clock requests.</summary>
    private const int TimingFrameMilliseconds = 17;

    /// <summary>Defines the elapsed step after doubling interactive speed in milliseconds.</summary>
    private const int SpeedStepMilliseconds = 100;

    /// <summary>Defines the delayed activation offset in milliseconds.</summary>
    private const int BeginDelayMilliseconds = 200;

    /// <summary>Defines one quarter of the forward interval in milliseconds.</summary>
    private const int QuarterIterationMilliseconds = 250;

    /// <summary>Defines the first observation after delayed activation in milliseconds.</summary>
    private const int DelayedFirstTickMilliseconds = 300;

    /// <summary>Defines one half of the forward interval in milliseconds.</summary>
    private const int HalfIterationMilliseconds = 500;

    /// <summary>Defines three quarters of the forward interval in milliseconds.</summary>
    private const int ThreeQuarterIterationMilliseconds = 750;

    /// <summary>Defines the immediate seek position in milliseconds.</summary>
    private const int AlignedSeekMilliseconds = 800;

    /// <summary>Defines one complete forward interval in milliseconds.</summary>
    private const int IterationMilliseconds = 1000;

    /// <summary>Defines the quarter point of the second interval in milliseconds.</summary>
    private const int SecondIterationQuarterMilliseconds = 1250;

    /// <summary>Defines one and one-half forward intervals in milliseconds.</summary>
    private const int OneAndHalfIterationsMilliseconds = 1500;

    /// <summary>Defines the elapsed observation gap after completion in milliseconds.</summary>
    private const int PostCompletionGapMilliseconds = 5000;

    /// <summary>Children follow the parent timer and remain held while the root is paused.</summary>
    [Test]
    public void ParallelTreeUsesParentTime() => Run(static (time, dispatcher) =>
    {
        ParallelTimeline timeline = new();
        timeline.Children.Add(new DoubleAnimation(0, AnimationEndpoint, TimeSpan.FromMilliseconds(IterationMilliseconds)));
        var root = timeline.CreateClock();
        try
        {
            var child = (AnimationClock)root.Children[0];
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Advance(time, dispatcher, QuarterIterationMilliseconds - TimingFrameMilliseconds);
            root.Controller!.Pause();
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Equal((double)child.GetCurrentValue(0D, 0D), QuarterValue, "The child must follow its parent time.");
            Advance(time, dispatcher, QuarterIterationMilliseconds);
            Equal((double)child.GetCurrentValue(0D, 0D), QuarterValue, "Pausing the root must hold the child.");
            root.Controller.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(ThreeQuarterIterationMilliseconds), TimeSeekOrigin.BeginTime);
            Equal((double)child.GetCurrentValue(0D, 0D), ThreeQuarterValue, "Root seeking must publish child values.");
        }
        finally
        {
            root.Controller!.Remove();
        }
    });

    /// <summary>Desired frame rate throttles publications without dropping elapsed time or aligned seeks.</summary>
    [Test]
    public void DesiredFrameRateRetainsElapsedTime() => Run(static (time, dispatcher) =>
    {
        DoubleAnimation animation = new(0, 1, TimeSpan.FromMilliseconds(OneAndHalfIterationsMilliseconds));
        Timeline.SetDesiredFrameRate(animation, 1);
        var clock = animation.CreateClock();
        try
        {
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Advance(time, dispatcher, SchedulerTickMilliseconds);
            var firstTime = clock.CurrentTime;
            Advance(time, dispatcher, SchedulerTickMilliseconds);
            Check(clock.CurrentTime == firstTime, "A scheduled publication must honor the desired rate.");
            Advance(time, dispatcher, IterationMilliseconds);
            Check(clock.CurrentTime == TimeSpan.FromMilliseconds(IterationMilliseconds + SchedulerTickMilliseconds + SchedulerTickMilliseconds), "Throttling must retain elapsed time.");
            clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(QuarterIterationMilliseconds), TimeSeekOrigin.BeginTime);
            Check(clock.CurrentTime == TimeSpan.FromMilliseconds(QuarterIterationMilliseconds), "An aligned seek must bypass throttling.");
        }
        finally
        {
            clock.Controller!.Remove();
        }
    });

    /// <summary>A first To-only animation follows its raw base until a replacement captures a snapshot.</summary>
    [Test]
    public void BaseAssignmentsRemainIndependentFromAnimationAndRemoval()
    {
        Run(static (time, dispatcher) =>
        {
            var owner = new Owner();
            var clock = new DoubleAnimation(AnimationEndpoint, Seconds(1)).CreateClock();
            owner.ApplyAnimationClock(Owner.ValueProperty, clock);
            owner.Value = UpdatedBaseValue;
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Advance(time, dispatcher, HalfIterationMilliseconds);
            Equal(owner.Value, UpdatedBaseHalfwayValue, "The first To-only animation must follow the updated raw base of 20.");
            Equal((double)owner.GetAnimationBaseValue(Owner.ValueProperty)!, UpdatedBaseValue, "Animation must not overwrite the base.");
            clock.Controller!.Stop();
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Equal(owner.Value, UpdatedBaseValue, "Stopped clocks restore the current base assignment.");
            Check(owner.HasAnimatedProperties, "Stopping must preserve the clock attachment.");
            clock.Controller.Remove();
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Check(!owner.HasAnimatedProperties, "Removing must detach animation state.");
            Equal(owner.Value, UpdatedBaseValue, "Removal must preserve the current base.");
        });
    }

    /// <summary>Animation base queries retain metadata coercion until the clock is removed.</summary>
    [Test]
    public void CoercionRunsAfterAnimationAndRestoresBase()
    {
        Run(static (time, dispatcher) =>
        {
            var owner = new Owner();
            owner.SetValue(Owner.LimitedProperty, UpdatedBaseValue);
            owner.BeginAnimation(Owner.LimitedProperty, new DoubleAnimation(0, AnimationEndpoint, Seconds(1)));
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Advance(time, dispatcher, ThreeQuarterIterationMilliseconds);
            Equal((double)owner.GetValue(Owner.LimitedProperty)!, CoercionLimit, "Coercion must cap the animated value.");
            Equal((double)owner.GetAnimationBaseValue(Owner.LimitedProperty)!, CoercionLimit, "The animation base must retain metadata coercion.");
            owner.BeginAnimation(Owner.LimitedProperty, null);
            Equal((double)owner.GetValue(Owner.LimitedProperty)!, UpdatedBaseValue, "Removal must restore the base through coercion.");
        });
    }

    /// <summary>Delayed clocks, pause, interactive speed and both seek modes use dispatcher time.</summary>
    [Test]
    public void DelayPauseSpeedAndSeekHaveRealTiming()
    {
        Run(static (time, dispatcher) =>
        {
            var animation = new DoubleAnimation(0, AnimationEndpoint, Seconds(1)) { BeginTime = TimeSpan.FromMilliseconds(BeginDelayMilliseconds) };
            var clock = animation.CreateClock();
            Check(clock.CurrentState == ClockState.Stopped, "The clock must wait for its delay.");
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Advance(time, dispatcher, DelayedFirstTickMilliseconds - TimingFrameMilliseconds);
            clock.Controller!.Pause();
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Equal(clock.CurrentProgress!.Value, InitialDelayedProgress, "The begin delay must be excluded from local time.");
            Advance(time, dispatcher, HalfIterationMilliseconds);
            Equal(clock.CurrentProgress!.Value, InitialDelayedProgress, "Paused clocks must retain their timing.");
            Equal(clock.CurrentGlobalSpeed!.Value, 0, "Paused clocks have zero effective speed.");
            clock.Controller.SpeedRatio = InteractiveSpeedMultiplier;
            clock.Controller.Resume();
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Advance(time, dispatcher, SpeedStepMilliseconds);
            Equal(clock.CurrentProgress!.Value, ResumedProgress, "Interactive speed must scale elapsed time.");
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(AlignedSeekMilliseconds), TimeSeekOrigin.BeginTime);
            Equal(clock.CurrentProgress!.Value, AlignedSeekProgress, "Aligned seek must publish immediately.");
            clock.Controller.Seek(TimeSpan.FromMilliseconds(BeginDelayMilliseconds), TimeSeekOrigin.BeginTime);
            Equal(clock.CurrentProgress!.Value, AlignedSeekProgress, "Deferred seek must wait for the next tick.");
            Advance(time, dispatcher, SchedulerTickMilliseconds);
            Equal(clock.CurrentProgress!.Value, DeferredSeekProgress, "Deferred seek must publish on the next tick.");
            clock.Controller.Remove();
        });
    }

    /// <summary>Fractional repeat counts include the reverse half and retain a precise final value.</summary>
    [Test]
    public void ReverseFractionalRepeatAndCompletionAreCorrect()
    {
        Run(static (time, dispatcher) =>
        {
            var animation = new DoubleAnimation(0, AnimationEndpoint, Seconds(1)) { AutoReverse = true, RepeatBehavior = new(FractionalRepeatCount) };
            var clock = animation.CreateClock();
            var completed = 0;
            clock.Completed += (_, _) => completed++;
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Advance(time, dispatcher, OneAndHalfIterationsMilliseconds);
            Equal(clock.CurrentProgress!.Value, HalfProgress, "The second half of an iteration must run backward.");
            Equal(clock.CurrentGlobalSpeed!.Value, -1, "Reverse timing must report negative speed.");
            Advance(time, dispatcher, OneAndHalfIterationsMilliseconds);
            Check(clock.CurrentState == ClockState.Filling && clock.CurrentIteration == ExpectedFinalIteration, "The partial second iteration must fill.");
            Equal(clock.CurrentProgress!.Value, 1, "The fractional reverse repetition ends at its forward endpoint.");
            Check(completed == 1, "Completion must fire once per run.");
            Advance(time, dispatcher, PostCompletionGapMilliseconds);
            Check(completed == 1, "Filling clocks must stop scheduling and repeating completion.");
            clock.Controller!.Remove();
        });
    }

    /// <summary>Repeat duration can end partway through an iteration and Stop restores the base.</summary>
    [Test]
    public void RepeatDurationAndStopFillRestoreBase()
    {
        Run(static (time, dispatcher) =>
        {
            var owner = new Owner();
            var animation = new DoubleAnimation(0, AnimationEndpoint, Seconds(1), FillBehavior.Stop) { RepeatBehavior = new(TimeSpan.FromMilliseconds(OneAndHalfIterationsMilliseconds)) };
            var clock = animation.CreateClock();
            owner.ApplyAnimationClock(Owner.ValueProperty, clock);
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Advance(time, dispatcher, SecondIterationQuarterMilliseconds);
            Equal(owner.Value, QuarterValue, "The second iteration must start at zero.");
            Advance(time, dispatcher, QuarterIterationMilliseconds);
            Check(clock.CurrentState == ClockState.Stopped, "Stop fill behavior must stop at its finite end.");
            Equal(owner.Value, DefaultValue, "Stopped fill must restore the base value.");
            owner.ApplyAnimationClock(Owner.ValueProperty, null);
        });
    }

    /// <summary>Composition feeds each clock the preceding output; removing one preserves the others.</summary>
    [Test]
    public void CompositionAndIndividualRemovalPreserveRemainingClocks()
    {
        Run(static (time, dispatcher) =>
        {
            var owner = new Owner();
            var first = new DoubleAnimation(0, AnimationEndpoint, Seconds(1)).CreateClock();
            owner.ApplyAnimationClock(Owner.ValueProperty, first);
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Advance(time, dispatcher, HalfIterationMilliseconds - TimingFrameMilliseconds);
            var second = new DoubleAnimation { By = CompositionDisplacement, Duration = Seconds(1) }.CreateClock();
            owner.ApplyAnimationClock(Owner.ValueProperty, second, HandoffBehavior.Compose);
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Advance(time, dispatcher, QuarterIterationMilliseconds - TimingFrameMilliseconds);
            first.Controller!.Pause();
            second.Controller!.Pause();
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Equal(owner.Value, ComposedThreeQuarterValue, "By-only composition must add its displacement to the prior output.");
            second.Controller!.Remove();
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Equal(owner.Value, ThreeQuarterValue, "Removing a composed clock must preserve the earlier clock.");
            first.Controller!.Remove();
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Equal(owner.Value, DefaultValue, "Removing the final clock must restore the base.");
        });
    }

    /// <summary>Replacing a clock captures the old output and detaches all old callbacks.</summary>
    [Test]
    public void ReplacementSnapshotsAndDetachesOldClock()
    {
        Run(static (time, dispatcher) =>
        {
            var owner = new Owner();
            var oldClock = new DoubleAnimation(0, AnimationEndpoint, Seconds(1)).CreateClock();
            owner.ApplyAnimationClock(Owner.ValueProperty, oldClock);
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Advance(time, dispatcher, HalfIterationMilliseconds);
            var replacement = new DoubleAnimation(AnimationEndpoint, Seconds(1)).CreateClock();
            owner.ApplyAnimationClock(Owner.ValueProperty, replacement);
            oldClock.Controller!.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
            Equal(owner.Value, HalfwayValue, "The old clock must no longer affect the replacement snapshot.");
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Advance(time, dispatcher, HalfIterationMilliseconds - TimingFrameMilliseconds);
            replacement.Controller!.Pause();
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Equal(owner.Value, ThreeQuarterValue, "The replacement must interpolate from the captured value of 50.");
            oldClock.Controller.Remove();
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Equal(owner.Value, ThreeQuarterValue, "Old removal callbacks must be detached.");
            replacement.Controller!.Remove();
        });
    }

    /// <summary>Base and current clones differ; attached clocks prevent freezing.</summary>
    [Test]
    public void CloneVariantsAndFreezePreserveValueMeaning()
    {
        Run(static (time, dispatcher) =>
        {
            var owner = new Owner { Value = UpdatedBaseValue };
            owner.BeginAnimation(Owner.ValueProperty, new DoubleAnimation(0, AnimationEndpoint, Seconds(1)));
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Advance(time, dispatcher, HalfIterationMilliseconds);
            Check(!owner.CanFreeze, "An attached animation must veto freezing.");
            var baseClone = (Owner)owner.Clone();
            var currentClone = (Owner)owner.CloneCurrentValue();
            Equal(baseClone.Value, UpdatedBaseValue, "Clone must preserve base local values.");
            Equal(currentClone.Value, HalfwayValue, "CloneCurrentValue must capture the animated effective value.");
            Check(!baseClone.HasAnimatedProperties && !currentClone.HasAnimatedProperties, "Clones must detach all animation state.");
            var defaultOwner = new Owner();
            defaultOwner.BeginAnimation(Owner.ValueProperty, new DoubleAnimation(DefaultValue, DefaultValue, Seconds(1)));
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Check(!defaultOwner.CanFreeze, "An animation equal to metadata's default must still veto freezing.");
            var defaultBaseClone = (Owner)defaultOwner.Clone();
            var defaultCurrentClone = (Owner)defaultOwner.CloneCurrentValue();
            Check(ReferenceEquals(defaultBaseClone.ReadLocalValue(Owner.ValueProperty), DependencyProperty.UnsetValue), "Clone must not promote a metadata-default animation origin.");
            Check(
                Equals(defaultCurrentClone.ReadLocalValue(Owner.ValueProperty), DefaultValue),
                "CloneCurrentValue must preserve an animation origin even when its output equals the metadata default.");
            Check(defaultCurrentClone.CanFreeze && !defaultCurrentClone.HasAnimatedProperties, "The current clone must retain the value without retaining animation state.");
            defaultOwner.BeginAnimation(Owner.ValueProperty, null);
            var removedCurrentClone = (Owner)defaultOwner.CloneCurrentValue();
            Check(
                ReferenceEquals(removedCurrentClone.ReadLocalValue(Owner.ValueProperty), DependencyProperty.UnsetValue),
                "Removal must clear the modifier origin rather than promote an untouched default.");
            owner.BeginAnimation(Owner.ValueProperty, null);
            Check(owner.CanFreeze, "Removing animation must permit freezing.");
            owner.Freeze();
            Check(owner.IsFrozen && owner.Dispatcher is null, "Freezing must detach dispatcher ownership.");
        });
    }

    /// <summary>A null BeginTime holds the current value until explicit animation removal.</summary>
    [Test]
    public void NullBeginTimeHoldsSnapshot()
    {
        Run(static (time, dispatcher) =>
        {
            var owner = new Owner();
            owner.BeginAnimation(Owner.ValueProperty, new DoubleAnimation(0, AnimationEndpoint, Seconds(1)));
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Advance(time, dispatcher, HalfIterationMilliseconds);
            owner.BeginAnimation(Owner.ValueProperty, new DoubleAnimation { BeginTime = null });
            owner.Value = HeldUpdatedBaseValue;
            Advance(time, dispatcher, IterationMilliseconds);
            Equal(owner.Value, HalfwayValue, "A null begin time must hold the current animation snapshot.");
            Check(!owner.CanFreeze, "A held animated snapshot must veto freezing.");
            owner.BeginAnimation(Owner.ValueProperty, null);
            Equal(owner.Value, HeldUpdatedBaseValue, "Removing held state must restore the updated base.");
            var defaultOwner = new Owner();
            defaultOwner.BeginAnimation(Owner.ValueProperty, new DoubleAnimation { BeginTime = null });
            Check(!defaultOwner.CanFreeze, "A held metadata-default snapshot must still veto freezing.");
            var heldClone = (Owner)defaultOwner.CloneCurrentValue();
            Check(Equals(heldClone.ReadLocalValue(Owner.ValueProperty), DefaultValue), "CloneCurrentValue must preserve a held origin even when it equals the metadata default.");
            Check(!heldClone.HasAnimatedProperties && heldClone.CanFreeze, "A current clone must preserve the held value without its freeze veto.");
            defaultOwner.BeginAnimation(Owner.ValueProperty, null);
            Check(defaultOwner.CanFreeze, "Removing held metadata-default state must release the freeze veto.");
        });
    }

    /// <summary>Many clocks share one timer and explicit removal stops all queued animation work.</summary>
    [Test]
    public void SchedulerUsesOneTimerAndStopsAfterRemoval()
    {
        Run(static (time, dispatcher) =>
        {
            var clocks = new List<AnimationClock>();
            for (var index = 0; index < SchedulerClockCount; index++)
            {
                clocks.Add(new DoubleAnimation(0, AnimationEndpoint, Seconds(1)) { RepeatBehavior = RepeatBehavior.Forever }.CreateClock());
            }

            Check(TimerCount(dispatcher) == 1, "Clocks must share one dispatcher timer.");
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Advance(time, dispatcher, HalfIterationMilliseconds);
            Equal(clocks[SchedulerClockCount - 1].CurrentProgress!.Value, HalfProgress, "The shared timer must update every clock.");
            foreach (var clock in clocks)
            {
                clock.Controller!.Remove();
            }

            Advance(time, dispatcher, TimingFrameMilliseconds);
            Check(TimerCount(dispatcher) == 0, "Removing the final running clock must unregister the timer.");
            Advance(time, dispatcher, IterationMilliseconds);
            Check(clocks[0].CurrentState == ClockState.Stopped, "Canceled work must not restart clocks.");
        });
    }

    /// <summary>An externally retained clock must not retain its animated target.</summary>
    [Test]
    public void ClockCallbacksDoNotRetainTargets()
    {
        Run(static (time, dispatcher) =>
        {
            var clock = new DoubleAnimation(0, AnimationEndpoint, Seconds(1)) { RepeatBehavior = RepeatBehavior.Forever }.CreateClock();
            var target = MakeTarget(clock);
            Collect();
            Check(!target.IsAlive, "Clock subscriptions must hold only a weak target reference.");
            Advance(time, dispatcher, SchedulerTickMilliseconds);
            clock.Controller!.Remove();
            GC.KeepAlive(clock);
        });
    }

    /// <summary>The timer must not keep abandoned clocks alive and must stop when weak entries die.</summary>
    [Test]
    public void SchedulerDoesNotRetainAbandonedClocks()
    {
        Run(static (time, dispatcher) =>
        {
            var clock = MakeAbandonedClock();
            Collect();
            Check(!clock.IsAlive, "Scheduler entries must not strongly retain clocks.");
            Advance(time, dispatcher, SchedulerTickMilliseconds);
            Check(TimerCount(dispatcher) == 0, "The next tick must prune dead clocks and stop the timer.");
        });
        WeakReference? abandonedDispatcher = null;
        Run((_, dispatcher) =>
        {
            var runningClock = new DoubleAnimation(0, AnimationEndpoint, Seconds(1)) { RepeatBehavior = RepeatBehavior.Forever }.CreateClock();
            abandonedDispatcher = new(dispatcher);
            Check(TimerCount(dispatcher) == 1, "The owner must have registered a real animation scheduler.");
            GC.KeepAlive(runningClock);
        });
        Check(CollectsEventually(abandonedDispatcher!), "The scheduler table must not keep an abandoned dispatcher alive.");
    }

    /// <summary>Immutable timeline snapshots resist later edits and clocks reject foreign threads.</summary>
    [Test]
    public void TimelineSnapshotsAndThreadAffinityAreEnforced()
    {
        Run(static (time, dispatcher) =>
        {
            var description = new DoubleAnimation(0, AnimationEndpoint, Seconds(1));
            var clock = description.CreateClock();
            description.To = UpdatedAnimationEndpoint;
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Advance(time, dispatcher, HalfIterationMilliseconds);
            Equal((double)clock.GetCurrentValue(0D, 0D), HalfwayValue, "Clock timing must use an immutable description snapshot.");
            Check(clock.Timeline.IsFrozen, "A clock's timeline must be frozen.");
            var rejected = false;
            var thread = new Thread(() =>
            {
                try
                {
                    clock.Controller!.Pause();
                }
                catch (InvalidOperationException)
                {
                    rejected = true;
                }
            });
            thread.Start();
            thread.Join();
            Check(rejected, "Clock control must reject foreign-thread access.");
            clock.Controller!.Remove();
        });
    }

    /// <summary>A failing user callback cannot skip other subscribers or clocks in the same tick.</summary>
    [Test]
    public void CallbackFailuresStillPublishOtherClockValues()
    {
        Run(static (time, dispatcher) =>
        {
            var firstOwner = new Owner();
            var secondOwner = new Owner();
            var first = new DoubleAnimation(0, AnimationEndpoint, Seconds(1)).CreateClock();
            var second = new DoubleAnimation(0, AnimationEndpoint, Seconds(1)).CreateClock();
            Advance(time, dispatcher, TimingFrameMilliseconds);
            first.CurrentTimeInvalidated += Fail;
            firstOwner.ApplyAnimationClock(Owner.ValueProperty, first);
            secondOwner.ApplyAnimationClock(Owner.ValueProperty, second);
            Exception? dispatchedFailure = null;
            dispatcher.UnhandledException += (_, args) => dispatchedFailure = args.Exception;
            var rejected = false;
            try
            {
                Advance(time, dispatcher, HalfIterationMilliseconds);
            }
            catch (InvalidOperationException exception) when (exception.Message == "Expected callback failure.")
            {
                rejected = ReferenceEquals(dispatchedFailure, exception);
            }

            Check(rejected, "The first callback failure must be propagated to the dispatcher caller.");
            Equal(firstOwner.Value, HalfwayValue, "A failing earlier subscriber must not skip animated property invalidation.");
            Equal(secondOwner.Value, HalfwayValue, "A failing clock must not skip other clocks in the tick.");
            first.CurrentTimeInvalidated -= Fail;
            Advance(time, dispatcher, QuarterIterationMilliseconds);
            Equal(firstOwner.Value, ThreeQuarterValue, "The first clock must continue after its observable callback failure.");
            Equal(secondOwner.Value, ThreeQuarterValue, "Other clocks must continue through the rearmed scheduler timer.");
            Check(TimerCount(dispatcher) == 1, "A failing animation callback must not disable the live scheduler timer.");
            first.Controller!.Remove();
            second.Controller!.Remove();
        });
    }

    /// <summary>Timeline event handlers are captured for clocks and report the clock as sender.</summary>
    [Test]
    public void TimelineHandlersAreCapturedByCreatedClocks()
    {
        Run(static (time, dispatcher) =>
        {
            var description = new DoubleAnimation(0, AnimationEndpoint, Seconds(1));
            object? completedSender = null;
            var completed = 0;
            description.Completed += (sender, _) =>
            {
                completedSender = sender;
                completed++;
            };
            var clock = description.CreateClock();
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Advance(time, dispatcher, IterationMilliseconds);
            Check(completed == 1 && ReferenceEquals(completedSender, clock), "Timeline events must be delivered from the created clock.");
            clock.Controller!.Remove();
        });
    }

    /// <summary>Duration seek origin references a single iteration even when repetitions are infinite.</summary>
    [Test]
    public void DurationSeekOriginUsesSingleIteration()
    {
        Run(static (_, _) =>
        {
            var clock = new DoubleAnimation(0, AnimationEndpoint, Seconds(1)) { RepeatBehavior = RepeatBehavior.Forever }.CreateClock();
            clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(-QuarterIterationMilliseconds), TimeSeekOrigin.Duration);
            Equal(clock.CurrentProgress!.Value, ThreeQuarterProgress, "Duration seek origin must refer to one forward iteration.");
            Check(clock.CurrentIteration == 1, "Seeking relative to Duration must not use the total repeat interval.");
            clock.Controller.Remove();
        });
    }

    /// <summary>Cumulative animation adds completed iteration displacement to current interpolation.</summary>
    [Test]
    public void CumulativeAnimationAddsCompletedIterationDisplacement()
    {
        Run(static (time, dispatcher) =>
        {
            var owner = new Owner();
            var animation = new DoubleAnimation(0, AnimationEndpoint, Seconds(1)) { IsCumulative = true, RepeatBehavior = new(FullRepeatCount) };
            var clock = animation.CreateClock();
            owner.ApplyAnimationClock(Owner.ValueProperty, clock);
            Advance(time, dispatcher, TimingFrameMilliseconds);
            Advance(time, dispatcher, SecondIterationQuarterMilliseconds);
            Equal(owner.Value, CumulativeQuarterValue, "The second iteration must add its prior full displacement.");
            clock.Controller!.Remove();
        });
    }

    /// <summary>Throws the deliberate callback failure used by the exception-isolation test.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The event arguments.</param>
    private static void Fail(object? sender, EventArgs args) => throw new InvalidOperationException("Expected callback failure.");

    /// <summary>Creates a finite test iteration duration.</summary>
    /// <param name="seconds">The duration in seconds.</param>
    /// <returns>The finite duration.</returns>
    private static Duration Seconds(double seconds) => new(TimeSpan.FromSeconds(seconds));

    /// <summary>Advances root time or applies a pending seek.</summary>
    /// <param name="time">The manually advanced clock.</param>
    /// <param name="dispatcher">The owning dispatcher.</param>
    /// <param name="milliseconds">The elapsed test interval.</param>
    private static void Advance(ManualTime time, Dispatcher dispatcher, int milliseconds)
    {
        time.Advance(TimeSpan.FromMilliseconds(milliseconds));
        dispatcher.Pump();
    }

    /// <summary>Checks double results with a tolerance for interpolation arithmetic.</summary>
    /// <param name="actual">The observed result.</param>
    /// <param name="expected">The required result.</param>
    /// <param name="message">The behavioral failure message.</param>
    private static void Equal(double actual, double expected, string message) => Check(Math.Abs(actual - expected) < InterpolationTolerance, $"{message} Expected {expected}, got {actual}.");

    /// <summary>Fails a scenario when its behavioral requirement is unmet.</summary>
    /// <param name="condition">Whether the requirement is met.</param>
    /// <param name="message">The behavioral failure message.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Runs each timing scenario on an isolated dispatcher thread with manual time.</summary>
    /// <param name="action">The owner-thread test scenario.</param>
    private static void Run(Action<ManualTime, Dispatcher> action)
    {
        ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            var time = new ManualTime();
            var dispatcher = new Dispatcher(time);
            typeof(Dispatcher).GetField("_current", BindingFlags.NonPublic | BindingFlags.Static)!.SetValue(null, dispatcher);
            try
            {
                action(time, dispatcher);
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
            finally
            {
                dispatcher.InvokeShutdown();
            }
        });
        thread.Start();
        thread.Join();
        failure?.Throw();
    }

    /// <summary>Reads the registered timer count for the scheduler-lifetime assertions.</summary>
    /// <param name="dispatcher">The owning dispatcher.</param>
    /// <returns>The registered timer count.</returns>
    private static int TimerCount(Dispatcher dispatcher)
    {
        var timers = typeof(Dispatcher).GetField("_timers", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(dispatcher);
        return ((System.Collections.ICollection)timers!).Count;
    }

    /// <summary>Creates an animated target without retaining it on the caller stack.</summary>
    /// <param name="clock">The clock to operate on.</param>
    /// <returns>A weak reference to the new target.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference MakeTarget(AnimationClock clock)
    {
        var owner = new Owner();
        owner.ApplyAnimationClock(Owner.ValueProperty, clock);
        return new(owner);
    }

    /// <summary>Creates a running clock reachable only through a weak reference.</summary>
    /// <returns>A weak reference to the abandoned clock.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference MakeAbandonedClock() => new(new DoubleAnimation(0, AnimationEndpoint, Seconds(1)) { RepeatBehavior = RepeatBehavior.Forever }.CreateClock());

    /// <summary>
    /// Collects until a weakly held object of a thread that has ended is gone, or the attempts run out. The storage of the statics of
    /// an ended thread is released shortly after the thread is joined, so one collection can still see them; a strong root keeps the
    /// object alive through every attempt.
    /// </summary>
    /// <param name="reference">The weak reference to the object.</param>
    /// <returns>Whether the object was collected.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool CollectsEventually(WeakReference reference)
    {
        for (var attempt = 0; attempt < CollectionAttempts; attempt++)
        {
            Collect();
            if (!reference.IsAlive)
            {
                return true;
            }

            Thread.Sleep(CollectionRetryMilliseconds);
        }

        return false;
    }

    /// <summary>Collects unreachable targets and clocks before lifetime assertions.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [SuppressMessage(
        "Performance",
        "PSH1021",
        Justification = "This isolated lifetime regression must force collection and finalization to detect unintended strong roots to animated targets, clocks, and dispatcher schedulers.")]
    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Provides owner-thread animation state.</summary>
    private sealed class ManualTime : TimeProvider
    {
        /// <summary>Stores manually advanced monotonic test time.</summary>
        private long _ticks;

        /// <summary>Gets the manual timestamp frequency.</summary>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <summary>Reads manually advanced monotonic time.</summary>
        /// <returns>The current manual timestamp in ticks.</returns>
        public override long GetTimestamp() => _ticks;

        /// <summary>Advances root time or applies a pending seek.</summary>
        /// <param name="elapsed">The virtual time to advance.</param>
        internal void Advance(TimeSpan elapsed) => _ticks += elapsed.Ticks;
    }

    /// <summary>Provides owner-thread animation state.</summary>
    private sealed class Owner : Animatable
    {
        /// <summary>Performs the ValueProperty operation on owner-thread animation state.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(double), typeof(Owner), new(DefaultValue));

        /// <summary>Performs the LimitedProperty operation on owner-thread animation state.</summary>
        internal static readonly DependencyProperty LimitedProperty = DependencyProperty.Register(
            "Limited",
            typeof(double),
            typeof(Owner),
            new(DefaultValue, null, static (_, value) => Math.Min(CoercionLimit, (double)value!)));

        /// <summary>Gets or sets the animated scalar value.</summary>
        internal double Value
        {
            get => (double)GetValue(ValueProperty)!;
            set => SetValue(ValueProperty, value);
        }

        /// <summary>Creates a mutable scalar owner for clone and freeze scenarios.</summary>
        /// <returns>The new owner.</returns>
        protected override Freezable CreateInstanceCore() => new Owner();
    }
}
