// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks synchronous startup stages independently calibrated against native WPF.</summary>
public sealed partial class CurrentValueAnimation296Tests
{
    /// <summary>The metadata count after an inactive clock is attached.</summary>
    private const int StartupAttachmentCoercions = 2;

    /// <summary>The metadata count after the first aligned seek evaluates animation.</summary>
    private const int StartupActiveCoercions = 3;

    /// <summary>Creation and Begin defer timeline evaluation until an aligned seek or timing tick.</summary>
    /// <param name="raw">The independently selected local base.</param>
    /// <returns>The asynchronous assertions after all synchronous observations.</returns>
    [Test]
    [Arguments(Zero)]
    [Arguments(Raw)]
    public async Task ClockStartupDefersInitialEvaluation(double raw)
    {
        var target = new CoercionTarget(Zero);
        var property = CoercionTarget.ValueProperty;
        target.SetValue(property, raw);
        CountingAnimation.Evaluations = 0;
        CountingAnimation.Failure = null;
        var clock = new CountingAnimation { From = Animated, To = Animated, Duration = TimeSpan.FromMinutes(DurationMinutes) }.CreateClock();
        var created = (clock.CurrentState, clock.CurrentTime, target.Coercions, CountingAnimation.Evaluations);
        target.ApplyAnimationClock(property, clock);
        var attached = ((double)target.GetValue(property)!, (double)target.GetAnimationBaseValue(property)!, target.Coercions, CountingAnimation.Evaluations);
        clock.Controller!.Begin();
        var begun = (clock.CurrentState, clock.CurrentTime, target.Coercions, CountingAnimation.Evaluations);
        clock.Controller.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(SeekMilliseconds), TimeSeekOrigin.BeginTime);
        var active = (clock.CurrentState, (double)target.GetValue(property)!, (double)target.GetAnimationBaseValue(property)!, target.Coercions, CountingAnimation.Evaluations);
        target.ApplyAnimationClock(property, null);
        clock.Controller.Stop();

        await Assert.That(created).IsEqualTo((ClockState.Stopped, (TimeSpan?)null, 1, 0));
        await Assert.That(attached).IsEqualTo((raw, raw, StartupAttachmentCoercions, 0));
        await Assert.That(begun).IsEqualTo((ClockState.Stopped, (TimeSpan?)null, StartupAttachmentCoercions, 0));
        await Assert.That(active).IsEqualTo((ClockState.Active, Animated, raw, StartupActiveCoercions, 1));
    }
}
