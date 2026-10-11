// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Threading;
using RPF.Presentation.Automation;

namespace RPF.Accessibility.Mirror;

/// <summary>
/// Keeps a <see cref="NodeStore"/> in step with the automation peer tree and tells the backend what changed. Everything here runs
/// on the UI thread, so peers are read without locks; only the short writes into the store take its lock. Changes arrive as invalidations,
/// are queued once per node, and are applied in one batch at background priority.
/// </summary>
[DebuggerDisplay("TreeMirror: {_store.Count} nodes")]
internal sealed class TreeMirror : IAutomationPeerObserver, IDisposable
{
    /// <summary>The dispatcher of the UI thread.</summary>
    private readonly Dispatcher _dispatcher;

    /// <summary>The peers at the top of the tree.</summary>
    private readonly IPeerRootSource _roots;

    /// <summary>The nodes being kept up to date.</summary>
    private readonly NodeStore _store;

    /// <summary>The screen position of the window coordinate origin.</summary>
    private readonly AccessibilityOptions _options;

    /// <summary>The slot of every mirrored peer.</summary>
    private readonly Dictionary<AutomationPeer, int> _slots = [];

    /// <summary>Guards the queue of slots that owe a refresh.</summary>
    private readonly StoreLock _queueLock = new();

    /// <summary>The callback that applies the queued refreshes, created once so scheduling allocates nothing but the dispatcher operation.</summary>
    private readonly Action _process;

    /// <summary>Scratch space for the peers of one parent.</summary>
    private readonly List<AutomationPeer> _peerScratch = [];

    /// <summary>Scratch space for the top-level peers.</summary>
    private readonly List<AutomationPeer> _rootScratch = [];

    /// <summary>Scratch space for the slots of one parent's children.</summary>
    private readonly List<int> _slotScratch = [];

    /// <summary>The slots that owe a refresh.</summary>
    private List<int> _queue = [];

    /// <summary>The slots being refreshed, swapped with the queue so that work queued during a batch is kept.</summary>
    private List<int> _work = [];

    /// <summary>The requests that run on the UI thread, created on first use.</summary>
    private UiRequests? _requests;

    /// <summary>Whether the mirror has been disposed, after which no event is sent.</summary>
    private volatile bool _disposed;

    /// <summary>The registration with the peer notifications.</summary>
    private IDisposable? _registration;

    /// <summary>The stamp of the current reconcile pass.</summary>
    private int _stamp;

    /// <summary>Whether a batch is queued on the dispatcher.</summary>
    private bool _scheduled;

    /// <summary>Whether the set of top-level windows changed.</summary>
    private bool _rootsDirty;

    /// <summary>Whether invalidations raised by the mirror's own cache resets are to be ignored.</summary>
    private bool _ignoreInvalidations;

    /// <summary>Whether the mirror is being built, when no events are sent.</summary>
    private bool _populating;

    /// <summary>Whether the keyboard focus moved during the current batch.</summary>
    private bool _focusDirty;

    /// <summary>Initializes a new instance of the <see cref="TreeMirror"/> class.</summary>
    /// <param name="store">The nodes to keep up to date.</param>
    /// <param name="dispatcher">The dispatcher of the UI thread.</param>
    /// <param name="roots">The peers at the top of the tree.</param>
    /// <param name="options">The bridge settings.</param>
    internal TreeMirror(NodeStore store, Dispatcher dispatcher, IPeerRootSource roots, AccessibilityOptions options)
    {
        _store = store;
        _dispatcher = dispatcher;
        _roots = roots;
        _options = options;
        _process = ProcessPending;
        store.Backend?.Attach(store);
    }

    /// <summary>Gets the requests that run on the UI thread on behalf of screen readers.</summary>
    internal UiRequests Requests => _requests ??= new UiRequests(this);

    /// <summary>Gets the backend that receives the events, or null once the mirror is disposed or when none is attached.</summary>
    internal IAccessibilityBackend? Sink => _disposed ? null : _store.Backend;

    /// <summary>Gets the dispatcher of the UI thread.</summary>
    internal Dispatcher Dispatcher => _dispatcher;

    /// <summary>Gets the nodes being kept up to date.</summary>
    internal NodeStore Store => _store;

    /// <inheritdoc/>
    public void Dispose()
    {
        IDisposable? registration;
        lock (_queueLock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _dispatcher.ShutdownStarted -= OnDispatcherShutdown;
            registration = _registration;
            _registration = null;
        }

        registration?.Dispose();
    }

