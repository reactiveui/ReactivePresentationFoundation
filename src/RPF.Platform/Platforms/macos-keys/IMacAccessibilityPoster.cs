// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.MacOS;

/// <summary>Where the macOS backend sends its notifications. The Cocoa host posts them with <c>NSAccessibilityPostNotification</c>; tests record them.</summary>
internal interface IMacAccessibilityPoster
{
    /// <summary>Posts a notification about an element.</summary>
    /// <param name="target">The node the notification is about; the host finds or makes its Cocoa element.</param>
    /// <param name="notification">The notification.</param>
    void Post(MacAccessibilityTag target, MacNotification notification);

    /// <summary>Asks for a message to be spoken.</summary>
    /// <param name="target">The node the message is about.</param>
    /// <param name="message">The message.</param>
    /// <param name="priority">The priority: <see cref="MacAccessibilityNames.PoliteAnnouncementPriority"/> or <see cref="MacAccessibilityNames.AssertiveAnnouncementPriority"/>.</param>
    void Announce(MacAccessibilityTag target, string message, int priority);
}
