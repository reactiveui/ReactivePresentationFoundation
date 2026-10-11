// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Media.Animation;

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
        ManualDispatcher.Run((time, dispatcher) =>
        {
            var element = new Border();
            var storyboard = CreateOpacityStoryboard();
            storyboard.Begin(element, true);
            storyboard.SeekAlignedToLastTick(element, TimeSpan.Zero, TimeSeekOrigin.BeginTime);
            ManualDispatcher.Advance(time, dispatcher, HalfwayMilliseconds);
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
        ManualDispatcher.Run((time, dispatcher) =>
        {
            var element = new Border();
            var storyboard = CreateOpacityStoryboard();
            storyboard.Begin(element, true);
            storyboard.SeekAlignedToLastTick(element, TimeSpan.Zero, TimeSeekOrigin.BeginTime);
            ManualDispatcher.Advance(time, dispatcher, SchedulerTickMilliseconds);
            storyboard.Pause(element);
            ManualDispatcher.Advance(time, dispatcher, SchedulerTickMilliseconds);
            paused = storyboard.GetIsPaused(element);
            storyboard.Resume(element);
            ManualDispatcher.Advance(time, dispatcher, SchedulerTickMilliseconds);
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
        ManualDispatcher.Run((time, dispatcher) =>
        {
            var element = new Border();
            var storyboard = CreateOpacityStoryboard();
            storyboard.Begin(element, true);
            storyboard.SeekAlignedToLastTick(element, TimeSpan.Zero, TimeSeekOrigin.BeginTime);
            ManualDispatcher.Advance(time, dispatcher, SchedulerTickMilliseconds);
            storyboard.Stop(element);
            ManualDispatcher.Advance(time, dispatcher, SchedulerTickMilliseconds);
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
}
