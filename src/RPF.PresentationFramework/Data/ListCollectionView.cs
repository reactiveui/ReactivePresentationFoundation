// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;

namespace System.Windows.Data;

/// <summary>Provides filtering, sorting, grouping and currency over an <see cref="IList"/>.</summary>
/// <remarks>
/// Live source access uses the owning thread's synchronization registry; projected items need no source lock.
/// Registered cross-thread changes update an owner-thread shadow before projection and publication.
/// </remarks>
#nullable disable annotations
public partial class ListCollectionView : CollectionView, IComparer, IEditableCollectionViewAddNewItem, IItemProperties
{
    /// <summary>Identifies the synthetic placeholder occurrence independently of source items.</summary>
    private const long PlaceholderIdentity = long.MinValue;

    /// <summary>Stores the indexed source collection.</summary>
    private readonly IList _sourceList;

    /// <summary>Tracks source occurrences with stable identities.</summary>
    private readonly CollectionViewProjection _projection = new();

    /// <summary>Stores the active declarative sort criteria.</summary>
    private readonly SortDescriptionCollection _sortDescriptions = [];

    /// <summary>Builds and maintains the observable grouping hierarchy.</summary>
    private readonly CollectionViewGrouping _grouping;

    /// <summary>Stores the projected source occurrences.</summary>
    private List<CollectionViewProjection.Entry> _viewEntries = [];

    /// <summary>Stores the projected items exposed through protected WPF members.</summary>
    private List<object> _viewItems = [];

    /// <summary>Stores the active custom comparer.</summary>
    private IComparer _customSort;

    /// <summary>Stores whether an add transaction is active, including when the new item is null.</summary>
    private bool _isAddingNew;

    /// <summary>Stores the item in the active add transaction.</summary>
    private object _currentAddItem;

    /// <summary>Stores the source occurrence identity owned by the active add transaction.</summary>
    private long _newItemIdentity;

    /// <summary>Marks the synchronous source insertion initiated by AddNew or AddNewItem.</summary>
    private bool _awaitingNewItem;

    /// <summary>Identifies synchronized ungrouped additions that retain pending-item currency.</summary>
    private bool _publishingSynchronizedPendingAddition;

    /// <summary>Tracks the exact source removal initiated by synchronized pending-item cancellation.</summary>
    private SynchronizedNewCancellation _synchronizedNewCancellation;

    /// <summary>Stores the item in the active edit transaction.</summary>
    private object _currentEditItem;

    /// <summary>Initializes a new instance of the <see cref="ListCollectionView"/> class.</summary>
    /// <param name="list">The source list.</param>
    public ListCollectionView(IList list)
        : base(list)
    {
        ArgumentNullException.ThrowIfNull(list);
        _sourceList = list;
        _grouping = new(OnGroupingChanged);
        ((INotifyCollectionChanged)_sortDescriptions).CollectionChanged += OnSortDescriptionsChanged;
        if (TryReadSourceSnapshot(out var source))
        {
            _projection.Reset(source);
        }

        RebuildProjection(new(NotifyCollectionChangedAction.Reset));
    }

    /// <inheritdoc/>
    public override bool CanSort => true;

    /// <inheritdoc/>
    public override bool CanFilter => true;

    /// <inheritdoc/>
    public override int Count
    {
        get
        {
            var count = base.Count;
            return ResolveListCount(count);
        }
    }

    /// <inheritdoc/>
    public override bool IsEmpty => ResolveListIsEmpty(base.IsEmpty);

    /// <inheritdoc/>
    public override bool CanGroup => true;

    /// <inheritdoc/>
    public override ObservableCollection<GroupDescription> GroupDescriptions => _grouping.Descriptions;

    /// <inheritdoc/>
    public override ReadOnlyObservableCollection<object> Groups => _grouping.Groups;

    /// <inheritdoc/>
    public override Predicate<object> Filter
    {
        get => base.Filter;
        set
        {
            VerifyNoTransaction(nameof(Filter));
            base.Filter = value;
        }
    }

    /// <summary>Gets or sets the callback selecting a description for each parent group and level.</summary>
    [DefaultValue(null)]
    public virtual GroupDescriptionSelectorCallback GroupBySelector
    {
        get => _grouping.Selector;
        set
        {
            VerifyNoTransaction(nameof(GroupBySelector));
            _grouping.Selector = value;
            RefreshOrDefer();
        }
    }

    /// <summary>Gets or sets a hint that the filtered and sorted source is already ordered by group.</summary>
    public bool IsDataInGroupOrder { get; set; }

    /// <inheritdoc/>
    public override SortDescriptionCollection SortDescriptions => _sortDescriptions;

    /// <summary>Gets or sets a custom comparison that takes precedence over sort descriptions.</summary>
    public IComparer CustomSort
    {
        get => _customSort;
        set
        {
            VerifyNoTransaction(nameof(CustomSort));
            if (ReferenceEquals(_customSort, value))
            {
                return;
            }

            if (value is not null && _sortDescriptions.Count != 0)
            {
                ((INotifyCollectionChanged)_sortDescriptions).CollectionChanged -= OnSortDescriptionsChanged;
                _sortDescriptions.Clear();
                ((INotifyCollectionChanged)_sortDescriptions).CollectionChanged += OnSortDescriptionsChanged;
            }

            _customSort = value;
            OnPropertyChanged(new(nameof(CustomSort)));
            RefreshOrDefer();
        }
    }

