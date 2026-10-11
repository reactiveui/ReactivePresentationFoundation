// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;

namespace RPF.Presentation.Automation;

/// <summary>Reads the peer tree for code that only observes it, such as an accessibility backend. This is an RPF extension; WPF has no equivalent.</summary>
public static class AutomationPeerTree
{
    /// <summary>Gets the child peers without allocating, because the list <c>GetChildren</c> returns may be changed by its caller.</summary>
    /// <param name="peer">The peer.</param>
    /// <returns>The cached children, in order. They stay valid until the peer's child cache is reset.</returns>
    public static ReadOnlySpan<AutomationPeer> GetChildren(AutomationPeer peer)
    {
        ArgumentNullException.ThrowIfNull(peer);
        return peer.GetChildrenForRead();
    }
}
