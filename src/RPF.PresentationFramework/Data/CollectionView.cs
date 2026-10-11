// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.ExceptionServices;
using System.Windows.Threading;

namespace System.Windows.Data;

/// <summary>Provides a WPF-compatible view over an enumerable collection.</summary>
/// <remarks>
/// Source access uses the synchronization registry captured on the owning thread.
/// Registered cross-thread notifications are queued for the owning dispatcher.
/// </remarks>
#nullable disable annotations
public partial class CollectionView : DispatcherObject, ICollectionView, INotifyPropertyChanged
{
    /// <summary>Limits refresh passes used to settle callback-driven projection invalidations.</summary>
    private const int MaximumReentrantRefreshPasses = 32;

    /// <summary>Shared arguments for the non-cancelable current-changing notification.</summary>
    private static readonly CurrentChangingEventArgs NonCancelableCurrentChangingEventArgs = new(false);

    /// <summary>Controls source processing for adapters that forward another view.</summary>
    private readonly bool _shouldProcessCollectionChanged;

    /// <summary>Stores whether the source supports collection change notifications.</summary>
    private readonly bool _isDynamic;

    /// <summary>Stores the enumerable projected by this view.</summary>
    private IEnumerable _sourceCollection;

    /// <summary>Stores the current filtered projection.</summary>
    private List<object> _items = [];

    /// <summary>Stores the active filter predicate.</summary>
    private Predicate<object> _filter;

    /// <summary>Stores the current item.</summary>
    private object _currentItem;

    /// <summary>Stores the current position.</summary>
    private int _currentPosition = -1;

    /// <summary>Retains native before-first state while a noncancelable change invalidates numeric currency.</summary>
    private bool _isCurrentBeforeFirst = true;

    /// <summary>Retains native after-last state independently of transient hierarchy counts.</summary>
    private bool _isCurrentAfterLast = true;

    /// <summary>Stores the nested refresh deferral depth.</summary>
    private int _deferLevel;

    /// <summary>Stores whether a deferred refresh is pending.</summary>
    private bool _needsRefresh;

    /// <summary>Retains the native initial refresh request independently of ordinary source delta publication.</summary>
    private bool _initialRefreshPending = true;

    /// <summary>Serializes refreshes requested from projection publication callbacks.</summary>
    private bool _isPublishingProjection;

    /// <summary>Allows native source publication while refresh searches for its old current item.</summary>
    private bool _isResolvingRefreshCurrency;

    /// <summary>Ensures one publication owns the bounded re-entrant refresh drain.</summary>
    private bool _isDrainingProjectionRefreshes;

    /// <summary>Prevents currency changes while current-changed handlers are running.</summary>
    private bool _isRaisingCurrentChanged;

    /// <summary>Stores whether source observation has been detached.</summary>
    private volatile bool _detached;

    /// <summary>Initializes a new instance of the <see cref="CollectionView"/> class.</summary>
    /// <param name="collection">The underlying collection.</param>
    public CollectionView(IEnumerable collection)
        : this(collection, true)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CollectionView"/> class with optional source processing.</summary>
    /// <param name="collection">The underlying collection.</param>
    /// <param name="shouldProcessCollectionChanged">Whether this view projects and processes the source.</param>
    internal CollectionView(IEnumerable collection, bool shouldProcessCollectionChanged)
    {
        ArgumentNullException.ThrowIfNull(collection);
        _sourceCollection = collection;
        _isDynamic = collection is INotifyCollectionChanged;
        _synchronizationRegistry = CollectionSynchronizationRegistry.Current;
        _allowsCrossThreadChanges = _synchronizationRegistry.GetSynchronizationInfo(collection).IsSynchronized;
        _shouldProcessCollectionChanged = shouldProcessCollectionChanged;
        if (shouldProcessCollectionChanged)
        {
            if (TryBuildProjection(out var initialItems))
            {
                _items = initialItems;
            }

            SetInitialCurrency();
        }
        else
        {
            InitializeProxyCurrency();
        }

        if (collection is not INotifyCollectionChanged notifications)
        {
            return;
        }

        notifications.CollectionChanged += OnCollectionChanged;
    }

    /// <summary>Occurs after the current item changes.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1070", Justification = "The canonical WPF contract requires a virtual CurrentChanged event.")]
    public virtual event EventHandler CurrentChanged;

