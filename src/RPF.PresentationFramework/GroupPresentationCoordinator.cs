// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Composes group headers around the owner's retained flat leaf containers.</summary>
internal sealed class GroupPresentationCoordinator
{
    /// <summary>Stores the owning items control.</summary>
    private readonly ItemsControl _owner;

    /// <summary>Stores weak subscriptions to external presentation publishers.</summary>
    private readonly List<Subscription> _subscriptions = [];

    /// <summary>Prevents repeated subscriptions when one style serves many groups.</summary>
    private readonly HashSet<object> _publishers = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Stores realized groups by view group identity.</summary>
    private Dictionary<Data.CollectionViewGroup, GroupItem> _groups = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Stores whether the visual host currently contains groups.</summary>
    private bool _grouped;

    /// <summary>Stores whether the leaf containers are realized on demand by the panels of the groups.</summary>
    private bool _onDemand;

    /// <summary>Initializes a new instance of the <see cref="GroupPresentationCoordinator"/> class.</summary>
    /// <param name="owner">The owning items control.</param>
    internal GroupPresentationCoordinator(ItemsControl owner) => _owner = owner;

    /// <summary>Restores direct leaf ownership before the existing occurrence lifecycle runs.</summary>
    /// <param name="containers">The flat leaf container coordinator.</param>
    internal void Flatten(ItemContainerCoordinator? containers)
    {
        if (!_grouped)
        {
            return;
        }

        _grouped = false;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        foreach (var group in _groups.Values)
        {
            ClearChildren(group.ItemsHost, ref failure);
        }

        var host = _owner.ItemsHostPanel;
        ClearChildren(host, ref failure);
        foreach (var container in containers?.SnapshotContainers() ?? [])
        {
            if (container is not null)
            {
                try
                {
                    _ = host.Children.AddInternal(container);
                }
                catch (Exception exception)
                {
                    failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
                }
            }
        }

        failure?.Throw();
    }

    /// <summary>Builds a nested visual tree while preserving source occurrence container identities.</summary>
    /// <param name="containers">The flat leaf container coordinator.</param>
    /// <param name="revision">The owner's current presentation revision.</param>
    internal void Update(ItemContainerCoordinator containers, ulong revision)
    {
        _onDemand = containers.GeneratesOnDemand;
        ClearSubscriptions();
        if (_owner.Items.CollectionView is INotifyPropertyChanged view)
        {
            Subscribe(view);
        }

        foreach (var style in _owner.GroupStyle)
        {
            Subscribe(style);
        }

        var source = _owner.Items.CollectionView?.Groups;
        if (source is null)
        {
            _groups.Clear();
            return;
        }

        Subscribe((INotifyCollectionChanged)source);
        Dictionary<Data.CollectionViewGroup, GroupItem> next = [with(comparer: ReferenceEqualityComparer.Instance)];
        var roots = new List<GroupNode>();
        var leaves = containers.SnapshotContainers();
        var leafIndex = 0;
        foreach (var item in source)
        {
            if (item is Data.CollectionViewGroup group)
            {
                roots.Add(StageGroup(group, 0, leaves, ref leafIndex, next));
            }
        }

        if (revision != _owner.ItemPresentationRevision)
        {
            return;
        }

        _owner.ItemsHostPanel.Children.ClearInternal();
        _groups = next;
        _grouped = true;
        foreach (var root in roots)
        {
            CommitGroup(root);
            _ = _owner.ItemsHostPanel.Children.AddInternal(root.Container);
        }
    }

    /// <summary>Attaches a staged group after all selectors have accepted the source revision.</summary>
    /// <param name="node">The staged group.</param>
    private static void CommitGroup(GroupNode node)
    {
        // The panel of a group of leaf items that virtualizes realizes and orders the containers of its items itself.
        if (!node.Container.IsLeafHost)
        {
            node.Container.ItemsHost.Children.ClearInternal();
        }

        foreach (var subgroup in node.Children)
        {
            CommitGroup(subgroup);
            _ = node.Container.ItemsHost.Children.AddInternal(subgroup.Container);
        }

        foreach (var leaf in node.Leaves)
        {
            _ = node.Container.ItemsHost.Children.AddInternal(leaf);
        }
    }

