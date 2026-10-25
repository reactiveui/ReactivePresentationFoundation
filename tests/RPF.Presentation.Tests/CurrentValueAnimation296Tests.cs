// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks current assignments against independently observed active native animation values.</summary>
[NotInParallel]
public sealed partial class CurrentValueAnimation296Tests
{
    /// <summary>The independently specified zero raw value.</summary>
    private const double Zero = 0;

    /// <summary>The independently specified active animation output.</summary>
    private const double Animated = 0.4;

    /// <summary>The independently specified distinct current proposal.</summary>
    private const double Proposed = 0.6;

    /// <summary>The independently specified nonzero raw value.</summary>
    private const double Raw = 0.8;

    /// <summary>The bounded clock duration in minutes.</summary>
    private const int DurationMinutes = 1;

    /// <summary>The synchronous seek offset in milliseconds.</summary>
    private const int SeekMilliseconds = 1;

    /// <summary>A current proposal overrides active animation unless it equals the unmodified animated output.</summary>
    /// <param name="raw">The actual local source.</param>
    /// <param name="proposal">The requested current value.</param>
    /// <param name="hasCurrent">The independently observed native current ownership.</param>
    /// <returns>The asynchronous assertions after synchronous snapshot capture.</returns>
    [Test]
    [Arguments(Zero, Zero, true)]
    [Arguments(Zero, Proposed, true)]
    [Arguments(Zero, Animated, false)]
    [Arguments(Raw, Raw, true)]
    [Arguments(Raw, Proposed, true)]
    [Arguments(Raw, Animated, false)]
    public async Task CurrentProposalComposesAboveActiveAnimation(double raw, double proposal, bool hasCurrent)
    {
        var target = new SolidColorBrush();
        target.SetValue(Brush.OpacityProperty, raw);
        var clock = new DoubleAnimation(Animated, Animated, new Duration(TimeSpan.FromMinutes(DurationMinutes))).CreateClock();
        target.ApplyAnimationClock(Brush.OpacityProperty, clock);
        clock.Controller!.Begin();
        clock.Controller.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(SeekMilliseconds), TimeSeekOrigin.BeginTime);
        var before = target.Opacity;
        target.SetCurrentValue(Brush.OpacityProperty, proposal);
        var effective = target.Opacity;
        var baseValue = target.GetAnimationBaseValue(Brush.OpacityProperty);
        var local = target.ReadLocalValue(Brush.OpacityProperty);
        target.ApplyAnimationClock(Brush.OpacityProperty, null);

        await Assert.That(before).IsEqualTo(Animated);
        await Assert.That(effective).IsEqualTo(proposal);
        await Assert.That(baseValue).IsEqualTo(hasCurrent ? proposal : raw);
        await Assert.That(local).IsEqualTo(hasCurrent ? proposal : raw);
    }
}
