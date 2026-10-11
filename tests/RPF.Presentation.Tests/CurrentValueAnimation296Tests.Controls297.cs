// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks controller requests before a dispatcher timing publication.</summary>
public sealed partial class CurrentValueAnimation296Tests
{
    /// <summary>The active position before requesting a queued operation.</summary>
    private const int ControlActiveMilliseconds = 500;

    /// <summary>The independent aligned position that does not flush queued controls.</summary>
    private const int ControlAlignedMilliseconds = 10;

    /// <summary>The independent deferred seek position.</summary>
    private const int ControlQueuedMilliseconds = 200;

    /// <summary>The queued interactive speed used by the native control.</summary>
    private const double ControlQueuedSpeed = 0.5;

    /// <summary>Controller requests preserve actual published fields until timing advances.</summary>
    /// <param name="operation">The independently calibrated controller operation.</param>
    /// <param name="active">Whether an aligned seek first activates the clock.</param>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    [Arguments("Begin", false)]
    [Arguments("Begin", true)]
    [Arguments("Pause", false)]
    [Arguments("Pause", true)]
    [Arguments("Resume", false)]
    [Arguments("Resume", true)]
    [Arguments("Stop", false)]
    [Arguments("Stop", true)]
    [Arguments("SkipToFill", false)]
    [Arguments("SkipToFill", true)]
    [Arguments("SpeedRatio", false)]
    [Arguments("SpeedRatio", true)]
    [Arguments("Seek", false)]
    [Arguments("Seek", true)]
    [Arguments("Remove", false)]
    [Arguments("Remove", true)]
    public async Task ControllerRequestsPreservePublishedTiming(string operation, bool active)
    {
        var target = new CoercionTarget(Zero);
        var property = CoercionTarget.ValueProperty;
        target.SetValue(property, Raw);
        CountingAnimation.Failure = null;
        var clock = new CountingAnimation { From = Animated, To = Animated, Duration = TimeSpan.FromMinutes(DurationMinutes) }.CreateClock();
        target.ApplyAnimationClock(property, clock);
        if (active)
        {
            clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(ControlActiveMilliseconds), TimeSeekOrigin.BeginTime);
        }

        var removals = 0;
        clock.RemoveRequested += (_, _) => removals++;
        target.Coercions = 0;
        CountingAnimation.Evaluations = 0;
        var before = (clock.CurrentState, clock.CurrentTime, clock.IsPaused, clock.Controller!.SpeedRatio,
            (double)target.GetValue(property)!, target.Coercions, CountingAnimation.Evaluations, removals);
        RequestTimingControl(clock.Controller, operation);
        var immediate = (clock.CurrentState, clock.CurrentTime, clock.IsPaused, clock.Controller.SpeedRatio,
            (double)target.GetValue(property)!, target.Coercions, CountingAnimation.Evaluations, removals);
        var offset = TimeSpan.FromMilliseconds(ControlAlignedMilliseconds);
        clock.Controller.SeekAlignedToLastTick(offset, TimeSeekOrigin.BeginTime);
        var aligned = (clock.CurrentState, clock.CurrentTime, clock.IsPaused, clock.Controller.SpeedRatio,
            (double)target.GetValue(property)!, target.Coercions, CountingAnimation.Evaluations, removals);
        target.ApplyAnimationClock(property, null);
        clock.Controller.Stop();

        await Assert.That(immediate).IsEqualTo(before);
        await Assert.That(aligned).IsEqualTo((ClockState.Active, (TimeSpan?)offset, false, 1D, Animated, 1, 1, 0));
    }

    /// <summary>Calls the actual public controller without pumping dispatcher work.</summary>
    /// <param name="controller">The owning clock controller.</param>
    /// <param name="operation">The native-calibrated request.</param>
    private static void RequestTimingControl(ClockController controller, string operation)
    {
        Action request = operation switch
        {
            "Begin" => controller.Begin,
            "Pause" => controller.Pause,
            "Resume" => controller.Resume,
            "Stop" => controller.Stop,
            "SkipToFill" => controller.SkipToFill,
            "SpeedRatio" => () => controller.SpeedRatio = ControlQueuedSpeed,
            "Seek" => () => controller.Seek(TimeSpan.FromMilliseconds(ControlQueuedMilliseconds), TimeSeekOrigin.BeginTime),
            "Remove" => controller.Remove,
            _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, "Unknown native control case."),
        };
        request();
    }
}
