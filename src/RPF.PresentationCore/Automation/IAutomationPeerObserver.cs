// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;

namespace RPF.Presentation.Automation;

/// <summary>Receives automation notifications on the UI thread so a platform accessibility bridge can mirror the peer tree.</summary>
/// <remarks>This is an RPF extension point with no WPF equivalent. WPF delivers the same information to native UI Automation clients through window messages, which do not exist on Linux.</remarks>
public interface IAutomationPeerObserver
{
    /// <summary>Called when a peer's data, or part of the tree below it, may have changed.</summary>
    /// <param name="peer">The changed peer.</param>
    /// <param name="invalidation">How much of the tree below the peer may have changed.</param>
    void PeerInvalidated(AutomationPeer peer, AutomationPeerInvalidation invalidation);

    /// <summary>Called when the set of top-level windows, which are the roots of the peer tree, changed.</summary>
    void RootsChanged();

    /// <summary>Called when a peer reports that one automation property changed.</summary>
    /// <param name="peer">The peer.</param>
    /// <param name="automationProperty">The changed property.</param>
    /// <param name="oldValue">The previous value.</param>
    /// <param name="newValue">The new value.</param>
    void PropertyChanged(AutomationPeer peer, AutomationProperty automationProperty, object? oldValue, object? newValue);

    /// <summary>Called when a peer raises an automation event.</summary>
    /// <param name="peer">The peer that supplies the event.</param>
    /// <param name="eventId">The event.</param>
    void EventRaised(AutomationPeer peer, AutomationEvents eventId);

    /// <summary>Called when a peer raises a notification for a screen reader to announce.</summary>
    /// <param name="peer">The peer.</param>
    /// <param name="kind">What kind of change the text describes.</param>
    /// <param name="processing">How the announcement is ordered.</param>
    /// <param name="displayString">The text to announce.</param>
    /// <param name="activityId">The activity identifier.</param>
    void NotificationRaised(AutomationPeer peer, AutomationNotificationKind kind, AutomationNotificationProcessing processing, string displayString, string activityId);
}
