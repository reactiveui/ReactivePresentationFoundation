// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the begin and control trigger actions for storyboards.</summary>
public sealed class StoryboardActionTests
{
    /// <summary>The scheduler tick, in milliseconds, that applies queued pause requests.</summary>
    private const int SchedulerTickMilliseconds = 20;

    /// <summary>The storyboard fades for one second.</summary>
    private static readonly TimeSpan FadeDuration = TimeSpan.FromSeconds(1D);

    /// <summary>A begin action keeps its storyboard, name and handoff policy.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task BeginStoryboardKeepsItsProperties()
    {
        var storyboard = new Storyboard();
        BeginStoryboard action = new() { Storyboard = storyboard, Name = "fade" };

        await Assert.That(action.Storyboard).IsSameReferenceAs(storyboard);
        await Assert.That(action.Name).IsEqualTo("fade");
        await Assert.That(action.HandoffBehavior).IsEqualTo(HandoffBehavior.SnapshotAndReplace);
    }

    /// <summary>A seek action serializes its offset only when it is not zero.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task SeekStoryboardSerializesOnlyANonZeroOffset()
    {
        SeekStoryboard action = new();

        await Assert.That(action.ShouldSerializeOffset()).IsFalse();
        await Assert.That(action.Origin).IsEqualTo(TimeSeekOrigin.BeginTime);

        action.Offset = FadeDuration;

        await Assert.That(action.ShouldSerializeOffset()).IsTrue();
    }

    /// <summary>A speed action defaults to normal speed.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task SetStoryboardSpeedRatioDefaultsToNormalSpeed()
    {
        SetStoryboardSpeedRatio action = new();

        await Assert.That(action.SpeedRatio).IsEqualTo(1D);
    }

    /// <summary>A control action with no matching begin action does nothing.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ControlActionWithoutAMatchingBeginDoesNothing()
    {
        PauseStoryboard action = new() { BeginStoryboardName = "missing" };
        var element = new Border();

        Invoke(action, element);

        await Assert.That(new Storyboard().GetIsPaused(element)).IsFalse();
    }

    /// <summary>A pause action pauses the storyboard that a named begin action started.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PauseActionPausesTheNamedStoryboard()
    {
        var paused = false;
        ManualDispatcher.Run((time, dispatcher) =>
        {
            var element = new Border();
            var storyboard = CreateFade();
            BeginStoryboard begin = new() { Storyboard = storyboard, Name = "fade" };
            Invoke(begin, element);
            storyboard.SeekAlignedToLastTick(element, TimeSpan.Zero, TimeSeekOrigin.BeginTime);
            ManualDispatcher.Advance(time, dispatcher, SchedulerTickMilliseconds);
            Invoke(new PauseStoryboard { BeginStoryboardName = "fade" }, element);
            ManualDispatcher.Advance(time, dispatcher, SchedulerTickMilliseconds);
            paused = storyboard.GetIsPaused(element);
        });

        await Assert.That(paused).IsTrue();
    }

    /// <summary>Creates a one-second opacity fade from one to zero.</summary>
    /// <returns>The storyboard.</returns>
    private static Storyboard CreateFade()
    {
        DoubleAnimation animation = new(0D, FadeDuration);
        Storyboard.SetTargetProperty(animation, new("Opacity"));
        var storyboard = new Storyboard();
        storyboard.Children.Add(animation);
        return storyboard;
    }

    /// <summary>Invokes a trigger action on an element, as a fired trigger does.</summary>
    /// <param name="action">The trigger action.</param>
    /// <param name="element">The element whose trigger fired.</param>
    private static void Invoke(TriggerAction action, FrameworkElement element) =>
        typeof(TriggerAction).GetMethod(nameof(Invoke), BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(action, [element]);
}
