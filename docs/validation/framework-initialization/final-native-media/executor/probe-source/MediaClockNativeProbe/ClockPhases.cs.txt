// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Media;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace MediaClockNativeProbe;

internal sealed partial class NativeScenario
{
    private Target OpenNaturalClock()
    {
        var timeline = new MediaTimeline(_source);
        var clock = timeline.CreateClock();
        clock.Controller!.Pause();
        timeline.Source = new Uri(Path.ChangeExtension(_options.Fixture, ".not-selected"));
        var target = CreateTarget(clock);
        var duration = target.Player.NaturalDuration;
        ProbeChecks.Require(duration.HasTimeSpan && duration.TimeSpan >= TimeSpan.FromSeconds(1), "Use a genuinely finite multi-frame video of at least one second.");
        ProbeChecks.Require(target.Player.Source == _source && clock.Timeline.Source == _source, "Binding did not select the immutable clock URI.");
        ProbeChecks.Require(clock.NaturalDuration == duration, "The real clock did not resolve accepted native natural duration.");
        _receipt.NaturalDurationTicks = duration.TimeSpan.Ticks;
        return target;
    }

    private void VerifyForeignOwner(Target target)
    {
        Exception? playerFailure = null;
        Exception? clockFailure = null;
        var foreign = new Thread(() =>
        {
            try
            {
                _ = target.Player.Position;
            }
            catch (Exception error)
            {
                playerFailure = error;
            }

            try
            {
                target.Clock.Controller!.Pause();
            }
            catch (Exception error)
            {
                clockFailure = error;
            }
        }) { IsBackground = true, Name = "media-clock-owner-check" };
        foreign.Start();
        ProbeChecks.Require(foreign.Join(TimeSpan.FromSeconds(ProbeOptions.ForeignOwnerSeconds)), "The real foreign-owner control check did not finish.");
        _receipt.ForeignPlayerReadRejected = playerFailure is InvalidOperationException;
        _receipt.ForeignClockControlRejected = clockFailure is InvalidOperationException;
        ProbeChecks.Require(_receipt.ForeignPlayerReadRejected && _receipt.ForeignClockControlRejected, "Mutable real playback accepted a foreign-owner read or control.");
    }

    private void ExerciseControls(Target target, in MediaFrameDescriptor first)
    {
        var firstSequence = first.Sequence;
        var duration = target.Player.NaturalDuration.TimeSpan;
        var seekTime = TimeSpan.FromTicks(duration.Ticks / 4);
        var frameTicks = first.Duration?.Ticks ?? TimeSpan.FromMilliseconds(ProbeOptions.ProgressMilliseconds).Ticks;
        var tolerance = TimeSpan.FromTicks(Math.Max(frameTicks * 3, TimeSpan.FromMilliseconds(ProbeOptions.ProgressMilliseconds).Ticks));
        target.Clock.Controller!.SeekAlignedToLastTick(seekTime, TimeSeekOrigin.BeginTime);
        Until(() => Math.Abs((target.Player.Position - seekTime).Ticks) <= tolerance.Ticks);
        using (var sought = Acquire(target, frame => frame.Descriptor.Sequence != firstSequence &&
            Math.Abs((frame.Descriptor.PresentationTime - seekTime).Ticks) <= tolerance.Ticks))
        {
            Observe("paused-seek-native-frame", target, sought);
        }

        RequireStablePause(target);
        var before = target.Player.Position;
        target.Clock.Controller.Resume();
        Until(() => target.Player.Position > before + TimeSpan.FromMilliseconds(ProbeOptions.ProgressMilliseconds));
        using (var resumed = Acquire(target, frame => frame.Descriptor.PresentationTime > seekTime))
        {
            Observe("resume-native-progress", target, resumed);
        }

        before = target.Player.Position;
        target.Clock.Controller.SpeedRatio = ProbeOptions.RequestedRate;
        ProbeChecks.Require(BitConverter.DoubleToInt64Bits(target.Player.SpeedRatio) == BitConverter.DoubleToInt64Bits(ProbeOptions.RequestedRate), "The bound desired rate was not the public requested rate.");
        Until(() => target.Player.Position > before + TimeSpan.FromMilliseconds(ProbeOptions.ProgressMilliseconds));
        using (var advanced = Acquire(target, frame => frame.Descriptor.PresentationTime > before))
        {
            Observe("requested-rate-with-native-progress", target, advanced);
        }

        target.Clock.Controller.Pause();
        RequireStablePause(target);
        Observe("pause-native-position-stability", target);
    }

