// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Data;

/// <summary>Composes group construction, descriptor observation and observable hierarchy updates.</summary>
#nullable disable annotations
internal sealed partial class CollectionViewGrouping
{
    /// <summary>Prevents recursive framework group registration on one thread.</summary>
    [ThreadStatic]
    private static bool _registeringGroupType;

    /// <summary>Stores the owning view's refresh callback.</summary>
    private readonly Action _invalidate;

    /// <summary>Stores the observable root group collection.</summary>
    private readonly ObservableCollection<object> _groups = [];

    /// <summary>Stores the stable read-only root collection.</summary>
    private readonly ReadOnlyObservableCollection<object> _readOnlyGroups;

    /// <summary>Stores descriptions observed by the current hierarchy.</summary>
    private readonly Dictionary<GroupDescription, DescriptionSubscription> _observedDescriptions = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Stores the last published hierarchy.</summary>
    private Node _root;

    /// <summary>Stores the prepared hierarchy until flat projection state has been installed.</summary>
    private Node _pendingRoot;

    /// <summary>Stores accepted filtered and sorted occurrences before grouping expands them.</summary>
    private List<CollectionViewProjection.Entry> _backbone = [];

    /// <summary>Stores the backbone corresponding to the prepared hierarchy.</summary>
    private List<CollectionViewProjection.Entry> _pendingBackbone;

    /// <summary>Identifies a complete local-list rebuild requiring native root Reset/Add publication.</summary>
    private bool _pendingFullRebuild;

    /// <summary>Tracks changes to the published hierarchy or its configuration.</summary>
    private long _generation;

    /// <summary>Stores the per-parent description selector.</summary>
    private GroupDescriptionSelectorCallback _selector;

    /// <summary>Stores the number of special root items before named groups.</summary>
    private int _leadingSpecialCount;

    /// <summary>Initializes a new instance of the <see cref="CollectionViewGrouping"/> class.</summary>
    /// <param name="invalidate">Requests a refresh of the owning view.</param>
    internal CollectionViewGrouping(Action invalidate)
    {
        _invalidate = invalidate;
        _readOnlyGroups = new(_groups);
        Descriptions.CollectionChanged += OnDescriptionsChanged;
    }

    /// <summary>Gets the observable grouping configuration.</summary>
    internal ObservableCollection<GroupDescription> Descriptions { get; } = [];

    /// <summary>Gets the group hierarchy, or null when grouping is inactive.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "SST2306", Justification = "The canonical WPF contract returns null when grouping is inactive.")]
    internal ReadOnlyObservableCollection<object> Groups
    {
        get
        {
            if (HasStreamingHierarchy)
            {
                return StreamingGroups;
            }

            return _root?.Description is null ? null : _readOnlyGroups;
        }
    }

    /// <summary>Gets or sets the per-parent description selector.</summary>
    internal GroupDescriptionSelectorCallback Selector
    {
        get => _selector;
        set
        {
            _selector = value;
            _generation++;
        }
    }

    /// <summary>Gets the hierarchy and configuration generation.</summary>
    internal long Generation => _generation;

    /// <summary>Gets the filtered and sorted occurrences underlying the published groups.</summary>
    internal IReadOnlyList<CollectionViewProjection.Entry> Backbone => _backbone;

    /// <summary>Builds a hierarchy and returns its flat leaf appearances.</summary>
    /// <param name="entries">The filtered and sorted source occurrences.</param>
    /// <param name="culture">The comparison and converter culture.</param>
    /// <param name="preserveGroupOrder">Whether a source mutation retains surviving group order.</param>
    /// <param name="unpublished">Accepted occurrences whose incomplete admission retains only already published appearances.</param>
    /// <returns>The flattened leaf appearances.</returns>
    internal List<CollectionViewProjection.Entry> Build(
        List<CollectionViewProjection.Entry> entries,
        CultureInfo culture,
        bool preserveGroupOrder,
        IReadOnlySet<long> unpublished = null)
    {
        RetireStreamingHierarchy();
        var backbone = new List<CollectionViewProjection.Entry>(entries);
        HashSet<GroupDescription> descriptions = [with(comparer: ReferenceEqualityComparer.Instance), .. Descriptions];
        var root = CreateNode(null, 0, true, descriptions);
        foreach (var entry in entries)
        {
            if (unpublished?.Contains(entry.Identity) == true)
            {
                RetainPublishedSourceEntry(root, entry, descriptions);
                continue;
            }

            AddEntry(root, entry, 0, culture, descriptions);
        }

        if (unpublished is not null)
        {
            RetainPublishedEmptySourceGroups(root, descriptions);
        }

        if (preserveGroupOrder && _root is not null)
        {
            Dictionary<long, int> positions = [with(capacity: entries.Count)];
            for (var index = 0; index < entries.Count; index++)
            {
                positions.Add(entries[index].Identity, index);
            }

            PreserveGroupOrder(_root, root, positions);
        }

        var flattened = new List<CollectionViewProjection.Entry>();
        OrderGroups(root, culture);
        Flatten(root, flattened);
        ObserveDescriptions(descriptions);
        _pendingRoot = root;
        _pendingBackbone = backbone;
        _pendingFullRebuild = unpublished is null;
        return flattened;
    }

