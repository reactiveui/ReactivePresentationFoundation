// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/Internal/Automation/ElementProxy.cs.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

/// <summary>The fragment navigation of the provider: tree navigation, runtime identifiers and focus, marshalled to the thread of the peer.</summary>
internal sealed partial class AutomationPeerProvider
{
    /// <summary>The source of the second number of the runtime identifiers.</summary>
    private static int _nextRuntimeId;

    /// <summary>Stores the runtime identifier of the peer.</summary>
    private int[]? _runtimeId;

    /// <inheritdoc/>
    public Rect BoundingRectangle => OnPeerThread(() => Peer.GetBoundingRectangle());

    /// <inheritdoc/>
    public IRawElementProviderFragmentRoot FragmentRoot => OnPeerThread(FindRoot)!;

    /// <inheritdoc/>
    public IRawElementProviderFragment Navigate(NavigateDirection direction) => OnPeerThread(() => NavigateCore(direction))!;

    /// <inheritdoc/>
    public int[] GetRuntimeId()
    {
        if (Volatile.Read(ref _runtimeId) is { } existing)
        {
            return (int[])existing.Clone();
        }

        int[] created = [AutomationInteropProvider.AppendRuntimeId, Interlocked.Increment(ref _nextRuntimeId)];
        var winner = Interlocked.CompareExchange(ref _runtimeId, created, null) ?? created;
        return (int[])winner.Clone();
    }

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetEmbeddedFragmentRoots() => null!;

    /// <inheritdoc/>
    public void SetFocus() => OnPeerThread(() =>
    {
        Peer.SetFocus();
        return true;
    });

    /// <inheritdoc/>
    public IRawElementProviderFragment ElementProviderFromPoint(double x, double y) => OnPeerThread(() =>
    {
        var hit = Peer.GetPeerFromPoint(new(x, y));
        return hit is null ? null : ProviderOf(hit);
    })!;

    /// <inheritdoc/>
    public IRawElementProviderFragment GetFocus() => OnPeerThread(() =>
    {
        var focused = FindFocused(Peer);
        return focused is null ? null : ProviderOf(focused);
    })!;

    /// <summary>Gets the provider of a peer.</summary>
    /// <param name="peer">The peer.</param>
    /// <returns>The provider that presents the peer.</returns>
    internal static AutomationPeerProvider ProviderOf(AutomationPeer peer) => peer.GetProvider();

    /// <summary>Finds the deepest peer at or below a peer that has keyboard focus.</summary>
    /// <param name="peer">The peer to start from.</param>
    /// <returns>The focused peer, or null when none has focus.</returns>
    private static AutomationPeer? FindFocused(AutomationPeer peer)
    {
        var children = peer.GetChildren();
        for (var index = 0; index < children.Count; index++)
        {
            if (FindFocused(children[index]) is { } found)
            {
                return found;
            }
        }

        return peer.HasKeyboardFocus() ? peer : null;
    }

    /// <summary>Runs work on the thread of the dispatcher that owns the peer, as the WPF element proxy does.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="work">The work.</param>
    /// <returns>The result of the work.</returns>
    private T OnPeerThread<T>(Func<T> work)
    {
        var dispatcher = Peer.Dispatcher;
        return dispatcher.CheckAccess() ? work() : dispatcher.Invoke(work);
    }

    /// <summary>Finds the provider of the topmost ancestor of the peer.</summary>
    /// <returns>The root provider.</returns>
    private AutomationPeerProvider FindRoot()
    {
        var peer = Peer;
        while (peer.GetParent() is { } parent)
        {
            peer = parent;
        }

        return ProviderOf(peer);
    }

    /// <summary>Moves from the peer in a direction.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>The provider of the peer reached, or null.</returns>
    private IRawElementProviderFragment? NavigateCore(NavigateDirection direction)
    {
        if (direction == NavigateDirection.Parent)
        {
            return Peer.GetParent() is { } parent ? ProviderOf(parent) : null;
        }

        if (direction is NavigateDirection.FirstChild or NavigateDirection.LastChild)
        {
            if (Peer.IsInteropPeer)
            {
                return Peer.GetInteropChild();
            }

            var children = Peer.GetChildren();
            if (children.Count == 0)
            {
                return null;
            }

            return ProviderOf(children[direction == NavigateDirection.FirstChild ? 0 : children.Count - 1]);
        }

        return NavigateToSibling(direction == NavigateDirection.NextSibling ? 1 : -1);
    }

    /// <summary>Moves to a sibling of the peer.</summary>
    /// <param name="step">One for the next sibling, minus one for the previous.</param>
    /// <returns>The provider of the sibling, or null when there is none.</returns>
    private AutomationPeerProvider? NavigateToSibling(int step)
    {
        if (Peer.GetParent() is not { } parent)
        {
            return null;
        }

        var siblings = parent.GetChildren();
        var index = siblings.IndexOf(Peer);
        var target = index + step;
        return index < 0 || target < 0 || target >= siblings.Count ? null : ProviderOf(siblings[target]);
    }
}