    /// <inheritdoc/>
    public override IComparer Comparer => _customSort ?? (_sortDescriptions.Count == 0 ? null : this);

    /// <summary>Gets or sets the position of the new-item placeholder.</summary>
    public NewItemPlaceholderPosition NewItemPlaceholderPosition
    {
        get;
        set
        {
            VerifyPlaceholderChangeAllowed();
            if (!Enum.IsDefined(value) || value == field)
            {
                return;
            }

            field = value;
            RebuildProjectionWithDelta();
            OnPropertyChanged(new(nameof(NewItemPlaceholderPosition)));
        }
    }

    /// <summary>Gets whether the view can construct and add an item.</summary>
    public bool CanAddNew => !IsEditingItem && CanAddNewItem && ResolveItemConstructor() is not null;

    /// <summary>Gets whether the view can add a caller-supplied item.</summary>
    public bool CanAddNewItem => !IsEditingItem && !_sourceList.IsFixedSize;

    /// <summary>Gets whether an add transaction is active.</summary>
    public bool IsAddingNew => _isAddingNew;

    /// <summary>Gets the item in the active add transaction.</summary>
    public object CurrentAddItem => _currentAddItem;

    /// <summary>Gets whether source items can be removed.</summary>
    public bool CanRemove => !IsEditingItem && !IsAddingNew && !_sourceList.IsFixedSize;

    /// <summary>Gets whether the current edit transaction can be canceled.</summary>
    public bool CanCancelEdit => _currentEditItem is IEditableObject;

    /// <summary>Gets whether an edit transaction is active.</summary>
    public bool IsEditingItem => _currentEditItem is not null;

    /// <summary>Gets the item in the active edit transaction.</summary>
    public object CurrentEditItem => _currentEditItem;

    /// <summary>Gets or sets the active comparer for derived implementations.</summary>
    protected IComparer ActiveComparer
    {
        get => Comparer;
        set => _customSort = value;
    }

    /// <summary>Gets or sets the active filter for derived implementations.</summary>
    protected Predicate<object> ActiveFilter
    {
        get => Filter;
        set => base.Filter = value;
    }

    /// <summary>Gets the projected list for derived implementations.</summary>
    protected IList InternalList => _viewItems;

    /// <summary>Gets the projected item count.</summary>
    protected int InternalCount => _grouping?.IsLiveReadActive == true ? _grouping.LiveItemCount + LiveDecorationCount : _viewEntries.Count;

    /// <summary>Gets whether a projected array is required.</summary>
    protected bool UsesLocalArray => Filter is not null || Comparer is not null;

    /// <inheritdoc/>
    public override bool Contains(object item) => InternalContains(item);

    /// <inheritdoc/>
    public override object GetItemAt(int index) => InternalItemAt(index);

    /// <inheritdoc/>
    public override int IndexOf(object item) => InternalIndexOf(item);

    /// <inheritdoc/>
    public override bool PassesFilter(object item) => ActiveFilter?.Invoke(item) != false;

    /// <summary>Begins an add transaction using the source item type's public parameterless constructor.</summary>
    /// <returns>The new item.</returns>
    public object AddNew()
    {
        VerifyEditableOperationAllowed(nameof(AddNew), allowActiveTransaction: true);
        if (IsEditingItem)
        {
            CommitEdit();
        }

        CommitNew();
        var constructor = ResolveItemConstructor();
        if (!CanAddNew || constructor is null)
        {
            throw new InvalidOperationException("'AddNew' is not allowed for this view.");
        }

        return AddNewItemCore(constructor.Invoke(null));
    }

    /// <summary>Begins an add transaction with a caller-supplied item.</summary>
    /// <param name="newItem">The item to add.</param>
    /// <returns>The supplied item.</returns>
    public object AddNewItem(object newItem)
    {
        VerifyEditableOperationAllowed(nameof(AddNewItem), allowActiveTransaction: true);
        if (IsEditingItem)
        {
            CommitEdit();
        }

        CommitNew();
        if (!CanAddNewItem)
        {
            throw new InvalidOperationException("AddNewItem is not allowed for this view.");
        }

        return AddNewItemCore(newItem);
    }

    /// <summary>Commits the active add transaction.</summary>
    public void CommitNew()
    {
        if (IsEditingItem)
        {
            throw new InvalidOperationException("CommitNew is not allowed during an EditItem transaction.");
        }

        VerifyEditableOperationAllowed(nameof(CommitNew), allowActiveTransaction: true);
        if (!IsAddingNew)
        {
            return;
        }

        if (TryCompleteRetiredPendingNew(cancel: false))
        {
            return;
        }

        var item = _currentAddItem;
        var identity = _newItemIdentity;
        var oldPosition = CurrentPosition;
        var wasCurrent = IsCurrentOccurrence(identity);
        SetAddItem(false, null);
        (item as IEditableObject)?.EndEdit();
        (item as ISupportInitialize)?.EndInit();
        if (Groups is not null)
        {
            CommitGroupedNew(item, identity, oldPosition, wasCurrent);
            return;
        }

        RebuildProjectionWithDelta();
    }