    /// <summary>Occurs before the current item changes.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1070", Justification = "The canonical WPF contract requires a virtual CurrentChanging event.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1159", Justification = "The canonical WPF contract requires CurrentChangingEventHandler.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2304", Justification = "The canonical WPF contract requires CurrentChangingEventHandler.")]
    public virtual event CurrentChangingEventHandler CurrentChanging;

    /// <summary>Occurs when the projected collection changes.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1070", Justification = "The canonical WPF contract exposes this event to derived views.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1159", Justification = "The canonical WPF contract requires NotifyCollectionChangedEventHandler.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2304", Justification = "The canonical WPF contract requires NotifyCollectionChangedEventHandler.")]
    protected virtual event NotifyCollectionChangedEventHandler CollectionChanged;

    /// <summary>Occurs when a public view property changes.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1070", Justification = "The canonical WPF contract exposes this event to derived views.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1159", Justification = "The canonical WPF contract requires PropertyChangedEventHandler.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2304", Justification = "The canonical WPF contract requires PropertyChangedEventHandler.")]
    protected virtual event PropertyChangedEventHandler PropertyChanged;

    /// <inheritdoc/>
    event NotifyCollectionChangedEventHandler INotifyCollectionChanged.CollectionChanged
    {
        add => CollectionChanged += value;
        remove => CollectionChanged -= value;
    }

    /// <inheritdoc/>
    event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
    {
        add => PropertyChanged += value;
        remove => PropertyChanged -= value;
    }

    /// <summary>Gets the sentinel used by editable views to represent a new-item insertion position.</summary>
    public static object NewItemPlaceholder { get; } = new PlaceholderToken();

