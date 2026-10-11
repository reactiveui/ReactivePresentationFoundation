// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text;

namespace System.Windows.Data;

/// <summary>
/// Represents the <see cref="CollectionView"/> over an <see cref="IBindingList"/>.
/// Sorting and custom filtering are delegated to the list, while grouping and editing are provided by the view.
/// </summary>
/// <remarks>
/// Live sorting and live filtering cannot be switched by this view. Items edited through the list
/// raise <see cref="IBindingList.ListChanged"/>, which refreshes the view unless the change is a single item property change.
/// </remarks>
#nullable disable annotations
[SuppressMessage("Design", "SST1181", Justification = "The canonical WPF contract overrides these members to expose them on the sealed view type.")]
public sealed class BindingListCollectionView : CollectionView, IComparer, IEditableCollectionView, ICollectionViewLiveShaping, IItemProperties
{
    /// <summary>Formats the message reported when a transaction blocks a property change.</summary>
    private static readonly CompositeFormat TransactionFormat = CompositeFormat.Parse("'{0}' is not allowed during an AddNew or EditItem transaction.");

    /// <summary>Stores the list that provides the data.</summary>
    private readonly IBindingList _list;

    /// <summary>Stores the optional filtering list view.</summary>
    private readonly IBindingListView _listView;

    /// <summary>Builds and maintains the observable grouping hierarchy.</summary>
    private readonly CollectionViewGrouping _grouping;

    /// <summary>Stores the live grouping property names.</summary>
    private readonly ObservableCollection<string> _liveGroupingProperties = [];

    /// <summary>Stores the declarative sort criteria.</summary>
    private SortDescriptionCollection _sort;

    /// <summary>Stores the filter expression passed to the list view.</summary>
    private string _customFilter;

    /// <summary>Stores whether the view has applied a sort to the list.</summary>
    private bool _sortApplied;

    /// <summary>Stores whether the view has applied a filter to the list.</summary>
    private bool _filterApplied;

    /// <summary>Ignores list notifications caused by the view itself.</summary>
    private bool _ignoreListChanged;

    /// <summary>Stores the placeholder position.</summary>
    private NewItemPlaceholderPosition _placeholderPosition;

    /// <summary>Stores whether live grouping is enabled.</summary>
    private bool? _isLiveGrouping;

    /// <summary>Stores whether an add transaction is active.</summary>
    private bool _isAddingNew;

    /// <summary>Stores the item created by the active add transaction.</summary>
    private object _currentAddItem;

    /// <summary>Stores the item in the active edit transaction.</summary>
    private object _currentEditItem;

    /// <summary>Initializes a new instance of the <see cref="BindingListCollectionView"/> class.</summary>
    /// <param name="list">The binding list that supplies the items.</param>
    public BindingListCollectionView(IBindingList list)
        : base(list)
    {
        _list = list;
        _listView = list as IBindingListView;
        _grouping = new(OnGroupingChanged);
        _liveGroupingProperties.CollectionChanged += OnLiveGroupingPropertiesChanged;
        _list.ListChanged += OnListChanged;
    }

    /// <summary>Gets the sort descriptions, or an immutable empty collection when the list cannot sort.</summary>
    public override SortDescriptionCollection SortDescriptions => _list.SupportsSorting ? EnsureSort() : SortDescriptionCollection.Empty;

    /// <summary>Gets a value that indicates whether the list supports sorting.</summary>
    public override bool CanSort => _list.SupportsSorting;

    /// <summary>Gets a value that is always false because callback filtering is not supported; use <see cref="CustomFilter"/>.</summary>
    public override bool CanFilter => false;

    /// <summary>Gets or sets the filter expression passed to the <see cref="IBindingListView"/>.</summary>
    public string CustomFilter
    {
        get => _customFilter;
        set
        {
            if (!CanCustomFilter)
            {
                throw new NotSupportedException("The underlying binding list does not support custom filtering.");
            }

            VerifyNoTransaction(nameof(CustomFilter));
            _customFilter = value;
            RefreshOrDefer();
        }
    }

    /// <summary>Gets a value that indicates whether the list supports filtering through <see cref="CustomFilter"/>.</summary>
    public bool CanCustomFilter => _listView?.SupportsFiltering == true;

    /// <summary>Gets a value that is always true because the view can group its items.</summary>
    public override bool CanGroup => true;