    /// <inheritdoc/>
    public void PeerInvalidated(AutomationPeer peer, AutomationPeerInvalidation invalidation)
    {
        if (_disposed || !ReferenceEquals(peer.Dispatcher, _dispatcher) || _ignoreInvalidations)
        {
            return;
        }

        if (!_dispatcher.CheckAccess())
        {
            InvalidateOnUiThread(peer, invalidation);
            return;
        }

        if (!_slots.TryGetValue(peer, out var slot))
        {
            return;
        }

        var kind = invalidation switch
        {
            AutomationPeerInvalidation.Data => RefreshKind.Data,
            AutomationPeerInvalidation.Children => RefreshKind.Children,
            _ => RefreshKind.Subtree,
        };
        Enqueue(slot, kind);
    }

    /// <inheritdoc/>
    public void RootsChanged()
    {
        lock (_queueLock)
        {
            if (_disposed)
            {
                return;
            }

            _rootsDirty = true;
        }

        Schedule();
    }

    /// <inheritdoc/>
    public void PropertyChanged(AutomationPeer peer, AutomationProperty automationProperty, object? oldValue, object? newValue) =>
        PeerInvalidated(peer, AutomationPeerInvalidation.Data);

    /// <inheritdoc/>
    public void EventRaised(AutomationPeer peer, AutomationEvents eventId) =>
        PeerInvalidated(peer, eventId == AutomationEvents.StructureChanged ? AutomationPeerInvalidation.Children : AutomationPeerInvalidation.Data);

    /// <inheritdoc/>
    public void NotificationRaised(AutomationPeer peer, AutomationNotificationKind kind, AutomationNotificationProcessing processing, string displayString, string activityId)
    {
        if (Sink is not { } sink || !_slots.TryGetValue(peer, out var slot))
        {
            return;
        }

        var assertive = processing is AutomationNotificationProcessing.ImportantAll or AutomationNotificationProcessing.ImportantMostRecent;
        sink.Announcement(slot, displayString, assertive);
    }

    /// <summary>Builds the whole mirror and starts following the peers. It must run on the UI thread.</summary>
    /// <param name="applicationName">The name of the application root.</param>
    internal void Start(string applicationName)
    {
        _dispatcher.VerifyAccess();
        _populating = true;
        try
        {
            InitializeRoot(applicationName);
            ReconcileChildren(NodeStore.RootSlot, deep: true);
        }
        finally
        {
            _populating = false;
        }

        UpdateActiveWindow();
        lock (_queueLock)
        {
            if (!_disposed && !_dispatcher.HasShutdownStarted)
            {
                _dispatcher.ShutdownStarted += OnDispatcherShutdown;
                _registration = AutomationPeerObservers.Register(this);
            }
        }
    }

    /// <summary>Applies every queued refresh. It runs on the UI thread, normally from the dispatcher.</summary>
    internal void ProcessPending()
    {
        _dispatcher.VerifyAccess();
        while (true)
        {
            bool rootsDirty;
            lock (_queueLock)
            {
                if (_queue.Count == 0 && !_rootsDirty)
                {
                    _scheduled = false;
                    break;
                }

                (_queue, _work) = (_work, _queue);
                rootsDirty = _rootsDirty;
                _rootsDirty = false;
            }

            if (rootsDirty)
            {
                ReconcileChildren(NodeStore.RootSlot, deep: false);
            }

            foreach (var slot in _work)
            {
                Refresh(slot);
            }

            _work.Clear();
        }

        UpdateActiveWindow();
    }

    /// <summary>Hands an invalidation raised on another thread to the UI thread. The closure lives here so the UI-thread path allocates none.</summary>
    /// <param name="peer">The peer.</param>
    /// <param name="invalidation">How much of the tree below it may have changed.</param>
    private void InvalidateOnUiThread(AutomationPeer peer, AutomationPeerInvalidation invalidation) =>
        _ = TryPost(() => PeerInvalidated(peer, invalidation));

    /// <summary>Retires the observer before its dispatcher stops accepting callbacks.</summary>
    /// <param name="sender">The dispatcher.</param>
    /// <param name="args">The shutdown event arguments.</param>
    private void OnDispatcherShutdown(object? sender, EventArgs args) => Dispose();

    /// <summary>Posts work unless shutdown has already completed.</summary>
    /// <param name="action">The work to run on the dispatcher.</param>
    /// <returns>Whether the dispatcher accepted the work.</returns>
    private bool TryPost(Action action)
    {
        try
        {
            _ = _dispatcher.BeginInvoke(action, DispatcherPriority.Background);
            return true;
        }
        catch (InvalidOperationException exception) when (_dispatcher.HasShutdownFinished && exception.Data[DispatcherShutdownMarker.DataKey] is true)
        {
            // Shutdown can finish between the disposed check and queue admission.
            return false;
        }
    }

