// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Globalization;

namespace System.Windows.Data;

/// <summary>Streams unshaped native refresh loading through a stable hidden root.</summary>
#nullable disable annotations
internal sealed partial class CollectionViewGrouping
{
    /// <summary>Retains root slots independently of the transient root description.</summary>
    private readonly List<object> _streamRootSlots = [];

    /// <summary>Records a root whose count follows native loading history.</summary>
    private bool _streamRootOwned;

    /// <summary>Retains native grouping activity while clearing temporarily removes its root descriptor.</summary>
    private bool _streamGroupingActive;

    /// <summary>Tracks nested synchronous loading frames.</summary>
    private int _streamRefreshDepth;

    /// <summary>Stores the current source operation's leaf completion callback separately from outer loading.</summary>
    private Action<int, int> _streamSourceCompletion;

    /// <summary>Gets whether count and root publication follow native streaming state.</summary>
    internal bool HasStreamingHierarchy => _streamRootOwned && _streamGroupingActive;

    /// <summary>Gets whether a synchronous refresh frame is active.</summary>
    internal bool IsStreamingRefresh => _streamRefreshDepth != 0;

    /// <summary>Gets the stable root collection during native root clearing.</summary>
    internal ReadOnlyObservableCollection<object> StreamingGroups => _readOnlyGroups;

    /// <summary>Gets the independently maintained hidden-root count.</summary>
    internal int StreamingItemCount => _root.ItemCount;

    /// <summary>Retires streaming-only counts and root slots when ordinary shaping takes ownership again.</summary>
    internal void RetireStreamingHierarchy()
    {
        if (IsStreamingRefresh)
        {
            return;
        }

        _streamRootOwned = false;
        _streamRootSlots.Clear();
    }

    /// <summary>Begins native old-group clearing and initializes the next root description.</summary>
    /// <param name="stage">Synchronizes the owner's callback-visible flat items.</param>
    internal void BeginStreamingRefresh(Action stage)
    {
        _streamRefreshDepth++;
        if (!_streamRootOwned)
        {
            _streamRootOwned = true;
            _streamGroupingActive = _root?.Description is not null;
            _streamRootSlots.AddRange(_root?.Children ?? []);
        }

        _root ??= new(new(null));
        SetStreamingParents(_root, null);
        ClearStreamingNode(_root, stage);
        _streamRootSlots.Clear();
        stage();
        _groups.Clear();
        _root.StreamingTargets.Clear();
        _root.Description = Selector?.Invoke(null, 0) ?? (Descriptions.Count != 0 ? Descriptions[0] : null);
        _streamGroupingActive = _root.Description is not null;
        ObserveDescriptions([with(comparer: ReferenceEqualityComparer.Instance), .. Descriptions]);
        _generation++;
    }

    /// <summary>Ends only the current synchronous frame, retaining detached outer targets.</summary>
    internal void EndStreamingRefresh() => _streamRefreshDepth--;

    /// <summary>Accepts the current unexpanded source list without rebuilding public appearances.</summary>
    /// <param name="entries">The current native local-list occurrences.</param>
    internal void SetStreamingBackbone(IReadOnlyList<CollectionViewProjection.Entry> entries) => _backbone = new(entries);

    /// <summary>Loads a source occurrence, preserving selected target nodes across reentrant callbacks.</summary>
    /// <param name="entry">The source occurrence being loaded.</param>
    /// <param name="culture">The converter culture.</param>
    /// <param name="stage">Synchronizes flat membership before observable item changes.</param>
    /// <param name="completed">Publishes one nested source appearance after its observable group addition.</param>
    internal void LoadStreamingEntry(CollectionViewProjection.Entry entry, CultureInfo culture, Action stage, Action<int, int> completed = null)
    {
        var previous = _streamSourceCompletion;
        _streamSourceCompletion = completed;
        try
        {
            AddStreamingEntry(_root, entry, 0, culture, stage);
        }
        finally
        {
            _streamSourceCompletion = previous;
        }
    }

