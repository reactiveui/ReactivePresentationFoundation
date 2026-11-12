// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Carries a notification for automation clients to announce.</summary>
public sealed class NotificationEventArgs : AutomationEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="NotificationEventArgs"/> class.</summary>
    /// <param name="notificationKind">The kind of notification.</param>
    /// <param name="notificationProcessing">How clients order the notification among others.</param>
    /// <param name="displayString">The text of the notification.</param>
    /// <param name="activityId">The identifier that groups related notifications.</param>
    public NotificationEventArgs(AutomationNotificationKind notificationKind, AutomationNotificationProcessing notificationProcessing, string displayString, string activityId)
        : base(AutomationElementIdentifiers.NotificationEvent)
    {
        NotificationKind = notificationKind;
        NotificationProcessing = notificationProcessing;
        DisplayString = displayString;
        ActivityId = activityId;
    }

    /// <summary>Gets the kind of notification.</summary>
    public AutomationNotificationKind NotificationKind { get; }

    /// <summary>Gets how clients order the notification among others.</summary>
    public AutomationNotificationProcessing NotificationProcessing { get; }

    /// <summary>Gets the text of the notification.</summary>
    public string DisplayString { get; }

    /// <summary>Gets the identifier that groups related notifications.</summary>
    public string ActivityId { get; }
}