    /// <summary>Gets the grouping descriptions.</summary>
    public override ObservableCollection<GroupDescription> GroupDescriptions => _grouping.Descriptions;

    /// <summary>Gets the top-level groups, or null when no grouping is active.</summary>
    public override ReadOnlyObservableCollection<object> Groups => _grouping.Groups;

    /// <summary>Gets or sets the callback that selects a group description for each level.</summary>
    [DefaultValue(null)]
    public GroupDescriptionSelectorCallback GroupBySelector
    {
        get => _grouping.Selector;
        set
        {
            VerifyNoTransaction(nameof(GroupBySelector));
            _grouping.Selector = value;
            RefreshOrDefer();
        }
    }

    /// <summary>Gets the number of items in the view.</summary>
    public override int Count => base.Count;

    /// <summary>Gets a value that indicates whether the view is empty.</summary>
    public override bool IsEmpty => base.IsEmpty;

    /// <summary>Gets or sets a value that indicates whether the data is already in group order.</summary>
    public bool IsDataInGroupOrder { get; set; }

    /// <summary>Gets or sets where the new-item placeholder appears.</summary>
    public NewItemPlaceholderPosition NewItemPlaceholderPosition
    {
        get => _placeholderPosition;
        set
        {
            if (value == _placeholderPosition)
            {
                return;
            }

            if (_isAddingNew)
            {
                throw new InvalidOperationException($"'{nameof(NewItemPlaceholderPosition)}' is not allowed during an AddNew transaction.");
            }

            _placeholderPosition = value;
            OnPropertyChanged(new(nameof(NewItemPlaceholderPosition)));
            RefreshOrDefer();
        }
    }

    /// <summary>Gets a value that indicates whether the list can add new items.</summary>
    public bool CanAddNew => _list.AllowNew;

    /// <summary>Gets a value that indicates whether an add transaction is active.</summary>
    public bool IsAddingNew => _isAddingNew;

    /// <summary>Gets the item created by the active add transaction, or null.</summary>
    public object CurrentAddItem => _isAddingNew ? _currentAddItem : null;

    /// <summary>Gets a value that indicates whether the list can remove items.</summary>
    public bool CanRemove => _list.AllowRemove;

    /// <summary>Gets a value that indicates whether the current edit can be cancelled.</summary>
    public bool CanCancelEdit => _currentEditItem is IEditableObject;

    /// <summary>Gets a value that indicates whether an edit transaction is active.</summary>
    public bool IsEditingItem => _currentEditItem is not null;

    /// <summary>Gets the item in the active edit transaction, or null.</summary>
    public object CurrentEditItem => _currentEditItem;

    /// <summary>Gets a value that indicates whether live sorting cannot be changed.</summary>
    public bool CanChangeLiveSorting => false;

    /// <summary>Gets a value that indicates whether live filtering cannot be changed.</summary>
    public bool CanChangeLiveFiltering => false;

    /// <summary>Gets a value that indicates whether live grouping can be changed.</summary>
    public bool CanChangeLiveGrouping => true;

    /// <summary>Gets or sets whether live sorting is enabled; the setter always throws.</summary>
    public bool? IsLiveSorting
    {
        get => IsDataView ? true : null;
        set => throw new InvalidOperationException("Cannot change IsLiveSorting when CanChangeLiveSorting is false.");
    }

    /// <summary>Gets or sets whether live filtering is enabled; the setter always throws.</summary>
    public bool? IsLiveFiltering
    {
        get => IsDataView ? true : null;
        set => throw new InvalidOperationException("Cannot change IsLiveFiltering when CanChangeLiveFiltering is false.");
    }

    /// <summary>Gets or sets whether live grouping is enabled.</summary>
    public bool? IsLiveGrouping
    {
        get => _isLiveGrouping;
        set => SetLiveGrouping(value ?? throw new ArgumentNullException(nameof(value)));
    }

    /// <summary>Gets the property names that trigger a live sorting recalculation.</summary>
    public ObservableCollection<string> LiveSortingProperties { get; } = [];

    /// <summary>Gets the property names that trigger a live filtering recalculation.</summary>
    public ObservableCollection<string> LiveFilteringProperties { get; } = [];

