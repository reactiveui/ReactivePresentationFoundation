// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Threading;

namespace System.Windows.Data;

/// <summary>Configures an independent collection view and locates dispatcher-scoped default views.</summary>
#nullable disable annotations
public class CollectionViewSource : DependencyObject, ISupportInitialize
{
    /// <summary>Identifies the source collection.</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(object),
        typeof(CollectionViewSource),
        new(null, static (owner, args) => ((CollectionViewSource)owner).ChangeSource(args.OldValue, args.NewValue)),
        static source => source is null or IEnumerable or ICollectionView or ICollectionViewFactory);

    /// <summary>Identifies the read-only configured view.</summary>
    public static readonly DependencyProperty ViewProperty;

    /// <summary>Stores dispatcher-scoped default views by source identity.</summary>
    private static readonly ConditionalWeakTable<object, DispatcherViewTable> DefaultViews = new();

    /// <summary>Marks views created as shared default views.</summary>
    private static readonly ConditionalWeakTable<ICollectionView, object> DefaultViewMarkers = new();

    /// <summary>Stores the key for the read-only view dependency property.</summary>
    private static readonly DependencyPropertyKey ViewPropertyKey;

    /// <summary>Stores the declarative sort configuration.</summary>
    private readonly SortDescriptionCollection _sortDescriptions = [];

    /// <summary>Stores the declarative grouping configuration.</summary>
    private readonly ObservableCollection<GroupDescription> _groupDescriptions = [];

    /// <summary>Stores the configured comparison culture.</summary>
    private CultureInfo _culture;

    /// <summary>Stores the configured filter handlers.</summary>
    private FilterEventHandler _filter;

    /// <summary>Stores the nested configuration deferral depth.</summary>
    private int _deferLevel;

    /// <summary>Stores whether configuration must be applied.</summary>
    private bool _needsApply;

    /// <summary>Stores whether this source created and owns the current view.</summary>
    private bool _ownsView;

    /// <summary>Stores the single accepted definition context until contexts become ambiguous.</summary>
    private DependencyObject _inheritanceContext;

    /// <summary>Records permanent ambiguity after a second context offer.</summary>
    private bool _hasMultipleInheritanceContexts;

    /// <summary>Initializes static dependency-property state.</summary>
    static CollectionViewSource()
    {
        ViewPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(View),
            typeof(ICollectionView),
            typeof(CollectionViewSource),
            new((object)null));
        ViewProperty = ViewPropertyKey.DependencyProperty;
    }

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
            ApplyOrDefer();
        }

        remove
        {
            _filter -= value;
            ApplyOrDefer();
        }
    }

    /// <summary>Gets or sets the source object used to create the view.</summary>
    public object Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <summary>Gets the independently configured view.</summary>
    public ICollectionView View => (ICollectionView)GetValue(ViewProperty);

    /// <summary>Gets or sets the culture forwarded to the configured view.</summary>
    [DefaultValue(null)]
    public CultureInfo Culture
    {
        get => _culture;
        set
        {
            if (Equals(_culture, value))
            {
                return;
            }

            _culture = value;
            ApplyOrDefer();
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
        ArgumentNullException.ThrowIfNull(source);
        if (source is ICollectionView existing)
        {
            return existing;
        }

        var enumerable = source as IEnumerable;
        if (enumerable is null && source is not ICollectionViewFactory)
        {
            throw new ArgumentException("The source must implement IEnumerable or ICollectionView.", nameof(source));
        }

        var dispatcher = Dispatcher.CurrentDispatcher;
        var table = DefaultViews.GetValue(source, static _ => new());
        lock (table.Gate)
        {
            if (table.Views.TryGetValue(dispatcher, out var view))
            {
                return view;
            }

            view = CreateView(source, enumerable);
            table.Views.Add(dispatcher, view);
            RegisterCachedView(enumerable, view);
            _ = DefaultViewMarkers.GetValue(view, static _ => new object());
            return view;
        }
    }

    /// <summary>Determines whether <paramref name="view"/> was created as a shared default view.</summary>
    /// <param name="view">The view to inspect.</param>
    /// <returns>Whether the view is registered as a default view.</returns>
    public static bool IsDefaultView(ICollectionView view)
        => view is not null && DefaultViewMarkers.TryGetValue(view, out _);

    /// <summary>Defers applying configuration until the returned token is disposed.</summary>
    /// <returns>A nested defer token.</returns>
    public IDisposable DeferRefresh()
    {
        VerifyAccess();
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

    void ISupportInitialize.BeginInit()
    {
        VerifyAccess();
        _deferLevel++;
    }

    void ISupportInitialize.EndInit()
    {
        VerifyAccess();
        EndDefer();
    }

    /// <summary>Creates a view suitable for a source object.</summary>
    /// <param name="source">The source object.</param>
    /// <param name="enumerable">The enumerable source, when available.</param>
    /// <returns>A new collection view.</returns>
    private static ICollectionView CreateView(object source, IEnumerable enumerable)
    {
        if (source is ICollectionViewFactory factory)
        {
            return factory.CreateView() ?? throw new InvalidOperationException("The collection-view factory returned null.");
        }

        return source is IList list ? new ListCollectionView(list) : new CollectionView(enumerable);
    }

    /// <summary>Associates only cached views with later synchronization registration changes.</summary>
    /// <param name="source">The source identity, when enumerable.</param>
    /// <param name="view">The created or factory-supplied view.</param>
    private static void RegisterCachedView(IEnumerable source, ICollectionView view)
    {
        if (source is null || view is not CollectionView collectionView)
        {
            return;
        }

        CollectionSynchronizationRegistry.Current.AddCachedView(source, collectionView);
    }

    /// <summary>Replaces the configured source and its independent view.</summary>
    /// <param name="oldSource">The previous source.</param>
    /// <param name="newSource">The new source.</param>
    private void ChangeSource(object oldSource, object newSource)
    {
        VerifyAccess();

        if (_ownsView && View is CollectionView oldView)
        {
            oldView.DetachFromSourceCollection();
        }

        _ownsView = false;
        ICollectionView newView = null;
        if (newSource is ICollectionView existing)
        {
            newView = existing;
        }
        else if (newSource is ICollectionViewFactory factory)
        {
            newView = factory.CreateView() ?? throw new InvalidOperationException("The collection-view factory returned null.");
            _ownsView = true;
        }
        else if (newSource is IEnumerable enumerable)
        {
            newView = newSource is IList list ? new ListCollectionView(list) : new CollectionView(enumerable);
            _ownsView = true;
        }

        if (_ownsView)
        {
            RegisterCachedView(newSource as IEnumerable, newView);
        }

        SetValue(ViewPropertyKey, newView);
        _needsApply = true;
        ApplyOrDefer();
        OnSourceChanged(oldSource, newSource);
    }

    /// <summary>Applies configuration immediately or records a deferred update.</summary>
    private void ApplyOrDefer()
    {
        VerifyAccess();
        _needsApply = true;
        if (_deferLevel != 0)
        {
            return;
        }

        ApplyPropertiesToView();
    }

    /// <summary>Copies this source's configuration into the current view.</summary>
    private void ApplyPropertiesToView()
    {
        var view = View;
        if (view is null)
        {
            _needsApply = false;
            return;
        }

        using (view.DeferRefresh())
        {
            view.Culture = _culture ?? CultureInfo.CurrentCulture;
            view.Filter = _filter is null ? null : PassesEventFilter;
            ApplySortDescriptions(view);
            ApplyGroupDescriptions(view);
        }

        _needsApply = false;
    }

    /// <summary>Copies configured sorting into a supporting view.</summary>
    /// <param name="view">The configured view.</param>
    private void ApplySortDescriptions(ICollectionView view)
    {
        if (_sortDescriptions.Count != 0 && !view.CanSort)
        {
            throw new InvalidOperationException("The configured view does not support sorting.");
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
            throw new InvalidOperationException("The configured view does not support grouping.");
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

    /// <summary>Applies a changed sort-description configuration.</summary>
    /// <param name="sender">The sort-description collection.</param>
    /// <param name="args">The collection change.</param>
    private void OnSortDescriptionsChanged(object sender, NotifyCollectionChangedEventArgs args)
    {
        _ = sender;
        _ = args;
        ApplyOrDefer();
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
        if (_deferLevel != 0 || !_needsApply)
        {
            return;
        }

        ApplyPropertiesToView();
    }

    /// <summary>Stores default views for one source, partitioned by dispatcher.</summary>
    private sealed class DispatcherViewTable
    {
        /// <summary>Gets the table synchronization gate.</summary>
        internal object Gate { get; } = new();

        /// <summary>Gets the views indexed by owning dispatcher.</summary>
        internal Dictionary<Dispatcher, ICollectionView> Views { get; } = [];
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
