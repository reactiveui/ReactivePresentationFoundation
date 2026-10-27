// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.ExceptionServices;
using System.Windows.Data;

namespace System.Windows.Controls;

/// <summary>Exposes local items or a read-only view of the assigned item source.</summary>
public sealed class ItemCollection : ObservableCollection<object?>, ICollectionView, IEditableCollectionViewAddNewItem
{
    /// <summary>Stores the collection owner.</summary>
    private readonly ItemsControl _owner;

    /// <summary>Stores whether a source snapshot is being published.</summary>
    private bool _refreshingSource;

    /// <summary>Stores whether a nested source change requires another snapshot.</summary>
    private bool _sourceRefreshPending;

    /// <summary>Stores whether the preceding snapshot still requires a collection notification.</summary>
    private bool _sourceResetRequired;

    /// <summary>Stores the assigned source collection.</summary>
    private IEnumerable? _source;

    /// <summary>Stores the active collection view projected from the assigned source.</summary>
    private ICollectionView? _view;

    /// <summary>Stores the lazily-created editable view used for local item mode.</summary>
    private ListCollectionView? _localEditableView;

    /// <summary>Prevents recursive projection while the local view snapshots this collection.</summary>
    private bool _creatingLocalView;

    /// <summary>Uses the committed local source snapshot while source callbacks are still ahead of the view callback.</summary>
    private bool _publishingLocalChange;

    /// <summary>Publishes raw local mutations independently of projected public notifications.</summary>
    private NotifyCollectionChangedEventHandler? _localSourceChanged;

    /// <summary>Stores the weak source event subscription.</summary>
    private SourceSubscription? _sourceSubscription;

    /// <summary>Initializes a new instance of the <see cref="ItemCollection"/> class.</summary>
    /// <param name="owner">The owning items control.</param>
    internal ItemCollection(ItemsControl owner)
    {
        _owner = owner;
    }

    /// <inheritdoc/>
    public event EventHandler? CurrentChanged
    {
        add => ActiveCollectionView.CurrentChanged += value;
        remove => ActiveCollectionView.CurrentChanged -= value;
    }

    /// <inheritdoc/>
    public event CurrentChangingEventHandler? CurrentChanging
    {
        add => ActiveCollectionView.CurrentChanging += value;
        remove => ActiveCollectionView.CurrentChanging -= value;
    }

    /// <summary>Gets whether items are supplied by an external source.</summary>
    public bool IsReadOnly => _source is not null;

    /// <summary>Gets the number of projected items, including a local new-item placeholder.</summary>
    public new int Count => _source is null && _localEditableView is not null && !_publishingLocalChange
        ? _localEditableView.Count
        : base.Count;

    /// <summary>Gets the assigned source without replacing its public identity with the active view.</summary>
    public IEnumerable SourceCollection => _source ?? this;

    /// <inheritdoc/>
    public CultureInfo Culture
    {
        get => ActiveCollectionView.Culture;
        set => ActiveCollectionView.Culture = value;
    }

    /// <inheritdoc/>
    public Predicate<object> Filter
    {
        get => ActiveCollectionView.Filter;
        set => ActiveCollectionView.Filter = value;
    }

    /// <inheritdoc/>
    public bool CanFilter => ActiveCollectionView.CanFilter;

    /// <inheritdoc/>
    public SortDescriptionCollection SortDescriptions => ActiveCollectionView.SortDescriptions;

    /// <inheritdoc/>
    public bool CanSort => ActiveCollectionView.CanSort;

    /// <inheritdoc/>
    public bool CanGroup => ActiveCollectionView.CanGroup;

    /// <inheritdoc/>
    public ObservableCollection<GroupDescription> GroupDescriptions => ActiveCollectionView.GroupDescriptions;

    /// <inheritdoc/>
    public ReadOnlyObservableCollection<object> Groups => ActiveCollectionView.Groups;

    /// <inheritdoc/>
    public bool IsEmpty => _source is null && _publishingLocalChange ? base.Count == 0 : ActiveCollectionView.IsEmpty;

    /// <inheritdoc/>
    public object CurrentItem => ActiveCollectionView.CurrentItem;

    /// <inheritdoc/>
    public int CurrentPosition => ActiveCollectionView.CurrentPosition;

    /// <inheritdoc/>
    public bool IsCurrentAfterLast => ActiveCollectionView.IsCurrentAfterLast;