    /// <summary>Cancels the active add transaction and removes its source occurrence.</summary>
    public void CancelNew()
    {
        if (IsEditingItem)
        {
            throw new InvalidOperationException("CancelNew is not allowed during an EditItem transaction.");
        }

        if (!_publishingSynchronizedPendingAddition || !IsPublishingWithoutRefreshDeferral)
        {
            VerifyEditableOperationAllowed(nameof(CancelNew), allowActiveTransaction: true);
        }

        if (!IsAddingNew)
        {
            return;
        }

        if (TryCompleteRetiredPendingNew(cancel: true))
        {
            return;
        }

        var item = _currentAddItem;
        var identity = _newItemIdentity;
        var oldPosition = CurrentPosition;
        var wasCurrent = IsCurrentOccurrence(identity);
        if (CanCancelSynchronizedNew())
        {
            CancelSynchronizedNew(item, identity, oldPosition, ReferenceEquals(CurrentItem, item));
            return;
        }

        SetAddItem(false, null);
        (item as IEditableObject)?.CancelEdit();
        (item as ISupportInitialize)?.EndInit();
        if (CanCancelGroupedNew())
        {
            CancelGroupedNew(item, identity, oldPosition, wasCurrent);
            return;
        }

        RemoveSourceOccurrence(identity);
    }

    /// <summary>Removes the item at a view-relative index.</summary>
    /// <param name="index">The view-relative index.</param>
    public void RemoveAt(int index)
    {
        VerifyRemovalAllowed(nameof(RemoveAt));
        var entry = _viewEntries[index];
        if (entry.Identity == PlaceholderIdentity)
        {
            throw new InvalidOperationException("Removing the NewItem placeholder is not allowed.");
        }

        RemoveSourceOccurrence(entry.Identity, entry.Item, true);
    }

    /// <summary>Removes the first projected occurrence equal to the supplied item.</summary>
    /// <param name="item">The item to remove.</param>
    public void Remove(object item)
    {
        VerifyRemovalAllowed(nameof(Remove));
        var index = InternalIndexOf(item);
        if (index < 0)
        {
            return;
        }

        RemoveAt(index);
    }

    /// <summary>Begins an edit transaction for an item.</summary>
    /// <param name="item">The item to edit.</param>
    public void EditItem(object item)
    {
        VerifyEditableOperationAllowed(nameof(EditItem), allowActiveTransaction: true);
        if (ReferenceEquals(item, NewItemPlaceholder))
        {
            throw new ArgumentException("Editing the NewItem placeholder is not allowed.", nameof(item));
        }

        if (item is null)
        {
            return;
        }

        if (IsAddingNew)
        {
            if (ItemsEqual(item, CurrentAddItem))
            {
                return;
            }

            CommitNew();
        }

        CommitEdit();
        SetEditItem(item);
        (item as IEditableObject)?.BeginEdit();
    }

    /// <summary>Commits the active edit transaction and reapplies the projection.</summary>
    public void CommitEdit()
    {
        if (IsAddingNew)
        {
            throw new InvalidOperationException("CommitEdit is not allowed during an AddNew transaction.");
        }

        VerifyEditableOperationAllowed(nameof(CommitEdit), allowActiveTransaction: true);
        if (!IsEditingItem)
        {
            return;
        }

        var item = _currentEditItem;
        SetEditItem(null);
        (item as IEditableObject)?.EndEdit();
        if (Groups is not null)
        {
            CommitGroupedEdit(item);
            return;
        }

        RebuildProjectionWithDelta(item);
    }

    /// <summary>Cancels the active edit transaction.</summary>
    public void CancelEdit()
    {
        if (IsAddingNew)
        {
            throw new InvalidOperationException("CancelEdit is not allowed during an AddNew transaction.");
        }

        VerifyEditableOperationAllowed(nameof(CancelEdit), allowActiveTransaction: true);
        if (!IsEditingItem)
        {
            return;
        }

        var item = _currentEditItem;
        SetEditItem(null);
        if (item is IEditableObject editable)
        {
            editable.CancelEdit();
            return;
        }

        throw new InvalidOperationException("CancelEdit is not supported for the current edit item.");
    }

    /// <inheritdoc/>
    public override IDisposable DeferRefresh()
    {
        VerifyNoTransaction(nameof(DeferRefresh));
        return base.DeferRefresh();
    }

    /// <inheritdoc/>
    public override void Refresh()
    {
        VerifyNoTransaction(nameof(Refresh));
        base.Refresh();
    }

    /// <inheritdoc/>
    internal override void PrepareProjectionNotifications()
    {
        if (!PublishGrouping())
        {
            return;
        }

        OnPropertyChanged(new(nameof(Groups)));
    }

    /// <summary>Compares two items using the active sort.</summary>
    /// <param name="left">The left item.</param>
    /// <param name="right">The right item.</param>
    /// <returns>The ordering.</returns>
    protected virtual int Compare(object left, object right)
    {
        if (_customSort is not null)
        {
            return _customSort.Compare(left, right);
        }

        foreach (var description in _sortDescriptions)
        {
            var leftValue = ReadSortValue(left, description.PropertyName);
            var rightValue = ReadSortValue(right, description.PropertyName);
            var comparison = CompareValues(leftValue, rightValue);
            if (comparison == 0)
            {
                continue;
            }

            return description.Direction == ListSortDirection.Descending ? -comparison : comparison;
        }

        return 0;
    }

    /// <summary>Determines whether the projected list contains an item.</summary>
    /// <param name="item">The item.</param>
    /// <returns>Whether the item is present.</returns>
    protected bool InternalContains(object item) => InternalIndexOf(item) >= 0;

