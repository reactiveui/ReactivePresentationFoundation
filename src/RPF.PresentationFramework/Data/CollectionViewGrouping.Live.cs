// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;

namespace System.Windows.Data;

/// <summary>Prepares occurrence membership changes without modifying the published hierarchy.</summary>
#nullable disable annotations
internal sealed partial class CollectionViewGrouping
{
    /// <summary>Stores the hierarchy whose live mutation is currently observable.</summary>
    private Node _liveReadRoot;

    /// <summary>Identifies the boundary around each observable mutation.</summary>
    internal enum LiveGroupingStage
    {
        /// <summary>Before attaching or pruning a public child group.</summary>
        BeforeGroupItems,
        /// <summary>After attaching or pruning a public child group.</summary>
        AfterGroupItems,
        /// <summary>Before the first descendant count notification.</summary>
        BeforeCount,
        /// <summary>After the first descendant count notification.</summary>
        AfterCount,
        /// <summary>Before the repeated zero count notification for a removed implicit leaf.</summary>
        BeforeEmptyCount,
        /// <summary>After the repeated zero count notification for a removed implicit leaf.</summary>
        AfterEmptyCount,
        /// <summary>Before leaf Items mutation.</summary>
        BeforeItems,
        /// <summary>After leaf Items mutation.</summary>
        AfterItems,
        /// <summary>After hierarchy mutation, ready for the owning view event.</summary>
        Completed,
    }

    /// <summary>Gets whether reads should follow the hierarchy currently being mutated.</summary>
    internal bool IsLiveReadActive => _liveReadRoot is not null && ReferenceEquals(_liveReadRoot, _root);

    /// <summary>Gets the hidden root count, which changes after descendant count callbacks.</summary>
    internal int LiveItemCount => _root.ItemCount;

    /// <summary>Reads a leaf using each child's declared count, including transient count/item mismatches.</summary>
    /// <param name="index">The undecorated flattened index.</param>
    /// <returns>The indexed item.</returns>
    internal object LiveItemAt(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        var node = _root;
        while (node.Description is not null)
        {
            Node selected = null;
            foreach (var child in node.Children)
            {
                if (index < child.ItemCount)
                {
                    selected = child;
                    break;
                }

                index -= child.ItemCount;
            }

            node = selected ?? throw new ArgumentOutOfRangeException(nameof(index));
        }

        return index < node.Entries.Count ? node.Entries[index].Item : throw new ArgumentOutOfRangeException(nameof(index));
    }

    /// <summary>Accepts private local-list membership before source grouping callbacks run.</summary>
    /// <param name="backbone">The complete filtered and sorted local-list occurrence order.</param>
    /// <remarks>A failed converter can leave an accepted occurrence without a public group appearance, as in WPF.</remarks>
    internal void AcceptSourceBackbone(IReadOnlyList<CollectionViewProjection.Entry> backbone)
    {
        _backbone = new(backbone);
        _generation++;
    }

    /// <summary>Prepares the memberships of one dirty source occurrence using retained node descriptions.</summary>
    /// <param name="entry">The source occurrence whose grouping properties changed.</param>
    /// <param name="culture">The converter culture.</param>
    /// <param name="included">Whether the occurrence remains accepted by the filter.</param>
    /// <returns>The proposal, or null when there is no active published grouping.</returns>
    internal LiveGroupingPlan PrepareLiveGrouping(CollectionViewProjection.Entry entry, CultureInfo culture, bool included = true)
    {
        var root = _root;
        var generation = _generation;
        if (root?.Description is null)
        {
            return null;
        }

        // Snapshot before converters, name comparers or selectors can reenter the view.
        var snapshot = CaptureLiveNode(root);
        var previous = new List<LiveMembershipPath>();
        var path = new List<object>();
        var flatIndex = 0;
        CollectLiveMemberships(snapshot, entry.Identity, path, previous, ref flatIndex);

        var preparation = new LiveGroupingPreparation(entry, culture);
        if (included)
        {
            CollectDesiredMemberships(snapshot, 0, preparation);
        }

        var desired = preparation.Desired;

        var retained = new bool[previous.Count];
        var changes = new List<LiveMembershipChange>();
        for (var index = 0; index < desired.Count; index++)
        {
            var matching = FindLiveMembership(previous, retained, desired[index].LeafToken);
            if (matching >= 0)
            {
                retained[matching] = true;
                desired[index] = previous[matching];
            }
            else
            {
                changes.Add(new(true, desired[index]));
            }
        }

        for (var index = 0; index < previous.Count; index++)
        {
            if (!retained[index])
            {
                changes.Add(new(false, previous[index]));
            }
        }

        return new(root, generation, entry, previous.AsReadOnly(), desired.AsReadOnly(), changes.AsReadOnly(), preparation.NewNodes.AsReadOnly(), preparation.Descriptions);
    }