    /// <summary>Gets the property names that trigger a live grouping recalculation.</summary>
    public ObservableCollection<string> LiveGroupingProperties => _liveGroupingProperties;

    /// <summary>Gets a description of the properties of the items in the list.</summary>
    public ReadOnlyCollection<ItemPropertyInfo> ItemProperties => DescribeProperties(GetPropertyDescriptors());

    /// <summary>Gets a value that indicates whether the list is an ADO data view.</summary>
    private bool IsDataView => _list.GetType().FullName is "System.Data.DataView" or "System.Data.DataViewManagerListItemTypeDescriptor";

    /// <summary>Returns true because the view does not apply callback filters.</summary>
    /// <param name="item">The item to test.</param>
    /// <returns>Always true.</returns>
    public override bool PassesFilter(object item) => true;

    /// <summary>Determines whether the view contains an item.</summary>
    /// <param name="item">The item to find.</param>
    /// <returns>Whether the item is in the view.</returns>
    public override bool Contains(object item) => base.Contains(item);

    /// <summary>Moves the current item to a position.</summary>
    /// <param name="position">The target position.</param>
    /// <returns>Whether the current item is within the view.</returns>
    public override bool MoveCurrentToPosition(int position) => base.MoveCurrentToPosition(position);

    /// <summary>Returns the position of an item.</summary>
    /// <param name="item">The item to find.</param>
    /// <returns>The zero-based position, or -1.</returns>
    public override int IndexOf(object item) => base.IndexOf(item);

    /// <summary>Returns the item at a position.</summary>
    /// <param name="index">The zero-based position.</param>
    /// <returns>The item.</returns>
    public override object GetItemAt(int index) => base.GetItemAt(index);

    /// <summary>Stops observing the list.</summary>
    public override void DetachFromSourceCollection()
    {
        _list.ListChanged -= OnListChanged;
        base.DetachFromSourceCollection();
    }

    /// <summary>Adds a new item to the list and begins an add transaction.</summary>
    /// <returns>The new item.</returns>
    public object AddNew()
    {
        if (!CanAddNew)
        {
            throw new InvalidOperationException("The underlying binding list does not allow adding new items.");
        }

        CommitEdit();
        CommitNew();
        object item;
        _ignoreListChanged = true;
        try
        {
            item = _list.AddNew();
        }
        finally
        {
            _ignoreListChanged = false;
        }

        _isAddingNew = true;
        _currentAddItem = item;
        RefreshOrDefer();
        _ = MoveCurrentTo(item);
        OnPropertyChanged(new(nameof(IsAddingNew)));
        OnPropertyChanged(new(nameof(CurrentAddItem)));
        return item;
    }

    /// <summary>Commits the active add transaction.</summary>
    public void CommitNew()
    {
        if (!_isAddingNew)
        {
            return;
        }

        var item = _currentAddItem;
        if (_list is ICancelAddNew cancelable)
        {
            cancelable.EndNew(_list.IndexOf(item));
        }
        else
        {
            (item as IEditableObject)?.EndEdit();
        }

        EndAddTransaction();
    }

    /// <summary>Cancels the active add transaction and removes the new item.</summary>
    public void CancelNew()
    {
        if (!_isAddingNew)
        {
            return;
        }

        var item = _currentAddItem;
        _ignoreListChanged = true;
        try
        {
            if (_list is ICancelAddNew cancelable)
            {
                cancelable.CancelNew(_list.IndexOf(item));
            }
            else
            {
                (item as IEditableObject)?.CancelEdit();
                _list.Remove(item);
            }
        }
        finally
        {
            _ignoreListChanged = false;
        }

        EndAddTransaction();
    }

    /// <summary>Removes the item at a view position.</summary>
    /// <param name="index">The view position.</param>
    public void RemoveAt(int index)
    {
        if (IsAddingNew || IsEditingItem)
        {
            throw new InvalidOperationException(string.Format(Culture, TransactionFormat, nameof(RemoveAt)));
        }

        var item = GetItemAt(index);
        if (ReferenceEquals(item, NewItemPlaceholder))
        {
            throw new InvalidOperationException("The new-item placeholder cannot be removed.");
        }

        RemoveSourceItem(item);
    }

    /// <summary>Removes an item from the list.</summary>
    /// <param name="item">The item to remove.</param>
    public void Remove(object item)
    {
        var index = IndexOf(item);
        if (index < 0)
        {
            return;
        }

        RemoveAt(index);
    }