    /// <inheritdoc/>
    public bool IsCurrentBeforeFirst => ActiveCollectionView.IsCurrentBeforeFirst;

    /// <summary>Gets direct local item membership without projecting an external source into the logical tree.</summary>
    internal IEnumerator LogicalItems => _source is null && Items.Count > 0 ? Items.GetEnumerator() : Panel.EmptyLogicalChildren;

    /// <summary>Gets the view currently projected by this collection.</summary>
    internal ICollectionView? CollectionView => _view;

    /// <summary>Gets the applied external source independently of the public collection-view source identity.</summary>
    internal IEnumerable? ItemsSource => _source;

    /// <summary>Gets the collection view that owns projection and currency state.</summary>
    private ICollectionView ActiveCollectionView => _source is null
        ? EnsureLocalView()
        : _view ?? throw new InvalidOperationException("The item source view is unavailable.");

    /// <summary>Gets the editable view for the current local or source-backed mode.</summary>
    private IEditableCollectionView? EditableView => ActiveCollectionView as IEditableCollectionView;

    /// <summary>Gets an already-created editable view without creating local view state.</summary>
    private IEditableCollectionView? ExistingEditableView => _source is null
        ? _localEditableView
        : _view as IEditableCollectionView;

    /// <summary>Gets the add-new-item extension for the current view.</summary>
    private IEditableCollectionViewAddNewItem? AddNewItemView => EditableView as IEditableCollectionViewAddNewItem;

    /// <summary>Gets or sets an item by its projected index.</summary>
    /// <param name="index">The projected index.</param>
    /// <returns>The item at the index.</returns>
    public new object? this[int index]
    {
        get => _source is null && _localEditableView is not null && !_publishingLocalChange
            ? _localEditableView.GetItemAt(index)
            : base[index];
        set
        {
            VerifyMutable();
            base[index] = value;
        }
    }

    /// <summary>Adds a local item and returns its index.</summary>
    /// <param name="value">The item to add.</param>
    /// <returns>The added item's index.</returns>
    public new int Add(object? value)
    {
        var index = Items.Count;
        base.Add(value);
        return index;
    }

    /// <summary>Gets a projected generic enumerator for source-compatible foreach usage.</summary>
    /// <returns>The projected enumerator.</returns>
    public new IEnumerator<object?> GetEnumerator() => EnumerateProjectedItems().GetEnumerator();

    /// <inheritdoc/>
    public new bool Contains(object item) => ActiveCollectionView.Contains(item);

    /// <inheritdoc/>
    public IDisposable DeferRefresh() => ActiveCollectionView.DeferRefresh();

    /// <inheritdoc/>
    public bool MoveCurrentTo(object item) => ActiveCollectionView.MoveCurrentTo(item);

    /// <inheritdoc/>
    public bool MoveCurrentToFirst() => ActiveCollectionView.MoveCurrentToFirst();

    /// <inheritdoc/>
    public bool MoveCurrentToLast() => ActiveCollectionView.MoveCurrentToLast();

    /// <inheritdoc/>
    public bool MoveCurrentToNext() => ActiveCollectionView.MoveCurrentToNext();

    /// <inheritdoc/>
    public bool MoveCurrentToPosition(int position) => ActiveCollectionView.MoveCurrentToPosition(position);

    /// <inheritdoc/>
    public bool MoveCurrentToPrevious() => ActiveCollectionView.MoveCurrentToPrevious();

    /// <inheritdoc/>
    public void Refresh() => ActiveCollectionView.Refresh();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => _creatingLocalView || _publishingLocalChange
        ? Items.GetEnumerator()
        : ActiveCollectionView.GetEnumerator();

    /// <summary>Constructs a callback-free owned collection for immediate storage by its owner.</summary>
    /// <param name="owner">The owning items control.</param>
    /// <returns>The collection, which only retains the supplied owner during construction.</returns>
    internal static ItemCollection Create(ItemsControl owner) => new(owner);

