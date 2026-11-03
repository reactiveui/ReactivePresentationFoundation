// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the storyboard attached properties and its state before playback.</summary>
public sealed class StoryboardTests
{
    /// <summary>The target name attached to an animation is read back unchanged.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TargetNameRoundTrips()
    {
        DoubleAnimation animation = new();

        Storyboard.SetTargetName(animation, "target");

        await Assert.That(Storyboard.GetTargetName(animation)).IsEqualTo("target");
    }

    /// <summary>The target property path attached to an animation is read back as the same instance.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TargetPropertyRoundTrips()
    {
        DoubleAnimation animation = new();
        PropertyPath path = new("Opacity");

        Storyboard.SetTargetProperty(animation, path);

        await Assert.That(Storyboard.GetTargetProperty(animation)).IsSameReferenceAs(path);
    }

    /// <summary>A storyboard that has not begun reports a stopped, unpaused state.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task UnstartedStoryboardReportsStopped()
    {
        Storyboard storyboard = new();

        await Assert.That(storyboard.GetCurrentState()).IsEqualTo(ClockState.Stopped);
        await Assert.That(storyboard.GetIsPaused()).IsFalse();
        await Assert.That(storyboard.GetCurrentTime()).IsEqualTo(TimeSpan.Zero);
    }

    /// <summary>Cloning a storyboard returns a separate storyboard.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task CloneReturnsASeparateStoryboard()
    {
        Storyboard storyboard = new();

        await Assert.That(storyboard.Clone()).IsNotSameReferenceAs(storyboard);
    }
}