    /// <summary>Begins editing an item.</summary>
    /// <param name="item">The item to edit.</param>
    public void EditItem(object item)
    {
        if (ReferenceEquals(item, NewItemPlaceholder))
        {
            throw new ArgumentException("The new-item placeholder cannot be edited.", nameof(item));
        }

        if (ReferenceEquals(item, _currentEditItem))
        {
            return;
        }

        CommitEdit();
        if (_isAddingNew && ReferenceEquals(item, _currentAddItem))
        {
            return;
        }

        _currentEditItem = item;
        (item as IEditableObject)?.BeginEdit();
        OnEditStateChanged();
    }

    /// <summary>Commits the active edit transaction.</summary>
    public void CommitEdit()
    {
        if (_currentEditItem is null)
        {
            return;
        }

        var item = _currentEditItem;
        _currentEditItem = null;
        (item as IEditableObject)?.EndEdit();
        OnEditStateChanged();
        RefreshOrDefer();
    }

    /// <summary>Cancels the active edit transaction.</summary>
    public void CancelEdit()
    {
        if (_currentEditItem is null)
        {
            return;
        }

        if (!CanCancelEdit)
        {
            throw new InvalidOperationException("The edited item does not support cancelling edits.");
        }

        var item = (IEditableObject)_currentEditItem;
        _currentEditItem = null;
        item.CancelEdit();
        OnEditStateChanged();
        RefreshOrDefer();
    }

    /// <summary>Re-creates the view, applying the sort, custom filter and grouping.</summary>
    protected override void RefreshOverride()
    {
        ApplyListShaping();
        var entries = ReadEntries();
        var oldItems = ViewItems;
        var flat = _grouping.Build(entries, Culture, IsDataInGroupOrder);
        List<object> items = [with(capacity: flat.Count + 1)];
        foreach (var entry in flat)
        {
            items.Add(entry.Item);
        }

        var (leading, trailing) = AddPlaceholder(items);
        var preferred = CollectionViewProjectionChange.FindEquivalentOccurrence(oldItems, items, CurrentPosition);
        PublishProjection(items, preferred, new(NotifyCollectionChangedAction.Reset), true, () => _grouping.Publish(leading, trailing));
    }

    /// <summary>Handles a change to the cross-thread access mode.</summary>
    protected override void OnAllowsCrossThreadChangesChanged() => base.OnAllowsCrossThreadChangesChanged();

    /// <summary>Processes a source collection change by refreshing the view.</summary>
    /// <param name="args">The change description.</param>
    protected override void ProcessCollectionChanged(NotifyCollectionChangedEventArgs args) => base.ProcessCollectionChanged(args);

    /// <summary>Returns an enumerator over the view.</summary>
    /// <returns>The enumerator.</returns>
    protected override IEnumerator GetEnumerator() => base.GetEnumerator();

    /// <summary>Compares two items using the active sort descriptions.</summary>
    /// <param name="x">The first item.</param>
    /// <param name="y">The second item.</param>
    /// <returns>The comparison result.</returns>
    int IComparer.Compare(object x, object y)
    {
        if (_sort is null)
        {
            return 0;
        }

        foreach (var description in _sort)
        {
            var property = FindProperty(description.PropertyName);
            var result = CompareValues(property.GetValue(x), property.GetValue(y));
            if (result != 0)
            {
                return description.Direction == ListSortDirection.Ascending ? result : -result;
            }
        }

        return 0;
    }

    /// <summary>Wraps property metadata in public descriptions.</summary>
    /// <param name="descriptors">The descriptors or reflection members.</param>
    /// <returns>The item property descriptions.</returns>
    private static ReadOnlyCollection<ItemPropertyInfo> DescribeProperties(IEnumerable descriptors)
    {
        List<ItemPropertyInfo> properties = [];
        foreach (var property in descriptors)
        {
            if (property is PropertyDescriptor descriptor)
            {
                properties.Add(new(descriptor.Name, descriptor.PropertyType, descriptor));
            }
            else if (property is PropertyInfo info)
            {
                properties.Add(new(info.Name, info.PropertyType, info));
            }
        }

        return properties.AsReadOnly();
    }