    /// <summary>Gets the projected enumerator.</summary>
    /// <returns>The enumerator.</returns>
    protected IEnumerator InternalGetEnumerator() => _viewItems.GetEnumerator();

    /// <summary>Gets the first projected index of an item.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The index or -1.</returns>
    protected int InternalIndexOf(object item)
    {
        for (var index = 0; index < _viewEntries.Count; index++)
        {
            if (ItemsEqual(_viewEntries[index].Item, item))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Gets a projected item, including transient grouped states.</summary>
    /// <param name="index">The index.</param>
    /// <returns>The item.</returns>
    protected object InternalItemAt(int index) => _grouping?.IsLiveReadActive == true ? LiveGroupItemAt(index) : _viewEntries[index].Item;

    /// <inheritdoc/>
    protected override IEnumerator GetEnumerator() => InternalGetEnumerator();

    /// <inheritdoc/>
    protected override void RefreshOverride()
    {
        VerifyNoTransaction(nameof(Refresh));
        if (TryRefreshStreamingGroups())
        {
            return;
        }

        if (!TryReadSourceSnapshot(out var source))
        {
            return;
        }

        _projection.Reset(source);
        RebuildProjection(new(NotifyCollectionChangedAction.Reset), true);
        if (_liveModes == LiveModes.None)
        {
            return;
        }

        SyncLiveObservers();
    }

    /// <inheritdoc/>
    int IComparer.Compare(object x, object y)
        => Groups is null ? Compare(x, y) : InternalIndexOf(x).CompareTo(InternalIndexOf(y));

    /// <summary>Checks a source-change item list using WPF's guarded object equality semantics.</summary>
    /// <param name="items">The changed items.</param>
    /// <param name="target">The transaction item.</param>
    /// <returns>Whether an equal target occurs in the item list.</returns>
    private static bool ContainsEqualItem(IList items, object target)
    {
        if (items is null)
        {
            return false;
        }

        foreach (var item in items)
        {
            if (ItemsEqual(item, target))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Compares items while tolerating invalid casts in poorly implemented equality overrides, as WPF does.</summary>
    /// <param name="left">The left item.</param>
    /// <param name="right">The right item.</param>
    /// <returns>Whether the items are equal.</returns>
    private static bool ItemsEqual(object left, object right)
    {
        try
        {
            return Equals(left, right);
        }
        catch (InvalidCastException)
        {
            return false;
        }
    }

    /// <summary>Finds an IEnumerable{T} item type on the source type.</summary>
    /// <param name="sourceType">The concrete source type.</param>
    /// <returns>The generic item type, or null.</returns>
    private static Type ResolveGenericItemType(Type sourceType)
    {
        if (sourceType.IsGenericType && sourceType.GetGenericTypeDefinition() == typeof(IEnumerable<>))
        {
            return NormalizeInferredItemType(sourceType.GetGenericArguments()[0]);
        }

        foreach (var contract in sourceType.GetInterfaces())
        {
            if (contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            {
                var inferred = NormalizeInferredItemType(contract.GetGenericArguments()[0]);
                if (inferred is not null)
                {
                    return inferred;
                }
            }
        }

        return null;
    }

    /// <summary>Rejects generic item types for which WPF requires a representative item.</summary>
    /// <param name="itemType">The inferred generic item type.</param>
    /// <returns>The usable type, or null.</returns>
    private static Type NormalizeInferredItemType(Type itemType) =>
        itemType == typeof(object) || typeof(ICustomTypeProvider).IsAssignableFrom(itemType) ? null : itemType;

    /// <summary>Reads a possibly nested property path for declarative sorting.</summary>
    /// <param name="item">The item to inspect.</param>
    /// <param name="propertyName">The property path.</param>
    /// <returns>The resolved value, or null when the path cannot be resolved.</returns>
    private static object ReadSortValue(object item, string propertyName)
    {
        if (string.IsNullOrEmpty(propertyName) || item is null)
        {
            return item;
        }

        var value = item;
        foreach (var segment in propertyName.Split('.'))
        {
            if (value is null)
            {
                return null;
            }

            var property = TypeDescriptor.GetProperties(value)[segment];
            if (property is null)
            {
                return null;
            }

            value = property.GetValue(value);
        }

        return value;
    }

    /// <summary>Applies source state before synchronized callbacks while preserving ordinary callback ordering.</summary>
    /// <param name="args">The source notification.</param>
    /// <returns>Whether this notification still has authority to publish.</returns>
    private bool TryPrepareSourceChange(NotifyCollectionChangedEventArgs args)
    {
        if (!AllowsCrossThreadChanges)
        {
            var previousVersion = _projection.Version;
            ReconcileEditTransactionBeforeSourceChange(args);
            if (!IsSourceVersionCurrent(previousVersion))
            {
                return false;
            }
        }

        if (AllowsCrossThreadChanges && args.Action != NotifyCollectionChangedAction.Reset &&
            !CollectionViewProjection.CanApply(args, _projection.SourceEntries.Count))
        {
            return false;
        }

        if (!TryApplySourceChange(args))
        {
            if (!TryReadSourceSnapshot(out var source))
            {
                return false;
            }

            _projection.Reset(source);
        }

        var version = _projection.Version;
        if (AllowsCrossThreadChanges)
        {
            ReconcileEditTransactionBeforeSourceChange(args);
            if (!IsSourceVersionCurrent(version))
            {
                return false;
            }
        }

        return !IsSourceDetached;
    }

    /// <summary>Compares two resolved sort values using the view culture.</summary>
    /// <param name="left">The left value.</param>
    /// <param name="right">The right value.</param>
    /// <returns>The ordering.</returns>
    private int CompareValues(object left, object right)
    {
        if (ReferenceEquals(left, right))
        {
            return 0;
        }

        if (left is null)
        {
            return -1;
        }

        if (right is null)
        {
            return 1;
        }

        return left is string leftText && right is string rightText
            ? (Culture ?? CultureInfo.CurrentCulture).CompareInfo.Compare(leftText, rightText, CompareOptions.None)
            : new Comparer(Culture ?? CultureInfo.CurrentCulture).Compare(left, right);
    }

    /// <summary>Creates the filtered and sorted occurrence projection.</summary>
    /// <param name="preserveGroupOrder">Whether surviving groups retain their established order.</param>
    /// <param name="preserveLiveSort">Whether native live sort blocks survive this incremental change.</param>
    /// <param name="editedItem">The committed edit whose occurrences must be repositioned.</param>
    /// <returns>The projected occurrences.</returns>
    private List<CollectionViewProjection.Entry> CreateProjection(bool preserveGroupOrder = false, bool preserveLiveSort = false, object editedItem = null)
    {
        PrepareSourceGroupAdmissions(preserveLiveSort);
        for (var pass = 0; pass < MaximumSourceProjectionPasses; pass++)
        {
            var version = _projection.Version;
            var liveVersion = _liveVersion;
            var configurationVersion = _liveConfigurationVersion;
            var entries = CreateProjectionCore(preserveGroupOrder, preserveLiveSort, editedItem);
            if (!IsSourceVersionCurrent(version) || (liveVersion == _liveVersion && configurationVersion == _liveConfigurationVersion))
            {
                return entries;
            }
        }

        throw new InvalidOperationException("Collection view source callbacks contain an unstable feedback cycle.");
    }

    /// <summary>Builds one proposal from a detached occurrence snapshot across application callbacks.</summary>
    /// <param name="preserveGroupOrder">Whether surviving groups retain their previous order.</param>
    /// <param name="preserveLiveSort">Whether the native accepted blocks survive this proposal.</param>
    /// <param name="editedItem">The item explicitly committed by the current edit transaction.</param>
    /// <returns>The proposed ordered source occurrences.</returns>
    private List<CollectionViewProjection.Entry> CreateProjectionCore(bool preserveGroupOrder, bool preserveLiveSort, object editedItem)
    {
        var version = _projection.Version;
        var liveVersion = _liveVersion;
        var configurationVersion = _liveConfigurationVersion;
        var projected = new List<CollectionViewProjection.Entry>();
        foreach (var entry in new List<CollectionViewProjection.Entry>(_projection.SourceEntries))
        {
            if (IsAddingNew && entry.Identity == _newItemIdentity)
            {
                continue;
            }

            if (PassesFilter(entry.Item))
            {
                projected.Add(entry);
            }
        }

        if (!IsProjectionProposalCurrent(version, liveVersion, configurationVersion))
        {
            return projected;
        }

        projected = CreateSortedProjection(projected, preserveLiveSort, editedItem);

        if (!IsProjectionProposalCurrent(version, liveVersion, configurationVersion))
        {
            return projected;
        }

        if (!UsesLiveSortTree)
        {
            _liveSortTree = null;
            _liveSortHandles.Clear();
        }

        projected = _grouping.Build(projected, Culture, preserveGroupOrder, preserveLiveSort ? _unpublishedSourceGroupAdmissions : null);
        AddTransactionEntries(projected);
        return projected;
    }

    /// <summary>Rebuilds and publishes the occurrence projection.</summary>
    /// <param name="change">The proposed collection change.</param>
    /// <param name="refreshCurrency">Whether this rebuild is an explicit refresh currency cycle.</param>
    private void RebuildProjection(NotifyCollectionChangedEventArgs change, bool refreshCurrency = false)
    {
        var version = _projection.Version;
        var oldEntries = _viewEntries;
        var newEntries = CreateProjection();
        if (!IsSourceVersionCurrent(version))
        {
            return;
        }

        PublishEntries(oldEntries, newEntries, change, refreshCurrency);
    }

    /// <summary>Rebuilds the projection and publishes its narrowest collection delta.</summary>
    /// <param name="editedItem">The item explicitly committed by the current edit transaction.</param>
    private void RebuildProjectionWithDelta(object editedItem = null)
    {
        var version = _projection.Version;
        var oldEntries = _viewEntries;
        var newEntries = CreateProjection(preserveLiveSort: true, editedItem: editedItem);
        if (!IsSourceVersionCurrent(version))
        {
            return;
        }

        PublishEntries(oldEntries, newEntries, CollectionViewProjectionChange.Describe(oldEntries, newEntries));
    }

    /// <summary>Adds the placeholder and pending-new-item occurrences around the ordinary projection.</summary>
    /// <param name="projected">The ordinary filtered, sorted and grouped projection.</param>
    private void AddTransactionEntries(List<CollectionViewProjection.Entry> projected)
    {
        CollectionViewProjection.Entry newEntry = null;
        if (PendingSourceAppearanceEnabled)
        {
            foreach (var entry in _projection.SourceEntries)
            {
                if (entry.Identity == _newItemIdentity)
                {
                    newEntry = entry;
                    break;
                }
            }

            newEntry ??= _pendingSourceAppearance;
        }

        if (NewItemPlaceholderPosition == NewItemPlaceholderPosition.AtBeginning)
        {
            projected.Insert(0, new(PlaceholderIdentity, NewItemPlaceholder));
            if (newEntry is not null)
            {
                projected.Insert(1, newEntry);
            }

            return;
        }

        if (newEntry is not null)
        {
            projected.Add(newEntry);
        }

        if (NewItemPlaceholderPosition != NewItemPlaceholderPosition.AtEnd)
        {
            return;
        }

        projected.Add(new(PlaceholderIdentity, NewItemPlaceholder));
    }

    /// <summary>Adds one item to the source and establishes its pending transaction projection.</summary>
    /// <param name="newItem">The new item, which may be null.</param>
    /// <returns>The supplied item.</returns>
    private object AddNewItemCore(object newItem)
    {
        long addedIdentity = 0;
        AccessSourceCollection(
            () =>
            {
                ProcessPendingChanges();
                addedIdentity = AddSourceItem(newItem);
            },
            true);
        if (addedIdentity == 0)
        {
            _ = MoveCurrentTo(newItem);
        }
        else
        {
            var position = FindViewIdentity(addedIdentity);
            if (position >= 0)
            {
                _ = MoveCurrentToPosition(position);
            }
        }

        (newItem as ISupportInitialize)?.BeginInit();
        (newItem as IEditableObject)?.BeginEdit();
        return newItem;
    }

    /// <summary>Adds an item while the caller owns registered write access.</summary>
    /// <param name="newItem">The new item, which may be null.</param>
    /// <returns>The identity of the actual inserted occurrence.</returns>
    private long AddSourceItem(object newItem)
    {
        _newItemIdentity = 0;
        _awaitingNewItem = true;
        SetAddItem(true, newItem);
        try
        {
            var sourceIndex = _sourceList.Add(newItem);
            if (_awaitingNewItem)
            {
                var source = CaptureSourceSnapshot();
                if (sourceIndex < 0 || sourceIndex >= source.Count || !ItemsEqual(source[sourceIndex], newItem))
                {
                    sourceIndex = _sourceList.IndexOf(newItem);
                }

                if (sourceIndex < 0 || sourceIndex >= source.Count || !ItemsEqual(source[sourceIndex], newItem))
                {
                    throw new InvalidOperationException("The item added by AddNew was not found in the source list.");
                }

                ReplaceSourceSnapshot(source);
                _newItemIdentity = _projection.SourceEntries[sourceIndex].Identity;
                _awaitingNewItem = false;
                RebuildProjectionWithDelta();
            }

            return _newItemIdentity;
        }
        catch
        {
            _awaitingNewItem = false;
            SetAddItem(false, null);
            throw;
        }
    }

    /// <summary>Finds the constructor WPF uses for parameterless AddNew.</summary>
    /// <returns>The public parameterless constructor, or null.</returns>
    private ConstructorInfo ResolveItemConstructor()
    {
        var itemType = ResolveItemType();
        _isItemConstructorValid |= itemType is not null;
        return itemType?.GetConstructor(Type.EmptyTypes);
    }

    /// <summary>Resolves the source item type from a generic list contract or an existing item.</summary>
    /// <returns>The inferred item type, or null.</returns>
    private Type ResolveItemType()
    {
        var sourceType = _sourceList.GetType();
        var genericType = ResolveGenericItemType(sourceType);
        if (genericType is not null)
        {
            return genericType;
        }

        Type itemType = null;
        AccessSourceCollection(
            () =>
            {
                itemType = null;
                foreach (var item in _sourceList)
                {
                    if (item is not null && !ReferenceEquals(item, NewItemPlaceholder))
                    {
                        itemType = item is ICustomTypeProvider customTypeProvider
                            ? customTypeProvider.GetCustomType()
                            : TypeDescriptor.GetReflectionType(item);
                        break;
                    }
                }
            },
            false);
        return itemType;
    }

    /// <summary>Reads a complete source snapshot through the calling thread's synchronization policy.</summary>
    /// <param name="result">The last source snapshot, usable only when access succeeded and remains current.</param>
    /// <returns>Whether the callback supplied a snapshot that still has installation authority.</returns>
    private bool TryReadSourceSnapshot(out List<object> result)
    {
        var generation = BeginSourceSnapshot();
        var version = _projection.Version;
        List<object> candidate = null;
        AccessSourceCollection(
            () =>
            {
                var source = CaptureSourceSnapshot();
                if (!IsSourceSnapshotCurrent(generation))
                {
                    return;
                }

                ClearPendingChanges();
                candidate = source;
            },
            false);
        result = candidate;
        if (!IsSourceSnapshotCurrent(generation) || version != _projection.Version || candidate is null)
        {
            return false;
        }

        _shadowCollection = AllowsCrossThreadChanges ? new(candidate) : null;
        return true;
    }

    /// <summary>Copies the source while the caller owns a registered read or write access.</summary>
    /// <returns>The complete source snapshot.</returns>
    private List<object> CaptureSourceSnapshot()
    {
        var source = new List<object>();
        foreach (var item in _sourceList)
        {
            source.Add(item);
        }

        return source;
    }

    /// <summary>Resolves the identity inserted by the source notification caused by AddNew.</summary>
    /// <param name="args">The source add notification.</param>
    /// <returns>The inserted occurrence identity.</returns>
    private long ResolveAddedIdentity(NotifyCollectionChangedEventArgs args)
    {
        if (args.NewStartingIndex >= 0 && args.NewStartingIndex < _projection.SourceEntries.Count)
        {
            return _projection.SourceEntries[args.NewStartingIndex].Identity;
        }

        for (var index = _projection.SourceEntries.Count - 1; index >= 0; index--)
        {
            if (ItemsEqual(_projection.SourceEntries[index].Item, _currentAddItem))
            {
                return _projection.SourceEntries[index].Identity;
            }
        }

        throw new InvalidOperationException("The item added by AddNew was not found in the source projection.");
    }

    /// <summary>Finds a projected occurrence by stable identity.</summary>
    /// <param name="identity">The occurrence identity.</param>
    /// <returns>The view position, or -1.</returns>
    private int FindViewIdentity(long identity)
    {
        for (var index = 0; index < _viewEntries.Count; index++)
        {
            if (_viewEntries[index].Identity == identity)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Removes a source occurrence selected by its stable projection identity.</summary>
    /// <param name="identity">The occurrence identity.</param>
    /// <param name="item">The original item used if pending work removed the selected occurrence.</param>
    /// <param name="allowEqualFallback">Whether another equal projected item may satisfy the removal.</param>
    private void RemoveSourceOccurrence(long identity, object item = null, bool allowEqualFallback = false)
    {
        AccessSourceCollection(
            () =>
            {
                ProcessPendingChanges();
                var sourceIndex = FindSourceIndex(identity);
                if (sourceIndex < 0 && allowEqualFallback)
                {
                    var viewIndex = InternalIndexOf(item);
                    if (viewIndex >= 0)
                    {
                        sourceIndex = FindSourceIndex(_viewEntries[viewIndex].Identity);
                    }
                }

                if (sourceIndex < 0)
                {
                    return;
                }

                var removedItem = _sourceList[sourceIndex];
                var version = _projection.Version;
                _sourceList.RemoveAt(sourceIndex);
                if (_sourceList is INotifyCollectionChanged)
                {
                    return;
                }

                if (TryPublishSilentGroupedCancellation(identity, removedItem, sourceIndex, version))
                {
                    return;
                }

                ReplaceSourceSnapshot(CaptureSourceSnapshot());
                RebuildProjectionWithDelta();
            },
            true);
    }

    /// <summary>Finds a source index after pending notifications have updated its occurrence identities.</summary>
    /// <param name="identity">The source occurrence identity.</param>
    /// <returns>The source index, or -1.</returns>
    private int FindSourceIndex(long identity)
    {
        for (var index = 0; index < _projection.SourceEntries.Count; index++)
        {
            if (_projection.SourceEntries[index].Identity == identity)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Cancels an edit transaction invalidated by a reset or external removal.</summary>
    /// <param name="args">The source change.</param>
    private void ReconcileEditTransactionBeforeSourceChange(NotifyCollectionChangedEventArgs args)
    {
        if (!IsEditingItem)
        {
            return;
        }

        if (args.Action != NotifyCollectionChangedAction.Reset &&
            (args.Action != NotifyCollectionChangedAction.Remove || !ContainsEqualItem(args.OldItems, _currentEditItem)))
        {
            return;
        }

        ImplicitlyCancelEdit();
    }

    /// <summary>Ends or relocates an add transaction after an external source change.</summary>
    /// <param name="args">The source change.</param>
    /// <param name="preservePendingReplacement">Whether native retains the replaced pending transaction.</param>
    private void ReconcileAddTransactionAfterSourceChange(NotifyCollectionChangedEventArgs args, bool preservePendingReplacement = false)
    {
        if (!IsAddingNew || _awaitingNewItem || preservePendingReplacement)
        {
            return;
        }

        if (args.Action == NotifyCollectionChangedAction.Reset && TryFindSourceIdentity(_currentAddItem, out var resetIdentity))
        {
            _newItemIdentity = resetIdentity;
            return;
        }

        foreach (var entry in _projection.SourceEntries)
        {
            if (entry.Identity == _newItemIdentity)
            {
                return;
            }
        }

        var item = _currentAddItem;
        SetAddItem(false, null);
        (item as IEditableObject)?.CancelEdit();
        (item as ISupportInitialize)?.EndInit();
    }

    /// <summary>Finds the stable source identity for an equal transaction item.</summary>
    /// <param name="item">The transaction item.</param>
    /// <param name="identity">The located identity.</param>
    /// <returns>Whether an occurrence was found.</returns>
    private bool TryFindSourceIdentity(object item, out long identity)
    {
        foreach (var entry in _projection.SourceEntries)
        {
            if (ItemsEqual(entry.Item, item))
            {
                identity = entry.Identity;
                return true;
            }
        }

        identity = 0;
        return false;
    }

    /// <summary>Cancels an active edit without applying the public CancelEdit capability check.</summary>
    private void ImplicitlyCancelEdit()
    {
        var item = _currentEditItem;
        SetEditItem(null);
        (item as IEditableObject)?.CancelEdit();
    }

    /// <summary>Rejects a public operation while projection refresh is deferred.</summary>
    /// <param name="operation">The operation name.</param>
    /// <param name="allowActiveTransaction">Whether transaction state is handled by the operation itself.</param>
    private void VerifyEditableOperationAllowed(string operation, bool allowActiveTransaction)
    {
        if (IsRefreshDeferred)
        {
            throw new InvalidOperationException($"{operation} is not allowed during a deferred refresh.");
        }

        if (allowActiveTransaction || (!IsAddingNew && !IsEditingItem))
        {
            return;
        }

        throw new InvalidOperationException($"{operation} is not allowed during an AddNew or EditItem transaction.");
    }

    /// <summary>Rejects removal when the source or transaction state does not permit it.</summary>
    /// <param name="operation">The operation name.</param>
    private void VerifyRemovalAllowed(string operation)
    {
        VerifyEditableOperationAllowed(operation, allowActiveTransaction: true);
        if (!IsAddingNew && !IsEditingItem)
        {
            if (CanRemove)
            {
                return;
            }

            throw new InvalidOperationException($"{operation} is not allowed for this view.");
        }

        throw new InvalidOperationException($"{operation} is not allowed during an AddNew or EditItem transaction.");
    }

    /// <summary>Rejects placeholder changes during deferred refresh or an add transaction.</summary>
    private void VerifyPlaceholderChangeAllowed()
    {
        if (IsRefreshDeferred)
        {
            throw new InvalidOperationException("NewItemPlaceholderPosition is not allowed during a deferred refresh.");
        }

        if (!IsAddingNew)
        {
            return;
        }

        throw new InvalidOperationException("NewItemPlaceholderPosition is not allowed during an AddNew transaction.");
    }

    /// <summary>Rejects refresh operations during editable transactions.</summary>
    /// <param name="operation">The operation name.</param>
    private void VerifyNoTransaction(string operation)
    {
        if (!IsAddingNew && !IsEditingItem)
        {
            return;
        }

        throw new InvalidOperationException($"{operation} is not allowed during an AddNew or EditItem transaction.");
    }

    /// <summary>Publishes projected occurrences and their corresponding item list.</summary>
    /// <param name="oldEntries">The previous occurrences.</param>
    /// <param name="newEntries">The new occurrences.</param>
    /// <param name="change">The projected collection change.</param>
    /// <param name="refreshCurrency">Whether refresh requires an unconditional currency cycle.</param>
    /// <param name="preserveCurrency">Whether pending-item currency remains unchanged for this source addition.</param>
    private void PublishEntries(
        List<CollectionViewProjection.Entry> oldEntries,
        List<CollectionViewProjection.Entry> newEntries,
        NotifyCollectionChangedEventArgs change,
        bool refreshCurrency = false,
        bool preserveCurrency = false)
    {
        preserveCurrency |= IsResolvingRefreshCurrency && CurrentPosition < 0 && CurrentItem is not null;
        var version = _projection.Version;
        var preferred = refreshCurrency ? -1 : FindCurrentOccurrence(oldEntries, newEntries);
        if (!IsSourceVersionCurrent(version))
        {
            return;
        }

        var newItems = CollectionViewProjectionChange.CreateItemList(newEntries);
        PublishProjection(
            newItems,
            preferred,
            change,
            refreshCurrency,
            () =>
            {
                if (Groups is null)
                {
                    AcceptLiveSortMembership(newEntries);
                }

                _viewEntries = newEntries;
                _viewItems = newItems;
            },
            preserveCurrency,
            refreshCurrency ? CreateRefreshCurrencyResolver() : null);
    }

    /// <summary>Finds the new position of the current occurrence.</summary>
    /// <param name="oldEntries">The previous occurrences.</param>
    /// <param name="newEntries">The new occurrences.</param>
    /// <returns>The new currency position.</returns>
    private int FindCurrentOccurrence(
        List<CollectionViewProjection.Entry> oldEntries,
        List<CollectionViewProjection.Entry> newEntries)
    {
        if (CurrentPosition < 0 || CurrentPosition >= oldEntries.Count)
        {
            return CollectionViewProjectionChange.FindEquivalentOccurrence(
                ViewItems,
                CollectionViewProjectionChange.CreateItemList(newEntries),
                CurrentPosition);
        }

        var identity = oldEntries[CurrentPosition].Identity;
        var occurrence = 0;
        for (var index = 0; index < CurrentPosition; index++)
        {
            if (oldEntries[index].Identity == identity)
            {
                occurrence++;
            }
        }

        for (var index = 0; index < newEntries.Count; index++)
        {
            if (newEntries[index].Identity == identity)
            {
                if (occurrence == 0)
                {
                    return index;
                }

                occurrence--;
            }
        }

        return CollectionViewProjectionChange.FindEquivalentOccurrence(
            CollectionViewProjectionChange.CreateItemList(oldEntries),
            CollectionViewProjectionChange.CreateItemList(newEntries),
            CurrentPosition);
    }

    /// <summary>Refreshes sorting after declarative criteria change.</summary>
    /// <param name="sender">The sort-description collection.</param>
    /// <param name="args">The collection change.</param>
    private void OnSortDescriptionsChanged(object sender, NotifyCollectionChangedEventArgs args)
    {
        _ = sender;
        _ = args;
        VerifyNoTransaction(nameof(SortDescriptions));
        if (_customSort is not null)
        {
            _customSort = null;
            OnPropertyChanged(new(nameof(CustomSort)));
        }

        RefreshOrDefer();
    }

    /// <summary>Rejects grouping changes during editable transactions and otherwise refreshes.</summary>
    private void OnGroupingChanged()
    {
        VerifyNoTransaction(nameof(GroupDescriptions));
        RefreshOrDefer();
    }
}
#nullable restore annotations
