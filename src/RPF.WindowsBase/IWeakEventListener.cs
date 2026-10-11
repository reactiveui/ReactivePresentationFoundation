// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Receives an event forwarded by a recognized event manager.</summary>
public interface IWeakEventListener
{
    /// <summary>Routes an event to an interested listener.</summary>
    /// <param name="managerType">The identity of the forwarding event manager.</param>
    /// <param name="sender">The event source supplied by that manager.</param>
    /// <param name="e">The forwarded event arguments.</param>
    /// <returns>Whether this listener recognized and handled the forwarded event.</returns>
    bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e);
}