    /// <summary>Compares two property values, ordering nulls first.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>The comparison result.</returns>
    private static int CompareValues(object left, object right)
    {
        if (left is null || right is null)
        {
            return (left is null ? 0 : 1) - (right is null ? 0 : 1);
        }

        return left is IComparable comparable ? comparable.CompareTo(right) : 0;
    }

    /// <summary>Sets whether live grouping is enabled.</summary>
    /// <param name="value">The new value.</param>
    private void SetLiveGrouping(bool value)
    {
        if (value == _isLiveGrouping)
        {
            return;
        }

        _isLiveGrouping = value;
        RefreshOrDefer();
        OnPropertyChanged(new(nameof(IsLiveGrouping)));
    }

    /// <summary>Gets the items of the list as occurrences.</summary>
    /// <returns>The occurrences in list order.</returns>
    private List<CollectionViewProjection.Entry> ReadEntries()
    {
        List<CollectionViewProjection.Entry> entries = [];
        AccessSourceCollection(
            () =>
            {
                foreach (var item in _list)
                {
                    entries.Add(new(entries.Count, item));
                }
            },
            false);
        return entries;
    }

    /// <summary>Adds the placeholder to the projected items.</summary>
    /// <param name="items">The projected items.</param>
    /// <returns>The special root items before and after the named groups.</returns>
    private (IReadOnlyList<object> Leading, IReadOnlyList<object> Trailing) AddPlaceholder(List<object> items)
    {
        if (_placeholderPosition == NewItemPlaceholderPosition.AtBeginning)
        {
            items.Insert(0, NewItemPlaceholder);
            return ([NewItemPlaceholder], []);
        }

        if (_placeholderPosition != NewItemPlaceholderPosition.AtEnd)
        {
            return ([], []);
        }

        items.Add(NewItemPlaceholder);
        return ([], [NewItemPlaceholder]);
    }

    /// <summary>Creates the sort collection on first use.</summary>
    /// <returns>The sort collection.</returns>
    private SortDescriptionCollection EnsureSort()
    {
        if (_sort is not null)
        {
            return _sort;
        }

        _sort = new BindingListSortDescriptions(_listView?.SupportsAdvancedSorting == true);
        ((INotifyCollectionChanged)_sort).CollectionChanged += OnSortDescriptionsChanged;
        return _sort;
    }

    /// <summary>Applies the sort descriptions and custom filter to the list.</summary>
    private void ApplyListShaping()
    {
        _ignoreListChanged = true;
        try
        {
            ApplyFilter();
            ApplySort();
        }
        finally
        {
            _ignoreListChanged = false;
        }
    }

    /// <summary>Applies the custom filter to the list view.</summary>
    private void ApplyFilter()
    {
        if (_listView is not { SupportsFiltering: true })
        {
            return;
        }

        if (string.IsNullOrEmpty(_customFilter))
        {
            if (_filterApplied)
            {
                _listView.RemoveFilter();
                _filterApplied = false;
            }

            return;
        }

        RPF.BindingListFilterRegistry.ApplyFilter(_listView, _customFilter);
        _filterApplied = true;
    }

    /// <summary>Applies the sort descriptions to the list.</summary>
    private void ApplySort()
    {
        if (!_list.SupportsSorting)
        {
            return;
        }

        if (_sort is not { Count: > 0 })
        {
            if (_sortApplied)
            {
                _list.RemoveSort();
                _sortApplied = false;
            }

            return;
        }

        if (_listView?.SupportsAdvancedSorting == true)
        {
            ListSortDescription[] descriptions = new ListSortDescription[_sort.Count];
            for (var index = 0; index < descriptions.Length; index++)
            {
                descriptions[index] = new(FindProperty(_sort[index].PropertyName), _sort[index].Direction);
            }

            _listView.ApplySort(new(descriptions));
        }
        else
        {
            _list.ApplySort(FindProperty(_sort[0].PropertyName), _sort[0].Direction);
        }

        _sortApplied = true;
    }

    /// <summary>Finds the descriptor of a property by name.</summary>
    /// <param name="name">The property name.</param>
    /// <returns>The descriptor.</returns>
    private PropertyDescriptor FindProperty(string name)
    {
        foreach (var property in GetPropertyDescriptors())
        {
            if (property is PropertyDescriptor descriptor && string.Equals(descriptor.Name, name, StringComparison.Ordinal))
            {
                return descriptor;
            }
        }

        throw new ArgumentException($"The list items have no property named '{name}'.", nameof(name));
    }

