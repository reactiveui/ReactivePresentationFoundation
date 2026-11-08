// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks the lifetime of elements with pending size changes on a live dispatcher.</summary>
public sealed class FrameworkElementSizeNotificationLifetimeTests
{
    /// <summary>The slot that queues an initial size change for each detached element.</summary>
    private static readonly Rect Slot = new(0, 0, 40, 30);

    /// <summary>Checks that collecting the newest pending element leaves the older change deliverable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectedNewestSizeChangeDoesNotHideOlderNotification()
    {
        var retained = new FrameworkElement();
        var notifications = 0;
        Size deliveredSize = default;
        retained.SizeChanged += (_, args) =>
        {
            notifications++;
            deliveredSize = args.NewSize;
        };
        retained.Measure(Slot.Size);
        retained.Arrange(Slot);
        var abandoned = QueueAbandonedElement();
        ForceCollection();
        var wasCollected = !abandoned.TryGetTarget(out _);
        var beforeUpdate = notifications;

        retained.UpdateLayout();

        await Assert.That(wasCollected).IsTrue();
        await Assert.That(beforeUpdate).IsEqualTo(0);
        await Assert.That(notifications).IsEqualTo(1);
        await Assert.That(deliveredSize).IsEqualTo(Slot.Size);
    }

    /// <summary>Checks that UpdateLayout keeps its receiver alive during newer size callbacks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LastUseUpdateLayoutReceiverSurvivesCollectionInNewerNotification()
    {
        var result = DeliverDuringLastReceiverUse();

        await Assert.That(result.NewerNotifications).IsEqualTo(1);
        await Assert.That(result.OlderNotifications).IsEqualTo(1);
        await Assert.That(result.OlderNotifiedAfterCollection).IsTrue();
    }

    /// <summary>Calls the base API at the older element's last use while retaining the newer element.</summary>
    /// <returns>The delivery counts and whether collection preceded older delivery.</returns>
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.AggressiveOptimization)]
    private static (int OlderNotifications, int NewerNotifications, bool OlderNotifiedAfterCollection) DeliverDuringLastReceiverUse()
    {
        var olderNotifications = 0;
        var newerNotifications = 0;
        var olderNotifiedAfterCollection = false;
        var older = new FrameworkElement();
        older.SizeChanged += (_, _) =>
        {
            olderNotifications++;
            olderNotifiedAfterCollection = newerNotifications > 0;
        };
        older.Measure(Slot.Size);
        older.Arrange(Slot);

        var newer = new FrameworkElement();
        newer.SizeChanged += (_, _) =>
        {
            ForceCollection();
            newerNotifications++;
        };
        newer.Measure(Slot.Size);
        newer.Arrange(Slot);

        ((UIElement)older).UpdateLayout();
        GC.KeepAlive(newer);
        return (olderNotifications, newerNotifications, olderNotifiedAfterCollection);
    }

    /// <summary>Queues a size change for a detached element and returns only a weak reference to it.</summary>
    /// <returns>The weak target.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<FrameworkElement> QueueAbandonedElement()
    {
        var abandoned = new FrameworkElement();
        abandoned.Measure(Slot.Size);
        abandoned.Arrange(Slot);
        return new(abandoned);
    }

    /// <summary>Forces collection while the dispatcher has pending changes.</summary>
    [SuppressMessage("Performance", "PSH1021", Justification = "These weak queue lifetime tests require collection while size changes are pending on a live dispatcher.")]
    private static void ForceCollection()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }
}
