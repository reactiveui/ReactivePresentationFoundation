// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.ExceptionServices;

namespace System.Windows.Controls;

/// <summary>Maintains applied view state independently of a nullable external source.</summary>
public sealed partial class ItemCollection
{
    /// <summary>The native deferred-content access error.</summary>
    private const string DeferredViewMessage = "Cannot change or check the contents or Current position of CollectionView while Refresh is being deferred.";

    /// <summary>The native uninitialized or null-source item access error.</summary>
    private const string MissingViewMessage = "Operation is not valid while ItemCollection has no inner collection. " +
        "ItemCollection is uninitialized or binding on ItemsControl.ItemSource supplied null for collection.";

    /// <summary>Counts nested owner deferrals, including deferrals begun without an active view.</summary>
    private int _viewDeferLevel;

    /// <summary>Retains the active inner deferral while the owner defers publication.</summary>
    private IDisposable? _innerViewDefer;

    /// <summary>Remembers a view replacement whose reset is delayed by owner deferral.</summary>
    private bool _deferredSourceReset;

    /// <summary>Tracks actual publication while an inner defer token is being disposed.</summary>
    private ulong _viewPublicationVersion;

    /// <summary>Retains a weak subscription to the current view's currency and shaping publishers.</summary>
    private ViewStateSubscription? _viewStateSubscription;

    /// <summary>Gets an already-created view without creating local state.</summary>
    private ICollectionView? StoredCollectionView => _view;

    /// <summary>Gets the current projection after validating content access during deferral.</summary>
    private ICollectionView? ContentView
    {
        get
        {
            var view = ActiveCollectionView;
            VerifyViewNotDeferred(view);
            return view;
        }
    }

    /// <inheritdoc/>
    bool IList.IsReadOnly => _isUsingItemsSource;

    /// <inheritdoc/>
    bool IList.IsFixedSize => _isUsingItemsSource;

#nullable disable annotations

    /// <summary>Clears direct items and then clears the owner's local presence value.</summary>
    public void Clear()
    {
        VerifyMutable();
        if (_localStorage is not null)
        {
            ClearItems();
        }

        _owner.SetHasItemsAfterMutation(false);
    }

    /// <summary>Removes a direct item after validating applied source mode.</summary>
    /// <param name="removeItem">The item to remove.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Preserve native WPF parameter names and interface slots.")]
    public void Remove(object removeItem)
    {
        BeginLocalMutation();
        var index = Items.IndexOf(removeItem);
        if (index >= 0)
        {
            RemoveItem(index);
        }

        if (!IsEmpty)
        {
            return;
        }

        _owner.SetHasItemsAfterMutation(false);
    }

    /// <summary>Removes a direct item by position after validating applied source mode.</summary>
    /// <param name="removeIndex">The item's position.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Preserve native WPF parameter names and interface slots.")]
    public void RemoveAt(int removeIndex)
    {
        BeginLocalMutation();
        RemoveItem(removeIndex);
        if (!IsEmpty)
        {
            return;
        }

        _owner.SetHasItemsAfterMutation(false);
    }

    /// <summary>Inserts a direct item after validating applied source mode.</summary>
    /// <param name="insertIndex">The new item's position.</param>
    /// <param name="insertItem">The item to insert.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Preserve native WPF parameter names and interface slots.")]
    public void Insert(int insertIndex, object insertItem)
    {
        BeginLocalMutation();
        InsertItem(insertIndex, insertItem);
        _owner.SetHasItemsAfterMutation(true);
    }

    /// <inheritdoc/>
    public override int IndexOf(object item)
    {
        var view = ContentView;
        if (view is null)
        {
            return -1;
        }

        if (view is Data.CollectionView collectionView)
        {
            return collectionView.IndexOf(item);
        }

        var index = 0;
        foreach (var candidate in view)
        {
            if (Equals(candidate, item))
            {
                return index;
            }

            index++;
        }

        return -1;
    }

#nullable restore annotations

