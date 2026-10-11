// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks the RPF observable for the computed FrameworkElement actual size.</summary>
public sealed class FrameworkElementActualSizeObservationTests
{
    /// <summary>Checks that fresh subscriptions replay the live value and established subscriptions await layout notifications.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ActualWidthObservationReplaysLiveSizeBeforeDeferredNotification()
    {
        const double InitialWidth = 40;
        const double SlotHeight = 30;
        const double ResizedWidth = 60;
        var initialSlot = new Rect(0, 0, InitialWidth, SlotHeight);
        var resizedSlot = new Rect(0, 0, ResizedWidth, SlotHeight);
        var element = new FrameworkElement();
        element.Measure(resizedSlot.Size);
        element.Arrange(initialSlot);

        List<double> established = [];
        var width = element.ObserveValue(FrameworkElement.ActualWidthProperty);
        using var subscription = width.Subscribe(new Observer<object?>(value => established.Add((double)value!)));
        var firstReplay = established.ToArray();
        element.UpdateLayout();

        element.Arrange(resizedSlot);
        var beforeResizeNotification = established.ToArray();
        List<double> recent = [];
        using var recentSubscription = width.Subscribe(new Observer<object?>(value => recent.Add((double)value!)));
        var latestReplay = recent.ToArray();
        element.UpdateLayout();

        await Assert.That(firstReplay.SequenceEqual([0D])).IsTrue();
        await Assert.That(beforeResizeNotification.SequenceEqual([0D, initialSlot.Width])).IsTrue();
        await Assert.That(latestReplay.SequenceEqual([resizedSlot.Width])).IsTrue();
        await Assert.That(established.SequenceEqual([0D, initialSlot.Width, resizedSlot.Width])).IsTrue();
    }
}