    /// <summary>Reads the property metadata of the list items.</summary>
    /// <returns>The descriptors or reflection members.</returns>
    private IEnumerable GetPropertyDescriptors()
    {
        if (_list is ITypedList typedList)
        {
            return typedList.GetItemProperties(null);
        }

        var itemType = RPF.CollectionViewTypeRegistry.ResolveGenericItemType(_list.GetType());
        if (itemType is not null)
        {
            return RPF.RuntimeTypeRegistry.GetPropertiesForType(itemType);
        }

        foreach (var item in _list)
        {
            if (item is not null)
            {
                return RPF.RuntimeTypeRegistry.GetPropertiesForInstance(item);
            }
        }

        return Array.Empty<PropertyDescriptor>();
    }

    /// <summary>Removes an item from the list.</summary>
    /// <param name="item">The item to remove.</param>
    private void RemoveSourceItem(object item)
    {
        var sourceIndex = _list.IndexOf(item);
        if (sourceIndex < 0)
        {
            return;
        }

        _ignoreListChanged = true;
        try
        {
            _list.RemoveAt(sourceIndex);
        }
        finally
        {
            _ignoreListChanged = false;
        }

        RefreshOrDefer();
    }

    /// <summary>Completes the add transaction.</summary>
    private void EndAddTransaction()
    {
        _isAddingNew = false;
        _currentAddItem = null;
        RefreshOrDefer();
        OnPropertyChanged(new(nameof(IsAddingNew)));
        OnPropertyChanged(new(nameof(CurrentAddItem)));
    }

    /// <summary>Raises change notifications for the edit transaction state.</summary>
    private void OnEditStateChanged()
    {
        OnPropertyChanged(new(nameof(IsEditingItem)));
        OnPropertyChanged(new(nameof(CurrentEditItem)));
        OnPropertyChanged(new(nameof(CanCancelEdit)));
    }

    /// <summary>Rejects a property change while an add or edit transaction is active.</summary>
    /// <param name="member">The member being changed.</param>
    private void VerifyNoTransaction(string member)
    {
        if (!_isAddingNew && _currentEditItem is null)
        {
            return;
        }

        throw new InvalidOperationException(string.Format(Culture, TransactionFormat, member));
    }

    /// <summary>Refreshes the view after grouping descriptions change.</summary>
    private void OnGroupingChanged()
    {
        VerifyNoTransaction(nameof(GroupDescriptions));
        RefreshOrDefer();
    }

    /// <summary>Refreshes the view after the sort descriptions change.</summary>
    /// <param name="sender">The sort collection.</param>
    /// <param name="e">The change description.</param>
    private void OnSortDescriptionsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        VerifyNoTransaction(nameof(SortDescriptions));
        RefreshOrDefer();
    }

    /// <summary>Refreshes the view when live grouping properties change and live grouping is on.</summary>
    /// <param name="sender">The property collection.</param>
    /// <param name="e">The change description.</param>
    private void OnLiveGroupingPropertiesChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (_isLiveGrouping != true)
        {
            return;
        }

        RefreshOrDefer();
    }

    /// <summary>Refreshes the view when the list reports a structural change.</summary>
    /// <param name="sender">The list.</param>
    /// <param name="e">The change description.</param>
    private void OnListChanged(object sender, ListChangedEventArgs e)
    {
        if (_ignoreListChanged || e.ListChangedType == ListChangedType.ItemChanged)
        {
            return;
        }

        RefreshOrDefer();
    }

    /// <summary>Limits multiple sort descriptions to lists that support advanced sorting.</summary>
    /// <param name="allowMultiple">Whether more than one description is allowed.</param>
    private sealed class BindingListSortDescriptions(bool allowMultiple) : SortDescriptionCollection
    {
        /// <summary>Inserts a description when the list supports it.</summary>
        /// <param name="index">The insertion index.</param>
        /// <param name="item">The description.</param>
        protected override void InsertItem(int index, SortDescription item)
        {
            if (!allowMultiple && Count > 0)
            {
                throw new NotSupportedException("The underlying binding list supports only one sort description.");
            }

            base.InsertItem(index, item);
        }
    }
}
#nullable restore annotations