    /// <summary>Reads actual published root slots while count metadata may deliberately differ.</summary>
    /// <returns>The callback-visible leaf appearances.</returns>
    internal List<CollectionViewProjection.Entry> GetStreamingEntries()
    {
        List<CollectionViewProjection.Entry> entries = [];
        foreach (var slot in _streamRootSlots)
        {
            if (slot is Node node)
            {
                FlattenStreamingNode(node, entries);
            }
            else
            {
                entries.Add((CollectionViewProjection.Entry)slot);
            }
        }

        return entries;
    }

    /// <summary>Removes native first-equal appearances from the callback-visible partial hierarchy.</summary>
    /// <param name="item">The removed source payload.</param>
    /// <param name="culture">The converter culture.</param>
    /// <param name="stage">Synchronizes flat membership before group notifications.</param>
    /// <param name="completed">Publishes each reached native view removal.</param>
    internal void RemoveStreamingEntry(object item, CultureInfo culture, Action stage, Action<int, int> completed)
    {
        if (RemoveStreamingPaths(_root, item, 0, new(culture, stage, completed)))
        {
            return;
        }

        RemoveStreamingExhaustively(_root, item, new(culture, stage, completed));
    }

    /// <summary>Translates a source move within each reached currently published leaf.</summary>
    /// <param name="item">The moved source payload.</param>
    /// <param name="oldIndex">Its original source coordinate.</param>
    /// <param name="newIndex">Its destination source coordinate.</param>
    /// <param name="culture">The converter culture.</param>
    /// <param name="stage">Synchronizes flat membership before group notifications.</param>
    /// <param name="completed">Publishes each reached native view move.</param>
    internal void MoveStreamingEntry(object item, int oldIndex, int newIndex, CultureInfo culture, Action stage, Action<int, int> completed) =>
        MoveStreamingPaths(_root, item, (oldIndex, newIndex), 0, new(culture, stage, completed));

    /// <summary>Counts declared preceding child populations on one retained parent.</summary>
    /// <param name="parent">The retained parent.</param>
    /// <param name="target">The reached child.</param>
    /// <returns>The declared preceding population.</returns>
    private static int CountStreamingChildrenBefore(Node parent, Node target)
    {
        var count = 0;
        foreach (var sibling in parent.Children)
        {
            if (ReferenceEquals(sibling, target))
            {
                return count;
            }

            count += sibling.ItemCount;
        }

        return count;
    }

    /// <summary>Flattens actual retained node contents independently of count metadata and descriptor clearing.</summary>
    /// <param name="node">The published node.</param>
    /// <param name="entries">Receives actual leaf appearances.</param>
    private static void FlattenStreamingNode(Node node, List<CollectionViewProjection.Entry> entries)
    {
        foreach (var child in node.Children)
        {
            FlattenStreamingNode(child, entries);
        }

        entries.AddRange(node.Entries);
    }

    /// <summary>Retains native parent links even when nested refresh later detaches a selected target.</summary>
    /// <param name="node">The current node.</param>
    /// <param name="parent">Its native parent.</param>
    private static void SetStreamingParents(Node node, Node parent)
    {
        node.Parent = parent;
        foreach (var child in node.Children)
        {
            SetStreamingParents(child, node);
        }
    }

    /// <summary>Resolves native weak name targets before searching current public children.</summary>
    /// <param name="node">The current parent.</param>
    /// <param name="name">The reached membership name.</param>
    /// <returns>The retained target, including a detached outer target, or null.</returns>
    private static Node FindStreamingTarget(Node node, object name)
    {
        for (var index = node.StreamingTargets.Count - 1; index >= 0; index--)
        {
            if (node.StreamingTargets[index].TryGetTarget(out var target) && node.Description.NamesMatch(target.Group.Name, name))
            {
                return target;
            }
        }

        foreach (var child in node.Children)
        {
            if (node.Description.NamesMatch(child.Group.Name, name))
            {
                node.StreamingTargets.Add(new(child));
                return child;
            }
        }

        return null;
    }

