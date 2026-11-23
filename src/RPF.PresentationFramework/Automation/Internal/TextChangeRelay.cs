// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;

namespace MS.Internal.Automation;

/// <summary>Raises the text changed event of the text pattern for a peer when the text of a surface changes, without keeping the peer alive.</summary>
internal sealed class TextChangeRelay
{
    /// <summary>The peer that raises the event.</summary>
    private readonly WeakReference<AutomationPeer> _peer;

    /// <summary>The subscription to the changes of the text, or null before it is made.</summary>
    private IDisposable? _subscription;

    /// <summary>Initializes a new instance of the <see cref="TextChangeRelay"/> class.</summary>
    /// <param name="peer">The peer that raises the event.</param>
    private TextChangeRelay(AutomationPeer peer) => _peer = new(peer);

    /// <summary>Starts to relay the changes of the text of a surface.</summary>
    /// <param name="peer">The peer that raises the event.</param>
    /// <param name="surface">The text.</param>
    /// <returns>True when the surface reports changes and the relay follows them.</returns>
    internal static bool Attach(AutomationPeer peer, IFlowTextSurface surface)
    {
        TextChangeRelay relay = new(peer);
        relay._subscription = surface.ObserveTextChanges(relay.Changed);
        return relay._subscription is not null;
    }

    /// <summary>Raises the event for the peer, or stops the relay when the peer is gone.</summary>
    private void Changed()
    {
        if (_peer.TryGetTarget(out var peer))
        {
            peer.RaiseAutomationEvent(AutomationEvents.TextPatternOnTextChanged);
            return;
        }

        _subscription?.Dispose();
    }
}
