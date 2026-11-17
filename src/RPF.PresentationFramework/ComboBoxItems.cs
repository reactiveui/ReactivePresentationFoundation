// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Composes combo-box occurrence tracking with retained dropdown containers.</summary>
internal sealed class ComboBoxItems
{
    /// <summary>Stores the owning selector.</summary>
    private readonly ComboBox _owner;

    /// <summary>Stores the host used while no items panel is set.</summary>
    private readonly StackPanel _defaultHost = new();

    /// <summary>Stores the container factory.</summary>
    private readonly Func<DependencyObject> _create;

    /// <summary>Stores the explicit-container predicate.</summary>
    private readonly Func<object, bool> _isOwn;

    /// <summary>Stores the preparation hook.</summary>
    private readonly Action<DependencyObject, object> _prepare;

    /// <summary>Stores the clearing hook.</summary>
    private readonly Action<DependencyObject, object> _clear;

    /// <summary>Stores retained generated and explicit containers.</summary>
    private ItemContainerCoordinator _containers;

    /// <summary>Stores the items panel template the host was created from; null while the default host is used.</summary>
    private ItemsPanelTemplate? _itemsPanel;

    /// <summary>Stores the preceding source occurrence order.</summary>
    private object?[] _items = [];

    /// <summary>Defers item events while peer flags are changing.</summary>
    private List<(ListBoxItem Container, bool Selected)>? _events;

    /// <summary>Initializes a new instance of the <see cref="ComboBoxItems"/> class.</summary>
    /// <param name="owner">The owning selector.</param>
    /// <param name="create">The container factory.</param>
    /// <param name="isOwn">The explicit-container predicate.</param>
    /// <param name="prepare">The preparation hook.</param>
    /// <param name="clear">The clearing hook.</param>
    internal ComboBoxItems(ComboBox owner, Func<DependencyObject> create, Func<object, bool> isOwn, Action<DependencyObject, object> prepare, Action<DependencyObject, object> clear)
    {
        _owner = owner;
        _create = create;
        _isOwn = isOwn;
        _prepare = prepare;
        _clear = clear;
        Host = _defaultHost;
        _containers = new(owner, Host, create, isOwn, prepare, clear);
    }

    /// <summary>Gets the detached host used by the owned popup window: the panel the items panel describes, else a stack panel.</summary>
    internal Panel Host { get; private set; }

    /// <summary>Gets the coordinator of the containers shown in the dropdown.</summary>
    internal ItemContainerCoordinator Coordinator => _containers;

    /// <summary>Gets whether selection flags are being synchronized.</summary>
    internal bool IsSynchronizing => _events is not null;