    /// <summary>Reads current projected cardinality while preserving committed local callback membership.</summary>
    /// <returns>The current projected count.</returns>
    private int GetProjectedCount()
    {
        VerifyViewNotDeferred(StoredCollectionView);
        if (_publishingLocalChange)
        {
            return Items.Count;
        }

        if (_view is Data.CollectionView view)
        {
            return view.Count;
        }

        return _isUsingItemsSource && _view is null ? 0 : Items.Count;
    }

    /// <summary>Reads a projected slot without reviving a local view for an applied null source.</summary>
    /// <param name="index">The requested slot.</param>
    /// <returns>The projected item.</returns>
    private object? GetProjectedItem(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        if (_viewDeferLevel > 0)
        {
            throw new InvalidOperationException(DeferredViewMessage);
        }

        if (_publishingLocalChange)
        {
            return Items[index];
        }

        var view = ContentView ?? throw new InvalidOperationException(MissingViewMessage);

        return view is Data.CollectionView collectionView ? collectionView.GetItemAt(index) : Items[index];
    }

    /// <summary>Rejects content access only when an actual view is deferred.</summary>
    /// <param name="view">The current view, which can be absent.</param>
    private void VerifyViewNotDeferred(ICollectionView? view)
    {
        if (_viewDeferLevel == 0 || view is null)
        {
            return;
        }

        throw new InvalidOperationException(DeferredViewMessage);
    }

    /// <summary>Starts an owner deferral without creating an artificial view for a null source.</summary>
    /// <returns>The independently disposable owner token.</returns>
    private ViewDeferToken BeginViewDefer()
    {
        if (_viewDeferLevel == 0)
        {
            _innerViewDefer = StoredCollectionView?.DeferRefresh();
        }

        _viewDeferLevel++;
        return new(this);
    }

    /// <summary>Ends an owner deferral and emits a pending replacement reset once.</summary>
    private void EndViewDefer()
    {
        _viewDeferLevel--;
        if (_viewDeferLevel != 0)
        {
            return;
        }

        var inner = _innerViewDefer;
        _innerViewDefer = null;
        inner?.Dispose();

        if (!_deferredSourceReset && StoredCollectionView is not null)
        {
            return;
        }

        _deferredSourceReset = false;
        if (_isUsingItemsSource)
        {
            RefreshSource();
            return;
        }

        PublishEmptyViewReset();
    }

    /// <summary>Disconnects old publishers before completing their deferred work.</summary>
    private void DetachViewState()
    {
        _viewStateSubscription?.Detach();
        _viewStateSubscription = null;
        CloseExistingTransactions();
        var inner = _innerViewDefer;
        _innerViewDefer = null;

        // Native replacement releases this token only inside an owner defer cycle.
        // Outside that cycle, a shaping failure leaves the rejected shared view deferred.
        if (_viewDeferLevel == 0)
        {
            return;
        }

        inner?.Dispose();
    }

    /// <summary>Applies retained shaping before publishing a replacement external view.</summary>
    private void ActivateSourceView()
    {
        var inner = _view?.DeferRefresh();
        _innerViewDefer = inner;
        ApplyShaping(_view);
        if (_view is { } view)
        {
            _sourceSubscription = new(this, view);
            _viewStateSubscription = new(this, view);
        }

        var published = _viewPublicationVersion;
        if (_viewDeferLevel > 0)
        {
            _innerViewDefer = inner;
            _deferredSourceReset = true;
            return;
        }

        inner?.Dispose();
        _innerViewDefer = null;
        if (published != _viewPublicationVersion)
        {
            return;
        }

        RefreshSource();
    }

    /// <summary>Restores a retained local view after external snapshot storage has been cleared.</summary>
    private void ActivateLocalView()
    {
        _view = _localEditableView;
        AttachLocalViewState();
        PublishEmptyViewReset();
    }

