// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using RPF.Accessibility;
using RPF.Accessibility.Mirror;

namespace RPF.Platform.MacOS;

/// <summary>
/// The accessibility tree of one window: the node table, the mirror that keeps it current and the backend that turns changes into notifications.
/// It is built the first time AppKit asks the window for accessibility children, which happens only while an assistive technology is running, so a
/// window nobody inspects pays nothing.
/// </summary>
/// <param name="window">The window that is served.</param>
/// <param name="poster">Where the notifications go.</param>
[DebuggerDisplay("MacAccessibilityTree: {_store}")]
internal sealed class MacAccessibilityTree(Window window, IMacAccessibilityPoster poster) : IDisposable
{
    /// <summary>The name of the application when it has no entry assembly.</summary>
    private const string FallbackName = "RPF";

    /// <summary>The nodes, or null before the tree is built.</summary>
    private NodeStore? _store;

    /// <summary>The mirror, or null before the tree is built.</summary>
    private TreeMirror? _mirror;

    /// <summary>The requests of the mirror, or null before the tree is built.</summary>
    private MacMirrorRequests? _requests;

    /// <summary>Whether the tree was disposed, after which it is not built again.</summary>
    private bool _disposed;

    /// <summary>Gets the nodes, or null before the tree is built.</summary>
    internal NodeStore? Store => _store;

    /// <summary>Gets the requests that screen readers make, or null before the tree is built.</summary>
    internal IMacAccessibilityRequests? Requests => _requests;

    /// <inheritdoc/>
    public void Dispose()
    {
        _disposed = true;
        _mirror?.Dispose();
        _mirror = null;
        _requests = null;
        _store = null;
    }

    /// <summary>Builds the tree when it does not exist yet. It must run on the UI thread, because peers belong to it.</summary>
    /// <returns>Whether the tree exists; false when the caller is on another thread or the tree was disposed.</returns>
    internal bool EnsureStarted()
    {
        if (_mirror is not null)
        {
            return true;
        }

        if (_disposed || !window.Dispatcher.CheckAccess())
        {
            return false;
        }

        var store = new NodeStore(new MacAccessibilityBackend(poster));
        var mirror = new TreeMirror(store, window.Dispatcher, new MacWindowRootSource(window), new AccessibilityOptions());
        mirror.Start(System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name ?? FallbackName);
        _store = store;
        _requests = new(mirror.Requests);
        _mirror = mirror;
        return true;
    }

    /// <summary>Gets the node of the window that is served.</summary>
    /// <returns>The slot, or -1 when the tree is not built or the window has no node.</returns>
    internal int WindowSlot()
    {
        if (_store is not { } store)
        {
            return -1;
        }

        lock (store.Gate)
        {
            var roots = store.At(NodeStore.RootSlot).Children;
            return roots.Length > 0 ? roots[0] : -1;
        }
    }

    /// <summary>Gets the nodes at the top of the window, which are the children of the content view.</summary>
    /// <returns>The slots in order; empty when the tree is not built.</returns>
    internal int[] TopLevelSlots()
    {
        var windowSlot = WindowSlot();
        if (windowSlot < 0 || _store is not { } store)
        {
            return [];
        }

        lock (store.Gate)
        {
            return store.At(windowSlot).Children;
        }
    }

    /// <summary>Applies the changes the mirror has queued now, instead of at the next background batch of the dispatcher.</summary>
    internal void ProcessPending() => _mirror?.ProcessPending();

    /// <summary>Tells whether a node is still the node an element was made for.</summary>
    /// <param name="id">The id the element was made with.</param>
    /// <param name="slot">The slot, when the id still names a node.</param>
    /// <returns>Whether the node is alive.</returns>
    internal bool TryResolve(uint id, out int slot)
    {
        slot = -1;
        if (_store is not { } store)
        {
            return false;
        }

        lock (store.Gate)
        {
            return store.TryResolve(id, out slot);
        }
    }
}
