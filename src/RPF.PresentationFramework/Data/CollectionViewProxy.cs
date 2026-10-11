// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Data;

/// <summary>Adapts an application view to the concrete collection-view lifecycle.</summary>
#nullable disable annotations
internal sealed partial class CollectionViewProxy : CollectionView, IEditableCollectionViewAddNewItem, ICollectionViewLiveShaping, IItemProperties
{
    /// <summary>Stores the application view until observation is detached.</summary>
    private ICollectionView _view;

    /// <summary>Stores subscribers to the original current-changing event data.</summary>
    private CurrentChangingEventHandler _currentChanging;

    /// <summary>Stores subscribers to the original current-changed event data.</summary>
    private EventHandler _currentChanged;

    /// <summary>Initializes a new instance of the <see cref="CollectionViewProxy"/> class.</summary>
    /// <param name="view">The original application view.</param>
    internal CollectionViewProxy(ICollectionView view)
        : base(view.SourceCollection, false)
    {
        _view = view;
        view.CollectionChanged += OnViewChanged;
        view.CurrentChanging += OnViewCurrentChanging;
        view.CurrentChanged += OnViewCurrentChanged;
        if (view is not INotifyPropertyChanged notifications)
        {
            return;
        }

        notifications.PropertyChanged += OnViewPropertyChanged;
    }

    /// <inheritdoc/>
    public override event CurrentChangingEventHandler CurrentChanging
    {
        add => _currentChanging += value;
        remove => _currentChanging -= value;
    }

    /// <inheritdoc/>
    public override event EventHandler CurrentChanged
    {
        add => _currentChanged += value;
        remove => _currentChanged -= value;
    }

    /// <inheritdoc/>
    public override CultureInfo Culture
    {
        get => ProxiedView.Culture;
        set => ProxiedView.Culture = value;
    }

    /// <inheritdoc/>
    public override Predicate<object> Filter
    {
        get => ProxiedView.Filter;
        set => ProxiedView.Filter = value;
    }

    /// <inheritdoc/>
    public override bool CanFilter => ProxiedView.CanFilter;

    /// <inheritdoc/>
    public override SortDescriptionCollection SortDescriptions => ProxiedView.SortDescriptions;

    /// <inheritdoc/>
    public override bool CanSort => ProxiedView.CanSort;

    /// <inheritdoc/>
    public override bool CanGroup => ProxiedView.CanGroup;

    /// <inheritdoc/>
    public override ObservableCollection<GroupDescription> GroupDescriptions => ProxiedView.GroupDescriptions;

    /// <inheritdoc/>
    public override ReadOnlyObservableCollection<object> Groups => ProxiedView.Groups;

    /// <inheritdoc/>
    public override int Count
    {
        get
        {
            var count = 0;
            foreach (var item in EnumerateFilteredItems())
            {
                _ = item;
                count++;
            }

            return count;
        }
    }

    /// <inheritdoc/>
    public override bool IsEmpty => ProxiedView.IsEmpty;

    /// <inheritdoc/>
    public override object CurrentItem => ProxiedView.CurrentItem;

    /// <inheritdoc/>
    public override int CurrentPosition => ProxiedView.CurrentPosition;

    /// <inheritdoc/>
    public override bool IsCurrentAfterLast => ProxiedView.IsCurrentAfterLast;

    /// <inheritdoc/>
    public override bool IsCurrentBeforeFirst => ProxiedView.IsCurrentBeforeFirst;

    /// <summary>Gets the original application view.</summary>
    internal ICollectionView ProxiedView => _view;

    /// <inheritdoc/>
    ReadOnlyCollection<ItemPropertyInfo> IItemProperties.ItemProperties => (ProxiedView as IItemProperties)?.ItemProperties;

    /// <inheritdoc/>
    public override bool Contains(object item) => ProxiedView.Contains(item);