    /// <summary>Attaches only actual local view state and preserves an owner deferral.</summary>
    private void AttachLocalViewState()
    {
        if (_isUsingItemsSource || _localEditableView is not { } view)
        {
            return;
        }

        var inner = view.DeferRefresh();
        _innerViewDefer = inner;
        ApplyShaping(view);
        _viewStateSubscription = new(this, view);
        if (_viewDeferLevel > 0)
        {
            _innerViewDefer = inner;
        }
        else
        {
            inner.Dispose();
            _innerViewDefer = null;
        }
    }

    /// <summary>Publishes an absent or restored view reset using current projection semantics.</summary>
    private void PublishEmptyViewReset()
    {
        if (_viewDeferLevel > 0)
        {
            _deferredSourceReset = true;
            return;
        }

        _deferredSourceReset = false;
        ExceptionDispatchInfo? failure = null;
        PublishSourceView(new(NotifyCollectionChangedAction.Reset), ref failure);
        failure?.Throw();
    }

    /// <summary>Ends a nested owner deferral at most once.</summary>
    /// <param name="owner">The collection that owns the deferral.</param>
    private sealed class ViewDeferToken(ItemCollection owner) : IDisposable
    {
        /// <summary>Retains the owner until token disposal.</summary>
        private ItemCollection? _owner = owner;

        /// <inheritdoc/>
        public void Dispose() => Interlocked.Exchange(ref _owner, null)?.EndViewDefer();
    }

    /// <summary>Relays currency and descriptor changes without letting external views root their item owner.</summary>
    private sealed class ViewStateSubscription
    {
        /// <summary>Retains the item owner weakly.</summary>
        private readonly WeakReference<ItemCollection> _owner;

        /// <summary>Retains the publisher weakly for explicit detachment.</summary>
        private readonly WeakReference<ICollectionView> _view;

        /// <summary>Initializes a new instance of the <see cref="ViewStateSubscription"/> class.</summary>
        /// <param name="owner">The item owner.</param>
        /// <param name="view">The active view.</param>
        internal ViewStateSubscription(ItemCollection owner, ICollectionView view)
        {
            _owner = new(owner);
            _view = new(view);
            view.CurrentChanged += CurrentChanged;
            view.CurrentChanging += CurrentChanging;
            if (view is INotifyPropertyChanged properties)
            {
                properties.PropertyChanged += ViewPropertyChanged;
            }

            SubscribeLive(view, true);
            if (view.SortDescriptions is INotifyCollectionChanged sorting)
            {
                sorting.CollectionChanged += SortChanged;
            }

            if (view.GroupDescriptions is not { } groups)
            {
                return;
            }

            groups.CollectionChanged += GroupChanged;
        }

        /// <summary>Withdraws all retained publisher hooks.</summary>
        internal void Detach()
        {
            if (!_view.TryGetTarget(out var view))
            {
                return;
            }

            view.CurrentChanged -= CurrentChanged;
            view.CurrentChanging -= CurrentChanging;
            if (view is INotifyPropertyChanged properties)
            {
                properties.PropertyChanged -= ViewPropertyChanged;
            }

            SubscribeLive(view, false);
            if (view.SortDescriptions is INotifyCollectionChanged sorting)
            {
                sorting.CollectionChanged -= SortChanged;
            }

            if (view.GroupDescriptions is not { } groups)
            {
                return;
            }

            groups.CollectionChanged -= GroupChanged;
        }

        /// <summary>Attaches or withdraws the three actual live-property-list publishers.</summary>
        /// <param name="view">The current publisher.</param>
        /// <param name="subscribe">Whether to attach the handlers.</param>
        private void SubscribeLive(ICollectionView view, bool subscribe)
        {
            if (view is not ICollectionViewLiveShaping live)
            {
                return;
            }

            if (subscribe)
            {
                live.LiveSortingProperties.CollectionChanged += LiveSortChanged;
                live.LiveFilteringProperties.CollectionChanged += LiveFilterChanged;
                live.LiveGroupingProperties.CollectionChanged += LiveGroupChanged;
            }
            else
            {
                live.LiveSortingProperties.CollectionChanged -= LiveSortChanged;
                live.LiveFilteringProperties.CollectionChanged -= LiveFilterChanged;
                live.LiveGroupingProperties.CollectionChanged -= LiveGroupChanged;
            }
        }

