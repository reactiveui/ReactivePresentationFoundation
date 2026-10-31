// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the lost focus weak event manager delivers and releases element notifications.</summary>
[NotInParallel]
public sealed class LostFocusEventManagerTests
{
    /// <summary>Handlers added through the manager receive lost focus notifications from the element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandlerReceivesLostFocusFromElement()
    {
        var element = new Border();
        var sources = new List<object?>();
        EventHandler<RoutedEventArgs> handler = (sender, _) => sources.Add(sender);
        LostFocusEventManager.AddHandler(element, handler);
        element.RaiseEvent(new(FocusManager.LostFocusEvent));
        await Assert.That(sources.Count).IsEqualTo(1);
        await Assert.That(sources[0]).IsSameReferenceAs(element);
        GC.KeepAlive(handler);
    }

    /// <summary>Removing a handler stops further lost focus notifications.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovedHandlerReceivesNoFurtherNotifications()
    {
        var element = new Border();
        var calls = 0;
        EventHandler<RoutedEventArgs> handler = (_, _) => calls++;
        LostFocusEventManager.AddHandler(element, handler);
        LostFocusEventManager.RemoveHandler(element, handler);
        element.RaiseEvent(new(FocusManager.LostFocusEvent));
        await Assert.That(calls).IsEqualTo(0);
        GC.KeepAlive(handler);
    }

    /// <summary>Weak listeners receive lost focus notifications until they are removed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WeakListenerReceivesNotificationsUntilRemoved()
    {
        var element = new Border();
        var listener = new CountingListener();
        LostFocusEventManager.AddListener(element, listener);
        element.RaiseEvent(new(FocusManager.LostFocusEvent));
        await Assert.That(listener.Count).IsEqualTo(1);
        await Assert.That(listener.ManagerType).IsEqualTo(typeof(LostFocusEventManager));
        LostFocusEventManager.RemoveListener(element, listener);
        element.RaiseEvent(new(FocusManager.LostFocusEvent));
        await Assert.That(listener.Count).IsEqualTo(1);
        GC.KeepAlive(listener);
    }

    /// <summary>Null handlers and listeners are rejected before any listener state changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullArgumentsAreRejected()
    {
        var element = new Border();
        await Assert.That(static () => LostFocusEventManager.AddHandler(new Border(), null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => LostFocusEventManager.RemoveHandler(new Border(), null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => LostFocusEventManager.AddListener(new Border(), null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => LostFocusEventManager.RemoveListener(new Border(), null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => LostFocusEventManager.AddListener(null!, new CountingListener())).Throws<ArgumentNullException>();
        GC.KeepAlive(element);
    }

    /// <summary>Records weak event deliveries for assertions.</summary>
    private sealed class CountingListener : IWeakEventListener
    {
        /// <summary>Gets the number of deliveries received.</summary>
        public int Count { get; private set; }

        /// <summary>Gets the manager type that delivered the most recent event.</summary>
        public Type? ManagerType { get; private set; }

        /// <inheritdoc/>
        public bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
        {
            ManagerType = managerType;
            Count++;
            return true;
        }
    }
}