    /// <summary>Gets or sets the culture used for comparisons.</summary>
    [TypeConverter(typeof(CultureInfoIetfLanguageTagConverter))]
    public virtual CultureInfo Culture
    {
        get => field;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (ReferenceEquals(field, value))
            {
                return;
            }

            field = value;
            OnPropertyChanged(new(nameof(Culture)));
        }
    }

    /// <summary>Gets the underlying source collection.</summary>
    public virtual IEnumerable SourceCollection => _sourceCollection;

    /// <summary>Gets or sets the predicate used to include items.</summary>
    public virtual Predicate<object> Filter
    {
        get => _filter;
        set
        {
            if (ReferenceEquals(_filter, value))
            {
                return;
            }

            _filter = value;
            OnPropertyChanged(new(nameof(Filter)));
            RefreshOrDefer();
        }
    }

    /// <summary>Gets whether filtering is supported.</summary>
    public virtual bool CanFilter => true;

    /// <summary>Gets the immutable empty sort-description collection.</summary>
    public virtual SortDescriptionCollection SortDescriptions => SortDescriptionCollection.Empty;

    /// <summary>Gets whether declarative sorting is supported.</summary>
    public virtual bool CanSort => false;

    /// <summary>Gets whether grouping is supported.</summary>
    public virtual bool CanGroup => false;

    /// <summary>Gets the unsupported grouping descriptions, which are absent for this view.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "SST2306", Justification = "The canonical WPF contract returns null when grouping is unsupported.")]
    public virtual ObservableCollection<GroupDescription> GroupDescriptions => null;

    /// <summary>Gets the unsupported top-level groups, which are absent for this view.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "SST2306", Justification = "The canonical WPF contract returns null when grouping is unsupported.")]
    public virtual ReadOnlyObservableCollection<object> Groups => null;

    /// <summary>Gets the comparer used by the view, or null when source order is retained.</summary>
    public virtual IComparer Comparer => null;

    /// <summary>Gets the number of projected items.</summary>
    public virtual int Count
    {
        get
        {
            VerifyRefreshNotDeferred();
            return _items.Count;
        }
    }

    /// <summary>Gets whether the view contains no items.</summary>
    public virtual bool IsEmpty => _items.Count == 0;

    /// <summary>Gets whether this view has any event subscribers.</summary>
    public virtual bool IsInUse => CollectionChanged is not null || PropertyChanged is not null || CurrentChanged is not null || CurrentChanging is not null;

    /// <summary>Gets the current item.</summary>
    public virtual object CurrentItem => _currentItem;

    /// <summary>Gets the current position.</summary>
    public virtual int CurrentPosition => _currentPosition;

    /// <summary>Gets whether currency is beyond the end of the view.</summary>
    public virtual bool IsCurrentAfterLast => _isCurrentAfterLast;

    /// <summary>Gets whether currency is before the beginning of the view.</summary>
    public virtual bool IsCurrentBeforeFirst => _isCurrentBeforeFirst;

    /// <summary>Gets whether the view requires a refresh.</summary>
    public virtual bool NeedsRefresh => _initialRefreshPending || _needsRefresh;

    /// <summary>Gets whether the current item agrees with the current position.</summary>
    protected bool IsCurrentInSync
    {
        get
        {
            VerifyRefreshNotDeferred();
            return CurrentPosition >= 0 && CurrentPosition < Count
                ? ReferenceEquals(GetItemAt(CurrentPosition), CurrentItem)
                : CurrentItem is null;
        }
    }

    /// <summary>Gets whether the source supports collection change notifications.</summary>
    protected bool IsDynamic => _isDynamic;

    /// <summary>Gets whether a refresh is currently deferred.</summary>
    protected bool IsRefreshDeferred => _deferLevel != 0 || _isPublishingProjection;

    /// <summary>Gets whether a publication callback is active without an explicit refresh deferral.</summary>
    private protected bool IsPublishingWithoutRefreshDeferral => _isPublishingProjection && _deferLevel == 0;

    /// <summary>Gets whether native refresh currency lookup is executing application equality.</summary>
    private protected bool IsResolvingRefreshCurrency => _isResolvingRefreshCurrency;

    /// <summary>Gets the current immutable projection for derived view implementations.</summary>
    private protected IReadOnlyList<object> ViewItems => _items;

    /// <summary>Determines whether the projected view contains <paramref name="item"/>.</summary>
    /// <param name="item">The item to locate.</param>
    /// <returns>Whether an equal item exists.</returns>
    public virtual bool Contains(object item) => IndexOf(item) >= 0;

    /// <summary>Gets the projected item at <paramref name="index"/>.</summary>
    /// <param name="index">The zero-based projected index.</param>
    /// <returns>The item at the index.</returns>
    public virtual object GetItemAt(int index) => _items[index];

    /// <summary>Gets the first projected index of <paramref name="item"/>.</summary>
    /// <param name="item">The item to locate.</param>
    /// <returns>The index or -1.</returns>
    public virtual int IndexOf(object item) => _items.IndexOf(item);

    /// <summary>Determines whether an item passes the active filter.</summary>
    /// <param name="item">The item to test.</param>
    /// <returns>Whether the item belongs in the view.</returns>
    public virtual bool PassesFilter(object item) => _filter?.Invoke(item) != false;

    /// <summary>Enters a nested cycle that coalesces refreshes.</summary>
    /// <returns>A token that ends the cycle.</returns>
    public virtual IDisposable DeferRefresh()
    {
        if (this is IEditableCollectionView { IsAddingNew: true } or IEditableCollectionView { IsEditingItem: true })
        {
            throw new InvalidOperationException("DeferRefresh is not allowed during an AddNew or EditItem transaction.");
        }

        VerifyAccess();
        _deferLevel++;
        return new DeferToken(this);
    }

    /// <summary>Moves currency to an equal item.</summary>
    /// <param name="item">The requested item.</param>
    /// <returns>Whether currency is on a projected item.</returns>
    public virtual bool MoveCurrentTo(object item) => MoveCurrentToPosition(IndexOf(item));

    /// <summary>Moves currency to the first item.</summary>
    /// <returns>Whether currency is on an item.</returns>
    public virtual bool MoveCurrentToFirst() => MoveCurrentToPosition(0);

    /// <summary>Moves currency to the last item.</summary>
    /// <returns>Whether currency is on an item.</returns>
    public virtual bool MoveCurrentToLast() => MoveCurrentToPosition(Count - 1);

    /// <summary>Moves currency to the next position.</summary>
    /// <returns>Whether currency is on an item.</returns>
    public virtual bool MoveCurrentToNext() => MoveCurrentToPosition(CurrentPosition + 1);

    /// <summary>Moves currency to the supplied position.</summary>
    /// <param name="position">A value from -1 through <see cref="Count"/>.</param>
    /// <returns>Whether currency is on an item.</returns>
    public virtual bool MoveCurrentToPosition(int position)
    {
        VerifyAccess();
        VerifyRefreshNotDeferred();
        if (position < -1 || position > Count)
        {
            throw new ArgumentOutOfRangeException(nameof(position));
        }

        if (position == _currentPosition)
        {
            return position >= 0 && position < Count;
        }

        if (!OKToChangeCurrent())
        {
            return _currentPosition >= 0 && _currentPosition < Count;
        }

        var oldBefore = IsCurrentBeforeFirst;
        var oldAfter = IsCurrentAfterLast;
        var oldItem = _currentItem;
        SetCurrent(position >= 0 && position < Count ? _items[position] : null, position, Count);
        PublishCurrencyProperties(oldItem, oldBefore, oldAfter);
        OnCurrentChanged();
        return position >= 0 && position < Count;
    }

    /// <summary>Moves currency to the previous position.</summary>
    /// <returns>Whether currency is on an item.</returns>
    public virtual bool MoveCurrentToPrevious() => MoveCurrentToPosition(CurrentPosition - 1);

    /// <summary>Immediately recreates the projection.</summary>
    public virtual void Refresh()
    {
        if (this is IEditableCollectionView { IsAddingNew: true } or IEditableCollectionView { IsEditingItem: true })
        {
            throw new InvalidOperationException("Refresh is not allowed during an AddNew or EditItem transaction.");
        }

        VerifyAccess();
        VerifyRefreshNotDeferred();
        RefreshOverride();
    }

    /// <summary>Stops observing the source collection.</summary>
    public virtual void DetachFromSourceCollection()
    {
        if (_detached)
        {
            return;
        }

        _detached = true;
        try
        {
            if (_sourceCollection is INotifyCollectionChanged notifications)
            {
                notifications.CollectionChanged -= OnCollectionChanged;
            }

            _sourceCollection = null;
        }
        finally
        {
            OnSourceDetached();
        }
    }

    /// <summary>Retires additional composed source subscriptions after detachment.</summary>
    internal virtual void OnSourceDetached()
    {
    }

    /// <summary>Installs a prepared internal projection without publishing collection or currency events.</summary>
    /// <param name="items">The new projected membership.</param>
    internal void SetProjectionSilently(IReadOnlyList<object> items) => _items = [.. items];

    /// <summary>Updates composed view state before projection notifications are raised.</summary>
    internal virtual void PrepareProjectionNotifications()
    {
    }

    /// <summary>Returns an enumerator over the projected items.</summary>
    /// <returns>The projected enumerator.</returns>
    protected virtual IEnumerator GetEnumerator() => _items.GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Raises a cancelable current-changing event.</summary>
    /// <returns>Whether the change was accepted.</returns>
    protected bool OKToChangeCurrent()
    {
        var args = new CurrentChangingEventArgs();
        OnCurrentChanging(args);
        return !args.Cancel;
    }

    /// <summary>Raises a non-cancelable current-changing event.</summary>
    protected void OnCurrentChanging()
    {
        _currentPosition = -1;
        OnCurrentChanging(NonCancelableCurrentChangingEventArgs);
    }

    /// <summary>Raises a current-changing event.</summary>
    /// <param name="args">The event data.</param>
    protected virtual void OnCurrentChanging(CurrentChangingEventArgs args)
    {
        if (_isRaisingCurrentChanged)
        {
            if (args.IsCancelable)
            {
                args.Cancel = true;
            }

            return;
        }

        CurrentChanging?.Invoke(this, args);
    }

    /// <summary>Raises the current-changed event.</summary>
    protected virtual void OnCurrentChanged()
    {
        if (_isRaisingCurrentChanged)
        {
            return;
        }

        _isRaisingCurrentChanged = true;
        try
        {
            CurrentChanged?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            _isRaisingCurrentChanged = false;
        }
    }

    /// <summary>Raises a collection-changed event.</summary>
    /// <param name="args">The change.</param>
    protected virtual void OnCollectionChanged(NotifyCollectionChangedEventArgs args) => CollectionChanged?.Invoke(this, args);

    /// <summary>Processes a source collection mutation.</summary>
    /// <param name="args">The source change.</param>
    protected virtual void ProcessCollectionChanged(NotifyCollectionChangedEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);
        RefreshOrDefer();
    }

    /// <summary>Raises a property-changed event.</summary>
    /// <param name="e">The property change.</param>
    protected virtual void OnPropertyChanged(PropertyChangedEventArgs e) => PropertyChanged?.Invoke(this, e);

    /// <summary>Refreshes immediately or marks the view dirty during a defer cycle.</summary>
    protected void RefreshOrDefer()
    {
        if (IsRefreshDeferred)
        {
            _needsRefresh = true;
            return;
        }

        RefreshOverride();
    }

    /// <summary>Rebuilds the filtered projection.</summary>
    protected virtual void RefreshOverride()
    {
        var oldItems = _items;
        if (!TryBuildProjection(out var newItems))
        {
            return;
        }

        var preferred = CollectionViewProjectionChange.FindEquivalentOccurrence(oldItems, newItems, CurrentPosition);
        PublishProjection(newItems, preferred, new(NotifyCollectionChangedAction.Reset), true);
    }

    /// <summary>Updates the current item and position without raising events.</summary>
    /// <param name="newItem">The new current item.</param>
    /// <param name="newPosition">The new current position.</param>
    protected void SetCurrent(object newItem, int newPosition) => SetCurrent(newItem, newPosition, Count);

    /// <summary>Updates the current item and position without raising events.</summary>
    /// <param name="newItem">The new current item.</param>
    /// <param name="newPosition">The new current position.</param>
    /// <param name="count">The count used to interpret sentinel positions.</param>
    protected void SetCurrent(object newItem, int newPosition, int count)
    {
        _currentItem = newItem;
        _currentPosition = newItem is null && count == 0 ? -1 : newPosition;
        _isCurrentBeforeFirst = count == 0 || _currentPosition < 0;
        _isCurrentAfterLast = count == 0 || _currentPosition >= count;
    }

    /// <summary>Runs a native synchronous refresh frame without deferring its source or nested refresh callbacks.</summary>
    /// <param name="refresh">The scoped refresh frame.</param>
    private protected void RunSynchronousRefresh(Action refresh)
    {
        var publishing = _isPublishingProjection;
        _isPublishingProjection = false;
        try
        {
            refresh();
            _needsRefresh = false;
            _initialRefreshPending = false;
        }
        finally
        {
            _isPublishingProjection = publishing;
        }
    }

    /// <summary>Publishes a rebuilt projection and updates currency atomically.</summary>
    /// <param name="newItems">The new ordered items.</param>
    /// <param name="preferredCurrentPosition">The surviving occurrence, or -1.</param>
    /// <param name="change">The projected collection change, or null when unchanged.</param>
    /// <param name="refreshCurrency">Whether this is a refresh that always publishes a currency cycle.</param>
    /// <param name="installDerivedState">Installs derived projection state once publication is accepted.</param>
    /// <param name="preserveCurrency">Whether a pending transaction retains its current item and position.</param>
    /// <param name="resolveRefreshCurrency">Resolves refresh currency after installing the rebuilt list.</param>
    private protected void PublishProjection(
        IReadOnlyList<object> newItems,
        int preferredCurrentPosition,
        NotifyCollectionChangedEventArgs change,
        bool refreshCurrency = false,
        Action installDerivedState = null,
        bool preserveCurrency = false,
        Func<int> resolveRefreshCurrency = null)
    {
        ArgumentNullException.ThrowIfNull(newItems);
        if (_isPublishingProjection)
        {
            _needsRefresh = true;
            return;
        }

        var ownsRefreshDrain = !_isDrainingProjectionRefreshes;
        _isDrainingProjectionRefreshes = true;
        ExceptionDispatchInfo failure = null;
        try
        {
            _isPublishingProjection = true;
            try
            {
                PublishAcceptedProjection(newItems, preferredCurrentPosition, change, refreshCurrency, installDerivedState, preserveCurrency, resolveRefreshCurrency);
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
            finally
            {
                _isPublishingProjection = false;
            }

            if (ownsRefreshDrain)
            {
                DrainProjectionRefreshes(ref failure);
            }
        }
        finally
        {
            if (ownsRefreshDrain)
            {
                _isDrainingProjectionRefreshes = false;
            }
        }

        failure?.Throw();
    }

    /// <summary>Drains deferred refreshes and preserves the first publication failure.</summary>
    /// <param name="failure">The first failure captured by the publication.</param>
    private void DrainProjectionRefreshes(ref ExceptionDispatchInfo failure)
    {
        for (var pass = 0; _needsRefresh && pass < MaximumReentrantRefreshPasses; pass++)
        {
            _needsRefresh = false;
            try
            {
                RefreshOverride();
            }
            catch (Exception exception)
            {
                failure ??= ExceptionDispatchInfo.Capture(exception);
            }
        }

        if (!_needsRefresh || failure is not null)
        {
            return;
        }

        failure = ExceptionDispatchInfo.Capture(
            new InvalidOperationException("Collection view refresh callbacks contain an unstable feedback cycle."));
    }

    /// <summary>Installs derived state and publishes an accepted projection.</summary>
    /// <param name="newItems">The new ordered items.</param>
    /// <param name="preferredCurrentPosition">The surviving occurrence, or -1.</param>
    /// <param name="change">The projected collection change, or null.</param>
    /// <param name="refreshCurrency">Whether refresh requires currency events.</param>
    /// <param name="installDerivedState">Installs the derived projection, when present.</param>
    /// <param name="preserveCurrency">Whether a pending transaction retains its currency.</param>
    /// <param name="resolveRefreshCurrency">Resolves refresh currency after installing the rebuilt list.</param>
    private void PublishAcceptedProjection(
        IReadOnlyList<object> newItems,
        int preferredCurrentPosition,
        NotifyCollectionChangedEventArgs change,
        bool refreshCurrency,
        Action installDerivedState,
        bool preserveCurrency,
        Func<int> resolveRefreshCurrency)
    {
        var delayedInstallation = refreshCurrency && resolveRefreshCurrency is not null;
        if (!delayedInstallation)
        {
            installDerivedState?.Invoke();
        }

        PublishProjectionCore(
            newItems,
            preferredCurrentPosition,
            change,
            refreshCurrency,
            preserveCurrency,
            resolveRefreshCurrency,
            delayedInstallation ? installDerivedState : null);
    }

    /// <summary>Publishes one projection while nested refresh requests are queued.</summary>
    /// <param name="newItems">The new ordered items.</param>
    /// <param name="preferredCurrentPosition">The surviving occurrence, or -1.</param>
    /// <param name="change">The projected collection change, or null when unchanged.</param>
    /// <param name="refreshCurrency">Whether refresh requires currency events even for an unchanged item.</param>
    /// <param name="preserveCurrency">Whether a pending transaction retains its currency.</param>
    /// <param name="resolveRefreshCurrency">Resolves refresh currency after installing the rebuilt list.</param>
    /// <param name="installRefreshState">Installs derived refresh state after CurrentChanging.</param>
    private void PublishProjectionCore(
        IReadOnlyList<object> newItems,
        int preferredCurrentPosition,
        NotifyCollectionChangedEventArgs change,
        bool refreshCurrency,
        bool preserveCurrency,
        Func<int> resolveRefreshCurrency,
        Action installRefreshState)
    {
        var oldCount = Count;
        var oldEmpty = IsEmpty;
        var oldItem = CurrentItem;
        var oldPosition = CurrentPosition;
        var oldBefore = IsCurrentBeforeFirst;
        var oldAfter = IsCurrentAfterLast;
        _needsRefresh = false;
        var refresh = PrepareRefreshCurrency(newItems, preferredCurrentPosition, refreshCurrency, resolveRefreshCurrency, installRefreshState);
        preferredCurrentPosition = refresh.PreferredPosition;
        var acceptedItems = refresh.IsResolved ? _items : newItems;
        var newPosition = CollectionViewProjectionChange.ResolveCurrencyPosition(acceptedItems.Count, preferredCurrentPosition, oldPosition);
        var newItem = newPosition >= 0 && newPosition < acceptedItems.Count ? acceptedItems[newPosition] : null;
        var currentChanged = !preserveCurrency && (oldPosition != newPosition || !ReferenceEquals(oldItem, newItem));
        var publishCurrency = currentChanged || refreshCurrency;
        PublishProjectionChanging(publishCurrency, refresh.IsResolved);
        _items = [.. acceptedItems];
        if (!preserveCurrency)
        {
            SetCurrent(newItem, newPosition, _items.Count);
        }

        if (refreshCurrency)
        {
            _initialRefreshPending = false;
        }

        PrepareAcceptedProjectionNotifications(refresh.IsResolved);

        PublishProjectionSizeProperties(oldCount, oldEmpty);

        if (change is not null)
        {
            OnCollectionChanged(change);
        }

        PublishProjectionCurrency(oldItem, oldBefore, oldAfter, currentChanged, publishCurrency);
    }

    /// <summary>Publishes prepared hierarchy state unless native refresh preparation already published it.</summary>
    /// <param name="refreshResolved">Whether refresh prepared its hierarchy before restoring currency.</param>
    private void PrepareAcceptedProjectionNotifications(bool refreshResolved)
    {
        if (refreshResolved)
        {
            return;
        }

        PrepareProjectionNotifications();
    }

    /// <summary>Raises a currency event unless native refresh preparation already raised it.</summary>
    /// <param name="publishCurrency">Whether currency needs a publication cycle.</param>
    /// <param name="refreshResolved">Whether refresh already invalidated currency.</param>
    private void PublishProjectionChanging(bool publishCurrency, bool refreshResolved)
    {
        if (!publishCurrency || refreshResolved)
        {
            return;
        }

        OnCurrentChanging();
    }

    /// <summary>Installs native refresh failure state before application equality callbacks run.</summary>
    /// <param name="newItems">The rebuilt local list.</param>
    /// <param name="preferredPosition">The position supplied by an ordinary publication.</param>
    /// <param name="refreshCurrency">Whether this is an explicit refresh.</param>
    /// <param name="resolveCurrency">The optional delayed native currency search.</param>
    /// <param name="installRefreshState">Installs derived state after the noncancelable CurrentChanging event.</param>
    /// <returns>The resolved position and whether the refresh event has already been raised.</returns>
    private (int PreferredPosition, bool IsResolved) PrepareRefreshCurrency(
        IReadOnlyList<object> newItems,
        int preferredPosition,
        bool refreshCurrency,
        Func<int> resolveCurrency,
        Action installRefreshState)
    {
        if (!refreshCurrency || resolveCurrency is null)
        {
            return (preferredPosition, false);
        }

        OnCurrentChanging();
        installRefreshState?.Invoke();
        _items = [.. newItems];
        PrepareProjectionNotifications();
        return (ResolveRefreshCurrencyCallback(resolveCurrency), true);
    }

    /// <summary>Publishes nested source changes immediately during native refresh equality search.</summary>
    /// <param name="resolveCurrency">The native current-item search.</param>
    /// <returns>The rank found in the authoritative local list.</returns>
    private int ResolveRefreshCurrencyCallback(Func<int> resolveCurrency)
    {
        var publishing = _isPublishingProjection;
        var resolving = _isResolvingRefreshCurrency;
        _isPublishingProjection = false;
        _isResolvingRefreshCurrency = true;
        try
        {
            return resolveCurrency();
        }
        finally
        {
            _isResolvingRefreshCurrency = resolving;
            _isPublishingProjection = publishing;
        }
    }

    /// <summary>Publishes size properties that changed with the projection.</summary>
    /// <param name="oldCount">The previous item count.</param>
    /// <param name="oldEmpty">The previous empty state.</param>
    private void PublishProjectionSizeProperties(int oldCount, bool oldEmpty)
    {
        if (oldCount != Count)
        {
            OnPropertyChanged(new(nameof(Count)));
        }

        if (oldEmpty == IsEmpty)
        {
            return;
        }

        OnPropertyChanged(new(nameof(IsEmpty)));
    }

    /// <summary>Completes currency events before publishing changed currency properties.</summary>
    /// <param name="oldItem">The previous current item.</param>
    /// <param name="oldBefore">The previous before-first state.</param>
    /// <param name="oldAfter">The previous after-last state.</param>
    /// <param name="currentChanged">Whether the actual currency changed.</param>
    /// <param name="publishCurrency">Whether the publication requires a currency cycle.</param>
    private void PublishProjectionCurrency(object oldItem, bool oldBefore, bool oldAfter, bool currentChanged, bool publishCurrency)
    {
        if (!publishCurrency)
        {
            return;
        }

        OnCurrentChanged();
        if (!currentChanged)
        {
            return;
        }

        PublishCurrencyProperties(oldItem, oldBefore, oldAfter);
    }

    /// <summary>Builds the current filtered projection.</summary>
    /// <param name="result">The proposed projection, usable only when the request remains current.</param>
    /// <returns>Whether the proposal still has authority to replace the projection.</returns>
    private bool TryBuildProjection(out List<object> result)
    {
        var generation = BeginSourceSnapshot();
        var candidate = _items;
        AccessSourceCollection(
            () =>
            {
                var projection = new List<object>();
                foreach (var item in _sourceCollection)
                {
                    if (PassesFilter(item))
                    {
                        projection.Add(item);
                    }
                }

                if (!IsSourceSnapshotCurrent(generation))
                {
                    return;
                }

                ClearPendingChanges();
                candidate = projection;
            },
            false);
        result = candidate;
        return IsSourceSnapshotCurrent(generation);
    }

    /// <summary>Reads initial source currency without projecting a composed view.</summary>
    private void InitializeProxyCurrency() => AccessSourceCollection(
        () =>
        {
            var enumerator = _sourceCollection.GetEnumerator();
            try
            {
                if (enumerator.MoveNext())
                {
                    SetCurrent(enumerator.Current, 0, 1);
                }
            }
            finally
            {
                (enumerator as IDisposable)?.Dispose();
            }
        },
        false);

    /// <summary>Places initial currency on the first item or before an empty view.</summary>
    private void SetInitialCurrency()
    {
        if (_items.Count == 0)
        {
            SetCurrent(null, -1, 0);
            return;
        }

        SetCurrent(_items[0], 0, _items.Count);
    }

    /// <summary>Publishes changes to the public currency properties.</summary>
    /// <param name="oldItem">The previous current item.</param>
    /// <param name="oldBefore">Whether currency was previously before the first item.</param>
    /// <param name="oldAfter">Whether currency was previously after the last item.</param>
    private void PublishCurrencyProperties(object oldItem, bool oldBefore, bool oldAfter)
    {
        OnPropertyChanged(new(nameof(CurrentPosition)));
        if (!ReferenceEquals(oldItem, CurrentItem))
        {
            OnPropertyChanged(new(nameof(CurrentItem)));
        }

        if (oldBefore != IsCurrentBeforeFirst)
        {
            OnPropertyChanged(new(nameof(IsCurrentBeforeFirst)));
        }

        if (oldAfter == IsCurrentAfterLast)
        {
            return;
        }

        OnPropertyChanged(new(nameof(IsCurrentAfterLast)));
    }

    /// <summary>Rejects operations that require a stable view during refresh deferral.</summary>
    private void VerifyRefreshNotDeferred()
    {
        if (_deferLevel == 0)
        {
            return;
        }

        throw new InvalidOperationException("Cannot change or check the contents or Current position of CollectionView while Refresh is being deferred.");
    }

    /// <summary>Ends one nested refresh deferral and performs the pending refresh.</summary>
    private void EndDefer()
    {
        if (_deferLevel == 0)
        {
            return;
        }

        _deferLevel--;
        if (_deferLevel != 0 || !NeedsRefresh)
        {
            return;
        }

        RefreshOverride();
    }

    /// <summary>Ends a single refresh deferral when disposed.</summary>
    /// <param name="owner">The owning collection view.</param>
    private sealed class DeferToken(CollectionView owner) : IDisposable
    {
        /// <summary>Stores the owning view until this token is disposed.</summary>
        private CollectionView _owner = owner;

        /// <summary>Ends the owned deferral once.</summary>
        public void Dispose()
        {
            var owner = Interlocked.Exchange(ref _owner, null);
            owner?.EndDefer();
        }
    }

    /// <summary>Represents the shared new-item placeholder in view diagnostics.</summary>
    private sealed class PlaceholderToken
    {
        /// <inheritdoc/>
        public override string ToString() => "{NewItemPlaceholder}";
    }
}
#nullable restore annotations
