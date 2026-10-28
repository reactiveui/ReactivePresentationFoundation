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

    /// <summary>Clears count metadata before descendant callbacks, then actual old items.</summary>
    /// <param name="node">The old or nested current node.</param>
    /// <param name="stage">Synchronizes actual flat membership.</param>
    private void ClearStreamingNode(Node node, Action stage)
    {
        node.ItemCount = 0;
        node.Group.SetItemCount(0);
        node.Description = null;
        foreach (var child in new List<Node>(node.Children))
        {
            ClearStreamingNode(child, stage);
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
        for (var ancestor = node; ancestor is not null; ancestor = ancestor.Parent)
        {
            ancestor.ItemCount++;
            ancestor.Group.SetItemCount(ancestor.ItemCount);
        }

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
}
#nullable restore annotations