    /// <summary>Publishes the prepared hierarchy after the view's flat projection is current.</summary>
    /// <param name="leading">Special root items before named groups.</param>
    /// <param name="trailing">Special root items after named groups.</param>
    /// <param name="sourceStage">Synchronizes native callback-visible flat membership during a complete rebuild.</param>
    /// <returns>Whether grouping became active or inactive.</returns>
    internal bool Publish(IReadOnlyList<object> leading, IReadOnlyList<object> trailing, Action sourceStage = null)
    {
        var wasGrouping = _root?.Description is not null;
        var next = _pendingRoot;
        var backbone = _pendingBackbone;
        var fullRebuild = _pendingFullRebuild;
        _pendingRoot = null;
        _pendingBackbone = null;
        _pendingFullRebuild = false;
        if (next is null)
        {
            return false;
        }

        _generation++;
        _backbone = backbone;
        if (fullRebuild)
        {
            ClearPublishedSourceGroups(_root, sourceStage);
        }
        else
        {
            ReconcileNodes(_root, next);
        }

        _root = next;
        SynchronizeSourceRootStage(fullRebuild, sourceStage);
        var isGrouping = next.Description is not null;
        _leadingSpecialCount = isGrouping ? leading.Count : 0;
        var roots = new List<object>(next.Children.Count + (isGrouping ? leading.Count + trailing.Count : 0));
        if (isGrouping)
        {
            roots.AddRange(leading);
        }

        foreach (var child in next.Children)
        {
            roots.Add(child.Group);
        }

        if (isGrouping)
        {
            roots.AddRange(trailing);
        }

        PublishSourceRootGroups(roots, fullRebuild);
        return wasGrouping != (next.Description is not null);
    }

    /// <summary>Keeps surviving groups in their established order during incremental source changes.</summary>
    /// <param name="previous">The published parent.</param>
    /// <param name="next">The prepared parent.</param>
    /// <param name="positions">The sorted source positions used to insert newly discovered groups.</param>
    private static void PreserveGroupOrder(Node previous, Node next, Dictionary<long, int> positions)
    {
        if (next.Description is null || !ReferenceEquals(previous.Description, next.Description))
        {
            return;
        }

        var remaining = new List<Node>(next.Children);
        var ordered = new List<Node>(remaining.Count);
        foreach (var oldChild in previous.Children)
        {
            if (TakeMatchingGroup(oldChild, next.Description, remaining) is not { } candidate)
            {
                continue;
            }

            PreserveGroupOrder(oldChild, candidate, positions);
            ordered.Add(candidate);
        }

        foreach (var child in remaining)
        {
            ordered.Insert(FindInsertionIndex(next.Description, child, ordered, positions), child);
        }

        next.Children.Clear();
        next.Children.AddRange(ordered);
    }

    /// <summary>Removes the first group matching a retained sibling.</summary>
    /// <param name="previous">The retained sibling.</param>
    /// <param name="description">The active grouping description.</param>
    /// <param name="remaining">The prepared sibling candidates.</param>
    /// <returns>The matching candidate, or null.</returns>
    private static Node TakeMatchingGroup(Node previous, GroupDescription description, List<Node> remaining)
    {
        for (var index = 0; index < remaining.Count; index++)
        {
            if (!description.NamesMatch(previous.Group.Name, remaining[index].Group.Name))
            {
                continue;
            }

            var matching = remaining[index];
            remaining.RemoveAt(index);
            return matching;
        }

        return null;
    }