    /// <summary>Finds a realized or explicit container's source occurrence.</summary>
    /// <param name="container">The item container.</param>
    /// <returns>The source index, or minus one.</returns>
    internal int IndexFromContainer(UIElement container)
    {
        var realized = _containers.IndexFromContainer(container);
        if (realized >= 0)
        {
            return realized;
        }

        for (var index = 0; index < _items.Length; index++)
        {
            if (ReferenceEquals(_items[index], container))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Reconciles positional changes before external collection observers run.</summary>
    /// <param name="change">The source collection change.</param>
    internal void ItemsChanged(NotifyCollectionChangedEventArgs change)
    {
        var events = new List<(ListBoxItem Container, bool Selected)>();
        var precedingEvents = _events;
        _events = events;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            failure = TryReconcileItems(change);
            failure = TrySynchronizeFlags(failure);
        }
        finally
        {
            _events = precedingEvents;
        }

        PublishEvents(events, ref failure);
        failure?.Throw();
    }

    /// <summary>Makes the host the panel an items panel template describes. The containers are generated into it when it is next realized.</summary>
    /// <param name="template">The template; null for the default stack panel.</param>
    internal void UseItemsPanel(ItemsPanelTemplate? template)
    {
        if (ReferenceEquals(template, _itemsPanel))
        {
            return;
        }

        var host = template is null ? _defaultHost : ItemsControl.CreateItemsHost(template);
        ReleaseVisuals();
        _containers.Update([], false);
        Host.RegisterGeneratedItemsHost(null);
        Host = host;
        _containers = new(_owner, host, _create, _isOwn, _prepare, _clear);
        _itemsPanel = template;
    }

    /// <summary>Gives a container the selection and highlight flags of its item after the panel of the dropdown realized and prepared it on demand.</summary>
    /// <param name="container">The prepared container.</param>
    internal void SynchronizePrepared(ComboBoxItem container)
    {
        if (!_containers.GeneratesOnDemand || !ReferenceEquals(container.ComboBoxOwner, _owner))
        {
            return;
        }

        var index = _containers.IndexFromContainer(container);
        if (index < 0)
        {
            return;
        }

        var events = new List<(ListBoxItem Container, bool Selected)>();
        var preceding = _events;
        _events = events;
        try
        {
            var selected = index == _owner.SelectedIndex;
            container.SetCurrentValue(ListBoxItem.IsSelectedProperty, selected);
            container.SetHighlighted(selected && _owner.IsDropDownOpen);
        }
        finally
        {
            _events = preceding;
        }

        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        PublishEvents(events, ref failure);
        failure?.Throw();
    }

    /// <summary>Realizes or refreshes dropdown containers.</summary>
    internal void Realize()
    {
        _containers.Update(_items, true);
        Synchronize();
    }

    /// <summary>Retires popup visuals while keeping explicit items logically selected.</summary>
    internal void ReleaseVisuals()
    {
        var events = new List<(ListBoxItem Container, bool Selected)>();
        var precedingEvents = _events;
        _events = events;
        try
        {
            _containers.RemoveMissing([]);
        }
        finally
        {
            _events = precedingEvents;
        }

        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        PublishEvents(events, ref failure);
        failure?.Throw();
    }

    /// <summary>Publishes all container transitions after dependent selection flags agree.</summary>
    internal void Synchronize()
    {
        if (_events is not null)
        {
            SynchronizeFlags();
            return;
        }

        var events = new List<(ListBoxItem Container, bool Selected)>();
        _events = events;
        try
        {
            SynchronizeFlags();
        }
        finally
        {
            _events = null;
        }

        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        PublishEvents(events, ref failure);
        failure?.Throw();
    }

    /// <summary>Queues a container transition during flag synchronization.</summary>
    /// <param name="container">The changed container.</param>
    /// <param name="selected">Its new selected flag.</param>
    /// <returns>Whether the transition was deferred.</returns>
    internal bool DeferEvent(ListBoxItem container, bool selected)
    {
        if (_events is null)
        {
            return false;
        }

        _events.Add((container, selected));
        return true;
    }

    /// <summary>Publishes deferred events after their owning transaction has completed.</summary>
    /// <param name="events">The committed item transitions.</param>
    /// <param name="failure">The first user callback failure.</param>
    private static void PublishEvents(List<(ListBoxItem Container, bool Selected)> events, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        foreach (var (container, selected) in events)
        {
            try
            {
                container.RaiseSelectionEvent(selected);
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }
    }

    /// <summary>Tests source identity without equating different data objects.</summary>
    /// <param name="items">The source snapshot.</param>
    /// <param name="item">The requested item identity.</param>
    /// <returns>Whether the snapshot contains the identity.</returns>
    private static bool ContainsReference(object?[] items, object? item) => Array.Exists(items, value => ReferenceEquals(value, item));

    /// <summary>Reports whether a collection delta carries usable positional metadata.</summary>
    /// <param name="change">The collection delta.</param>
    /// <returns>Whether positional mapping can be used.</returns>
    private static bool HasUsableIndexes(NotifyCollectionChangedEventArgs change) => change.Action switch
    {
        NotifyCollectionChangedAction.Add => change.NewStartingIndex >= 0,
        NotifyCollectionChangedAction.Remove or NotifyCollectionChangedAction.Replace => change.OldStartingIndex >= 0,
        NotifyCollectionChangedAction.Move => change.OldStartingIndex >= 0 && change.NewStartingIndex >= 0,
        _ => false,
    };

    /// <summary>Maps an occurrence through insertion.</summary>
    /// <param name="index">The preceding source position.</param>
    /// <param name="start">The insertion start.</param>
    /// <param name="count">The insertion length.</param>
    /// <returns>The current source position.</returns>
    private static int MapAddedIndex(int index, int start, int count) => index >= start ? index + count : index;

    /// <summary>Maps movement of one occurrence through a range move.</summary>
    /// <param name="index">The preceding selected index.</param>
    /// <param name="oldStart">The moved range's old start.</param>
    /// <param name="newStart">The moved range's new start.</param>
    /// <param name="count">The number of moved occurrences.</param>
    /// <returns>The current selected index.</returns>
    private static int MapMovedIndex(int index, int oldStart, int newStart, int count)
    {
        if (index >= oldStart && index < oldStart + count)
        {
            return newStart + index - oldStart;
        }

        var remaining = index >= oldStart + count ? index - count : index;
        return remaining >= newStart ? remaining + count : remaining;
    }

    /// <summary>Maps an occurrence through removal without substituting an equal surviving item.</summary>
    /// <param name="index">The preceding source position.</param>
    /// <param name="start">The removed range start.</param>
    /// <param name="count">The removed range length.</param>
    /// <returns>The surviving position, or minus one.</returns>
    private static int MapRemovedIndex(int index, int start, int count)
    {
        if (index < start)
        {
            return index;
        }

        return index < start + count ? -1 : index - count;
    }

    /// <summary>Maps a replacement position for subsequent reference-identity validation.</summary>
    /// <param name="index">The preceding source position.</param>
    /// <param name="start">The replacement range start.</param>
    /// <param name="oldCount">The preceding range length.</param>
    /// <param name="newCount">The replacement range length.</param>
    /// <returns>The corresponding position, or minus one.</returns>
    private static int MapReplacedIndex(int index, int start, int oldCount, int newCount)
    {
        if (index < start)
        {
            return index;
        }

        if (index >= start + oldCount)
        {
            return index + newCount - oldCount;
        }

        return index - start < newCount ? index : -1;
    }

    /// <summary>Captures a fresh source snapshot without a LINQ allocation path.</summary>
    /// <returns>The current source occurrences.</returns>
    private object?[] SnapshotItems()
    {
        var snapshot = new object?[_owner.Items.Count];
        for (var index = 0; index < snapshot.Length; index++)
        {
            snapshot[index] = _owner.Items[index];
        }

        return snapshot;
    }

    /// <summary>Updates source identities and logical ownership inside a selection transaction.</summary>
    /// <param name="change">The source collection change.</param>
    private void ReconcileItems(NotifyCollectionChangedEventArgs change)
    {
        var next = SnapshotItems();
        var selected = MapSelectedIndex(next, change);
        var previous = _items;
        _items = next;
        var failure = TryRemoveMissing(next, change);
        if (!ReferenceEquals(_items, next))
        {
            failure?.Throw();
            return;
        }

        RetireMissingExplicitItems(previous, next);
        selected = AttachExplicitItems(previous, next, selected);
        _owner.CommitSelectionAtIndex(selected);
        failure?.Throw();
    }

    /// <summary>Captures a reconciliation failure so flag synchronization still runs.</summary>
    /// <param name="change">The source collection change.</param>
    /// <returns>The captured failure, if any.</returns>
    private Runtime.ExceptionServices.ExceptionDispatchInfo? TryReconcileItems(NotifyCollectionChangedEventArgs change)
    {
        try
        {
            ReconcileItems(change);
            return null;
        }
        catch (Exception exception)
        {
            return Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Captures synchronization failure without replacing an earlier failure.</summary>
    /// <param name="failure">The preceding failure.</param>
    /// <returns>The first captured failure.</returns>
    private Runtime.ExceptionServices.ExceptionDispatchInfo? TrySynchronizeFlags(Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            SynchronizeFlags();
            return failure;
        }
        catch (Exception exception)
        {
            return failure ?? Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Captures container retirement failure so logical ownership can still be reconciled.</summary>
    /// <param name="next">The current source snapshot.</param>
    /// <param name="change">The source collection change.</param>
    /// <returns>The captured failure, if any.</returns>
    private Runtime.ExceptionServices.ExceptionDispatchInfo? TryRemoveMissing(object?[] next, NotifyCollectionChangedEventArgs change)
    {
        try
        {
            var generator = ReferenceEquals(_owner.Containers, _containers) ? _owner.ExistingItemContainerGenerator : null;
            _containers.RemoveMissing(next, change, generator);
            return null;
        }
        catch (Exception exception)
        {
            return Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Retires explicit containers that no longer occur in the source.</summary>
    /// <param name="previous">The preceding source snapshot.</param>
    /// <param name="next">The current source snapshot.</param>
    private void RetireMissingExplicitItems(object?[] previous, object?[] next)
    {
        foreach (var item in previous)
        {
            if (item is not ComboBoxItem container || !ReferenceEquals(container.ComboBoxOwner, _owner) || ContainsReference(next, container))
            {
                continue;
            }

            container.SetCurrentValue(ListBoxItem.IsSelectedProperty, false);
            container.ComboBoxOwner = null;
            container.SetHighlighted(false);
        }
    }

    /// <summary>Attaches valid explicit containers and adopts newly preselected occurrences.</summary>
    /// <param name="previous">The preceding source snapshot.</param>
    /// <param name="next">The current source snapshot.</param>
    /// <param name="selected">The mapped selected occurrence.</param>
    /// <returns>The selected occurrence after explicit-container adoption.</returns>
    private int AttachExplicitItems(object?[] previous, object?[] next, int selected)
    {
        for (var index = 0; index < next.Length; index++)
        {
            if (next[index] is not ComboBoxItem container || container.Owner is not null ||
                (container.ComboBoxOwner is not null && !ReferenceEquals(container.ComboBoxOwner, _owner)))
            {
                continue;
            }

            container.ComboBoxOwner = _owner;
            if (container.IsSelected && !ContainsReference(previous, container))
            {
                selected = index;
            }
        }

        return selected;
    }

    /// <summary>Sets every selected projection before queued routed events are published.</summary>
    private void SynchronizeFlags()
    {
        for (var index = 0; index < _items.Length; index++)
        {
            var container = _containers.ContainerFromIndex(index) as ComboBoxItem ?? _items[index] as ComboBoxItem;
            if (container is null || !ReferenceEquals(container.ComboBoxOwner, _owner))
            {
                continue;
            }

            var selected = index == _owner.SelectedIndex;
            container.SetCurrentValue(ListBoxItem.IsSelectedProperty, selected);
            container.SetHighlighted(selected && _owner.IsDropDownOpen);
        }
    }

    /// <summary>Preserves the selected occurrence through collection deltas or reset ordinals.</summary>
    /// <param name="next">The new source snapshot.</param>
    /// <param name="change">The published delta.</param>
    /// <returns>The surviving selected occurrence, or minus one.</returns>
    private int MapSelectedIndex(object?[] next, NotifyCollectionChangedEventArgs change)
    {
        var index = _owner.SelectedIndex;
        if (index < 0 || index >= _items.Length)
        {
            return -1;
        }

        var mapped = MapChangedIndex(next, change, index);
        return mapped >= 0 && mapped < next.Length && ReferenceEquals(_items[index], next[mapped]) ? mapped : -1;
    }

    /// <summary>Maps the selected occurrence through a collection delta.</summary>
    /// <param name="next">The new source snapshot.</param>
    /// <param name="change">The published delta.</param>
    /// <param name="index">The preceding selected occurrence.</param>
    /// <returns>The mapped occurrence, or minus one.</returns>
    private int MapChangedIndex(object?[] next, NotifyCollectionChangedEventArgs change, int index)
    {
        if (!HasUsableIndexes(change))
        {
            return MapResetIndex(next, index);
        }

        var oldCount = change.OldItems?.Count ?? 0;
        var newCount = change.NewItems?.Count ?? 0;
        return change.Action switch
        {
            NotifyCollectionChangedAction.Add => MapAddedIndex(index, change.NewStartingIndex, newCount),
            NotifyCollectionChangedAction.Remove => MapRemovedIndex(index, change.OldStartingIndex, oldCount),
            NotifyCollectionChangedAction.Replace => MapReplacedIndex(index, change.OldStartingIndex, oldCount, newCount),
            NotifyCollectionChangedAction.Move => MapMovedIndex(index, change.OldStartingIndex, change.NewStartingIndex, oldCount),
            _ => MapResetIndex(next, index),
        };
    }

    /// <summary>Matches reference identity and duplicate ordinal after a source reset.</summary>
    /// <param name="next">The new source snapshot.</param>
    /// <param name="selectedIndex">The preceding selected occurrence.</param>
    /// <returns>The corresponding reset occurrence, or minus one.</returns>
    private int MapResetIndex(object?[] next, int selectedIndex)
    {
        var item = _items[selectedIndex];
        var occurrence = 0;
        for (var index = 0; index < selectedIndex; index++)
        {
            if (ReferenceEquals(_items[index], item))
            {
                occurrence++;
            }
        }

        for (var index = 0; index < next.Length; index++)
        {
            if (!ReferenceEquals(next[index], item))
            {
                continue;
            }

            if (occurrence == 0)
            {
                return index;
            }

            occurrence--;
        }

        return -1;
    }
}