    /// <summary>Gets the screen position of a node's left and top edges.</summary>
    /// <param name="slot">The slot.</param>
    /// <returns>The position, which is the sum of the offsets from the root.</returns>
    private (int X, int Y) AbsoluteOrigin(int slot)
    {
        var x = 0;
        var y = 0;
        for (var current = slot; current >= 0; current = _store.At(current).Parent)
        {
            ref var node = ref _store.At(current);
            x += node.X;
            y += node.Y;
        }

        return (x, y);
    }

    /// <summary>Queues a refresh of one node.</summary>
    /// <param name="slot">The node.</param>
    /// <param name="kind">What the node owes.</param>
    private void Enqueue(int slot, RefreshKind kind)
    {
        lock (_queueLock)
        {
            ref var node = ref _store.At(slot);
            if (node.Pending == RefreshKind.None)
            {
                _queue.Add(slot);
            }

            node.Pending |= kind;
        }

        Schedule();
    }

    /// <summary>Asks the dispatcher to apply the queue, once.</summary>
    private void Schedule()
    {
        lock (_queueLock)
        {
            if (_disposed || _scheduled)
            {
                return;
            }

            _scheduled = true;
        }

        if (TryPost(_process))
        {
            return;
        }

        lock (_queueLock)
        {
            _scheduled = false;
        }
    }

    /// <summary>Applies the refresh a node owes.</summary>
    /// <param name="slot">The node.</param>
    private void Refresh(int slot)
    {
        RefreshKind pending;
        lock (_queueLock)
        {
            ref var node = ref _store.At(slot);
            if (!node.InUse)
            {
                return;
            }

            pending = node.Pending;
            node.Pending = RefreshKind.None;
        }

        SyncNode(slot);
        if ((pending & RefreshKind.Subtree) != 0)
        {
            ReconcileChildren(slot, deep: true);
        }
        else if ((pending & RefreshKind.Children) != 0)
        {
            ReconcileChildren(slot, deep: false);
        }
    }

    /// <summary>Sets up the root node.</summary>
    /// <param name="applicationName">The name of the application.</param>
    private void InitializeRoot(string applicationName)
    {
        lock (_store.Gate)
        {
            ref var root = ref _store.At(NodeStore.RootSlot);
            root.Name = applicationName;
            root.ControlType = AutomationControlType.Pane;
            root.Flags = AccessibleNodeFlags.Application;
            root.States = AccessibleStates.Enabled | AccessibleStates.Showing;
            root.X = _options.OriginX;
            root.Y = _options.OriginY;
        }
    }

    /// <summary>Reads a node's peer again and sends the events for what changed.</summary>
    /// <param name="slot">The node.</param>
    private void SyncNode(int slot)
    {
        var peer = _store.At(slot).Peer;
        if (peer is null)
        {
            return;
        }

        var parent = _store.At(slot).Parent;
        var (parentX, parentY) = AbsoluteOrigin(parent);
        var context = new ReadContext(parentX, parentY, _options.OriginX, _options.OriginY);
        var fresh = default(NodeData);
        var outcome = PeerReader.Read(peer, in context, ref fresh);

        AccessibleChangeSet changes;
        lock (_store.Gate)
        {
            ref var target = ref _store.At(slot);
            target.LabelledBy = outcome.Labeler is not null && _slots.TryGetValue(outcome.Labeler, out var labeler) ? labeler : -1;
            changes = PeerReader.Apply(ref target, ref fresh);
        }

        TrackFocus(slot, in changes, fresh.States);
        if (_populating)
        {
            return;
        }

        Sink?.Changed(slot, in changes, ref fresh);
    }

    /// <summary>Follows which node holds the keyboard focus.</summary>
    /// <param name="slot">The node.</param>
    /// <param name="changes">The changes the refresh found.</param>
    /// <param name="newStates">The node's state set after the refresh.</param>
    private void TrackFocus(int slot, in AccessibleChangeSet changes, AccessibleStates newStates)
    {
        var had = (changes.OldStates & AccessibleStates.Focused) != 0;
        var has = (newStates & AccessibleStates.Focused) != 0;
        if (had == has)
        {
            return;
        }

        if (has)
        {
            _store.FocusedSlot = slot;
            _focusDirty = true;
            if (!_populating)
            {
                Sink?.FocusMoved(slot);
            }
        }
        else if (_store.FocusedSlot == slot)
        {
            _store.FocusedSlot = -1;
            _focusDirty = true;
        }
    }