    /// <summary>Finds the stable insertion point for one newly discovered group.</summary>
    /// <param name="description">The active grouping description.</param>
    /// <param name="child">The new group.</param>
    /// <param name="ordered">The retained groups already ordered.</param>
    /// <param name="positions">The sorted source positions.</param>
    /// <returns>The insertion index.</returns>
    private static int FindInsertionIndex(GroupDescription description, Node child, List<Node> ordered, Dictionary<long, int> positions)
    {
        var lowerBound = description.CustomSort is not null || description.ShouldSerializeSortDescriptions()
            ? ordered.Count
            : description.GroupNames.Count;
        for (var index = lowerBound; index < ordered.Count; index++)
        {
            var otherSeed = SeedPosition(ordered[index], positions);
            if (otherSeed != int.MaxValue && SeedPosition(child, positions) < otherSeed)
            {
                return index;
            }
        }

        return ordered.Count;
    }

    /// <summary>Finds a group's first leaf position for inserting a newly discovered sibling.</summary>
    /// <param name="node">The candidate group.</param>
    /// <param name="positions">The sorted source positions.</param>
    /// <returns>The first position, or the largest integer for an empty group.</returns>
    private static int SeedPosition(Node node, Dictionary<long, int> positions)
    {
        if (node.Description is null)
        {
            return node.Entries.Count == 0 ? int.MaxValue : positions.GetValueOrDefault(node.Entries[0].Identity, int.MaxValue);
        }

        if (node.Description.GroupNames.Count != 0)
        {
            return int.MaxValue;
        }

        foreach (var child in node.Children)
        {
            var position = SeedPosition(child, positions);
            if (position != int.MaxValue)
            {
                return position;
            }
        }

        return int.MaxValue;
    }

    /// <summary>Projects ordered hierarchy leaves without exposing group nodes as view items.</summary>
    /// <param name="node">The prepared hierarchy.</param>
    /// <param name="flattened">Receives each leaf appearance.</param>
    private static void Flatten(Node node, List<CollectionViewProjection.Entry> flattened)
    {
        if (node.Description is null)
        {
            flattened.AddRange(node.Entries);
            return;
        }

        foreach (var child in node.Children)
        {
            Flatten(child, flattened);
        }
    }

    /// <summary>Reads a declarative ordering property from a group object.</summary>
    /// <param name="value">The group object.</param>
    /// <param name="path">The sort property path.</param>
    /// <returns>The resolved value.</returns>
    private static object ReadValue(object value, string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return value;
        }

        foreach (var segment in path.Split('.'))
        {
            if (value is null)
            {
                return null;
            }

            if (value is CollectionViewGroupNode && !RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled && !_registeringGroupType &&
                !TypeDescriptor.GetProvider(typeof(CollectionViewGroupNode)).IsRegisteredType(typeof(CollectionViewGroupNode)))
            {
                try
                {
                    _registeringGroupType = true;
                    RPF.RuntimeTypeRegistration<CollectionViewGroupNode>.RegisterConverter();
                }
                finally
                {
                    _registeringGroupType = false;
                }
            }

            value = RPF.RuntimeTypeRegistry.GetPropertiesForInstance(value)[segment]?.GetValue(value);
        }

