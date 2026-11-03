// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Verifies storyboard playback on a dispatcher driven by manual time.</summary>
public sealed class StoryboardPlaybackTests
{
    /// <summary>The tolerance used when comparing animated opacity values.</summary>
    private const double Tolerance = 0.01D;

    /// <summary>The opacity expected halfway through the fade.</summary>
    private const double HalfwayOpacity = 0.5D;

    /// <summary>The offset, in milliseconds, of the halfway point of the fade.</summary>
    private const int HalfwayMilliseconds = 500;

    /// <summary>The scheduler tick, in milliseconds, that applies queued pause, resume and stop requests.</summary>
    private const int SchedulerTickMilliseconds = 20;

    /// <summary>Seeking a storyboard changes the animated opacity of its element, once time advances.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AnimatedOpacityFollowsTheClockAtHalfway()
    {
        var opacity = 0D;
        Run((time, dispatcher) =>
        {
            var element = new Border();
            var storyboard = CreateOpacityStoryboard();
            storyboard.Begin(element, true);
            storyboard.SeekAlignedToLastTick(element, TimeSpan.Zero, TimeSeekOrigin.BeginTime);
            Advance(time, dispatcher, HalfwayMilliseconds);
            opacity = element.Opacity;
        });

        await Assert.That(Math.Abs(opacity - HalfwayOpacity) < Tolerance).IsTrue();
    }

    /// <summary>A pause and a resume take effect on the next dispatcher tick.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PauseAndResumeTakeEffectOnTheNextTick()
    {
        var paused = false;
        var pausedAfterResume = true;
        Run((time, dispatcher) =>
        {
            var element = new Border();
            var storyboard = CreateOpacityStoryboard();
            storyboard.Begin(element, true);
            storyboard.SeekAlignedToLastTick(element, TimeSpan.Zero, TimeSeekOrigin.BeginTime);
            Advance(time, dispatcher, SchedulerTickMilliseconds);
            storyboard.Pause(element);
            Advance(time, dispatcher, SchedulerTickMilliseconds);
            paused = storyboard.GetIsPaused(element);
            storyboard.Resume(element);
            Advance(time, dispatcher, SchedulerTickMilliseconds);
            pausedAfterResume = storyboard.GetIsPaused(element);
        });

        await Assert.That(paused).IsTrue();
        await Assert.That(pausedAfterResume).IsFalse();
    }

    /// <summary>Stopping a storyboard returns its element to the stopped state on the next tick.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task StopReturnsTheElementToStopped()
    {
        var state = ClockState.Active;
        Run((time, dispatcher) =>
        {
            var element = new Border();
            var storyboard = CreateOpacityStoryboard();
            storyboard.Begin(element, true);
            storyboard.SeekAlignedToLastTick(element, TimeSpan.Zero, TimeSeekOrigin.BeginTime);
            Advance(time, dispatcher, SchedulerTickMilliseconds);
            storyboard.Stop(element);
            Advance(time, dispatcher, SchedulerTickMilliseconds);
            state = storyboard.GetCurrentState(element);
        });

        await Assert.That(state).IsEqualTo(ClockState.Stopped);
    }

    /// <summary>Creates a one-second opacity fade from one to zero.</summary>
    /// <returns>The storyboard.</returns>
    private static Storyboard CreateOpacityStoryboard()
    {
        DoubleAnimation animation = new(0D, TimeSpan.FromSeconds(1D));
        Storyboard.SetTargetProperty(animation, new("Opacity"));
        var storyboard = new Storyboard();
        storyboard.Children.Add(animation);
        return storyboard;
    }

    /// <summary>Advances manual time and drains the dispatcher.</summary>
    /// <param name="time">The manual time source.</param>
    /// <param name="dispatcher">The dispatcher to drain.</param>
    /// <param name="milliseconds">The virtual time to advance.</param>
    private static void Advance(ManualTime time, Dispatcher dispatcher, int milliseconds)
    {
        time.Advance(TimeSpan.FromMilliseconds(milliseconds));
        dispatcher.Pump();
    }

    /// <summary>Runs each playback scenario on an isolated dispatcher thread with manual time.</summary>
    /// <param name="action">The owner-thread scenario.</param>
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

    /// <summary>Provides manually advanced monotonic time for the dispatcher.</summary>
    private sealed class ManualTime : TimeProvider
    {
        /// <summary>Stores manually advanced monotonic test time.</summary>
        private long _ticks;

        /// <summary>Gets the manual timestamp frequency.</summary>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <summary>Reads manually advanced monotonic time.</summary>
        /// <returns>The current manual timestamp in ticks.</returns>
        public override long GetTimestamp() => _ticks;

        /// <summary>Advances the manual time.</summary>
        /// <param name="elapsed">The virtual time to advance.</param>
        internal void Advance(TimeSpan elapsed) => _ticks += elapsed.Ticks;
    }
}