        /// <summary>Forwards actual view property changes through the canonical owner event.</summary>
        /// <param name="sender">The actual publisher.</param>
        /// <param name="args">The changed property.</param>
        private void ViewPropertyChanged(object? sender, PropertyChangedEventArgs args)
        {
            if (_owner.TryGetTarget(out var owner))
            {
                owner.OnPropertyChanged(args);
            }
            else
            {
                Detach();
            }
        }

        /// <summary>Publishes a current-item transition through the stable item owner.</summary>
        /// <param name="sender">The view publisher.</param>
        /// <param name="args">The transition arguments.</param>
        private void CurrentChanged(object? sender, EventArgs args)
        {
            if (_owner.TryGetTarget(out var owner))
            {
                owner.OnCurrentChanged();
            }
            else
            {
                Detach();
            }
        }

        /// <summary>Publishes a cancellable current-item transition through the stable item owner.</summary>
        /// <param name="sender">The view publisher.</param>
        /// <param name="args">The transition arguments.</param>
        private void CurrentChanging(object? sender, CurrentChangingEventArgs args)
        {
            if (_owner.TryGetTarget(out var owner))
            {
                owner.OnCurrentChanging(args);
            }
            else
            {
                Detach();
            }
        }

        /// <summary>Mirrors an external sorting change into retained owner descriptors.</summary>
        /// <param name="sender">The descriptor publisher.</param>
        /// <param name="args">The accepted change.</param>
        private void SortChanged(object? sender, NotifyCollectionChangedEventArgs args)
        {
            if (_owner.TryGetTarget(out var owner) && _view.TryGetTarget(out var view))
            {
                owner.CopyViewSortDescriptions(view);
            }
            else
            {
                Detach();
            }
        }

        /// <summary>Mirrors an external grouping change into retained owner descriptors.</summary>
        /// <param name="sender">The descriptor publisher.</param>
        /// <param name="args">The accepted change.</param>
        private void GroupChanged(object? sender, NotifyCollectionChangedEventArgs args)
        {
            if (_owner.TryGetTarget(out var owner) && _view.TryGetTarget(out var view))
            {
                owner.CopyViewGroupDescriptions(view);
            }
            else
            {
                Detach();
            }
        }

        /// <summary>Mirrors an actual live-sorting property-list change.</summary>
        /// <param name="sender">The list publisher.</param>
        /// <param name="args">The list change.</param>
        private void LiveSortChanged(object? sender, NotifyCollectionChangedEventArgs args) => LiveChanged(LiveKind.Sorting);

        /// <summary>Mirrors an actual live-filtering property-list change.</summary>
        /// <param name="sender">The list publisher.</param>
        /// <param name="args">The list change.</param>
        private void LiveFilterChanged(object? sender, NotifyCollectionChangedEventArgs args) => LiveChanged(LiveKind.Filtering);

        /// <summary>Mirrors an actual live-grouping property-list change.</summary>
        /// <param name="sender">The list publisher.</param>
        /// <param name="args">The list change.</param>
        private void LiveGroupChanged(object? sender, NotifyCollectionChangedEventArgs args) => LiveChanged(LiveKind.Grouping);

        /// <summary>Adopts the changed property-list direction for the actual view.</summary>
        /// <param name="kind">The changed live channel.</param>
        private void LiveChanged(LiveKind kind)
        {
            if (_owner.TryGetTarget(out var owner) && _view.TryGetTarget(out var view))
            {
                owner.CopyViewLiveProperties(view, kind);
            }
            else
            {
                Detach();
            }
        }
    }
}