    /// <summary>Finds the first equal direct leaf without assuming source occurrence ownership.</summary>
    /// <param name="node">The reached current or detached group.</param>
    /// <param name="item">The requested payload.</param>
    /// <returns>The direct leaf coordinate, or minus one.</returns>
    private static int FindStreamingItem(Node node, object item)
    {
        for (var index = 0; index < node.Entries.Count; index++)
        {
            if (ReferenceEquals(node.Entries[index].Item, item) || Equals(node.Entries[index].Item, item))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Records the native zero-count transition through its removal-only collector.</summary>
    /// <param name="groups">The native collector, absent when an increment crosses zero.</param>
    /// <param name="node">The group whose declared count reached zero.</param>
    private static void RecordStreamingEmptyGroup(List<Node> groups, Node node) => groups.Add(node);

    /// <summary>Changes native ancestor counts before publishing any structural removal.</summary>
    /// <param name="node">The reached direct leaf group.</param>
    /// <param name="delta">The native leaf count increment.</param>
    /// <param name="stage">Synchronizes membership before empty-group notifications.</param>
    private void ChangeStreamingCounts(Node node, int delta, Action stage)
    {
        // Native ChangeCounts allocates its empty-group collector only for removal.
        // A reentrant removal can leave negative counts; a later increment to zero
        // reaches that absent collector and preserves the native exception timing.
        List<Node> emptyGroups = delta < 0 ? [] : null;
        for (var ancestor = node; ancestor is not null; ancestor = ancestor.Parent)
        {
            ancestor.ItemCount += delta;
            ancestor.Group.SetItemCount(ancestor.ItemCount);
            if (ancestor.ItemCount == 0)
            {
                RecordStreamingEmptyGroup(emptyGroups, ancestor);
            }
        }

        if (emptyGroups is null)
        {
            return;
        }

        foreach (var empty in emptyGroups)
        {
            RemoveStreamingEmptyGroup(empty, stage);
        }
    }

    /// <summary>Clears a newly empty implicit group before removing its published parent slot.</summary>
    /// <param name="node">The empty group selected after all ancestor counts changed.</param>
    /// <param name="stage">Synchronizes actual flat membership.</param>
    private void RemoveStreamingEmptyGroup(Node node, Action stage)
    {
        var parent = node.Parent;
        if (parent is null || node.IsExplicit)
        {
            return;
        }

        var index = parent.Children.IndexOf(node);
        if (index < 0)
        {
            return;
        }

        var slot = ReferenceEquals(parent, _root) ? _streamRootSlots.IndexOf(node) : -1;
        ClearStreamingNode(node, stage);
        _ = parent.StreamingTargets.RemoveAll(target => target.TryGetTarget(out var child) && ReferenceEquals(child, node));
        parent.Children.RemoveAt(index);
        if (ReferenceEquals(parent, _root))
        {
            _streamRootSlots.RemoveAt(slot);
            stage();
            _groups.RemoveAt(slot);
            return;
        }

        stage();
        parent.Group.RemoveItemAt(index);
    }

    /// <summary>Removes a reached direct first-equal slot, retaining native count and callback order.</summary>
    /// <param name="node">The current direct group.</param>
    /// <param name="item">The removed source payload.</param>
    /// <param name="mutation">The current source publication callbacks.</param>
    /// <returns>Whether an equal appearance was present.</returns>
    private bool RemoveStreamingLeaf(Node node, object item, StreamingMutation mutation)
    {
        var local = FindStreamingItem(node, item);
        if (local < 0)
        {
            return false;
        }

        var entry = node.Entries[local];
        var slot = _streamRootSlots.IndexOf(entry);
        var index = ReferenceEquals(node, _root) ? CountStreamingSlotsBefore(slot) : FindStreamingLeafOffset(node, local);
        var oldCount = _root.ItemCount;
        ChangeStreamingCounts(node, -1, mutation.Stage);
        if (node.Entries.Count != 0)
        {
            node.Entries.RemoveAt(local);
            if (ReferenceEquals(node, _root))
            {
                _streamRootSlots.RemoveAt(slot);
                mutation.Stage();
                _groups.RemoveAt(slot);
            }
            else
            {
                mutation.Stage();
                node.Group.RemoveItemAt(local);
            }
        }

        mutation.Completed(oldCount, index);
        return true;
    }

    /// <summary>Searches still-published old groups when cleared descriptions cannot locate the removed item.</summary>
    /// <param name="node">The reached current group.</param>
    /// <param name="item">The missing source payload.</param>
    /// <param name="mutation">The current source publication callbacks.</param>
    private void RemoveStreamingExhaustively(Node node, object item, StreamingMutation mutation)
    {
        if (RemoveStreamingLeaf(node, item, mutation))
        {
            return;
        }

        for (var index = node.Children.Count - 1; index >= 0; index--)
        {
            RemoveStreamingExhaustively(node.Children[index], item, mutation);
        }
    }

    /// <summary>Resolves native removal membership names against each current description.</summary>
    /// <param name="node">The reached current group.</param>
    /// <param name="item">The removed payload.</param>
    /// <param name="level">The current grouping depth.</param>
    /// <param name="mutation">The current source publication callbacks.</param>
    /// <returns>Whether every requested membership contained the payload.</returns>
    private bool RemoveStreamingPaths(Node node, object item, int level, StreamingMutation mutation)
    {
        if (node.Description is null)
        {
            return RemoveStreamingLeaf(node, item, mutation);
        }

        var name = node.Description.GroupNameFromItem(item, level, mutation.Culture);
        var found = true;
        if (name is ICollection names)
        {
            foreach (var membership in names)
            {
                found &= RemoveStreamingMembership(node, item, membership, level, mutation);
            }

            return found;
        }

        return RemoveStreamingMembership(node, item, name, level, mutation);
    }

    /// <summary>Removes from a named current or retained target without creating missing groups.</summary>
    /// <param name="node">The current parent.</param>
    /// <param name="item">The removed payload.</param>
    /// <param name="name">The requested group name.</param>
    /// <param name="level">The current grouping depth.</param>
    /// <param name="mutation">The current source publication callbacks.</param>
    /// <returns>Whether the requested membership contained the payload.</returns>
    private bool RemoveStreamingMembership(Node node, object item, object name, int level, StreamingMutation mutation)
    {
        var target = FindStreamingTarget(node, name);
        return target is not null && RemoveStreamingPaths(target, item, level + 1, mutation);
    }

    /// <summary>Moves within the native currently reached membership paths.</summary>
    /// <param name="node">The current group.</param>
    /// <param name="item">The moved payload.</param>
    /// <param name="positions">The native original and destination source coordinates.</param>
    /// <param name="level">The current grouping depth.</param>
    /// <param name="mutation">The current source publication callbacks.</param>
    private void MoveStreamingPaths(Node node, object item, (int OldIndex, int NewIndex) positions, int level, StreamingMutation mutation)
    {
        if (node.Description is null)
        {
            MoveStreamingLeaf(node, positions, mutation);
            return;
        }

        var name = node.Description.GroupNameFromItem(item, level, mutation.Culture);
        if (name is ICollection names)
        {
            foreach (var membership in names)
            {
                MoveStreamingMembership(node, item, membership, positions, level, mutation);
            }

            return;
        }

        MoveStreamingMembership(node, item, name, positions, level, mutation);
    }

    /// <summary>Moves within one named current target.</summary>
    /// <param name="node">The current parent.</param>
    /// <param name="item">The moved payload.</param>
    /// <param name="name">The requested group name.</param>
    /// <param name="positions">The native original and destination source coordinates.</param>
    /// <param name="level">The current grouping depth.</param>
    /// <param name="mutation">The current source publication callbacks.</param>
    private void MoveStreamingMembership(Node node, object item, object name, (int OldIndex, int NewIndex) positions, int level, StreamingMutation mutation)
    {
        var target = FindStreamingTarget(node, name);
        if (target is null)
        {
            return;
        }

        MoveStreamingPaths(target, item, positions, level + 1, mutation);
    }

    /// <summary>Translates and moves native local leaf coordinates against the post-move source.</summary>
    /// <param name="node">The reached direct group.</param>
    /// <param name="positions">The native original and destination source coordinates.</param>
    /// <param name="mutation">The current source publication callbacks.</param>
    private void MoveStreamingLeaf(Node node, (int OldIndex, int NewIndex) positions, StreamingMutation mutation)
    {
        var local = TranslateSourceLeafMove(node, _backbone, positions.OldIndex, positions.NewIndex, static () => true);
        if (local.OldIndex == local.NewIndex || local.OldIndex < 0)
        {
            return;
        }

        var oldFlat = FindStreamingLeafOffset(node, local.OldIndex);
        var newFlat = FindStreamingLeafOffset(node, local.NewIndex);
        var entry = node.Entries[local.OldIndex];
        node.Entries.RemoveAt(local.OldIndex);
        node.Entries.Insert(local.NewIndex, entry);
        mutation.Stage();
        node.Group.MoveItem(local.OldIndex, local.NewIndex);
        mutation.Completed(oldFlat, newFlat);
    }

    /// <summary>Counts the native populations preceding a mixed root slot.</summary>
    /// <param name="index">The root slot coordinate.</param>
    /// <returns>The declared preceding leaf population.</returns>
    private int CountStreamingSlotsBefore(int index)
    {
        var count = 0;
        for (var slot = 0; slot < index; slot++)
        {
            count += _streamRootSlots[slot] is Node child ? child.ItemCount : 1;
        }

        return count;
    }

    /// <summary>Clears count metadata before descendant callbacks, then actual old items.</summary>
    /// <param name="node">The old or nested current node.</param>
    /// <param name="stage">Synchronizes actual flat membership.</param>
    private void ClearStreamingNode(Node node, Action stage)
    {
        node.ItemCount = 0;
        node.Group.SetItemCount(0);
        if (node.Description is not null)
        {
            node.Description = null;
            var count = node.Children.Count;
            for (var index = 0; index < count; index++)
            {
                ClearStreamingNode(node.Children[index], stage);
            }
        }

        node.Entries.Clear();
        node.Children.Clear();
        stage();
        node.Group.ClearItems();
        if (ReferenceEquals(node, _root))
        {
            return;
        }

        node.StreamingTargets.Clear();
    }

    /// <summary>Evaluates reached grouping paths against the currently selected node.</summary>
    /// <param name="node">The current or detached target.</param>
    /// <param name="entry">The source occurrence.</param>
    /// <param name="level">The grouping depth.</param>
    /// <param name="culture">The converter culture.</param>
    /// <param name="stage">Synchronizes observable flat membership.</param>
    private void AddStreamingEntry(Node node, CollectionViewProjection.Entry entry, int level, CultureInfo culture, Action stage)
    {
        if (node.Description is null)
        {
            AddStreamingLeaf(node, entry, stage);
            return;
        }

        var name = node.Description.GroupNameFromItem(entry.Item, level, culture);
        if (name is ICollection names)
        {
            foreach (var membership in names)
            {
                AddStreamingMembership(node, entry, membership, level, culture, stage);
            }

            return;
        }

        AddStreamingMembership(node, entry, name, level, culture, stage);
    }

    /// <summary>Publishes an empty selected group before admitting its first item.</summary>
    /// <param name="node">The current parent.</param>
    /// <param name="entry">The admitted source occurrence.</param>
    /// <param name="name">The selected membership name.</param>
    /// <param name="level">The grouping depth.</param>
    /// <param name="culture">The converter culture.</param>
    /// <param name="stage">Synchronizes callback-visible flat membership.</param>
    private void AddStreamingMembership(Node node, CollectionViewProjection.Entry entry, object name, int level, CultureInfo culture, Action stage)
    {
        var target = FindStreamingTarget(node, name) ?? AttachStreamingNode(node, name, level + 1, stage);
        AddStreamingEntry(target, entry, level + 1, culture, stage);
    }

    /// <summary>Attaches a new empty group and retains its target across root callbacks.</summary>
    /// <param name="parent">The current parent.</param>
    /// <param name="name">The new group name.</param>
    /// <param name="level">The new grouping depth.</param>
    /// <param name="stage">Synchronizes flat membership.</param>
    /// <returns>The selected target, which can become detached during its add callback.</returns>
    private Node AttachStreamingNode(Node parent, object name, int level, Action stage)
    {
        HashSet<GroupDescription> descriptions = [with(comparer: ReferenceEqualityComparer.Instance)];
        var node = CreateNode(name, level, false, descriptions);
        SetStreamingParents(node, parent);
        parent.Children.Add(node);
        if (ReferenceEquals(parent, _root))
        {
            _streamRootSlots.Add(node);
            stage();
            _groups.Add(node.Group);
        }
        else
        {
            stage();
            parent.Group.InsertItem(parent.Group.Items.Count, node.Group);
        }

        parent.StreamingTargets.Add(new(node));
        return node;
    }

    /// <summary>Changes descendant counts before actual leaf mutation, preserving native callback order.</summary>
    /// <param name="node">The selected target, including detached targets.</param>
    /// <param name="entry">The source occurrence.</param>
    /// <param name="stage">Synchronizes flat membership before observable item addition.</param>
    private void AddStreamingLeaf(Node node, CollectionViewProjection.Entry entry, Action stage)
    {
        var completed = _streamSourceCompletion;
        var oldCount = _root.ItemCount;
        ChangeStreamingCounts(node, 1, stage);

        node.Entries.Add(entry);
        if (ReferenceEquals(node, _root))
        {
            _streamRootSlots.Add(entry);
            stage();
            _groups.Add(entry.Item);
            completed?.Invoke(oldCount, FindStreamingLeafOffset(node, node.Entries.Count - 1));
            return;
        }

        stage();
        node.Group.InsertItem(node.Group.Items.Count, entry.Item);
        completed?.Invoke(oldCount, FindStreamingLeafOffset(node, node.Entries.Count - 1));
    }

    /// <summary>Translates a reached leaf slot using declared native sibling counts.</summary>
    /// <param name="node">The reached leaf.</param>
    /// <param name="index">The local leaf coordinate.</param>
    /// <returns>The flattened native count coordinate.</returns>
    private int FindStreamingLeafOffset(Node node, int index)
    {
        if (ReferenceEquals(node, _root))
        {
            return _root.ItemCount - 1;
        }

        for (var current = node; current.Parent is { } parent; current = parent)
        {
            index += ReferenceEquals(parent, _root) ? CountStreamingRootBefore(current) : CountStreamingChildrenBefore(parent, current);
        }

        return index;
    }

    /// <summary>Counts mixed native root slots preceding a reached named group.</summary>
    /// <param name="target">The reached root child.</param>
    /// <returns>The declared preceding root population.</returns>
    private int CountStreamingRootBefore(Node target)
    {
        var count = 0;
        foreach (var slot in _streamRootSlots)
        {
            if (ReferenceEquals(slot, target))
            {
                return count;
            }

            count += slot is Node sibling ? sibling.ItemCount : 1;
        }

        return count;
    }

    /// <summary>Retains callbacks and culture for one synchronous native source operation.</summary>
    /// <param name="culture">The converter culture.</param>
    /// <param name="stage">Synchronizes flat membership.</param>
    /// <param name="completed">Publishes a native view event.</param>
    private sealed class StreamingMutation(CultureInfo culture, Action stage, Action<int, int> completed)
    {
        /// <summary>Gets the converter culture.</summary>
        internal CultureInfo Culture { get; } = culture;

        /// <summary>Gets the flat membership synchronization callback.</summary>
        internal Action Stage { get; } = stage;

        /// <summary>Gets the native view publication callback.</summary>
        internal Action<int, int> Completed { get; } = completed;
    }
}
#nullable restore annotations