        return value;
    }

    /// <summary>Finds a retained group with a matching name.</summary>
    /// <param name="description">The active grouping description.</param>
    /// <param name="child">The prepared child.</param>
    /// <param name="available">The retained candidates.</param>
    /// <returns>The matching node, or null.</returns>
    private static Node FindMatchingNode(GroupDescription description, Node child, List<Node> available)
    {
        foreach (var candidate in available)
        {
            if (description.NamesMatch(candidate.Group.Name, child.Group.Name))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>Compares group objects using the owning description.</summary>
    /// <param name="description">The ordering configuration.</param>
    /// <param name="left">The first group.</param>
    /// <param name="right">The second group.</param>
    /// <param name="culture">The comparison culture.</param>
    /// <returns>The group ordering.</returns>
    private static int CompareGroups(GroupDescription description, CollectionViewGroup left, CollectionViewGroup right, CultureInfo culture)
    {
        if (description.CustomSort is not null)
        {
            return description.CustomSort.Compare(left, right);
        }

        var comparer = new Comparer(culture ?? CultureInfo.CurrentCulture);
        foreach (var sort in description.SortDescriptions)
        {
            var comparison = comparer.Compare(ReadValue(left, sort.PropertyName), ReadValue(right, sort.PropertyName));
            if (comparison != 0)
            {
                return sort.Direction == ListSortDirection.Descending ? -comparison : comparison;
            }
        }

        return 0;
    }

    /// <summary>Reuses surviving group identities and publishes their item changes.</summary>
    /// <param name="previous">The prior parent, when present.</param>
    /// <param name="next">The prepared parent.</param>
    private static void ReconcileNodes(Node previous, Node next)
    {
        var available = previous is null ? new List<Node>() : new(previous.Children);
        foreach (var child in next.Children)
        {
            var matching = FindMatchingNode(next.Description, child, available);

            if (matching is not null)
            {
                _ = available.Remove(matching);
                child.Group = matching.Group;
            }

            ReconcileNodes(matching, child);
        }

        var items = new List<object>();
        if (next.Description is null)
        {
            foreach (var entry in next.Entries)
            {
                items.Add(entry.Item);
            }
        }
        else
        {
            foreach (var child in next.Children)
            {
                items.Add(child.Group);
            }
        }

        next.Group.Update(next.Description is null, next.ItemCount, items);
    }

    /// <summary>Orders each level stably and prepares the group objects used by comparers.</summary>
    /// <param name="node">The parent group.</param>
    /// <param name="culture">The group comparison culture.</param>
    private static void OrderGroups(Node node, CultureInfo culture)
    {
        var items = new List<object>();
        if (node.Description is null)
        {
            node.ItemCount = node.Entries.Count;
            foreach (var entry in node.Entries)
            {
                items.Add(entry.Item);
            }
        }
        else
        {
            foreach (var child in node.Children)
            {
                OrderGroups(child, culture);
                node.ItemCount += child.ItemCount;
            }

            var description = node.Description;
            if (description.CustomSort is not null || description.ShouldSerializeSortDescriptions())
            {
                Dictionary<Node, int> positions = [with(capacity: node.Children.Count)];
                for (var index = 0; index < node.Children.Count; index++)
                {
                    positions.Add(node.Children[index], index);
                }

                node.Children.Sort((left, right) =>
                {
                    var comparison = CompareGroups(description, left.Group, right.Group, culture);
                    return comparison != 0 ? comparison : positions[left].CompareTo(positions[right]);
                });
            }

            foreach (var child in node.Children)
            {
                items.Add(child.Group);
            }
        }

        node.Group.Update(node.Description is null, node.ItemCount, items);
    }

    /// <summary>Creates a group and its explicit descendants.</summary>
    /// <param name="name">The group name.</param>
    /// <param name="level">The description level.</param>
    /// <param name="isRoot">Whether the node is the hidden root.</param>
    /// <param name="descriptions">The descriptions used by this hierarchy.</param>
    /// <param name="isExplicit">Whether this node comes from the parent's explicit group names.</param>
    /// <returns>The initialized node.</returns>
    private Node CreateNode(object name, int level, bool isRoot, HashSet<GroupDescription> descriptions, bool isExplicit = false)
    {
        var node = new Node(new(name)) { IsExplicit = isExplicit };
        node.Description = Selector?.Invoke(isRoot ? null : node.Group, level)
            ?? (level < Descriptions.Count ? Descriptions[level] : null);
        if (node.Description is null)
        {
            return node;
        }

        _ = descriptions.Add(node.Description);
        foreach (var explicitName in node.Description.GroupNames)
        {
            node.Children.Add(CreateNode(explicitName, level + 1, false, descriptions, true));
        }

        return node;
    }

    /// <summary>Adds one source occurrence to its single or multiple memberships.</summary>
    /// <param name="node">The parent group.</param>
    /// <param name="entry">The source occurrence.</param>
    /// <param name="level">The description level.</param>
    /// <param name="culture">The converter culture.</param>
    /// <param name="descriptions">The descriptions used by this hierarchy.</param>
    private void AddEntry(Node node, CollectionViewProjection.Entry entry, int level, CultureInfo culture, HashSet<GroupDescription> descriptions)
    {
        if (node.Description is null)
        {
            node.Entries.Add(entry);
            return;
        }

        var name = node.Description.GroupNameFromItem(entry.Item, level, culture);
        if (name is ICollection names)
        {
            foreach (var membership in names)
            {
                AddMembership(node, entry, membership, level, culture, descriptions);
            }

            return;
        }

        AddMembership(node, entry, name, level, culture, descriptions);
    }

    /// <summary>Adds an occurrence to the first matching group, creating one when necessary.</summary>
    /// <param name="node">The parent group.</param>
    /// <param name="entry">The source occurrence.</param>
    /// <param name="name">The membership name.</param>
    /// <param name="level">The description level.</param>
    /// <param name="culture">The converter culture.</param>
    /// <param name="descriptions">The descriptions used by this hierarchy.</param>
    private void AddMembership(Node node, CollectionViewProjection.Entry entry, object name, int level, CultureInfo culture, HashSet<GroupDescription> descriptions)
    {
        Node target = null;
        foreach (var child in node.Children)
        {
            if (node.Description.NamesMatch(child.Group.Name, name))
            {
                target = child;
                break;
            }
        }

        if (target is null)
        {
            target = CreateNode(name, level + 1, false, descriptions);
            node.Children.Add(target);
        }

        AddEntry(target, entry, level + 1, culture, descriptions);
    }

    /// <summary>Updates weak subscriptions for configured and selector-provided descriptions.</summary>
    /// <param name="descriptions">The descriptions used by the prepared hierarchy.</param>
    private void ObserveDescriptions(HashSet<GroupDescription> descriptions)
    {
        foreach (var pair in _observedDescriptions)
        {
            if (!descriptions.Contains(pair.Key))
            {
                pair.Value.Detach();
            }
        }

        Dictionary<GroupDescription, DescriptionSubscription> retained = [with(comparer: ReferenceEqualityComparer.Instance)];
        foreach (var description in descriptions)
        {
            retained.Add(description, _observedDescriptions.TryGetValue(description, out var subscription)
                ? subscription
                : new(this, description));
        }

        _observedDescriptions.Clear();
        foreach (var pair in retained)
        {
            _observedDescriptions.Add(pair.Key, pair.Value);
        }
    }

    /// <summary>Requests refresh after a grouping configuration mutation.</summary>
    /// <param name="sender">The description collection.</param>
    /// <param name="args">The mutation.</param>
    private void OnDescriptionsChanged(object sender, NotifyCollectionChangedEventArgs args)
    {
        _ = sender;
        _ = args;
        _generation++;
        _invalidate();
    }

    /// <summary>Relays descriptor changes without retaining the owning view.</summary>
    private sealed class DescriptionSubscription
    {
        /// <summary>Stores the hierarchy weakly.</summary>
        private readonly WeakReference<CollectionViewGrouping> _owner;

        /// <summary>Stores the description weakly for detachment.</summary>
        private readonly WeakReference<GroupDescription> _source;

        /// <summary>Initializes a new instance of the <see cref="DescriptionSubscription"/> class.</summary>
        /// <param name="owner">The grouping engine receiving changes.</param>
        /// <param name="source">The observed description.</param>
        internal DescriptionSubscription(CollectionViewGrouping owner, GroupDescription source)
        {
            _owner = new(owner);
            _source = new(source);
            ((INotifyPropertyChanged)source).PropertyChanged += OnChanged;
        }

        /// <summary>Removes the descriptor handler.</summary>
        internal void Detach()
        {
            if (!_source.TryGetTarget(out var source))
            {
                return;
            }

            ((INotifyPropertyChanged)source).PropertyChanged -= OnChanged;
        }

        /// <summary>Refreshes the live owner or detaches after it has been collected.</summary>
        /// <param name="sender">The changed description.</param>
        /// <param name="args">The property change.</param>
        private void OnChanged(object sender, PropertyChangedEventArgs args)
        {
            _ = sender;
            _ = args;
            if (_owner.TryGetTarget(out var owner))
            {
                owner._generation++;
                owner._invalidate();
                return;
            }

            Detach();
        }
    }

    /// <summary>Stores a prepared hierarchy node independently of observable publication.</summary>
    /// <param name="group">The public group object.</param>
    private sealed class Node(CollectionViewGroupNode group)
    {
        /// <summary>Gets or sets the public group object reused during reconciliation.</summary>
        internal CollectionViewGroupNode Group { get; set; } = group;

        /// <summary>Gets or sets the description that divides this group.</summary>
        internal GroupDescription Description { get; set; }

        /// <summary>Gets or sets whether the parent declared this group explicitly.</summary>
        internal bool IsExplicit { get; set; }

        /// <summary>Gets or sets whether source admission stopped after attaching this group.</summary>
        internal bool HasIncompleteSourceAdmission { get; set; }

        /// <summary>Gets the ordered child groups.</summary>
        internal List<Node> Children { get; } = [];

        /// <summary>Gets the ordered leaf occurrences.</summary>
        internal List<CollectionViewProjection.Entry> Entries { get; } = [];

        /// <summary>Gets or sets the number of descendant leaf appearances.</summary>
        internal int ItemCount { get; set; }

        /// <summary>Gets or sets the native parent retained by detached refresh loading targets.</summary>
        internal Node Parent { get; set; }

        /// <summary>Gets native weak name-map targets, including a target detached by nested refresh.</summary>
        internal List<WeakReference<Node>> StreamingTargets { get; } = [];
    }
}
#nullable restore annotations