    /// <summary>Sets the external source and publishes its current contents.</summary>
    /// <param name="source">The source, or null to restore local item mode.</param>
    internal void SetItemsSource(IEnumerable? source)
    {
        _owner.VerifyAccess();
        if (ReferenceEquals(source, this))
        {
            throw new ArgumentException("An item collection cannot use itself as its source.", nameof(source));
        }

        if (source is not null && _source is null && Items.Count > 0)
        {
            throw new InvalidOperationException("Items collection must be empty before using ItemsSource.");
        }

        CloseExistingTransactions();
        _sourceSubscription?.Detach();
        _sourceSubscription = null;
        _source = source;
        _view = source switch
        {
            null => null,
            ICollectionView explicitView => explicitView,
            _ => CollectionViewSource.GetDefaultView(source),
        };

        if (_view is INotifyCollectionChanged current)
        {
            _sourceSubscription = new(this, current);
        }

        RefreshSource();
    }

    /// <summary>Inserts an item while the collection is in local item mode.</summary>
    /// <param name="index">The insertion index.</param>
    /// <param name="item">The item.</param>
    protected override void InsertItem(int index, object? item)
    {
        VerifyMutable();
        CheckReentrancy();
        ValidateLogicalItem(item);
        Items.Insert(index, item);
        try
        {
            AddLogicalItem(item);
        }
        catch
        {
            if (index < Items.Count && ReferenceEquals(Items[index], item))
            {
                Items.RemoveAt(index);
            }

            RemoveLogicalItem(item);
            throw;
        }

        PublishLocalItemChange(new(NotifyCollectionChangedAction.Add, item, index), true);
    }

    /// <summary>Replaces an item while the collection is in local item mode.</summary>
    /// <param name="index">The item index.</param>
    /// <param name="item">The replacement.</param>
    protected override void SetItem(int index, object? item)
    {
        VerifyMutable();
        CheckReentrancy();
        var previous = Items[index];
        ValidateLogicalItem(item);
        Items[index] = item;
        try
        {
            AddLogicalItem(item);
        }
        catch
        {
            Items[index] = previous;
            throw;
        }

        RemoveLogicalItem(previous);
        PublishLocalItemChange(new(NotifyCollectionChangedAction.Replace, item, previous, index), false);
    }

    /// <summary>Removes an item while the collection is in local item mode.</summary>
    /// <param name="index">The item index.</param>
    protected override void RemoveItem(int index)
    {
        VerifyMutable();
        CheckReentrancy();
        var previous = Items[index];
        Items.RemoveAt(index);
        try
        {
            RemoveLogicalItem(previous);
        }
        finally
        {
            PublishLocalItemChange(new(NotifyCollectionChangedAction.Remove, previous, index), true);
        }
    }

    /// <summary>Clears items while the collection is in local item mode.</summary>
    protected override void ClearItems()
    {
        VerifyMutable();
        CheckReentrancy();
        try
        {
            for (var index = Items.Count - 1; index >= 0; index--)
            {
                RemoveLogicalItem(Items[index]);
            }
        }
        finally
        {
            Items.Clear();
            PublishLocalItemChange(new(NotifyCollectionChangedAction.Reset), true);
        }
    }

    /// <summary>Moves an item while the collection is in local item mode.</summary>
    /// <param name="oldIndex">The current index.</param>
    /// <param name="newIndex">The destination index.</param>
    protected override void MoveItem(int oldIndex, int newIndex)
    {
        VerifyMutable();
        base.MoveItem(oldIndex, newIndex);
    }