    private void RequireStablePause(Target target)
    {
        ProbeChecks.Require(target.Clock.IsPaused, "The genuine timing clock is not paused.");
        var last = target.Player.Position;
        var stable = Environment.TickCount64;
        Until(() =>
        {
            var current = target.Player.Position;
            if (current != last)
            {
                last = current;
                stable = Environment.TickCount64;
            }

            return Environment.TickCount64 - stable >= ProbeOptions.StableMilliseconds;
        });
    }

    private void ExerciseRepeatAndFill()
    {
        var segment = TimeSpan.FromMilliseconds(ProbeOptions.RepeatMilliseconds);
        var clock = new MediaTimeline(_source) { Duration = new Duration(segment), RepeatBehavior = new RepeatBehavior(ProbeOptions.RepeatCount) }.CreateClock();
        clock.Controller!.Pause();
        var target = CreateTarget(clock);
        using (var preroll = Acquire(target, static frame => frame.Descriptor.PresentationTime >= TimeSpan.Zero))
        {
            Observe("repeat-paused-native-preroll", target, preroll);
        }

        clock.Controller.Begin();
        var half = TimeSpan.FromTicks(segment.Ticks / 2);
        using var firstIteration = Acquire(target, frame => target.Clock.CurrentIteration == 1 && frame.Descriptor.PresentationTime >= half);
        Observe("repeat-first-native-traversal", target, firstIteration);
        using var repeated = Acquire(target, frame => target.Clock.CurrentIteration == ProbeOptions.RepeatCount &&
            target.Player.Position < half && frame.Descriptor.PresentationTime < half && frame.Descriptor.Sequence != firstIteration.Descriptor.Sequence);
        Observe("repeat-second-native-rewind", target, repeated);
        Until(() => clock.CurrentState == ClockState.Filling && clock.CurrentTime == segment);
        Until(() => Math.Abs((target.Player.Position - segment).Ticks) <= TimeSpan.FromMilliseconds(ProbeOptions.ProgressMilliseconds).Ticks);
        using (var filled = Acquire(target, frame => Math.Abs((frame.Descriptor.PresentationTime - segment).Ticks) <= TimeSpan.FromMilliseconds(ProbeOptions.ProgressMilliseconds).Ticks))
        {
            Observe("natural-clock-fill-native-endpoint", target, filled);
        }

        clock.Controller.Stop();
        ProbeChecks.Require(clock.CurrentState == ClockState.Stopped && FrameIsAbsent(target), "Stopped timing did not suppress the actual video presentation lease.");
        Observe("clock-stop-masks-frame", target);
        target.Player.Close();
        clock.Controller.Remove();
    }

    private void ExerciseOwnerShutdown()
    {
        var clock = new MediaTimeline(_source).CreateClock();
        clock.Controller!.Pause();
        var target = CreateTarget(clock);
        using var frame = Acquire(target, static candidate => candidate.Descriptor.PresentationTime >= TimeSpan.Zero);
        Observe("source-open-before-owner-shutdown", target, frame);
        var before = _receipt.DrawingInvalidations;
        _dispatcher.InvokeShutdown();
        ProbeChecks.Require(_dispatcher.HasShutdownFinished && target.Player.Clock is null && target.Player.Source is null &&
            FrameIsAbsent(target), "Actual owner shutdown did not close its clock-bound source.");
        ProbeChecks.Require(_receipt.DrawingInvalidations > before, "Real owner source retirement did not invalidate its retained drawing.");
        _receipt.OwnerShutdownClosedSource = true;
        CheckRetained();
        _receipt.RetainedBytesAfterShutdown = true;
    }
}