    /// <summary>Makes the window that holds the focus the active window.</summary>
    private void UpdateActiveWindow()
    {
        if (!_focusDirty)
        {
            return;
        }

        _focusDirty = false;
        var target = WindowOf(_store.FocusedSlot);
        var previous = _store.ActiveWindowSlot;
        if (target == previous)
        {
            return;
        }

        _store.ActiveWindowSlot = target;
        SetActive(previous, false);
        SetActive(target, true);
    }

    /// <summary>Turns the active state of a window on or off and sends the events.</summary>
    /// <param name="slot">The window, or -1.</param>
    /// <param name="active">Whether it is now active.</param>
    private void SetActive(int slot, bool active)
    {
        if (slot < 0 || !_store.At(slot).InUse)
        {
            return;
        }

        AccessibleStates before;
        lock (_store.Gate)
        {
            ref var node = ref _store.At(slot);
            before = node.States;
            node.States = active ? before | AccessibleStates.Active : before & ~AccessibleStates.Active;
        }

        if (_populating || Sink is not { } sink)
        {
            return;
        }

        var changes = new AccessibleChangeSet(AccessibleChangeKinds.States, before, null, -1);
        sink.Changed(slot, in changes, ref _store.At(slot));
        sink.WindowActivity(slot, active);
    }

    /// <summary>Finds the top-level window a node is in.</summary>
    /// <param name="slot">The node, or -1.</param>
    /// <returns>The window's slot, or -1.</returns>
    private int WindowOf(int slot)
    {
        for (var current = slot; current >= 0; current = _store.At(current).Parent)
        {
            if (_store.At(current).ControlType == AutomationControlType.Window)
            {
                return current;
            }
        }

        return -1;
    }

    /// <summary>Brings a node's child list in line with its peer and refreshes the children.</summary>
    /// <param name="slot">The parent.</param>
    /// <param name="deep">Whether the whole subtree is read again; otherwise only the child set and the direct children.</param>
    private void ReconcileChildren(int slot, bool deep)
    {
        if (!_store.At(slot).InUse)
        {
            return;
        }

        _peerScratch.Clear();
        CollectChildren(slot, deep, _peerScratch);

        var stamp = ++_stamp;
        _ = _slots.EnsureCapacity(_slots.Count + _peerScratch.Count);
        _slotScratch.Clear();
        foreach (var peer in _peerScratch)
        {
            _slotScratch.Add(ClaimChild(peer, slot, stamp));
        }

        _peerScratch.Clear();
        var oldChildren = _store.At(slot).Children;
        if (!CollectionsMarshal.AsSpan(_slotScratch).SequenceEqual(oldChildren))
        {
            var newChildren = _slotScratch.ToArray();
            RemoveMissing(slot, oldChildren, stamp);
            lock (_store.Gate)
            {
                _store.At(slot).ReplaceChildren(newChildren);
            }
        }

        // The scratch lists are shared with the recursive calls below, so the loop runs on the stored array.
        var children = _store.At(slot).Children;
        for (var index = 0; index < children.Length; index++)
        {
            var child = children[index];
            var created = TakeCreated(child);
            SyncNode(child);
            if (created || deep)
            {
                ReconcileChildren(child, deep: true);
            }

            if (created)
            {
                AnnounceAdded(slot, index, child);
            }
        }
    }

    /// <summary>Reads and clears the flag that marks a node as new in this pass.</summary>
    /// <param name="slot">The node.</param>
    /// <returns>Whether the node was just created.</returns>
    private bool TakeCreated(int slot)
    {
        ref var node = ref _store.At(slot);
        var created = node.JustCreated;
        node.JustCreated = false;
        return created;
    }

    /// <summary>Finds or creates the node for a child peer.</summary>
    /// <param name="peer">The child peer.</param>
    /// <param name="parent">The parent slot.</param>
    /// <param name="stamp">The stamp of this pass.</param>
    /// <returns>The child's slot.</returns>
    private int ClaimChild(AutomationPeer peer, int parent, int stamp)
    {
        int child;
        if (_slots.TryGetValue(peer, out child))
        {
            lock (_store.Gate)
            {
                ref var existing = ref _store.At(child);
                existing.Parent = parent;
                existing.Stamp = stamp;
            }

            return child;
        }

        lock (_store.Gate)
        {
            child = _store.Allocate(peer, parent);
            ref var created = ref _store.At(child);
            created.Stamp = stamp;
            created.JustCreated = true;
        }

        _slots[peer] = child;
        return child;
    }

