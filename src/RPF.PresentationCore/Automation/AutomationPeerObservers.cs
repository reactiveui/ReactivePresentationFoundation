// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

namespace RPF.Presentation.Automation;

/// <summary>Holds the registered peer observers; with none registered every notification costs one volatile read.</summary>
public static class AutomationPeerObservers
{
    /// <summary>Serializes registration changes.</summary>
    private static readonly MediaFrameLock Gate = new();

    /// <summary>Stores the observers; replaced whole so notifications read it without locking.</summary>
    private static IAutomationPeerObserver[] _observers = [];

    /// <summary>Gets a value indicating whether any observer is registered or an in-process automation client is listening.</summary>
    public static bool HasObservers => Volatile.Read(ref _observers).Length != 0 || AutomationInteropProvider.ClientsAreListening;

    /// <summary>Registers an observer.</summary>
    /// <param name="observer">The observer.</param>
    /// <returns>A handle that unregisters the observer when disposed.</returns>
    public static IDisposable Register(IAutomationPeerObserver observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        lock (Gate)
        {
            var current = _observers;
            var next = new IAutomationPeerObserver[current.Length + 1];
            current.CopyTo(next, 0);
            next[current.Length] = observer;
            Volatile.Write(ref _observers, next);
        }

        return new Registration(observer);
    }

    /// <summary>Gets whether anything listens for an event: an observer, an in-process client, or a client of the platform that asked for the event.</summary>
    /// <param name="eventId">The event.</param>
    /// <returns><see langword="true"/> when the event has a listener.</returns>
    internal static bool HasListener(AutomationEvents eventId) => Volatile.Read(ref _observers).Length != 0 || AutomationInteropBridge.IsListening(eventId);

    /// <summary>Reports that a peer may have changed.</summary>
    /// <param name="peer">The peer.</param>
    /// <param name="invalidation">How much of the tree below it may have changed.</param>
    internal static void Invalidate(AutomationPeer peer, AutomationPeerInvalidation invalidation)
    {
        foreach (var observer in Volatile.Read(ref _observers))
        {
            observer.PeerInvalidated(peer, invalidation);
        }

        AutomationInteropBridge.Structure(peer, invalidation);
    }

    /// <summary>Reports that the set of top-level windows changed.</summary>
    internal static void NotifyRootsChanged()
    {
        foreach (var observer in Volatile.Read(ref _observers))
        {
            observer.RootsChanged();
        }
    }

    /// <summary>Reports a property change.</summary>
    /// <param name="peer">The peer.</param>
    /// <param name="automationProperty">The property.</param>
    /// <param name="oldValue">The previous value.</param>
    /// <param name="newValue">The new value.</param>
    internal static void RaisePropertyChanged(AutomationPeer peer, AutomationProperty automationProperty, object? oldValue, object? newValue)
    {
        if (Equals(oldValue, newValue))
        {
            return;
        }

        foreach (var observer in Volatile.Read(ref _observers))
        {
            observer.PropertyChanged(peer, automationProperty, oldValue, newValue);
        }

        AutomationInteropBridge.PropertyChanged(peer, automationProperty, oldValue, newValue);
    }

    /// <summary>Reports an automation event.</summary>
    /// <param name="peer">The peer.</param>
    /// <param name="eventId">The event.</param>
    /// <param name="args">The data to hand to the in-process client with the event, or null for the plain event.</param>
    internal static void RaiseEvent(AutomationPeer peer, AutomationEvents eventId, AutomationEventArgs? args = null)
    {
        foreach (var observer in Volatile.Read(ref _observers))
        {
            observer.EventRaised(peer, eventId);
        }

        AutomationInteropBridge.Event(peer, eventId, args);
    }

    /// <summary>Reports a notification.</summary>
    /// <param name="peer">The peer.</param>
    /// <param name="kind">The notification kind.</param>
    /// <param name="processing">The processing order.</param>
    /// <param name="displayString">The text.</param>
    /// <param name="activityId">The activity identifier.</param>
    internal static void RaiseNotification(AutomationPeer peer, AutomationNotificationKind kind, AutomationNotificationProcessing processing, string displayString, string activityId)
    {
        foreach (var observer in Volatile.Read(ref _observers))
        {
            observer.NotificationRaised(peer, kind, processing, displayString, activityId);
        }

        AutomationInteropBridge.Notification(peer, kind, processing, displayString, activityId);
    }

    /// <summary>Unregisters one observer exactly once.</summary>
    private sealed class Registration : IDisposable
    {
        /// <summary>The registered observer, or null once disposed.</summary>
        private IAutomationPeerObserver? _observer;

        /// <summary>Initializes a new instance of the <see cref="Registration"/> class.</summary>
        /// <param name="observer">The observer.</param>
        internal Registration(IAutomationPeerObserver observer) => _observer = observer;

        /// <inheritdoc/>
        public void Dispose()
        {
            var observer = Interlocked.Exchange(ref _observer, null);
            Remove(observer);
        }

        /// <summary>Removes an observer from the shared list.</summary>
        /// <param name="observer">The observer.</param>
        private static void Remove(IAutomationPeerObserver? observer)
        {
            lock (Gate)
            {
                var index = observer is null ? -1 : Array.IndexOf(_observers, observer);
                if (index < 0)
                {
                    return;
                }

                var next = new IAutomationPeerObserver[_observers.Length - 1];
                Array.Copy(_observers, 0, next, 0, index);
                Array.Copy(_observers, index + 1, next, index, next.Length - index);
                Volatile.Write(ref _observers, next);
            }
        }
    }
}
