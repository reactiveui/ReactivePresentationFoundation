// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

namespace RPF.Presentation.Automation;

/// <summary>Forwards what peers raise to the in-process automation client through <see cref="AutomationInteropProvider"/>, while a client listens.</summary>
internal static class AutomationInteropBridge
{
    /// <summary>Forwards an automation event.</summary>
    /// <param name="peer">The peer that supplies the event.</param>
    /// <param name="eventId">The event.</param>
    /// <param name="args">The data to hand to the client with the event, or null for the plain event.</param>
    internal static void Event(AutomationPeer peer, AutomationEvents eventId, AutomationEventArgs? args = null)
    {
        if (!AutomationInteropProvider.ClientsAreListening || ToEvent(eventId) is not { } automationEvent || !AutomationInteropProvider.IsEventAdvised(automationEvent.Id))
        {
            return;
        }

        // The event of a changed active text position always carries its range, so a plain one is not sent to a client.
        if (eventId == AutomationEvents.ActiveTextPositionChanged && args is not ActiveTextPositionChangedEventArgs)
        {
            return;
        }

        AutomationInteropProvider.RaiseAutomationEvent(automationEvent, peer.GetProvider(), args ?? new(automationEvent));
    }

    /// <summary>Forwards a property change.</summary>
    /// <param name="peer">The peer.</param>
    /// <param name="property">The property.</param>
    /// <param name="oldValue">The previous value.</param>
    /// <param name="newValue">The new value.</param>
    internal static void PropertyChanged(AutomationPeer peer, AutomationProperty property, object? oldValue, object? newValue)
    {
        if (!AutomationInteropProvider.ClientsAreListening || !AutomationInteropProvider.IsEventAdvised(AutomationElementIdentifiers.AutomationPropertyChangedEvent.Id))
        {
            return;
        }

        AutomationInteropProvider.RaiseAutomationPropertyChangedEvent(peer.GetProvider(), new(property, oldValue!, newValue!));
    }

    /// <summary>Forwards a change of the structure below a peer.</summary>
    /// <param name="peer">The peer.</param>
    /// <param name="invalidation">How much of the tree changed.</param>
    internal static void Structure(AutomationPeer peer, AutomationPeerInvalidation invalidation)
    {
        if (invalidation == AutomationPeerInvalidation.Data || !AutomationInteropProvider.ClientsAreListening
            || !AutomationInteropProvider.IsEventAdvised(AutomationElementIdentifiers.StructureChangedEvent.Id))
        {
            return;
        }

        var provider = peer.GetProvider();
        AutomationInteropProvider.RaiseStructureChangedEvent(provider, new(StructureChangeType.ChildrenInvalidated, provider.GetRuntimeId()));
    }

    /// <summary>Forwards a notification.</summary>
    /// <param name="peer">The peer.</param>
    /// <param name="kind">The kind of notification.</param>
    /// <param name="processing">How the announcement is ordered.</param>
    /// <param name="displayString">The text.</param>
    /// <param name="activityId">The activity identifier.</param>
    internal static void Notification(AutomationPeer peer, AutomationNotificationKind kind, AutomationNotificationProcessing processing, string displayString, string activityId)
    {
        if (!AutomationInteropProvider.ClientsAreListening || !AutomationInteropProvider.IsEventAdvised(AutomationElementIdentifiers.NotificationEvent.Id))
        {
            return;
        }

        AutomationInteropProvider.RaiseAutomationEvent(AutomationElementIdentifiers.NotificationEvent, peer.GetProvider(), new NotificationEventArgs(kind, processing, displayString, activityId));
    }

    /// <summary>Gets whether a client listens for an event of a peer: an in-process client listens for all, the platform core says which events its clients asked for.</summary>
    /// <param name="eventId">The peer event.</param>
    /// <returns><see langword="true"/> when a client listens for the event.</returns>
    internal static bool IsListening(AutomationEvents eventId)
    {
        var automationEvent = eventId switch
        {
            AutomationEvents.PropertyChanged => AutomationElementIdentifiers.AutomationPropertyChangedEvent,
            AutomationEvents.StructureChanged => AutomationElementIdentifiers.StructureChangedEvent,
            AutomationEvents.Notification => AutomationElementIdentifiers.NotificationEvent,
            _ => ToEvent(eventId),
        };
        return AutomationInteropProvider.ClientsAreListening && (automationEvent is null || AutomationInteropProvider.IsEventAdvised(automationEvent.Id));
    }

    /// <summary>Maps a peer event to the identifier of the automation event.</summary>
    /// <param name="eventId">The peer event.</param>
    /// <returns>The event, or null for events that are forwarded with their own data.</returns>
    private static AutomationEvent? ToEvent(AutomationEvents eventId) => eventId switch
    {
        AutomationEvents.ToolTipOpened => AutomationElementIdentifiers.ToolTipOpenedEvent,
        AutomationEvents.ToolTipClosed => AutomationElementIdentifiers.ToolTipClosedEvent,
        AutomationEvents.MenuOpened => AutomationElementIdentifiers.MenuOpenedEvent,
        AutomationEvents.MenuClosed => AutomationElementIdentifiers.MenuClosedEvent,
        AutomationEvents.AutomationFocusChanged => AutomationElementIdentifiers.AutomationFocusChangedEvent,
        AutomationEvents.InvokePatternOnInvoked => InvokePatternIdentifiers.InvokedEvent,
        AutomationEvents.SelectionItemPatternOnElementAddedToSelection => SelectionItemPatternIdentifiers.ElementAddedToSelectionEvent,
        AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection => SelectionItemPatternIdentifiers.ElementRemovedFromSelectionEvent,
        AutomationEvents.SelectionItemPatternOnElementSelected => SelectionItemPatternIdentifiers.ElementSelectedEvent,
        AutomationEvents.SelectionPatternOnInvalidated => SelectionPatternIdentifiers.InvalidatedEvent,
        AutomationEvents.TextPatternOnTextSelectionChanged => TextPatternIdentifiers.TextSelectionChangedEvent,
        AutomationEvents.TextPatternOnTextChanged => TextPatternIdentifiers.TextChangedEvent,
        AutomationEvents.AsyncContentLoaded => AutomationElementIdentifiers.AsyncContentLoadedEvent,
        AutomationEvents.InputReachedTarget => SynchronizedInputPatternIdentifiers.InputReachedTargetEvent,
        AutomationEvents.InputReachedOtherElement => SynchronizedInputPatternIdentifiers.InputReachedOtherElementEvent,
        AutomationEvents.InputDiscarded => SynchronizedInputPatternIdentifiers.InputDiscardedEvent,
        AutomationEvents.LiveRegionChanged => AutomationElementIdentifiers.LiveRegionChangedEvent,
        AutomationEvents.ActiveTextPositionChanged => AutomationElementIdentifiers.ActiveTextPositionChangedEvent,
        _ => null,
    };
}
