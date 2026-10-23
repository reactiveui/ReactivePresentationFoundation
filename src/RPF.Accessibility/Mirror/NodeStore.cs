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

    /// <summary>The factor the slot array grows by when it is full.</summary>
    private const int GrowthFactor = 2;

    /// <summary>The slots allocated at first.</summary>
    private const int InitialCapacity = 64;

    /// <summary>The backend that makes per-node data, or null when none is attached.</summary>
    private readonly IAccessibilityBackend? _backend;

    /// <summary>The first element of a free list, or -1.</summary>
    private int _freeHead = -1;

    /// <summary>The slot array.</summary>
    private NodeData[] _nodes = new NodeData[InitialCapacity];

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
    internal ref NodeData At(int slot) => ref _nodes[slot];

    /// <summary>Gets the id screen readers see for a slot.</summary>
    /// <param name="slot">The slot.</param>
    /// <returns>The id.</returns>
    internal uint IdOf(int slot) => ((uint)_nodes[slot].Generation << SlotBits) | (uint)slot;

    /// <summary>Finds the slot an id names.</summary>
    /// <param name="id">The id from an object path.</param>
    /// <param name="slot">The slot.</param>
    /// <returns>Whether the id names a live node.</returns>
    internal bool TryResolve(uint id, out int slot)
    {
        slot = (int)(id & SlotMask);
        return slot < _used && _nodes[slot].InUse && (uint)_nodes[slot].Generation == id >> SlotBits;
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
            _freeHead = _nodes[slot].Parent;
        }
        else
        {
            if (_used == _nodes.Length)
            {
                Array.Resize(ref _nodes, _nodes.Length * GrowthFactor);
            }

            slot = _used++;
        }

        ref var node = ref _nodes[slot];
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
        ref var node = ref _nodes[slot];
        var generation = node.Generation;
        node = default;
        node.Generation = generation;
        node.Parent = _freeHead;
        _freeHead = slot;
        Count--;
    }
}
