// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Carries the automation event identifier for automation event notifications.</summary>
public class AutomationEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="AutomationEventArgs"/> class.</summary>
    /// <param name="eventId">The automation event.</param>
    public AutomationEventArgs(AutomationEvent eventId) => EventId = eventId;

    /// <summary>Gets the automation event that was raised.</summary>
    public AutomationEvent EventId { get; }
}