    /// <inheritdoc/>
    public override object GetItemAt(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        foreach (var item in EnumerateFilteredItems())
        {
            if (index == 0)
            {
                return item;
            }

            index--;
        }

        throw new ArgumentOutOfRangeException(nameof(index));
    }

    /// <inheritdoc/>
    public override int IndexOf(object item)
    {
        var index = 0;
        foreach (var candidate in EnumerateFilteredItems())
        {
            if (Equals(candidate, item))
            {
                return index;
            }

            index++;
        }

        return -1;
    }

    /// <inheritdoc/>
    public override bool PassesFilter(object item) => !ProxiedView.CanFilter || ProxiedView.Filter is not { } filter ||
        ReferenceEquals(item, NewItemPlaceholder) || ReferenceEquals(item, ((IEditableCollectionView)this).CurrentAddItem) || filter(item);

    /// <inheritdoc/>
    public override IDisposable DeferRefresh() => ProxiedView.DeferRefresh();

    /// <inheritdoc/>
    public override bool MoveCurrentTo(object item) => ProxiedView.MoveCurrentTo(item);

    /// <inheritdoc/>
    public override bool MoveCurrentToFirst() => ProxiedView.MoveCurrentToFirst();

    /// <inheritdoc/>
    public override bool MoveCurrentToLast() => ProxiedView.MoveCurrentToLast();

    /// <inheritdoc/>
    public override bool MoveCurrentToNext() => ProxiedView.MoveCurrentToNext();

    /// <inheritdoc/>
    public override bool MoveCurrentToPosition(int position) => ProxiedView.MoveCurrentToPosition(position);

    /// <inheritdoc/>
    public override bool MoveCurrentToPrevious() => ProxiedView.MoveCurrentToPrevious();

    /// <inheritdoc/>
    public override void Refresh() => ProxiedView.Refresh();

    /// <inheritdoc/>
    public override void DetachFromSourceCollection()
    {
        if (_view is { } view)
        {
            view.CollectionChanged -= OnViewChanged;
            view.CurrentChanging -= OnViewCurrentChanging;
            view.CurrentChanged -= OnViewCurrentChanged;
            if (view is INotifyPropertyChanged notifications)
            {
                notifications.PropertyChanged -= OnViewPropertyChanged;
            }

            _view = null;
        }

        base.DetachFromSourceCollection();
    }

    /// <inheritdoc/>
    protected override IEnumerator GetEnumerator() => ProxiedView.GetEnumerator();

    /// <summary>Enumerates indexed items using the proxied view's active filter.</summary>
    /// <returns>The filtered items in view order.</returns>
    private IEnumerable<object> EnumerateFilteredItems()
    {
        foreach (var item in ProxiedView)
        {
            if (PassesFilter(item))
            {
                yield return item;
            }
        }
    }

    /// <summary>Forwards collection changes with this proxy as sender.</summary>
    /// <param name="sender">The original view.</param>
    /// <param name="args">The original event data.</param>
    private void OnViewChanged(object sender, NotifyCollectionChangedEventArgs args) => OnCollectionChanged(args);

    /// <summary>Forwards cancelable currency changes with their original event data.</summary>
    /// <param name="sender">The original view.</param>
    /// <param name="args">The original event data.</param>
    private void OnViewCurrentChanging(object sender, CurrentChangingEventArgs args) => _currentChanging?.Invoke(this, args);

    /// <summary>Forwards completed currency changes with their original event data.</summary>
    /// <param name="sender">The original view.</param>
    /// <param name="args">The original event data.</param>
    private void OnViewCurrentChanged(object sender, EventArgs args) => _currentChanged?.Invoke(this, args);

    /// <summary>Forwards view property changes with this proxy as sender.</summary>
    /// <param name="sender">The original view.</param>
    /// <param name="args">The original event data.</param>
    private void OnViewPropertyChanged(object sender, PropertyChangedEventArgs args) => OnPropertyChanged(args);
}
#nullable restore annotations