    /// <summary>Completes independent detach operations before preserving the original observer failure.</summary>
    /// <param name="host">The visual host to clear.</param>
    /// <param name="failure">The first observer failure.</param>
    private static void ClearChildren(Panel host, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            host.Children.ClearInternal();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Stages header presentation and maps each leaf to its flat source occurrence.</summary>
    /// <param name="group">The view group.</param>
    /// <param name="level">The group depth.</param>
    /// <param name="containers">The source-indexed flat leaf containers.</param>
    /// <param name="leafIndex">The next flat leaf occurrence.</param>
    /// <param name="next">The retained groups for the staged tree.</param>
    /// <returns>The staged group and its child containers.</returns>
    private GroupNode StageGroup(Data.CollectionViewGroup group, int level, UIElement?[] containers, ref int leafIndex, Dictionary<Data.CollectionViewGroup, GroupItem> next)
    {
        var style = ResolveGroupStyle(group, level);
        Subscribe(style);
        Subscribe((INotifyCollectionChanged)group.Items);
        var container = _groups.TryGetValue(group, out var retained) ? retained : new GroupItem { Owner = _owner };
        next.Add(group, container);
        container.Prepare(group, style);
        container.Visibility = style.HidesIfEmpty && group.ItemCount == 0 ? Visibility.Collapsed : Visibility.Visible;
        var children = new List<GroupNode>();
        var leaves = new List<UIElement>();
        var firstLeaf = leafIndex;
        StageChildren(group, level, containers, ref leafIndex, next, children, leaves);
        container.SetLeafRange(firstLeaf, leafIndex - firstLeaf, _onDemand && group.IsBottomLevel);
        return new(container, children, leaves);
    }

    /// <summary>Selects the style for one group level.</summary>
    /// <param name="group">The view group.</param>
    /// <param name="level">The group depth.</param>
    /// <returns>The selected style.</returns>
    private GroupStyle ResolveGroupStyle(Data.CollectionViewGroup group, int level)
    {
        return _owner.GroupStyleSelector?.Invoke(group, level)
            ?? (_owner.GroupStyle.Count == 0 ? GroupStyle.Default : _owner.GroupStyle[Math.Min(level, _owner.GroupStyle.Count - 1)]);
    }

    /// <summary>Stages nested groups and leaf occurrences for one group.</summary>
    /// <param name="group">The view group.</param>
    /// <param name="level">The group depth.</param>
    /// <param name="containers">The flat source occurrence containers.</param>
    /// <param name="leafIndex">The next flat leaf occurrence.</param>
    /// <param name="next">The retained groups for the staged tree.</param>
    /// <param name="children">Receives staged nested groups.</param>
    /// <param name="leaves">Receives staged leaf containers.</param>
    private void StageChildren(
        Data.CollectionViewGroup group,
        int level,
        UIElement?[] containers,
        ref int leafIndex,
        Dictionary<Data.CollectionViewGroup, GroupItem> next,
        List<GroupNode> children,
        List<UIElement> leaves)
    {
        foreach (var item in group.Items)
        {
            if (!group.IsBottomLevel && item is Data.CollectionViewGroup subgroup)
            {
                children.Add(StageGroup(subgroup, level + 1, containers, ref leafIndex, next));
            }
            else
            {
                if (!_onDemand && leafIndex < containers.Length && containers[leafIndex] is { } leaf)
                {
                    leaves.Add(leaf);
                }

                leafIndex++;
            }
        }
    }

    /// <summary>Subscribes without letting a long-lived publisher retain the control.</summary>
    /// <param name="source">The property publisher.</param>
    private void Subscribe(INotifyPropertyChanged source)
    {
        if (!_publishers.Add(source))
        {
            return;
        }

        _subscriptions.Add(new(_owner, source));
    }

    /// <summary>Subscribes without letting a long-lived publisher retain the control.</summary>
    /// <param name="source">The collection publisher.</param>
    private void Subscribe(INotifyCollectionChanged source)
    {
        if (!_publishers.Add(source))
        {
            return;
        }

        _subscriptions.Add(new(_owner, source));
    }

    /// <summary>Removes all preceding presentation subscriptions.</summary>
    private void ClearSubscriptions()
    {
        foreach (var subscription in _subscriptions)
        {
            subscription.Detach();
        }

        _subscriptions.Clear();
        _publishers.Clear();
    }

    /// <summary>Stores one staged group independently of public control inheritance.</summary>
    /// <param name="container">The header and child host.</param>
    /// <param name="children">The nested groups.</param>
    /// <param name="leaves">The flat occurrence containers.</param>
    private sealed class GroupNode(GroupItem container, List<GroupNode> children, List<UIElement> leaves)
    {
        /// <summary>Gets the header and child host.</summary>
        internal GroupItem Container { get; } = container;

        /// <summary>Gets the nested groups.</summary>
        internal List<GroupNode> Children { get; } = children;

        /// <summary>Gets the flat occurrence containers.</summary>
        internal List<UIElement> Leaves { get; } = leaves;
    }

    /// <summary>Relays source presentation changes through a weak owner reference.</summary>
    private sealed class Subscription
    {
        /// <summary>Stores the control weakly.</summary>
        private readonly WeakReference<ItemsControl> _owner;

        /// <summary>Stores the publisher weakly for detachment.</summary>
        private readonly WeakReference<object> _source;

        /// <summary>Initializes a new instance of the <see cref="Subscription"/> class.</summary>
        /// <param name="owner">The control receiving invalidation.</param>
        /// <param name="source">The property publisher.</param>
        internal Subscription(ItemsControl owner, INotifyPropertyChanged source)
        {
            _owner = new(owner);
            _source = new(source);
            source.PropertyChanged += PropertyChanged;
        }

        /// <summary>Initializes a new instance of the <see cref="Subscription"/> class.</summary>
        /// <param name="owner">The control receiving invalidation.</param>
        /// <param name="source">The collection publisher.</param>
        internal Subscription(ItemsControl owner, INotifyCollectionChanged source)
        {
            _owner = new(owner);
            _source = new(source);
            source.CollectionChanged += CollectionChanged;
        }

        /// <summary>Removes event handlers from a surviving publisher.</summary>
        internal void Detach()
        {
            if (!_source.TryGetTarget(out var source))
            {
                return;
            }

            if (source is INotifyPropertyChanged properties)
            {
                properties.PropertyChanged -= PropertyChanged;
            }

            if (source is not INotifyCollectionChanged collection)
            {
                return;
            }

            collection.CollectionChanged -= CollectionChanged;
        }

        /// <summary>Invalidates after an external style or view property changes.</summary>
        /// <param name="sender">The publisher.</param>
        /// <param name="args">The changed property.</param>
        private void PropertyChanged(object? sender, PropertyChangedEventArgs args) => Invalidate();

        /// <summary>Invalidates after group membership changes.</summary>
        /// <param name="sender">The publisher.</param>
        /// <param name="args">The collection change.</param>
        private void CollectionChanged(object? sender, NotifyCollectionChangedEventArgs args) => Invalidate();

        /// <summary>Refreshes a live owner or retires an abandoned subscription.</summary>
        private void Invalidate()
        {
            if (_owner.TryGetTarget(out var owner))
            {
                owner.InvalidateGroupPresentation();
            }
            else
            {
                Detach();
            }
        }
    }
}