    /// <summary>Captures relative subscriptions before owner and public collection callbacks.</summary>
    /// <param name="e">The committed collection change.</param>
    protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        var scope = _owner.BeginRelativeSourceNotification();
        _publishingLocalChange = _source is null;
        try
        {
            if (_source is null)
            {
                _localSourceChanged?.Invoke(this, e);
            }

            base.OnCollectionChanged(e);
        }
        finally
        {
            _publishingLocalChange = false;
            scope.Restore();
        }
    }

    /// <inheritdoc/>
    NewItemPlaceholderPosition IEditableCollectionView.NewItemPlaceholderPosition
    {
        get => EditableView?.NewItemPlaceholderPosition ?? NewItemPlaceholderPosition.None;
        set
        {
            if (EditableView is not { } view)
            {
                throw EditableOperationNotSupported(nameof(IEditableCollectionView.NewItemPlaceholderPosition));
            }

            view.NewItemPlaceholderPosition = value;
        }
    }

    /// <inheritdoc/>
    bool IEditableCollectionView.CanAddNew => EditableView?.CanAddNew == true;

    /// <inheritdoc/>
    bool IEditableCollectionView.IsAddingNew => EditableView?.IsAddingNew == true;

    /// <inheritdoc/>
    object IEditableCollectionView.CurrentAddItem => EditableView?.CurrentAddItem ?? null!;

    /// <inheritdoc/>
    bool IEditableCollectionView.CanRemove => EditableView?.CanRemove == true;

    /// <inheritdoc/>
    bool IEditableCollectionView.CanCancelEdit => EditableView?.CanCancelEdit == true;

    /// <inheritdoc/>
    bool IEditableCollectionView.IsEditingItem => EditableView?.IsEditingItem == true;

    /// <inheritdoc/>
    object IEditableCollectionView.CurrentEditItem => EditableView?.CurrentEditItem ?? null!;

    /// <inheritdoc/>
    bool IEditableCollectionViewAddNewItem.CanAddNewItem => AddNewItemView?.CanAddNewItem == true;

    /// <summary>Rejects a model child already present in any logical tree, including this collection.</summary>
    /// <param name="item">The proposed local item.</param>
    private static void ValidateLogicalItem(object? item)
    {
        var parent = item switch
        {
            FrameworkElement element => element.Parent,
            FrameworkContentElement content => content.Parent,
            _ => null,
        };
        if (parent is null)
        {
            return;
        }

        throw new InvalidOperationException("Element already has a logical parent. It must be detached from the old parent before it is attached to a new one.");
    }

    /// <summary>Checks whether source notifications contain usable occurrence positions.</summary>
    /// <param name="change">The source notification.</param>
    /// <param name="previousCount">The preceding source length.</param>
    /// <param name="currentCount">The refreshed source length.</param>
    /// <returns>Whether the original delta can be forwarded.</returns>
    private static bool IsUsableDelta(NotifyCollectionChangedEventArgs change, int previousCount, int currentCount) => change.Action switch
    {
        NotifyCollectionChangedAction.Add => IsUsableInsertion(change, previousCount, currentCount),
        NotifyCollectionChangedAction.Remove => IsUsableRemoval(change, previousCount, currentCount),
        NotifyCollectionChangedAction.Replace => IsUsableReplacement(change, previousCount, currentCount),
        NotifyCollectionChangedAction.Move => IsUsableMove(change, previousCount, currentCount),
        _ => false,
    };

    /// <summary>Validates source insertion positions and item counts.</summary>
    /// <param name="change">The source insertion.</param>
    /// <param name="previousCount">The preceding source length.</param>
    /// <param name="currentCount">The refreshed source length.</param>
    /// <returns>Whether the insertion positions are usable.</returns>
    private static bool IsUsableInsertion(NotifyCollectionChangedEventArgs change, int previousCount, int currentCount)
    {
        var addedCount = change.NewItems?.Count ?? 0;
        return addedCount > 0 && currentCount - previousCount == addedCount && IsValidRange(change.NewStartingIndex, addedCount, currentCount);
    }

    /// <summary>Validates source removal positions and item counts.</summary>
    /// <param name="change">The source removal.</param>
    /// <param name="previousCount">The preceding source length.</param>
    /// <param name="currentCount">The refreshed source length.</param>
    /// <returns>Whether the removal positions are usable.</returns>
    private static bool IsUsableRemoval(NotifyCollectionChangedEventArgs change, int previousCount, int currentCount)
    {
        var removedCount = change.OldItems?.Count ?? 0;
        return removedCount > 0 && previousCount - currentCount == removedCount && IsValidRange(change.OldStartingIndex, removedCount, previousCount);
    }

    /// <summary>Validates source replacement positions and item counts.</summary>
    /// <param name="change">The source replacement.</param>
    /// <param name="previousCount">The preceding source length.</param>
    /// <param name="currentCount">The refreshed source length.</param>
    /// <returns>Whether the replacement positions are usable.</returns>
    private static bool IsUsableReplacement(NotifyCollectionChangedEventArgs change, int previousCount, int currentCount)
    {
        var removedCount = change.OldItems?.Count ?? 0;
        var addedCount = change.NewItems?.Count ?? 0;
        if (removedCount <= 0 || addedCount <= 0 || change.NewStartingIndex != change.OldStartingIndex)
        {
            return false;
        }

        return currentCount - previousCount == addedCount - removedCount &&
            IsValidRange(change.OldStartingIndex, removedCount, previousCount) && IsValidRange(change.NewStartingIndex, addedCount, currentCount);
    }

    /// <summary>Validates source movement positions and item counts.</summary>
    /// <param name="change">The source movement.</param>
    /// <param name="previousCount">The preceding source length.</param>
    /// <param name="currentCount">The refreshed source length.</param>
    /// <returns>Whether the movement positions are usable.</returns>
    private static bool IsUsableMove(NotifyCollectionChangedEventArgs change, int previousCount, int currentCount)
    {
        var movedCount = change.OldItems?.Count ?? 0;
        var addedCount = change.NewItems?.Count ?? 0;
        return movedCount > 0 && movedCount == addedCount && previousCount == currentCount &&
            IsValidRange(change.OldStartingIndex, movedCount, previousCount) && IsValidRange(change.NewStartingIndex, movedCount, currentCount);
    }

    /// <summary>Checks that a source range lies within a snapshot without overflowing.</summary>
    /// <param name="start">The first source position.</param>
    /// <param name="count">The source range length.</param>
    /// <param name="totalCount">The snapshot length.</param>
    /// <returns>Whether the range lies within the snapshot.</returns>
    private static bool IsValidRange(int start, int count, int totalCount) => start >= 0 && count <= totalCount && start <= totalCount - count;

    /// <summary>Creates an unsupported editable-view operation error.</summary>
    /// <param name="operation">The operation name.</param>
    /// <returns>The error.</returns>
    private static InvalidOperationException EditableOperationNotSupported(string operation)
        => new($"{operation} is not allowed for this view.");

    /// <inheritdoc/>
    object IEditableCollectionView.AddNew() => RequireEditableView(nameof(IEditableCollectionView.AddNew)).AddNew();

    /// <inheritdoc/>
    void IEditableCollectionView.CommitNew() => RequireEditableView(nameof(IEditableCollectionView.CommitNew)).CommitNew();

    /// <inheritdoc/>
    void IEditableCollectionView.CancelNew() => RequireEditableView(nameof(IEditableCollectionView.CancelNew)).CancelNew();

    /// <inheritdoc/>
    void IEditableCollectionView.RemoveAt(int index) => RequireEditableView(nameof(IEditableCollectionView.RemoveAt)).RemoveAt(index);

    /// <inheritdoc/>
    void IEditableCollectionView.Remove(object item) => RequireEditableView(nameof(IEditableCollectionView.Remove)).Remove(item);

    /// <inheritdoc/>
    void IEditableCollectionView.EditItem(object item) => RequireEditableView(nameof(IEditableCollectionView.EditItem)).EditItem(item);

    /// <inheritdoc/>
    void IEditableCollectionView.CommitEdit() => RequireEditableView(nameof(IEditableCollectionView.CommitEdit)).CommitEdit();

    /// <inheritdoc/>
    void IEditableCollectionView.CancelEdit() => RequireEditableView(nameof(IEditableCollectionView.CancelEdit)).CancelEdit();

    /// <inheritdoc/>
    object IEditableCollectionViewAddNewItem.AddNewItem(object newItem)
        => (AddNewItemView ?? throw EditableOperationNotSupported(nameof(IEditableCollectionViewAddNewItem.AddNewItem))).AddNewItem(newItem);

    /// <summary>Creates the local collection view on first use.</summary>
    /// <returns>The local collection view.</returns>
    private ListCollectionView EnsureLocalView()
    {
        if (_localEditableView is not null)
        {
            return _localEditableView;
        }

        _creatingLocalView = true;
        try
        {
            _localEditableView = new(new LocalItemSource(this));
            ((INotifyCollectionChanged)_localEditableView).CollectionChanged += HandleLocalViewChanged;
            return _localEditableView;
        }
        finally
        {
            _creatingLocalView = false;
        }
    }

    /// <summary>Publishes explicit local-view refreshes without duplicating raw item mutation notifications.</summary>
    /// <param name="sender">The retained local view.</param>
    /// <param name="change">The accepted projected change.</param>
    private void HandleLocalViewChanged(object? sender, NotifyCollectionChangedEventArgs change)
    {
        if (_source is not null || _publishingLocalChange)
        {
            return;
        }

        var scope = _owner.BeginRelativeSourceNotification();
        try
        {
            base.OnCollectionChanged(change);
        }
        finally
        {
            scope.Restore();
        }
    }

    /// <summary>Enumerates projected items while avoiding recursive local-view construction.</summary>
    /// <returns>The projected items.</returns>
    private IEnumerable<object?> EnumerateProjectedItems()
    {
        if (_source is null && (_localEditableView is null || _publishingLocalChange))
        {
            for (var index = 0; index < Items.Count; index++)
            {
                yield return Items[index];
            }

            yield break;
        }

        foreach (var item in ActiveCollectionView)
        {
            yield return item;
        }
    }

    /// <summary>Closes transactions owned by the view being replaced.</summary>
    private void CloseExistingTransactions()
    {
        if (ExistingEditableView is not { } editable)
        {
            return;
        }

        if (editable.IsAddingNew)
        {
            editable.CancelNew();
        }

        if (!editable.IsEditingItem)
        {
            return;
        }

        if (editable.CanCancelEdit)
        {
            editable.CancelEdit();
            return;
        }

        editable.CommitEdit();
    }

    /// <summary>Publishes coherent source snapshots, collapsing nested notifications to resets.</summary>
    /// <param name="change">The source delta, or null when replacing the entire source.</param>
    private void RefreshSource(NotifyCollectionChangedEventArgs? change = null)
    {
        _owner.VerifyAccess();
        if (_refreshingSource)
        {
            _sourceRefreshPending = true;
            return;
        }

        _refreshingSource = true;
        ExceptionDispatchInfo? failure = null;
        try
        {
            if (_sourceResetRequired || _sourceRefreshPending)
            {
                change = null;
            }

            do
            {
                _sourceRefreshPending = false;
                var notification = RefreshSourceView(change);
                PublishSourceView(notification, ref failure);

                change = null;
            }
            while (_sourceRefreshPending);
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            _refreshingSource = false;
        }

        failure?.Throw();
    }

    /// <summary>Notifies source observers while preserving the first error for deferred refreshes.</summary>
    /// <param name="notification">The coherent source notification.</param>
    /// <param name="failure">The first observer error, preserving its original stack.</param>
    private void PublishSourceView(NotifyCollectionChangedEventArgs notification, ref ExceptionDispatchInfo? failure)
    {
        _sourceResetRequired = true;
        TryNotifySourceProperty(nameof(Count), ref failure);
        TryNotifySourceProperty("Item[]", ref failure);
        if (_sourceRefreshPending)
        {
            return;
        }

        _sourceResetRequired = false;
        try
        {
            OnCollectionChanged(notification);
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Attempts a source property notification without interrupting deferred reconciliation.</summary>
    /// <param name="propertyName">The refreshed property name.</param>
    /// <param name="failure">The first observer error, preserving its original stack.</param>
    private void TryNotifySourceProperty(string propertyName, ref ExceptionDispatchInfo? failure)
    {
        try
        {
            OnPropertyChanged(new(propertyName));
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Refreshes the source view and normalizes notifications lacking usable positions.</summary>
    /// <param name="change">The source delta, if supplied.</param>
    /// <returns>The usable delta or a reset for the refreshed snapshot.</returns>
    private NotifyCollectionChangedEventArgs RefreshSourceView(NotifyCollectionChangedEventArgs? change)
    {
        var previousCount = Items.Count;
        var snapshot = new List<object?>();
        var items = (IEnumerable?)_view ?? _source;
        if (items is not null)
        {
            foreach (var item in items)
            {
                snapshot.Add(item);
            }
        }

        var notification = change is not null && IsUsableDelta(change, previousCount, snapshot.Count)
            ? change
            : new(NotifyCollectionChangedAction.Reset);
        Items.Clear();
        foreach (var item in snapshot)
        {
            Items.Add(item);
        }

        return notification;
    }

    /// <summary>Rejects direct mutations while an item source is active.</summary>
    private void VerifyMutable()
    {
        _owner.VerifyAccess();
        if (!IsReadOnly)
        {
            return;
        }

        throw new InvalidOperationException("Direct item changes are not allowed while ItemsSource is assigned.");
    }

    /// <summary>Exposes committed local membership while initialization can query or mutate the collection.</summary>
    /// <param name="item">The committed item.</param>
    private void AddLogicalItem(object? item)
    {
        if (item is not DependencyObject)
        {
            return;
        }

        var previous = _publishingLocalChange;
        _publishingLocalChange = true;
        try
        {
            _owner.AddLogicalChild(item);
        }
        finally
        {
            _publishingLocalChange = previous;
        }
    }

    /// <summary>Withdraws local model ownership only for dependency objects, as native item views do.</summary>
    /// <param name="item">The removed local item.</param>
    private void RemoveLogicalItem(object? item)
    {
        if (item is not DependencyObject)
        {
            return;
        }

        _owner.RemoveLogicalChild(item);
    }

    /// <summary>Publishes collection notifications only after local logical ownership is established.</summary>
    /// <param name="change">The accepted local mutation.</param>
    /// <param name="countChanged">Whether the item count changed.</param>
    private void PublishLocalItemChange(NotifyCollectionChangedEventArgs change, bool countChanged)
    {
        if (countChanged)
        {
            OnPropertyChanged(new(nameof(Count)));
        }

        OnPropertyChanged(new("Item[]"));
        OnCollectionChanged(change);
    }

    /// <summary>Gets the active editable view or throws the canonical unsupported-operation error.</summary>
    /// <param name="operation">The operation name.</param>
    /// <returns>The active editable view.</returns>
    private IEditableCollectionView RequireEditableView(string operation)
        => EditableView ?? throw EditableOperationNotSupported(operation);

    /// <summary>Exposes raw local storage without feeding the view its own filtered enumeration or notifications.</summary>
    /// <param name="owner">The collection that owns local storage.</param>
    private sealed class LocalItemSource(ItemCollection owner) : IList, INotifyCollectionChanged
    {
        /// <inheritdoc/>
        public event NotifyCollectionChangedEventHandler? CollectionChanged
        {
            add => owner._localSourceChanged += value;
            remove => owner._localSourceChanged -= value;
        }

        /// <inheritdoc/>
        public int Count => owner.Items.Count;

        /// <inheritdoc/>
        public bool IsReadOnly => false;

        /// <inheritdoc/>
        public bool IsFixedSize => false;

        /// <inheritdoc/>
        public bool IsSynchronized => false;

        /// <inheritdoc/>
        public object SyncRoot => ((ICollection)owner.Items).SyncRoot;

        /// <inheritdoc/>
        public object? this[int index] { get => owner.Items[index]; set => owner[index] = value; }

        /// <inheritdoc/>
        public int Add(object? value) => owner.Add(value);

        /// <inheritdoc/>
        public void Clear() => owner.Clear();

        /// <inheritdoc/>
        public bool Contains(object? value) => owner.Items.Contains(value);

        /// <inheritdoc/>
        public int IndexOf(object? value) => owner.Items.IndexOf(value);

        /// <inheritdoc/>
        public void Insert(int index, object? value) => owner.Insert(index, value);

        /// <inheritdoc/>
        public void Remove(object? value) => owner.Remove(value);

        /// <inheritdoc/>
        public void RemoveAt(int index) => owner.RemoveAt(index);

        /// <inheritdoc/>
        public void CopyTo(Array array, int index) => ((ICollection)owner.Items).CopyTo(array, index);

        /// <inheritdoc/>
        public IEnumerator GetEnumerator() => owner.Items.GetEnumerator();
    }

    /// <summary>Relays source changes without letting a long-lived source retain its owner.</summary>
    private sealed class SourceSubscription
    {
        /// <summary>Stores the collection owner weakly.</summary>
        private readonly WeakReference<ItemCollection> _owner;

        /// <summary>Stores the source weakly for detachment, including null event senders.</summary>
        private readonly WeakReference<INotifyCollectionChanged> _source;

        /// <summary>Initializes a new instance of the <see cref="SourceSubscription"/> class.</summary>
        /// <param name="owner">The collection receiving source changes.</param>
        /// <param name="source">The notifying source.</param>
        internal SourceSubscription(ItemCollection owner, INotifyCollectionChanged source)
        {
            _owner = new(owner);
            _source = new(source);
            source.CollectionChanged += HandleCollectionChanged;
        }

        /// <summary>Removes the source handler when its owner changes sources or is collected.</summary>
        internal void Detach()
        {
            if (!_source.TryGetTarget(out var source))
            {
                return;
            }

            source.CollectionChanged -= HandleCollectionChanged;
        }

        /// <summary>Refreshes a live owner or detaches after the owner has been collected.</summary>
        /// <param name="sender">The source sender, which may be null.</param>
        /// <param name="change">The source change.</param>
        private void HandleCollectionChanged(object? sender, NotifyCollectionChangedEventArgs change)
        {
            if (_owner.TryGetTarget(out var owner))
            {
                owner.RefreshSource(change);
                return;
            }

            Detach();
        }
    }
}
