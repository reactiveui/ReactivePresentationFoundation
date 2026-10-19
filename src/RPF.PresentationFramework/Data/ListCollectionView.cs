// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Data;

/// <summary>Provides filtering, stable sorting, grouping and currency over an <see cref="IList"/>.</summary>
#nullable disable annotations
public class ListCollectionView : CollectionView, IComparer
{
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

    /// <summary>Initializes a new instance of the <see cref="ListCollectionView"/> class.</summary>
    /// <param name="list">The source list.</param>
    public ListCollectionView(IList list)
        : base(list)
    {
        ArgumentNullException.ThrowIfNull(list);
        _sourceList = list;
        _grouping = new(RefreshOrDefer);
        ((INotifyCollectionChanged)_sortDescriptions).CollectionChanged += OnSortDescriptionsChanged;
        _projection.Reset(list);
        RebuildProjection(new(NotifyCollectionChangedAction.Reset));
    }

    /// <inheritdoc/>
    public override bool CanSort => true;

    /// <inheritdoc/>
    public override bool CanGroup => true;

    /// <inheritdoc/>
    public override ObservableCollection<GroupDescription> GroupDescriptions => _grouping.Descriptions;

    /// <inheritdoc/>
    public override ReadOnlyObservableCollection<object> Groups => _grouping.Groups;

    /// <summary>Gets or sets the callback selecting a description for each parent group and level.</summary>
    [DefaultValue(null)]
    public virtual GroupDescriptionSelectorCallback GroupBySelector
    {
        get => _grouping.Selector;
        set
        {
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

    /// <summary>Gets the active comparer for derived implementations.</summary>
    protected IComparer ActiveComparer => Comparer;

    /// <summary>Gets the active filter for derived implementations.</summary>
    protected Predicate<object> ActiveFilter => Filter;

    /// <summary>Gets the projected list for derived implementations.</summary>
    protected IList InternalList => _viewItems;

    /// <summary>Gets the projected item count.</summary>
    protected int InternalCount => _viewEntries.Count;

    /// <summary>Gets whether a projected array is required.</summary>
    protected bool UsesLocalArray => Filter is not null || Comparer is not null;

    /// <inheritdoc/>
    public override bool Contains(object item) => InternalContains(item);

    /// <inheritdoc/>
    public override object GetItemAt(int index) => InternalItemAt(index);

    /// <inheritdoc/>
    public override int IndexOf(object item) => InternalIndexOf(item);

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1181", Justification = "The canonical WPF contract declares this override on ListCollectionView.")]
    public override bool MoveCurrentToPosition(int position) => base.MoveCurrentToPosition(position);

    /// <inheritdoc/>
    public override bool PassesFilter(object item) => ActiveFilter?.Invoke(item) != false;

    /// <inheritdoc/>
    internal override void PrepareProjectionNotifications()
    {
        if (!_grouping.Publish())
        {
            return;
        }

        OnPropertyChanged(new(nameof(Groups)));
    }

    /// <summary>Compares two items using the active sort.</summary>
    /// <param name="left">The left item.</param>
    /// <param name="right">The right item.</param>
    /// <returns>The ordering.</returns>
    protected int Compare(object left, object right)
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
            if (Equals(_viewEntries[index].Item, item))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Gets a projected item.</summary>
    /// <param name="index">The index.</param>
    /// <returns>The item.</returns>
    protected object InternalItemAt(int index) => _viewEntries[index].Item;

    /// <inheritdoc/>
    protected override IEnumerator GetEnumerator() => InternalGetEnumerator();

    /// <inheritdoc/>
    protected override void ProcessCollectionChanged(NotifyCollectionChangedEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);
        _projection.Apply(args, _sourceList);
        if (IsRefreshDeferred)
        {
            RefreshOrDefer();
            return;
        }

        var oldEntries = _viewEntries;
        var newEntries = CreateProjection(args.Action != NotifyCollectionChangedAction.Reset);
        NotifyCollectionChangedEventArgs change = args.Action == NotifyCollectionChangedAction.Reset
            ? new(NotifyCollectionChangedAction.Reset)
            : CollectionViewProjectionChange.Describe(oldEntries, newEntries);
        PublishEntries(oldEntries, newEntries, change);
    }

    /// <inheritdoc/>
    protected override void RefreshOverride()
    {
        _projection.Reset(_sourceList);
        RebuildProjection(new(NotifyCollectionChangedAction.Reset));
    }

    /// <inheritdoc/>
    int IComparer.Compare(object x, object y)
        => Groups is null ? Compare(x, y) : InternalIndexOf(x).CompareTo(InternalIndexOf(y));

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
            ? Culture.CompareInfo.Compare(leftText, rightText, CompareOptions.None)
            : new Comparer(Culture).Compare(left, right);
    }

    /// <summary>Creates the filtered and stably sorted occurrence projection.</summary>
    /// <param name="preserveGroupOrder">Whether surviving groups retain their established order.</param>
    /// <returns>The projected occurrences.</returns>
    private List<CollectionViewProjection.Entry> CreateProjection(bool preserveGroupOrder = false)
    {
        var projected = new List<CollectionViewProjection.Entry>();
        foreach (var entry in _projection.SourceEntries)
        {
            if (PassesFilter(entry.Item))
            {
                projected.Add(entry);
            }
        }

        if (Comparer is null)
        {
            return _grouping.Build(projected, Culture, preserveGroupOrder);
        }

        var sourcePositions = new Dictionary<long, int>(projected.Count);
        for (var index = 0; index < projected.Count; index++)
        {
            sourcePositions.Add(projected[index].Identity, index);
        }

        projected.Sort((left, right) =>
        {
            var comparison = Compare(left.Item, right.Item);
            return comparison != 0 ? comparison : sourcePositions[left.Identity].CompareTo(sourcePositions[right.Identity]);
        });
        return _grouping.Build(projected, Culture, preserveGroupOrder);
    }

    /// <summary>Rebuilds and publishes the occurrence projection.</summary>
    /// <param name="change">The proposed collection change.</param>
    private void RebuildProjection(NotifyCollectionChangedEventArgs change)
    {
        var oldEntries = _viewEntries;
        var newEntries = CreateProjection();
        PublishEntries(oldEntries, newEntries, change);
    }

    /// <summary>Publishes projected occurrences and their corresponding item list.</summary>
    /// <param name="oldEntries">The previous occurrences.</param>
    /// <param name="newEntries">The new occurrences.</param>
    /// <param name="change">The projected collection change.</param>
    private void PublishEntries(
        List<CollectionViewProjection.Entry> oldEntries,
        List<CollectionViewProjection.Entry> newEntries,
        NotifyCollectionChangedEventArgs change)
    {
        var preferred = FindCurrentOccurrence(oldEntries, newEntries);
        var newItems = CollectionViewProjectionChange.CreateItemList(newEntries);
        _viewEntries = newEntries;
        _viewItems = newItems;
        PublishProjection(newItems, preferred, change);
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
        if (_customSort is not null)
        {
            _customSort = null;
            OnPropertyChanged(new(nameof(CustomSort)));
        }

        RefreshOrDefer();
    }
}
#nullable restore annotations
