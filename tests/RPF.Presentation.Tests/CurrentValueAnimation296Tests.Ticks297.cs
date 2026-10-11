// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks actual scheduler publication after native-calibrated controller requests.</summary>
public sealed partial class CurrentValueAnimation296Tests
{
    /// <summary>The first real timing frame starts local time at zero.</summary>
    /// <returns>The asynchronous assertions after dispatcher cleanup.</returns>
    [Test]
    public async Task FirstTimingFrameStartsAtZero()
    {
        (ClockState, TimeSpan?, double?, double, double, int, int) observed;
        TimeSpan? firstEvent = null;
        using (var timing = new ClockTestTiming())
        {
            var target = new CoercionTarget(Zero);
            target.SetValue(CoercionTarget.ValueProperty, Raw);
            CountingAnimation.Failure = null;
            CountingAnimation.Evaluations = 0;
            var clock = new CountingAnimation { From = Animated, To = Animated, Duration = TimeSpan.FromMinutes(DurationMinutes) }.CreateClock();
            clock.CurrentTimeInvalidated += (_, _) => firstEvent ??= clock.CurrentTime;
            target.ApplyAnimationClock(CoercionTarget.ValueProperty, clock);
            timing.Frame();
            observed = (clock.CurrentState, clock.CurrentTime, clock.CurrentProgress,
                (double)target.GetAnimationBaseValue(CoercionTarget.ValueProperty)!,
                (double)target.GetValue(CoercionTarget.ValueProperty)!, target.Coercions, CountingAnimation.Evaluations);
            clock.Controller!.Remove();
            timing.Frame();
        }

        await Assert.That(observed).IsEqualTo((ClockState.Active, (TimeSpan?)TimeSpan.Zero, (double?)Zero, Raw, Animated, StartupActiveCoercions, 1));
        await Assert.That(firstEvent).IsEqualTo(TimeSpan.Zero);
    }

    /// <summary>Ordered requests commit their actual state on the next scheduler frame.</summary>
    /// <param name="sequence">The independently observed native request pair.</param>
    /// <returns>The asynchronous assertions after dispatcher cleanup.</returns>
    [Test]
    [Arguments("Begin+Pause")]
    [Arguments("Pause+Begin")]
    [Arguments("Begin+Stop")]
    [Arguments("Stop+Begin")]
    [Arguments("Begin+Seek")]
    [Arguments("Seek+Begin")]
    [Arguments("Pause+Resume")]
    [Arguments("Resume+Pause")]
    [Arguments("Remove+Begin")]
    [Arguments("Begin+Remove")]
    public async Task OrderedRequestsPublishOnNextFrame(string sequence)
    {
        (ClockState, TimeSpan?, bool, double?, int, double) observed;
        using (var timing = new ClockTestTiming())
        {
            var target = new CoercionTarget(Zero);
            target.SetValue(CoercionTarget.ValueProperty, Raw);
            CountingAnimation.Failure = null;
            var clock = new CountingAnimation { From = Animated, To = Animated, Duration = TimeSpan.FromMinutes(DurationMinutes) }.CreateClock();
            target.ApplyAnimationClock(CoercionTarget.ValueProperty, clock);
            var removals = 0;
            clock.RemoveRequested += (_, _) => removals++;
            var requests = sequence.Split('+');
            RequestTimingControl(clock.Controller!, requests[0]);
            RequestTimingControl(clock.Controller!, requests[1]);
            timing.Frame();
            observed = (clock.CurrentState, clock.CurrentTime, clock.IsPaused, clock.CurrentGlobalSpeed,
                removals, (double)target.GetValue(CoercionTarget.ValueProperty)!);
            clock.Controller!.Remove();
            timing.Frame();
        }

        await Assert.That(observed).IsEqualTo(ExpectedOrderedTiming(sequence));
    }

