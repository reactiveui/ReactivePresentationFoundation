// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace System.Windows.Data;

/// <summary>Configures an independent collection view and locates dispatcher-scoped default views.</summary>
#nullable disable annotations
public partial class CollectionViewSource : DependencyObject, ISupportInitialize, IWeakEventListener
{
    /// <summary>Identifies the source collection.</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(object),
        typeof(CollectionViewSource),
        new FrameworkPropertyMetadata(null, static (owner, args) => ((CollectionViewSource)owner).ChangeSource(args.OldValue, args.NewValue)),
        static source => (source is null or IEnumerable or IListSource or DataSourceProvider) && source is not ICollectionView);

    /// <summary>Identifies the requested collection-view type.</summary>
    public static readonly DependencyProperty CollectionViewTypeProperty = DependencyProperty.Register(
        nameof(CollectionViewType),
        typeof(Type),
        typeof(CollectionViewSource),
        new FrameworkPropertyMetadata((Type)null, static (owner, args) => ((CollectionViewSource)owner).ChangeCollectionViewType((Type)args.OldValue, (Type)args.NewValue)),
        static value => value is null || typeof(ICollectionView).IsAssignableFrom((Type)value));

    /// <summary>Identifies the read-only configured view.</summary>
    public static readonly DependencyProperty ViewProperty = RegisterViewProperty();

    /// <summary>Identifies default views in each calling thread's collection registry.</summary>
    private static readonly object DefaultViewOwner = new();

    /// <summary>Marks views created as shared default views.</summary>
    private static readonly ConditionalWeakTable<ICollectionView, object> DefaultViewMarkers = new();

    /// <summary>Stores the key for the read-only view dependency property.</summary>
    private static DependencyPropertyKey _viewPropertyKey;

    /// <summary>Stores the declarative sort configuration.</summary>
    private readonly SortDescriptionCollection _sortDescriptions = [];

    /// <summary>Stores the declarative grouping configuration.</summary>
    private readonly ObservableCollection<GroupDescription> _groupDescriptions = [];

    /// <summary>Retains the collection registry captured on this source's owning thread.</summary>
    private readonly CollectionSynchronizationRegistry _synchronizationRegistry = CollectionSynchronizationRegistry.Current;

    /// <summary>Stores the configured comparison culture.</summary>
    private CultureInfo _culture;

    /// <summary>Stores the configured filter handlers.</summary>
    private FilterEventHandler _filter;

    /// <summary>Stores the provider whose data-change notifications update this source.</summary>
    private DataSourceProvider _dataProvider;

    /// <summary>Stores the nested configuration deferral depth.</summary>
    private int _deferLevel;

    /// <summary>Records the non-nested initialization scope independently of refresh deferrals.</summary>
    private bool _isInitializing;

    /// <summary>Records whether the installed view's owner record has initialized currency.</summary>
    private bool _isViewInitialized;

    /// <summary>Identifies the latest change to this owner's forwarded configuration.</summary>
    private int _version;

    /// <summary>Detects source changes made by registration event handlers.</summary>
    private ulong _sourceChangeRevision;

    /// <summary>Stores the single accepted definition context until contexts become ambiguous.</summary>
    private DependencyObject _inheritanceContext;

    /// <summary>Records permanent ambiguity after a second context offer.</summary>
    private bool _hasMultipleInheritanceContexts;

    /// <summary>Initializes a new instance of the <see cref="CollectionViewSource"/> class.</summary>
    public CollectionViewSource()
    {
        ((INotifyCollectionChanged)_sortDescriptions).CollectionChanged += OnSortDescriptionsChanged;
        _groupDescriptions.CollectionChanged += OnGroupDescriptionsChanged;
    }

    /// <summary>Occurs for every candidate item when the configured view is filtered.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1159", Justification = "The canonical WPF contract requires FilterEventHandler.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2304", Justification = "The canonical WPF contract requires FilterEventHandler.")]
    public event FilterEventHandler Filter
    {
        add
        {
            _filter += value;
            OnForwardedPropertyChanged();
        }

        remove
        {
            _filter -= value;
            OnForwardedPropertyChanged();
        }
    }

    /// <summary>Gets or sets the source object used to create the view.</summary>
    public object Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <summary>Gets or sets the view type, which can change only during initialization.</summary>
    public Type CollectionViewType
    {
        get => (Type)GetValue(CollectionViewTypeProperty);
        set => SetValue(CollectionViewTypeProperty, value);
    }

    /// <summary>Gets the independently configured view.</summary>
    [ReadOnly(true)]
    public ICollectionView View => GetOriginalView(GetView());

    /// <summary>Gets or sets the culture forwarded to the configured view.</summary>
    [TypeConverter(typeof(CultureInfoIetfLanguageTagConverter))]
    public CultureInfo Culture
    {
        get => _culture;
        set
        {
            _culture = value;
            OnForwardedPropertyChanged();
        }
    }

    /// <summary>Gets the sort criteria forwarded to the configured view.</summary>
    public SortDescriptionCollection SortDescriptions => _sortDescriptions;

    /// <summary>Gets the group descriptions forwarded to the configured view.</summary>
    public ObservableCollection<GroupDescription> GroupDescriptions => _groupDescriptions;

    /// <inheritdoc/>
    internal override DependencyObject InheritanceContext => _inheritanceContext;

    /// <inheritdoc/>
    internal override bool HasMultipleInheritanceContexts => _hasMultipleInheritanceContexts;

    /// <summary>Returns the dispatcher-scoped default view for <paramref name="source"/>.</summary>
    /// <param name="source">An enumerable source or an existing view.</param>
    /// <returns>The shared default view.</returns>
    public static ICollectionView GetDefaultView(object source)
    {
        _ = TryGetDefaultView(source, out var view);
        return GetOriginalView(view);
    }

    /// <summary>Determines whether <paramref name="view"/> was created as a shared default view.</summary>
    /// <param name="view">The view to inspect.</param>
    /// <returns>Whether the view is registered as a default view.</returns>
    public static bool IsDefaultView(ICollectionView view)
        => view is not null && DefaultViewMarkers.TryGetValue(GetOriginalView(view), out _);

    /// <summary>Defers applying configuration until the returned token is disposed.</summary>
    /// <returns>A nested defer token.</returns>
    public IDisposable DeferRefresh()
    {
        _deferLevel++;
        return new DeferToken(this);
    }

    /// <inheritdoc/>
    internal override void AddInheritanceContext(DependencyObject context, DependencyProperty property)
    {
        if (_hasMultipleInheritanceContexts || ReferenceEquals(context, _inheritanceContext))
        {
            return;
        }

        if (_inheritanceContext is null)
        {
            _inheritanceContext = context;
        }
        else
        {
            _inheritanceContext = null;
            _hasMultipleInheritanceContexts = true;
        }

        OnInheritanceContextChanged(EventArgs.Empty);
    }

    /// <inheritdoc/>
    internal override void RemoveInheritanceContext(DependencyObject context, DependencyProperty property)
    {
        if (_hasMultipleInheritanceContexts || !ReferenceEquals(context, _inheritanceContext))
        {
            return;
        }

        _inheritanceContext = null;
        OnInheritanceContextChanged(EventArgs.Empty);
    }

    /// <summary>Called after the source changes.</summary>
    /// <param name="oldSource">The previous source.</param>
    /// <param name="newSource">The new source.</param>
    protected virtual void OnSourceChanged(object oldSource, object newSource)
    {
    }

    /// <summary>Called after the requested collection-view type changes during initialization.</summary>
    /// <param name="oldCollectionViewType">The previous requested type.</param>
    /// <param name="newCollectionViewType">The new requested type.</param>
    protected virtual void OnCollectionViewTypeChanged(Type oldCollectionViewType, Type newCollectionViewType)
    {
    }

    void ISupportInitialize.BeginInit()
    {
        _isInitializing = true;
    }

    void ISupportInitialize.EndInit()
    {
        _isInitializing = false;
        EnsureView();
    }

    /// <summary>Forwards a weak-event notification to the protected compatibility hook.</summary>
    /// <param name="managerType">The weak-event manager type.</param>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    /// <returns>Whether the notification was handled.</returns>
    bool IWeakEventListener.ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
        => ReceiveWeakEvent(managerType, sender, e);

    /// <summary>Handles events from a centralized weak-event table.</summary>
    /// <param name="managerType">The weak-event manager type.</param>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    /// <returns>Whether the notification was handled.</returns>
    protected virtual bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e) => false;

    /// <summary>Registers a read-only dependency property and retains its mutation key.</summary>
    /// <param name="name">The registered property name.</param>
    /// <param name="propertyType">The registered property value type.</param>
    /// <param name="defaultValue">The registered default value.</param>
    /// <param name="key">Receives the key used to set the read-only property.</param>
    /// <returns>The registered dependency property.</returns>
    private static DependencyProperty RegisterReadOnlyProperty(
        string name,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type propertyType,
        object defaultValue,
        out DependencyPropertyKey key)
    {
        key = DependencyProperty.RegisterReadOnly(
            name,
            propertyType,
            typeof(CollectionViewSource),
            new FrameworkPropertyMetadata(defaultValue));
        return key.DependencyProperty;
    }

    /// <summary>Registers the read-only View property and retains its key.</summary>
    /// <returns>The registered dependency property.</returns>
    private static DependencyProperty RegisterViewProperty() =>
        RegisterReadOnlyProperty(nameof(View), typeof(ICollectionView), null, out _viewPropertyKey);

    /// <summary>Registers the read-only CanChangeLiveSorting property and retains its key.</summary>
    /// <returns>The registered dependency property.</returns>
    private static DependencyProperty RegisterCanChangeLiveSortingProperty() =>
        RegisterReadOnlyProperty(nameof(CanChangeLiveSorting), typeof(bool), false, out _canChangeLiveSortingPropertyKey);

    /// <summary>Registers the read-only IsLiveSorting property and retains its key.</summary>
    /// <returns>The registered dependency property.</returns>
    private static DependencyProperty RegisterIsLiveSortingProperty() =>
        RegisterReadOnlyProperty(nameof(IsLiveSorting), typeof(bool?), (bool?)null, out _isLiveSortingPropertyKey);

    /// <summary>Registers the read-only CanChangeLiveFiltering property and retains its key.</summary>
    /// <returns>The registered dependency property.</returns>
    private static DependencyProperty RegisterCanChangeLiveFilteringProperty() =>
        RegisterReadOnlyProperty(nameof(CanChangeLiveFiltering), typeof(bool), false, out _canChangeLiveFilteringPropertyKey);

    /// <summary>Registers the read-only IsLiveFiltering property and retains its key.</summary>
    /// <returns>The registered dependency property.</returns>
    private static DependencyProperty RegisterIsLiveFilteringProperty() =>
        RegisterReadOnlyProperty(nameof(IsLiveFiltering), typeof(bool?), (bool?)null, out _isLiveFilteringPropertyKey);

    /// <summary>Registers the read-only CanChangeLiveGrouping property and retains its key.</summary>
    /// <returns>The registered dependency property.</returns>
    private static DependencyProperty RegisterCanChangeLiveGroupingProperty() =>
        RegisterReadOnlyProperty(nameof(CanChangeLiveGrouping), typeof(bool), false, out _canChangeLiveGroupingPropertyKey);

    /// <summary>Registers the read-only IsLiveGrouping property and retains its key.</summary>
    /// <returns>The registered dependency property.</returns>
    private static DependencyProperty RegisterIsLiveGroupingProperty() =>
        RegisterReadOnlyProperty(nameof(IsLiveGrouping), typeof(bool?), (bool?)null, out _isLiveGroupingPropertyKey);

    /// <summary>Locates a default view only for canonically admitted source identities.</summary>
    /// <param name="source">The requested source identity.</param>
    /// <param name="view">The cached or created view, when available.</param>
    /// <returns>Whether the source has a default view.</returns>
    private static bool TryGetDefaultView(object source, out ICollectionView view)
    {
        if (source is not IEnumerable and not IListSource)
        {
            view = null;
            return false;
        }

        var found = CollectionSynchronizationRegistry.Current.TryGetViewRecord(source, DefaultViewOwner, null, null, TryCreateDefaultView, out var record);
        view = record?.View;
        return found;
    }

    /// <summary>Creates a view suitable for a source object.</summary>
    /// <param name="source">The source object.</param>
    /// <param name="view">The created view, when available.</param>
    /// <returns>Whether the source supplied a view.</returns>
    private static bool TryCreateView(object source, out ICollectionView view)
    {
        view = source switch
        {
            ICollectionView existing => existing,
            ICollectionViewFactory factory => factory.CreateView(),
            IBindingList bindingList => new BindingListCollectionView(bindingList),
            IList list => new ListCollectionView(list),
            IEnumerable enumerable => new CollectionView(enumerable),
            _ => null,
        };
        return view is not null;
    }

    /// <summary>Creates and marks a shared default view before registration notification.</summary>
    /// <param name="source">The source identity.</param>
    /// <param name="view">The created default view, when available.</param>
    /// <returns>Whether a default view was created.</returns>
    private static bool TryCreateDefaultView(object source, out ICollectionView view)
    {
        if (!TryCreateView(source, out view))
        {
            return false;
        }

        _ = DefaultViewMarkers.GetValue(view, static _ => new object());
        return true;
    }

    /// <summary>Unwraps internal adapters at the public collection-view boundary.</summary>
    /// <param name="view">The internally cached view.</param>
    /// <returns>The original application view.</returns>
    private static ICollectionView GetOriginalView(ICollectionView view)
    {
        while (view is CollectionViewProxy proxy)
        {
            view = proxy.ProxiedView;
        }

        return view;
    }

    /// <summary>Initializes the current source record while returning the captured installed view.</summary>
    /// <returns>The view installed when this access began.</returns>
    private ICollectionView GetView()
    {
        var view = (ICollectionView)GetValue(ViewProperty);
        if (view is not null && !_isViewInitialized)
        {
            var source = Source;
            if (source is DataSourceProvider dataProvider)
            {
                source = dataProvider.Data;
            }

            var collectionViewType = CollectionViewType;
            if (source is not null && _synchronizationRegistry.TryGetViewRecord(source, this, collectionViewType, null, TryCreateView, out var record))
            {
                record.InitializeView();
                _isViewInitialized = true;
            }
        }

        return view;
    }

    /// <summary>Replaces the configured source while retaining owner-scoped cached views.</summary>
    /// <param name="oldSource">The previous source.</param>
    /// <param name="newSource">The new source.</param>
    private void ChangeSource(object oldSource, object newSource)
    {
        VerifyAccess();
        _sourceChangeRevision++;
        OnSourceChanged(oldSource, newSource);
        EnsureView();
    }

    /// <summary>Notifies subclasses after a view-type change permitted during initialization.</summary>
    /// <param name="oldCollectionViewType">The previous requested type.</param>
    /// <param name="newCollectionViewType">The new requested type.</param>
    private void ChangeCollectionViewType(Type oldCollectionViewType, Type newCollectionViewType)
    {
        if (!_isInitializing)
        {
            throw new InvalidOperationException("CollectionViewType property can only be set during initialization.");
        }

        OnCollectionViewTypeChanged(oldCollectionViewType, newCollectionViewType);
        EnsureView();
    }

    /// <summary>Installs the current source's view after initialization and refresh deferrals end.</summary>
    private void EnsureView()
    {
        if (_isInitializing || _deferLevel != 0)
        {
            return;
        }

        var source = Source;
        var collectionViewType = CollectionViewType;
        var revision = ++_sourceChangeRevision;
        var dataProvider = source as DataSourceProvider;
        ChangeDataProvider(dataProvider);

        if (revision != _sourceChangeRevision)
        {
            return;
        }

        if (dataProvider is not null)
        {
            source = dataProvider.Data;
        }

        _ = TryGetSourceViewRecord(source, collectionViewType, out var record);
        if (revision != _sourceChangeRevision)
        {
            return;
        }

        var newView = record?.View;
        if (record is not null)
        {
            _isViewInitialized = record.IsInitialized;
            if (_version != record.Version)
            {
                ApplyPropertiesToView(newView);
                record.Version = _version;
            }
        }

        if (revision != _sourceChangeRevision)
        {
            return;
        }

        SetValue(_viewPropertyKey, newView);
    }

    /// <summary>Switches weak provider subscriptions before starting an initial query.</summary>
    /// <param name="dataProvider">The provider selected by the current source.</param>
    private void ChangeDataProvider(DataSourceProvider dataProvider)
    {
        if (ReferenceEquals(dataProvider, _dataProvider))
        {
            return;
        }

        if (_dataProvider is not null)
        {
            DataChangedEventManager.RemoveHandler(_dataProvider, OnDataChanged);
        }

        _dataProvider = dataProvider;
        if (_dataProvider is null)
        {
            return;
        }

        DataChangedEventManager.AddHandler(_dataProvider, OnDataChanged);
        _dataProvider.InitialLoad();
    }

    /// <summary>Locates this source's cached view after resolving its binding parent.</summary>
    /// <param name="source">The source identity.</param>
    /// <param name="collectionViewType">The type captured before resolving the source.</param>
    /// <param name="record">The cached view record, when available.</param>
    /// <returns>Whether the source supplied a view.</returns>
    private bool TryGetSourceViewRecord(object source, Type collectionViewType, out CollectionViewRecord record)
    {
        if (source is null)
        {
            record = null;
            return false;
        }

        return _synchronizationRegistry.TryGetViewRecord(
            source,
            this,
            collectionViewType,
            value => BindingOperations.GetBindingExpressionBase(this, SourceProperty)?.GetSourceItem(value),
            TryCreateView,
            out record);
    }

    /// <summary>Advances the owner configuration version and forwards changes to its installed view.</summary>
    private void OnForwardedPropertyChanged()
    {
        VerifyAccess();
        unchecked
        {
            _version++;
        }

        ApplyPropertiesToView(View);
    }

    /// <summary>Copies this source's configuration into the candidate view before publication.</summary>
    /// <param name="view">The candidate view.</param>
    private void ApplyPropertiesToView(ICollectionView view)
    {
        if (view is null || _deferLevel != 0)
        {
            return;
        }

        using (view.DeferRefresh())
        {
            if (_culture is not null)
            {
                view.Culture = _culture;
            }

            ApplySortDescriptions(view);
            ApplyFilter(view);
            ApplyGroupDescriptions(view);
            ApplyLiveShaping(view as ICollectionViewLiveShaping);
        }
    }

    /// <summary>Copies the configured filter only into a supporting view.</summary>
    /// <param name="view">The candidate view.</param>
    private void ApplyFilter(ICollectionView view)
    {
        if (!view.CanFilter)
        {
            if (_filter is not null)
            {
                throw new InvalidOperationException($"'{view}' view does not support filtering.");
            }

            return;
        }

        view.Filter = _filter is null ? null : PassesEventFilter;
    }

    /// <summary>Copies configured sorting into a supporting view.</summary>
    /// <param name="view">The configured view.</param>
    private void ApplySortDescriptions(ICollectionView view)
    {
        if (_sortDescriptions.Count != 0 && !view.CanSort)
        {
            throw new InvalidOperationException($"'{view}' view does not support sorting.");
        }

        if (!view.CanSort)
        {
            return;
        }

        view.SortDescriptions.Clear();
        foreach (var description in _sortDescriptions)
        {
            view.SortDescriptions.Add(description);
        }
    }

    /// <summary>Copies configured grouping into a supporting view.</summary>
    /// <param name="view">The configured view.</param>
    private void ApplyGroupDescriptions(ICollectionView view)
    {
        if (_groupDescriptions.Count != 0 && !view.CanGroup)
        {
            throw new InvalidOperationException($"'{view}' view does not support grouping.");
        }

        if (!view.CanGroup)
        {
            return;
        }

        view.GroupDescriptions.Clear();
        foreach (var description in _groupDescriptions)
        {
            view.GroupDescriptions.Add(description);
        }
    }

    /// <summary>Invokes the WPF filter event for a candidate item.</summary>
    /// <param name="item">The candidate item.</param>
    /// <returns>Whether the event accepted the item.</returns>
    private bool PassesEventFilter(object item)
    {
        var args = new FilterEventArgs(item);
        _filter?.Invoke(this, args);
        return args.Accepted;
    }

    /// <summary>Updates the configured view after the current provider publishes data.</summary>
    /// <param name="sender">The provider that published data.</param>
    /// <param name="e">The notification arguments.</param>
    private void OnDataChanged(object sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        EnsureView();
    }

    /// <summary>Applies a changed sort-description configuration.</summary>
    /// <param name="sender">The sort-description collection.</param>
    /// <param name="args">The collection change.</param>
    private void OnSortDescriptionsChanged(object sender, NotifyCollectionChangedEventArgs args)
    {
        _ = sender;
        _ = args;
        OnForwardedPropertyChanged();
    }

    /// <summary>Applies changed group-description configuration.</summary>
    /// <param name="sender">The group-description collection.</param>
    /// <param name="args">The collection change.</param>
    private void OnGroupDescriptionsChanged(object sender, NotifyCollectionChangedEventArgs args)
        => OnSortDescriptionsChanged(sender, args);

    /// <summary>Ends one nested configuration deferral.</summary>
    private void EndDefer()
    {
        if (_deferLevel == 0)
        {
            return;
        }

        _deferLevel--;
        if (_deferLevel != 0)
        {
            return;
        }

        EnsureView();
    }

    /// <summary>Ends one source-level configuration deferral when disposed.</summary>
    /// <param name="owner">The owning collection-view source.</param>
    private sealed class DeferToken(CollectionViewSource owner) : IDisposable
    {
        /// <summary>Stores the owner until this token is disposed.</summary>
        private CollectionViewSource _owner = owner;

        /// <summary>Ends the owned deferral once.</summary>
        public void Dispose()
        {
            var owner = Interlocked.Exchange(ref _owner, null);
            owner?.EndDefer();
        }
    }
}
#nullable restore annotations