    /// <summary>Resolves abandoned appearances against the hierarchy after all batch additions.</summary>
    /// <param name="previous">The original membership proposal containing the abandoned paths.</param>
    /// <returns>A removal-only proposal with current appearance indices, or null after a root replacement.</returns>
    internal LiveGroupingPlan PrepareAbandonedLiveGrouping(LiveGroupingPlan previous)
    {
        if (!ReferenceEquals(_root, previous.RootToken))
        {
            return null;
        }

        List<LiveMembershipPath> current = [];
        List<object> path = [];
        var flatIndex = 0;
        CollectLiveMemberships(CaptureLiveNode(_root), previous.Entry.Identity, path, current, ref flatIndex);
        var consumed = new bool[current.Count];
        List<LiveMembershipChange> changes = [];
        foreach (var change in previous.Changes)
        {
            if (change.IsAddition)
            {
                continue;
            }

            var index = FindLiveMembership(current, consumed, change.Path.LeafToken);
            if (index < 0)
            {
                return null;
            }

            consumed[index] = true;
            changes.Add(new(false, current[index]));
        }

        return new(_root, _generation, previous.Entry, current.AsReadOnly(), [], changes.AsReadOnly(), [], []);
    }

    /// <summary>Gets the actual published leaf appearances without evaluating application code.</summary>
    /// <returns>A snapshot of the current internal leaf occurrences.</returns>
    internal List<CollectionViewProjection.Entry> GetLiveEntries()
    {
        List<CollectionViewProjection.Entry> entries = [];
        if (_root is not null)
        {
            Flatten(_root, entries);
        }

        return entries;
    }

    /// <summary>Relocates retained appearances using the accepted occurrence order without evaluating grouping callbacks.</summary>
    /// <param name="entry">The occurrence whose sort position changed.</param>
    /// <param name="backbone">The accepted unexpanded occurrence order.</param>
    /// <param name="stillCurrent">Checks source and live configuration generations.</param>
    /// <param name="stage">Installs flat state before leaf callbacks and publishes the subsequent view move.</param>
    /// <returns>Whether every observable stage remained current.</returns>
    internal bool ApplyLiveSorting(CollectionViewProjection.Entry entry, IReadOnlyList<CollectionViewProjection.Entry> backbone, Func<bool> stillCurrent, Action<LiveSortingStep> stage)
    {
        var root = _root;
        var generation = _generation;
        bool Current() => ReferenceEquals(root, _root) && generation == _generation && stillCurrent()
            && ReferenceEquals(root, _root) && generation == _generation;
        if (root?.Description is null || !Current())
        {
            return false;
        }

        Dictionary<long, int> positions = [];
        for (var index = 0; index < backbone.Count; index++)
        {
            positions[backbone[index].Identity] = index;
        }

        List<Node> leaves = [];
        CollectLiveSortLeaves(root, entry.Identity, leaves);
        generation = ++_generation;
        _backbone = new(backbone);
        foreach (var leaf in leaves)
        {
            if (!ApplyLiveLeafSorting(root, leaf, entry.Identity, positions, Current, stage))
            {
                return false;
            }
        }

        return Current();
    }

    /// <summary>Removes one known special root occurrence after the flat projection has been updated.</summary>
    /// <param name="rootIndex">The exact index in the public root collection.</param>
    /// <param name="leading">Whether the occurrence precedes the named groups.</param>
    /// <param name="stillCurrent">Checks the owning view's source and configuration generations.</param>
    /// <returns>Whether the removal completed without invalidating the publication.</returns>
    internal bool RemoveLiveSpecialRootItem(int rootIndex, bool leading, Func<bool> stillCurrent)
    {
        var root = _root;
        var generation = _generation;
        bool Current() => ReferenceEquals(root, _root) && generation == _generation && stillCurrent()
            && ReferenceEquals(root, _root) && generation == _generation;

        if (root?.Description is null || !Current() || rootIndex < 0 || rootIndex >= _groups.Count
            || (leading ? rootIndex >= _leadingSpecialCount : rootIndex < _leadingSpecialCount + root.Children.Count))
        {
            return false;
        }

        generation = ++_generation;
        if (leading)
        {
            _leadingSpecialCount--;
        }

        _groups.RemoveAt(rootIndex);
        return Current();
    }

    /// <summary>Publishes a prepared occurrence change with guarded observable stages.</summary>
    /// <param name="plan">The prepared memberships.</param>
    /// <param name="backbone">The accepted unexpanded order, including the dirty occurrence.</param>
    /// <param name="culture">The group ordering culture.</param>
    /// <param name="stillCurrent">Checks the owner's source and configuration generations.</param>
    /// <param name="stage">Lets the owner install callback-specific projection state.</param>
    /// <param name="ordering">The occurrence order used for new group and leaf insertion.</param>
    /// <returns>Whether every stage completed without invalidation.</returns>
    internal bool ApplyLiveGrouping(
        LiveGroupingPlan plan,
        IReadOnlyList<CollectionViewProjection.Entry> backbone,
        CultureInfo culture,
        Func<bool> stillCurrent,
        Action<LiveGroupingStep> stage,
        IReadOnlyList<CollectionViewProjection.Entry> ordering)
    {
        if (!IsLivePlanCurrent(plan) || !stillCurrent())
        {
            return false;
        }

        Dictionary<long, int> positions = [];
        for (var index = 0; index < ordering.Count; index++)
        {
            positions[ordering[index].Identity] = index;
        }

        var placements = PrepareLivePlacements(plan, positions, culture);
        if (!IsLivePlanCurrent(plan) || !stillCurrent())
        {
            return false;
        }

        ObserveLiveDescriptions(plan.NewDescriptions);
        _generation++;
        var context = new LiveGroupingApplication(this, plan, _root, _generation, stillCurrent, stage);
        var previousReadRoot = _liveReadRoot;
        _liveReadRoot = _root;
        try
        {
            return PublishLiveGrouping(context, backbone, positions, placements);
        }
        finally
        {
            _liveReadRoot = previousReadRoot;
        }
    }