    /// <summary>Removal completion follows request order independently of the final published state.</summary>
    /// <param name="sequence">The native-calibrated removal request sequence.</param>
    /// <param name="active">Whether the clock is already active.</param>
    /// <param name="aligned">Whether an aligned seek intervenes before the timing frame.</param>
    /// <returns>The asynchronous assertions after dispatcher cleanup.</returns>
    [Test]
    [MatrixDataSource]
    public async Task RemovalCompletionFollowsRequestOrder(
        [Matrix("Remove", "Remove+Begin", "Begin+Remove")] string sequence,
        [Matrix(false, true)] bool active,
        [Matrix(false, true)] bool aligned)
    {
        (int Completed, int Removed) immediate;
        (int Completed, int Removed) beforeFrame;
        (int Completed, int Removed, ClockState State) observed;
        using (var timing = new ClockTestTiming())
        {
            var clock = new DoubleAnimation { Duration = TimeSpan.FromMinutes(DurationMinutes) }.CreateClock();
            var controller = clock.Controller!;
            if (active)
            {
                controller.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(ControlActiveMilliseconds), TimeSeekOrigin.BeginTime);
            }

            var completions = 0;
            var removals = 0;
            clock.Completed += (_, _) => completions++;
            clock.RemoveRequested += (_, _) => removals++;
            foreach (var request in sequence.Split('+'))
            {
                RequestTimingControl(controller, request);
            }

            immediate = (completions, removals);
            if (aligned)
            {
                controller.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(ControlAlignedMilliseconds), TimeSeekOrigin.BeginTime);
            }

            beforeFrame = (completions, removals);
            timing.Frame();
            observed = (completions, removals, clock.CurrentState);
            controller.Remove();
            timing.Frame();
        }

        var expectedCompletions = sequence == "Remove+Begin" || (active && !aligned) ? 1 : 0;
        var expectedState = aligned || sequence == "Remove+Begin" ? ClockState.Active : ClockState.Stopped;
        await Assert.That(immediate).IsEqualTo((0, 0));
        await Assert.That(beforeFrame).IsEqualTo((0, 0));
        await Assert.That(observed).IsEqualTo((expectedCompletions, 1, expectedState));
    }

    /// <summary>Natural completion and removal completion coalesce within the same timing frame.</summary>
    /// <param name="sequence">The independently observed native request sequence.</param>
    /// <param name="expectedEvents">The exact native event order after publication.</param>
    /// <param name="expectedState">The native state after the zero-duration frame.</param>
    /// <returns>The asynchronous assertions after dispatcher cleanup.</returns>
    [Test]
    [Arguments("natural", "Completed", ClockState.Filling)]
    [Arguments("Remove+Begin", "Completed,RemoveRequested", ClockState.Filling)]
    [Arguments("Begin+Remove", "RemoveRequested", ClockState.Stopped)]
    public async Task ZeroDurationRemovalCoalescesCompletion(string sequence, string expectedEvents, ClockState expectedState)
    {
        (ClockState State, string Events) observed;
        using (var timing = new ClockTestTiming())
        {
            var clock = new DoubleAnimation { Duration = TimeSpan.Zero }.CreateClock();
            List<string> events = [];
            clock.Completed += (_, _) => events.Add("Completed");
            clock.RemoveRequested += (_, _) => events.Add("RemoveRequested");
            if (sequence != "natural")
            {
                foreach (var request in sequence.Split('+'))
                {
                    RequestTimingControl(clock.Controller!, request);
                }
            }

            timing.Frame();
            observed = (clock.CurrentState, string.Join(",", events));
            clock.Controller!.Remove();
            timing.Frame();
        }

        await Assert.That(observed).IsEqualTo((expectedState, expectedEvents));
    }

    /// <summary>Returns public observations from the independent native request-order controls.</summary>
    /// <param name="sequence">The native request pair.</param>
    /// <returns>The exact state, local time, paused flag, speed, removal count and effective value.</returns>
    private static (ClockState State, TimeSpan? Time, bool Paused, double? Speed, int Removals, double Value) ExpectedOrderedTiming(string sequence) => sequence switch
    {
        "Begin+Pause" or "Pause+Begin" or "Resume+Pause" => (ClockState.Active, TimeSpan.Zero, true, Zero, 0, Animated),
        "Begin+Stop" => (ClockState.Stopped, null, false, null, 0, Raw),
        "Stop+Begin" or "Seek+Begin" or "Pause+Resume" => (ClockState.Active, TimeSpan.Zero, false, 1D, 0, Animated),
        "Begin+Seek" => (ClockState.Active, TimeSpan.FromMilliseconds(ControlQueuedMilliseconds), false, 1D, 0, Animated),
        "Remove+Begin" => (ClockState.Active, TimeSpan.Zero, false, 1D, 1, Raw),
        "Begin+Remove" => (ClockState.Stopped, null, false, null, 1, Raw),
        _ => throw new ArgumentOutOfRangeException(nameof(sequence), sequence, "Unknown native request pair."),
    };
}
