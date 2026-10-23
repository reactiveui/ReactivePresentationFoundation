// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Windows.Automation.Peers;

namespace RPF.Accessibility.Mirror;

/// <summary>
/// Holds the mirrored nodes in one array, so a request touches one node's memory and the UI thread reuses slots instead of allocating.
/// Slot 0 is the application root. Every access goes through <see cref="Gate"/>.
/// </summary>
[DebuggerDisplay("NodeStore: {Count} nodes")]
internal sealed class NodeStore
{
    /// <summary>The slot of the application root.</summary>
    internal const int RootSlot = 0;

    /// <summary>The number of low bits of an id that hold the slot.</summary>
    private const int SlotBits = 20;

    /// <summary>The mask that picks the slot out of an id.</summary>
    private const uint SlotMask = (1U << SlotBits) - 1;

    /// <summary>The number of low bits of a slot that pick the node inside its page.</summary>
    private const int PageBits = 7;

    /// <summary>The number of nodes in a page. A page stays well under the large object heap limit, so growing never copies or fragments.</summary>
    private const int PageSize = 1 << PageBits;

    /// <summary>The mask that picks the node inside its page.</summary>
    private const int PageMask = PageSize - 1;

    /// <summary>The factor the page table grows by when it is full.</summary>
    private const int GrowthFactor = 2;

    /// <summary>The page table length at first.</summary>
    private const int InitialPages = 4;

    /// <summary>The backend that makes per-node data, or null when none is attached.</summary>
    private readonly IAccessibilityBackend? _backend;

    /// <summary>The first element of a free list, or -1.</summary>
    private int _freeHead = -1;

    /// <summary>The pages of nodes. A page is allocated when the first slot in it is handed out and never moves.</summary>
    private NodeData[][] _pages = new NodeData[InitialPages][];

    /// <summary>The number of slots ever handed out.</summary>
    private int _used;

    /// <summary>Initializes a new instance of the <see cref="NodeStore"/> class.</summary>
    /// <param name="backend">The backend that makes per-node data, or null.</param>
    internal NodeStore(IAccessibilityBackend? backend)
    {
        _backend = backend;
        _ = Allocate(null, -1);
    }

    /// <summary>Gets the lock that guards every access.</summary>
    internal StoreLock Gate { get; } = new();

    /// <summary>Gets the backend that makes per-node data and receives events, or null when none is attached.</summary>
    internal IAccessibilityBackend? Backend => _backend;

    /// <summary>Gets the number of live nodes.</summary>
    internal int Count { get; private set; }

    /// <summary>Gets or sets the slot of the node that has keyboard focus, or -1.</summary>
    internal int FocusedSlot { get; set; } = -1;

    /// <summary>Gets or sets the slot of the window that holds the focus, or -1.</summary>
    internal int ActiveWindowSlot { get; set; } = -1;

    /// <summary>Gets the number of slots in use or free; slots at or above it were never handed out.</summary>
    internal int Capacity => _used;

    /// <summary>Gets a slot by reference. The caller must hold <see cref="Gate"/> and must not keep the reference past the lock.</summary>
    /// <param name="slot">The slot.</param>
    /// <returns>The node data.</returns>
    internal ref NodeData At(int slot) => ref _pages[slot >> PageBits][slot & PageMask];

    /// <summary>Gets the id screen readers see for a slot.</summary>
    /// <param name="slot">The slot.</param>
    /// <returns>The id.</returns>
    internal uint IdOf(int slot) => ((uint)At(slot).Generation << SlotBits) | (uint)slot;

    /// <summary>Finds the slot an id names.</summary>
    /// <param name="id">The id from an object path.</param>
    /// <param name="slot">The slot.</param>
    /// <returns>Whether the id names a live node.</returns>
    internal bool TryResolve(uint id, out int slot)
    {
        slot = (int)(id & SlotMask);
        if (slot >= _used)
        {
            return false;
        }

        ref var node = ref At(slot);
        return node.InUse && (uint)node.Generation == id >> SlotBits;
    }

    /// <summary>Claims a slot for a node.</summary>
    /// <param name="peer">The peer the node mirrors.</param>
    /// <param name="parent">The slot of the parent, or -1.</param>
    /// <returns>The slot.</returns>
    internal int Allocate(AutomationPeer? peer, int parent)
    {
        int slot;
        if (_freeHead >= 0)
        {
            slot = _freeHead;
            _freeHead = At(slot).Parent;
        }
        else
        {
            slot = _used++;
            EnsurePage(slot >> PageBits);
        }

        ref var node = ref At(slot);
        var generation = node.Generation;
        node = default;
        node.Generation = (generation + 1) & (int)(uint.MaxValue >> SlotBits);
        node.InUse = true;
        node.Peer = peer;
        node.Parent = parent;
        node.ReplaceChildren([]);
        node.Name = string.Empty;
        node.Description = string.Empty;
        node.AutomationId = string.Empty;
        node.ClassName = string.Empty;
        node.LabelledBy = -1;
        node.Caret = -1;
        node.Tag = _backend?.CreateTag(IdOf(slot), slot == RootSlot);
        Count++;
        return slot;
    }

    /// <summary>Returns a slot to the free list. The generation survives, so the old id stops naming a node.</summary>
    /// <param name="slot">The slot.</param>
    internal void Release(int slot)
    {
        ref var node = ref At(slot);
        var generation = node.Generation;
        node = default;
        node.Generation = generation;
        node.Parent = _freeHead;
        _freeHead = slot;
        Count--;
    }

    /// <summary>Makes sure the page that holds a slot exists.</summary>
    /// <param name="page">The page number.</param>
    private void EnsurePage(int page)
    {
        if (page == _pages.Length)
        {
            Array.Resize(ref _pages, _pages.Length * GrowthFactor);
        }

        _pages[page] ??= new NodeData[PageSize];
    }
}