    /// <summary>Checks whether a prepared plan still describes the published hierarchy.</summary>
    /// <param name="plan">The previously prepared plan.</param>
    /// <returns>Whether the root and configuration generation are unchanged.</returns>
    internal bool IsLivePlanCurrent(LiveGroupingPlan plan) => ReferenceEquals(_root, plan.RootToken) && _generation == plan.Generation;

    /// <summary>Relocates the affected appearances in one leaf.</summary>
    /// <param name="root">The retained hierarchy root.</param>
    /// <param name="leaf">The affected leaf.</param>
    /// <param name="identity">The dirty source occurrence identity.</param>
    /// <param name="positions">The accepted occurrence positions.</param>
    /// <param name="current">Checks whether publication remains current.</param>
    /// <param name="stage">Publishes each move boundary.</param>
    /// <returns>Whether every observable stage remained current.</returns>
    private static bool ApplyLiveLeafSorting(Node root, Node leaf, long identity, Dictionary<long, int> positions, Func<bool> current, Action<LiveSortingStep> stage)
    {
        // Tokens distinguish repeated memberships of the very same source occurrence.
        List<int> tokens = [];
        List<int> desired = [];
        List<int> moving = [];
        var keys = new int[leaf.Entries.Count];
        for (var index = 0; index < leaf.Entries.Count; index++)
        {
            tokens.Add(index);
            desired.Add(index);
            keys[index] = positions.GetValueOrDefault(leaf.Entries[index].Identity, int.MaxValue);
            if (leaf.Entries[index].Identity == identity)
            {
                moving.Add(index);
            }
        }

        // Match OrderBy's stable ordering when multiple appearances have the same key.
        desired.Sort((left, right) => keys[left] != keys[right] ? keys[left].CompareTo(keys[right]) : left.CompareTo(right));
        if (moving.Count == 0)
        {
            return true;
        }

        if (desired.IndexOf(moving[0]) > moving[0])
        {
            moving.Reverse();
        }

        foreach (var token in moving)
        {
            if (!MoveLiveSortAppearance(root, leaf, tokens, desired, token, current, stage))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Moves a single appearance and publishes its observable boundaries.</summary>
    /// <param name="root">The retained hierarchy root.</param>
    /// <param name="leaf">The affected leaf.</param>
    /// <param name="tokens">The current appearance tokens.</param>
    /// <param name="desired">The desired appearance tokens.</param>
    /// <param name="token">The appearance to move.</param>
    /// <param name="current">Checks whether publication remains current.</param>
    /// <param name="stage">Publishes each move boundary.</param>
    /// <returns>Whether every observable stage remained current.</returns>
    private static bool MoveLiveSortAppearance(Node root, Node leaf, List<int> tokens, List<int> desired, int token, Func<bool> current, Action<LiveSortingStep> stage)
    {
        if (!current())
        {
            return false;
        }

        var oldIndex = tokens.IndexOf(token);
        var newIndex = desired.IndexOf(token);
        if (oldIndex == newIndex)
        {
            return true;
        }

        var oldFlatIndex = FindLiveFlatIndex(root, leaf, oldIndex);
        var newFlatIndex = FindLiveFlatIndex(root, leaf, newIndex);
        var moved = leaf.Entries[oldIndex];
        leaf.Entries.RemoveAt(oldIndex);
        leaf.Entries.Insert(newIndex, moved);
        tokens.RemoveAt(oldIndex);
        tokens.Insert(newIndex, token);
        stage(new(oldFlatIndex, newFlatIndex, false));
        if (!current())
        {
            return false;
        }

        leaf.Group.MoveItem(oldIndex, newIndex);
        if (!current())
        {
            return false;
        }

        stage(new(oldFlatIndex, newFlatIndex, true));
        return current();
    }

    /// <summary>Collects retained leaf memberships without invoking application code.</summary>
    /// <param name="node">The retained subtree.</param>
    /// <param name="identity">The dirty source occurrence identity.</param>
    /// <param name="leaves">Receives each affected leaf once.</param>
    private static void CollectLiveSortLeaves(Node node, long identity, List<Node> leaves)
    {
        if (node.Description is null)
        {
            if (node.Entries.Exists(entry => entry.Identity == identity))
            {
                leaves.Add(node);
            }

            return;
        }

        foreach (var child in node.Children)
        {
            CollectLiveSortLeaves(child, identity, leaves);
        }
    }

    /// <summary>Computes detached placements before observable mutations.</summary>
    /// <param name="plan">The prepared membership plan.</param>
    /// <param name="positions">The accepted occurrence positions.</param>
    /// <param name="culture">The ordering culture.</param>
    /// <returns>The prepared result, or whether publication can continue.</returns>
    private static List<(Node Parent, Node Child, int Index)> PrepareLivePlacements(LiveGroupingPlan plan, Dictionary<long, int> positions, CultureInfo culture)
    {
        Dictionary<Node, List<Node>> overlays = [];
        HashSet<Node> proposed = [];
        List<(Node Parent, Node Child, int Index)> placements = [];
        foreach (var placement in plan.NewNodes)
        {
            var parent = (Node)placement.ParentToken;
            var child = (Node)placement.ChildToken;
            OrderGroups(child, culture);
            ref var children = ref CollectionsMarshal.GetValueRefOrAddDefault(overlays, parent, out _);
            children ??= new(parent.Children);

            var insertion = FindLiveGroupInsertion(parent, child, children, positions, plan.Entry.Identity, culture, proposed);
            children.Insert(insertion, child);
            _ = proposed.Add(child);
            placements.Add((parent, child, insertion));
        }

        return placements;
    }

    /// <summary>Finds a detached group insertion boundary.</summary>
    /// <param name="parent">The parent node.</param>
    /// <param name="child">The detached child.</param>
    /// <param name="children">The proposed child ordering.</param>
    /// <param name="positions">The accepted occurrence positions.</param>
    /// <param name="identity">The inserted occurrence identity.</param>
    /// <param name="culture">The ordering culture.</param>
    /// <param name="proposed">Groups created for this occurrence in discovery order.</param>
    /// <returns>The prepared result, or whether publication can continue.</returns>
    private static int FindLiveGroupInsertion(Node parent, Node child, List<Node> children, Dictionary<long, int> positions, long identity, CultureInfo culture, HashSet<Node> proposed)
    {
        var description = parent.Description;
        if (description.CustomSort is not null || description.ShouldSerializeSortDescriptions())
        {
            for (var index = 0; index < children.Count; index++)
            {
                if (CompareGroups(description, child.Group, children[index].Group, culture) < 0)
                {
                    return index;
                }
            }

            return children.Count;
        }

        return FindLiveSeedInsertion(children, positions, identity, proposed);
    }

    /// <summary>Orders newly discovered groups using their source occurrence seeds.</summary>
    /// <param name="children">The proposed child ordering.</param>
    /// <param name="positions">The accepted occurrence positions.</param>
    /// <param name="identity">The inserted occurrence identity.</param>
    /// <param name="proposed">Groups created for this occurrence in discovery order.</param>
    /// <returns>The insertion boundary.</returns>
    private static int FindLiveSeedInsertion(List<Node> children, Dictionary<long, int> positions, long identity, HashSet<Node> proposed)
    {
        var seed = positions.GetValueOrDefault(identity, int.MaxValue);
        for (var index = 0; index < children.Count; index++)
        {
            var other = children[index];
            var otherSeed = proposed.Contains(other) ? seed : SeedPosition(other, positions);
            if (!other.IsExplicit && otherSeed != int.MaxValue && seed < otherSeed)
            {
                return index;
            }
        }

        return children.Count;
    }

    /// <summary>Tracks old appearances by identity.</summary>
    /// <param name="plan">The prepared membership plan.</param>
    /// <param name="slots">The stable leaf appearance slots.</param>
    private static void PrepareLiveSlots(LiveGroupingPlan plan, Dictionary<Node, List<object>> slots)
    {
        foreach (var path in plan.Previous)
        {
            var leaf = (Node)path.LeafToken;
            var tokens = GetLiveSlots(slots, leaf);

            tokens[path.OriginalLeafIndex] = path.AppearanceToken;
        }
    }

    /// <summary>Gets stable appearance slots for a leaf.</summary>
    /// <param name="slots">The stable leaf appearance slots.</param>
    /// <param name="leaf">The affected leaf.</param>
    /// <returns>The prepared result, or whether publication can continue.</returns>
    private static List<object> GetLiveSlots(Dictionary<Node, List<object>> slots, Node leaf)
    {
        ref var tokens = ref CollectionsMarshal.GetValueRefOrAddDefault(slots, leaf, out _);
        if (tokens is null)
        {
            tokens = [];
            for (var index = 0; index < leaf.Entries.Count; index++)
            {
                tokens.Add(new());
            }
        }

        return tokens;
    }

    /// <summary>Publishes ancestor count changes.</summary>
    /// <param name="context">The guarded application context.</param>
    /// <param name="change">The appearance change.</param>
    /// <param name="leaf">The affected leaf.</param>
    /// <param name="flatIndex">The current flattened boundary.</param>
    /// <returns>The prepared result, or whether publication can continue.</returns>
    private static bool UpdateLiveCounts(LiveGroupingApplication context, LiveMembershipChange change, Node leaf, int flatIndex)
    {
        var delta = change.IsAddition ? 1 : -1;
        for (var index = change.Path.Nodes.Count - 1; index >= 0; index--)
        {
            var node = (Node)change.Path.Nodes[index];
            node.ItemCount += delta;
            if (!ReferenceEquals(node, context.Root))
            {
                if (!context.Signal(change, flatIndex, LiveGroupingStage.BeforeCount, node))
                {
                    return false;
                }

                node.Group.SetItemCount(node.ItemCount);
                if (!context.Signal(change, flatIndex, LiveGroupingStage.AfterCount, node))
                {
                    return false;
                }
            }
        }

        return SignalLiveEmptyCount(context, change, leaf, flatIndex);
    }

    /// <summary>Publishes the repeated zero count for a removed implicit leaf.</summary>
    /// <param name="context">The guarded application context.</param>
    /// <param name="change">The appearance change.</param>
    /// <param name="leaf">The affected leaf.</param>
    /// <param name="flatIndex">The current flattened boundary.</param>
    /// <returns>The prepared result, or whether publication can continue.</returns>
    private static bool SignalLiveEmptyCount(LiveGroupingApplication context, LiveMembershipChange change, Node leaf, int flatIndex)
    {
        if (change.IsAddition || leaf.ItemCount != 0 || leaf.IsExplicit)
        {
            return true;
        }

        if (!context.Signal(change, flatIndex, LiveGroupingStage.BeforeEmptyCount, leaf))
        {
            return false;
        }

        leaf.Group.SetItemCount(0);
        return context.Signal(change, flatIndex, LiveGroupingStage.AfterEmptyCount, leaf);
    }

    /// <summary>Publishes the affected leaf items.</summary>
    /// <param name="context">The guarded application context.</param>
    /// <param name="change">The appearance change.</param>
    /// <param name="leaf">The affected leaf.</param>
    /// <param name="tokens">The stable appearance tokens.</param>
    /// <param name="leafIndex">The affected leaf boundary.</param>
    /// <param name="flatIndex">The current flattened boundary.</param>
    /// <returns>The prepared result, or whether publication can continue.</returns>
    private static bool UpdateLiveItems(LiveGroupingApplication context, LiveMembershipChange change, Node leaf, List<object> tokens, int leafIndex, int flatIndex)
    {
        if (!context.Signal(change, flatIndex, LiveGroupingStage.BeforeItems, leaf))
        {
            return false;
        }

        if (change.IsAddition)
        {
            leaf.Entries.Insert(leafIndex, context.Plan.Entry);
            tokens.Insert(leafIndex, change.Path.AppearanceToken);
            leaf.Group.InsertItem(leafIndex, context.Plan.Entry.Item);
        }
        else
        {
            leaf.Entries.RemoveAt(leafIndex);
            tokens.RemoveAt(leafIndex);
            if (leaf.ItemCount == 0 && !leaf.IsExplicit)
            {
                leaf.Group.ClearItems();
            }
            else
            {
                leaf.Group.RemoveItemAt(leafIndex);
            }
        }

        return context.Signal(change, flatIndex, LiveGroupingStage.AfterItems, leaf);
    }

    /// <summary>Collects descriptions still reachable after incremental pruning.</summary>
    /// <param name="node">The retained subtree.</param>
    /// <param name="descriptions">Receives its active descriptions.</param>
    private static void CollectLiveDescriptions(Node node, HashSet<GroupDescription> descriptions)
    {
        if (node.Description is not null)
        {
            _ = descriptions.Add(node.Description);
        }

        foreach (var child in node.Children)
        {
            CollectLiveDescriptions(child, descriptions);
        }
    }

    /// <summary>Finds an insertion boundary using accepted occurrence positions only.</summary>
    /// <param name="leaf">The destination leaf.</param>
    /// <param name="positions">The accepted occurrence positions.</param>
    /// <param name="identity">The inserted source identity.</param>
    /// <returns>The leaf insertion boundary.</returns>
    private static int FindLiveLeafInsertion(Node leaf, Dictionary<long, int> positions, long identity)
    {
        var position = positions.GetValueOrDefault(identity, int.MaxValue);
        var index = 0;
        while (index < leaf.Entries.Count && positions.GetValueOrDefault(leaf.Entries[index].Identity, int.MaxValue) <= position)
        {
            index++;
        }

        return index;
    }

    /// <summary>Finds a leaf boundary in the actual transient hierarchy.</summary>
    /// <param name="root">The hidden root.</param>
    /// <param name="leaf">The affected leaf.</param>
    /// <param name="leafIndex">The boundary within that leaf.</param>
    /// <returns>The undecorated flattened boundary.</returns>
    private static int FindLiveFlatIndex(Node root, Node leaf, int leafIndex)
    {
        var offset = 0;
        return FindLiveLeafOffset(root, leaf, ref offset) ? offset + leafIndex : -1;
    }

    /// <summary>Accumulates actual leaf sizes without invoking application callbacks.</summary>
    /// <param name="node">The subtree being searched.</param>
    /// <param name="leaf">The desired leaf identity.</param>
    /// <param name="offset">Accumulates preceding actual leaf appearances.</param>
    /// <returns>Whether the leaf was reached.</returns>
    private static bool FindLiveLeafOffset(Node node, Node leaf, ref int offset)
    {
        if (ReferenceEquals(node, leaf))
        {
            return true;
        }

        if (node.Description is null)
        {
            offset += node.Entries.Count;
            return false;
        }

        foreach (var child in node.Children)
        {
            if (FindLiveLeafOffset(child, leaf, ref offset))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Copies the internal hierarchy without invoking application code.</summary>
    /// <param name="node">The retained or detached node.</param>
    /// <returns>The preparation snapshot.</returns>
    private static LiveNodeSnapshot CaptureLiveNode(Node node)
    {
        var snapshot = new LiveNodeSnapshot(node, node.Group.Name, node.Description, node.Entries.ToArray());
        foreach (var child in node.Children)
        {
            snapshot.Children.Add(CaptureLiveNode(child));
        }

        return snapshot;
    }

    /// <summary>Finds every previous leaf appearance by stable source identity.</summary>
    /// <param name="node">The hierarchy snapshot.</param>
    /// <param name="identity">The source occurrence identity.</param>
    /// <param name="path">The ancestor tokens.</param>
    /// <param name="memberships">Receives old appearances, including repeated memberships.</param>
    /// <param name="flatIndex">Tracks the undecorated flattened position.</param>
    private static void CollectLiveMemberships(LiveNodeSnapshot node, long identity, List<object> path, List<LiveMembershipPath> memberships, ref int flatIndex)
    {
        path.Add(node.Token);
        if (node.Description is null)
        {
            for (var index = 0; index < node.Entries.Length; index++)
            {
                if (node.Entries[index].Identity == identity)
                {
                    memberships.Add(new(path.ToArray(), index, flatIndex));
                }

                flatIndex++;
            }
        }
        else
        {
            foreach (var child in node.Children)
            {
                CollectLiveMemberships(child, identity, path, memberships, ref flatIndex);
            }
        }

        path.RemoveAt(path.Count - 1);
    }

    /// <summary>Matches one desired appearance to one retained appearance of the same leaf.</summary>
    /// <param name="previous">The old appearances.</param>
    /// <param name="retained">Marks already consumed old appearances.</param>
    /// <param name="leaf">The desired leaf token.</param>
    /// <returns>The old appearance index, or -1.</returns>
    private static int FindLiveMembership(List<LiveMembershipPath> previous, bool[] retained, object leaf)
    {
        for (var index = 0; index < previous.Count; index++)
        {
            if (!retained[index] && ReferenceEquals(previous[index].LeafToken, leaf))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Applies a prepared hierarchy while callback reads use the in-flight group counts.</summary>
    /// <param name="context">The guarded publication context.</param>
    /// <param name="backbone">The accepted source ordering.</param>
    /// <param name="positions">The accepted source positions.</param>
    /// <param name="placements">The prepared group placements.</param>
    /// <returns>Whether all mutations remain current.</returns>
    private bool PublishLiveGrouping(
        LiveGroupingApplication context,
        IReadOnlyList<CollectionViewProjection.Entry> backbone,
        Dictionary<long, int> positions,
        List<(Node Parent, Node Child, int Index)> placements)
    {
        var plan = context.Plan;
        Dictionary<Node, List<object>> slots = [];
        PrepareLiveSlots(plan, slots);
        if (!AttachLiveGroups(context, placements))
        {
            return false;
        }

        foreach (var change in plan.Changes)
        {
            if (!ApplyLiveMembership(context, change, positions, slots))
            {
                return false;
            }
        }

        _backbone = new(backbone);
        HashSet<GroupDescription> descriptions = [with(comparer: ReferenceEqualityComparer.Instance)];
        CollectLiveDescriptions(context.Root, descriptions);
        ObserveDescriptions(descriptions);
        return context.Current();
    }

    /// <summary>Starts observing descriptions selected for a newly accepted plan.</summary>
    /// <param name="descriptions">The newly reached descriptions.</param>
    private void ObserveLiveDescriptions(IReadOnlyCollection<GroupDescription> descriptions)
    {
        foreach (var description in descriptions)
        {
            ref var observation = ref CollectionsMarshal.GetValueRefOrAddDefault(_observedDescriptions, description, out _);
            observation ??= new(this, description);
        }
    }

    /// <summary>Publishes detached group placements.</summary>
    /// <param name="context">The guarded application context.</param>
    /// <param name="placements">The prepared group placements.</param>
    /// <returns>The prepared result, or whether publication can continue.</returns>
    private bool AttachLiveGroups(LiveGroupingApplication context, List<(Node Parent, Node Child, int Index)> placements)
    {
        foreach (var placement in placements)
        {
            if (!context.Signal(null, -1, LiveGroupingStage.BeforeGroupItems, placement.Parent))
            {
                return false;
            }

            placement.Parent.Children.Insert(placement.Index, placement.Child);
            if (ReferenceEquals(placement.Parent, context.Root))
            {
                _groups.Insert(placement.Index + _leadingSpecialCount, placement.Child.Group);
            }
            else
            {
                placement.Parent.Group.InsertItem(placement.Index, placement.Child.Group);
            }

            if (!context.Signal(null, -1, LiveGroupingStage.AfterGroupItems, placement.Parent))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Publishes one appearance change.</summary>
    /// <param name="context">The guarded application context.</param>
    /// <param name="change">The appearance change.</param>
    /// <param name="positions">The accepted occurrence positions.</param>
    /// <param name="slots">The stable leaf appearance slots.</param>
    /// <returns>The prepared result, or whether publication can continue.</returns>
    private bool ApplyLiveMembership(LiveGroupingApplication context, LiveMembershipChange change, Dictionary<long, int> positions, Dictionary<Node, List<object>> slots)
    {
        var leaf = (Node)change.Path.LeafToken;
        var tokens = GetLiveSlots(slots, leaf);
        var leafIndex = change.IsAddition ? FindLiveLeafInsertion(leaf, positions, context.Plan.Entry.Identity) : tokens.IndexOf(change.Path.AppearanceToken);
        if (leafIndex < 0)
        {
            return false;
        }

        var flatIndex = FindLiveFlatIndex(context.Root, leaf, leafIndex);
        return UpdateLiveCounts(context, change, leaf, flatIndex)
            && UpdateLiveItems(context, change, leaf, tokens, leafIndex, flatIndex)
            && PruneLiveGroups(context, change, flatIndex)
            && context.Signal(change, flatIndex, LiveGroupingStage.Completed, leaf);
    }

    /// <summary>Prunes empty implicit ancestors.</summary>
    /// <param name="context">The guarded application context.</param>
    /// <param name="change">The appearance change.</param>
    /// <param name="flatIndex">The current flattened boundary.</param>
    /// <returns>The prepared result, or whether publication can continue.</returns>
    private bool PruneLiveGroups(LiveGroupingApplication context, LiveMembershipChange change, int flatIndex)
    {
        if (change.IsAddition)
        {
            return true;
        }

        for (var index = change.Path.Nodes.Count - 1; index > 0; index--)
        {
            var node = (Node)change.Path.Nodes[index];
            var parent = (Node)change.Path.Nodes[index - 1];
            if (node.ItemCount != 0 || node.IsExplicit)
            {
                break;
            }

            var childIndex = parent.Children.IndexOf(node);
            if (childIndex < 0 || !context.Signal(change, flatIndex, LiveGroupingStage.BeforeGroupItems, parent))
            {
                return false;
            }

            parent.Children.RemoveAt(childIndex);
            if (ReferenceEquals(parent, context.Root))
            {
                _groups.RemoveAt(childIndex + _leadingSpecialCount);
            }
            else
            {
                parent.Group.RemoveItemAt(childIndex);
            }

            if (!context.Signal(change, flatIndex, LiveGroupingStage.AfterGroupItems, parent))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Evaluates only the dirty occurrence along the reached grouping paths.</summary>
    /// <param name="node">The retained or detached snapshot.</param>
    /// <param name="level">The description level.</param>
    /// <param name="preparation">The dirty occurrence, converter culture and preparation-only results.</param>
    private void CollectDesiredMemberships(LiveNodeSnapshot node, int level, LiveGroupingPreparation preparation)
    {
        preparation.Path.Add(node.Token);
        if (node.Description is null)
        {
            preparation.Desired.Add(new(preparation.Path.ToArray(), -1, -1));
        }
        else
        {
            var name = node.Description.GroupNameFromItem(preparation.Entry.Item, level, preparation.Culture);
            if (name is ICollection names)
            {
                foreach (var membership in names)
                {
                    CollectDesiredMembership(node, membership, level, preparation);
                }
            }
            else
            {
                CollectDesiredMembership(node, name, level, preparation);
            }
        }

        preparation.Path.RemoveAt(preparation.Path.Count - 1);
    }

    /// <summary>Resolves a membership against the parent's stored name comparison.</summary>
    /// <param name="parent">The grouping parent snapshot.</param>
    /// <param name="name">One membership name.</param>
    /// <param name="level">The parent's description level.</param>
    /// <param name="preparation">The dirty occurrence, converter culture and preparation-only results.</param>
    private void CollectDesiredMembership(LiveNodeSnapshot parent, object name, int level, LiveGroupingPreparation preparation)
    {
        LiveNodeSnapshot target = null;
        foreach (var child in parent.Children)
        {
            if (parent.Description.NamesMatch(child.Name, name))
            {
                target = child;
                break;
            }
        }

        if (target is null)
        {
            // CreateNode only touches a detached subtree. Retained node descriptions and
            // public group objects are never reconstructed or updated during preparation.
            target = CaptureLiveNode(CreateNode(name, level + 1, false, preparation.Descriptions));
            parent.Children.Add(target);
            preparation.NewNodes.Add(new(parent.Token, target.Token));
        }

        CollectDesiredMemberships(target, level + 1, preparation);
    }

    /// <summary>Identifies one leaf appearance independently of item equality or duplicate memberships.</summary>
    /// <param name="nodes">The opaque path from hidden root through leaf.</param>
    /// <param name="originalLeafIndex">The original entry index, or -1 for a new appearance.</param>
    /// <param name="originalFlatIndex">The original undecorated flat index, or -1 for a new appearance.</param>
    internal sealed class LiveMembershipPath(object[] nodes, int originalLeafIndex, int originalFlatIndex)
    {
        /// <summary>Gets the opaque ancestor and leaf node identities.</summary>
        internal IReadOnlyList<object> Nodes { get; } = Array.AsReadOnly(nodes);

        /// <summary>Gets the opaque leaf node identity.</summary>
        internal object LeafToken { get; } = nodes[^1];

        /// <summary>Gets this appearance's identity, reused by a retained desired path.</summary>
        internal object AppearanceToken { get; } = new();

        /// <summary>Gets the original leaf index, or -1 for a new appearance.</summary>
        internal int OriginalLeafIndex { get; } = originalLeafIndex;

        /// <summary>Gets the original undecorated flat index, or -1 for a new appearance.</summary>
        internal int OriginalFlatIndex { get; } = originalFlatIndex;
    }

    /// <summary>Owns the guarded publication callbacks for one application.</summary>
    /// <param name="owner">The publishing grouping owner.</param>
    /// <param name="plan">The accepted membership plan.</param>
    /// <param name="root">The captured hierarchy root.</param>
    /// <param name="generation">The accepted publication generation.</param>
    /// <param name="stillCurrent">Checks the owner generations.</param>
    /// <param name="stage">Publishes observable boundaries.</param>
    private sealed class LiveGroupingApplication(CollectionViewGrouping owner, LiveGroupingPlan plan, Node root, long generation, Func<bool> stillCurrent, Action<LiveGroupingStep> stage)
    {
        /// <summary>Gets the accepted membership plan.</summary>
        internal LiveGroupingPlan Plan { get; } = plan;

        /// <summary>Gets the captured root.</summary>
        internal Node Root { get; } = root;

        /// <summary>Checks whether publication can continue.</summary>
        /// <returns>Whether all captured generations are current.</returns>
        internal bool Current() => ReferenceEquals(Root, owner._root) && generation == owner._generation && stillCurrent();

        /// <summary>Signals a guarded observable mutation boundary.</summary>
        /// <param name="change">The appearance change.</param>
        /// <param name="index">The current flattened boundary.</param>
        /// <param name="phase">The observable mutation phase.</param>
        /// <param name="node">The affected group node.</param>
        /// <returns>The prepared result, or whether publication can continue.</returns>
        internal bool Signal(LiveMembershipChange change, int index, LiveGroupingStage phase, Node node)
        {
            if (!Current())
            {
                return false;
            }

            stage(new(change, index, phase, node.Group));
            return Current();
        }
    }

    /// <summary>Contains the invocation context and unpublished results for one dirty occurrence.</summary>
    /// <param name="entry">The dirty source occurrence.</param>
    /// <param name="culture">The converter culture.</param>
    private sealed class LiveGroupingPreparation(CollectionViewProjection.Entry entry, CultureInfo culture)
    {
        /// <summary>Gets the dirty source occurrence.</summary>
        internal CollectionViewProjection.Entry Entry { get; } = entry;

        /// <summary>Gets the converter culture.</summary>
        internal CultureInfo Culture { get; } = culture;

        /// <summary>Gets the ancestor tokens being traversed.</summary>
        internal List<object> Path { get; } = [];

        /// <summary>Gets the desired appearances.</summary>
        internal List<LiveMembershipPath> Desired { get; } = [];

        /// <summary>Gets the detached subtree placements in discovery order.</summary>
        internal List<LiveGroupPlacement> NewNodes { get; } = [];

        /// <summary>Gets the newly selected descriptions requiring observation after acceptance.</summary>
        internal HashSet<GroupDescription> Descriptions { get; } = [with(comparer: ReferenceEqualityComparer.Instance)];
    }

    /// <summary>Stores a copied hierarchy whose child list is a preparation-only overlay.</summary>
    /// <param name="token">The opaque retained or detached node identity.</param>
    /// <param name="name">The name captured before application callbacks.</param>
    /// <param name="description">The node's stored grouping description.</param>
    /// <param name="entries">The copied leaf occurrences.</param>
    private sealed class LiveNodeSnapshot(Node token, object name, GroupDescription description, CollectionViewProjection.Entry[] entries)
    {
        /// <summary>Gets the underlying node identity.</summary>
        internal Node Token { get; } = token;

        /// <summary>Gets the captured group name.</summary>
        internal object Name { get; } = name;

        /// <summary>Gets the captured description.</summary>
        internal GroupDescription Description { get; } = description;

        /// <summary>Gets the copied leaf entries.</summary>
        internal CollectionViewProjection.Entry[] Entries { get; } = entries;

        /// <summary>Gets the copied child list and detached additions.</summary>
        internal List<LiveNodeSnapshot> Children { get; } = [];
    }

    /// <summary>Describes a retained appearance move; indices exclude view decorations.</summary>
    /// <param name="OldFlatIndex">The previous flattened appearance index.</param>
    /// <param name="NewFlatIndex">The new flattened appearance index.</param>
    /// <param name="Completed">Whether the public leaf move has completed.</param>
    internal sealed record LiveSortingStep(int OldFlatIndex, int NewFlatIndex, bool Completed);

    /// <summary>Describes an observable boundary; flat indices exclude view decorations.</summary>
    /// <param name="Change">The membership operation, or null for initial group attachment.</param>
    /// <param name="FlatIndex">Its current flat boundary, or -1 for initial attachment.</param>
    /// <param name="Stage">The boundary being entered.</param>
    /// <param name="Group">The group whose observable state is affected.</param>
    internal sealed record LiveGroupingStep(LiveMembershipChange Change, int FlatIndex, LiveGroupingStage Stage, CollectionViewGroup Group);

    /// <summary>Contains a proposal that callers must validate before any publication.</summary>
    /// <param name="RootToken">The published hierarchy identity captured before callbacks.</param>
    /// <param name="Generation">The hierarchy and configuration generation captured before callbacks.</param>
    /// <param name="Entry">The dirty source occurrence.</param>
    /// <param name="Previous">All previous appearances of this occurrence.</param>
    /// <param name="Desired">All desired appearances, retaining matching old appearance identities.</param>
    /// <param name="Changes">Ordered additions followed by removals.</param>
    /// <param name="NewNodes">Detached subtree placements in discovery order.</param>
    /// <param name="NewDescriptions">Newly selected descriptions requiring observation after acceptance.</param>
    internal sealed record LiveGroupingPlan(
        object RootToken,
        long Generation,
        CollectionViewProjection.Entry Entry,
        IReadOnlyList<LiveMembershipPath> Previous,
        IReadOnlyList<LiveMembershipPath> Desired,
        IReadOnlyList<LiveMembershipChange> Changes,
        IReadOnlyList<LiveGroupPlacement> NewNodes,
        IReadOnlyCollection<GroupDescription> NewDescriptions);

    /// <summary>Describes one appearance addition or removal.</summary>
    /// <param name="IsAddition">Whether the appearance is added.</param>
    /// <param name="Path">The appearance and its opaque membership path.</param>
    internal sealed record LiveMembershipChange(bool IsAddition, LiveMembershipPath Path);

    /// <summary>Describes where a detached subtree will be attached after validation.</summary>
    /// <param name="ParentToken">The opaque parent node identity.</param>
    /// <param name="ChildToken">The opaque detached child identity.</param>
    internal sealed record LiveGroupPlacement(object ParentToken, object ChildToken);
}
#nullable restore annotations