    /// <summary>Drops the old children that the new child list no longer holds.</summary>
    /// <param name="parent">The parent slot.</param>
    /// <param name="oldChildren">The previous child list.</param>
    /// <param name="stamp">The stamp of this pass.</param>
    private void RemoveMissing(int parent, int[] oldChildren, int stamp)
    {
        for (var index = 0; index < oldChildren.Length; index++)
        {
            var child = oldChildren[index];
            ref var node = ref _store.At(child);
            if (!node.InUse || node.Stamp == stamp || node.Parent != parent)
            {
                continue;
            }

            var tag = node.Tag;
            ReleaseSubtree(child);
            if (!_populating)
            {
                Sink?.ChildrenChanged(parent, added: false, index, tag);
            }
        }
    }

    /// <summary>Tells screen readers a child was added.</summary>
    /// <param name="parent">The parent slot.</param>
    /// <param name="index">The child's index.</param>
    /// <param name="child">The child's slot.</param>
    private void AnnounceAdded(int parent, int index, int child)
    {
        if (_populating || Sink is not { } sink)
        {
            return;
        }

        if (parent == NodeStore.RootSlot)
        {
            sink.WindowLifetime(child, created: true);
        }

        sink.ChildrenChanged(parent, added: true, index, _store.At(child).Tag);
    }

    /// <summary>Releases a node and everything below it.</summary>
    /// <param name="slot">The node.</param>
    private void ReleaseSubtree(int slot)
    {
        foreach (var child in _store.At(slot).Children)
        {
            ReleaseSubtree(child);
        }

        ref var node = ref _store.At(slot);
        if (node.Peer is { } peer)
        {
            _ = _slots.Remove(peer);
        }

        if (_store.FocusedSlot == slot)
        {
            _store.FocusedSlot = -1;
            _focusDirty = true;
        }

        if (_store.ActiveWindowSlot == slot)
        {
            _store.ActiveWindowSlot = -1;
            _focusDirty = true;
        }

        if (!_populating && node.ControlType == AutomationControlType.Window)
        {
            Sink?.WindowLifetime(slot, created: false);
        }

        lock (_store.Gate)
        {
            _store.Release(slot);
        }
    }

    /// <summary>Collects the peers that appear as children of a node, looking through peers that are not control elements.</summary>
    /// <param name="slot">The parent slot.</param>
    /// <param name="resetCaches">Whether each peer's cached child list is dropped first, so a change made while nobody watched is seen.</param>
    /// <param name="into">The list to fill.</param>
    private void CollectChildren(int slot, bool resetCaches, List<AutomationPeer> into)
    {
        if (slot == NodeStore.RootSlot)
        {
            _rootScratch.Clear();
            _roots.CollectRoots(_rootScratch);
            foreach (var root in _rootScratch)
            {
                AddControlPeers(root, resetCaches, into);
            }

            _rootScratch.Clear();
            return;
        }

        if (_store.At(slot).Peer is not { } parent)
        {
            return;
        }

        CollectBelow(parent, resetCaches, into);
    }

    /// <summary>Adds a peer if it is a control element, otherwise the control peers below it.</summary>
    /// <param name="peer">The peer.</param>
    /// <param name="resetCaches">Whether cached child lists are dropped.</param>
    /// <param name="into">The list to fill.</param>
    private void AddControlPeers(AutomationPeer peer, bool resetCaches, List<AutomationPeer> into)
    {
        if (peer.IsControlElement())
        {
            into.Add(peer);
            return;
        }

        CollectBelow(peer, resetCaches, into);
    }

    /// <summary>Adds the control peers below a peer.</summary>
    /// <param name="parent">The peer whose children are walked.</param>
    /// <param name="resetCaches">Whether cached child lists are dropped.</param>
    /// <param name="into">The list to fill.</param>
    private void CollectBelow(AutomationPeer parent, bool resetCaches, List<AutomationPeer> into)
    {
        if (resetCaches)
        {
            _ignoreInvalidations = true;
            try
            {
                parent.ResetChildrenCache();
            }
            finally
            {
                _ignoreInvalidations = false;
            }
        }

        var children = AutomationPeerTree.GetChildren(parent);
        for (var index = 0; index < children.Length; index++)
        {
            AddControlPeers(children[index], resetCaches, into);
        }
    }
}
