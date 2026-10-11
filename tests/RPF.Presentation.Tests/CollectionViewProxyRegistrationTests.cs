// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks foreign-view registration and list-source cache aliases through public discovery.</summary>
[NotInParallel]
public sealed class CollectionViewProxyRegistrationTests
{
    /// <summary>Public discovery retains foreign identity while source admission rejects existing views.</summary>
    /// <param name="configured">Whether discovery uses a configured source.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ForeignViewPublishesProxyBeforeReentry(bool configured)
    {
        var items = new ArrayList { "item" };
        var foreign = new ForeignView(items);
        using var events = new RegistrationProbe(foreign, items);
        var source = new CollectionViewSource();
        ICollectionView? nested = null;
        events.OnView = _ => nested = configured ? source.View : CollectionViewSource.GetDefaultView(foreign);
        if (configured)
        {
            var previous = new ArrayList { "previous" };
            source.Source = previous;
            var original = source.View;
            await Assert.That(() => source.Source = foreign).Throws<ArgumentException>();
            await Assert.That(source.Source).IsSameReferenceAs(previous);
            await Assert.That((object)source.View).IsSameReferenceAs(original);
            await Assert.That(events.Collections.Count).IsEqualTo(0);
            await Assert.That(events.Views.Count).IsEqualTo(0);
            return;
        }

        var view = CollectionViewSource.GetDefaultView(foreign);
        await Assert.That((object)view).IsSameReferenceAs(foreign);
        await Assert.That((object?)nested).IsSameReferenceAs(foreign);
        await Assert.That(events.Collections.Count).IsEqualTo(1);
        await Assert.That((object)events.Collections[0].Collection).IsSameReferenceAs(foreign);
        await Assert.That(events.Views.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(events.Views[0].CollectionView, foreign)).IsFalse();
        await Assert.That((object)events.Views[0].CollectionView.SourceCollection).IsSameReferenceAs(items);
    }

    /// <summary>Factory results retain foreign identity and register the original collection exactly once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignFactoryResultUsesConcreteRegistrationPayload()
    {
        var items = new ArrayList { "item" };
        var foreign = new ForeignView(items);
        var factory = new ViewFactory(foreign);
        using var events = new RegistrationProbe(factory, items);
        var first = CollectionViewSource.GetDefaultView(factory);
        var repeated = CollectionViewSource.GetDefaultView(factory);
        await Assert.That((object)first).IsSameReferenceAs(foreign);
        await Assert.That((object)repeated).IsSameReferenceAs(foreign);
        await Assert.That(factory.Calls).IsEqualTo(1);
        await Assert.That(events.Collections.Count).IsEqualTo(1);
        await Assert.That((object)events.Collections[0].Collection).IsSameReferenceAs(factory);
        await Assert.That(events.Views.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(events.Views[0].CollectionView, foreign)).IsFalse();
        await Assert.That((object)events.Views[0].CollectionView.SourceCollection).IsSameReferenceAs(items);
    }

    /// <summary>Source validation accepts enumerable and list sources while rejecting existing views and factory-only objects.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourcePropertyAdmissionMatchesCollectionShape()
    {
        var items = new ArrayList { "item" };
        var foreign = new ForeignView(items);
        var concrete = new ListCollectionView(items);
        var factory = new ViewFactory(foreign);
        var factoryOnly = new NonEnumerableFactory(foreign);
        await Assert.That(CollectionViewSource.SourceProperty.IsValidValue(null)).IsTrue();
        await Assert.That(CollectionViewSource.SourceProperty.IsValidValue(items)).IsTrue();
        await Assert.That(CollectionViewSource.SourceProperty.IsValidValue(new ListSource(items))).IsTrue();
        await Assert.That(CollectionViewSource.SourceProperty.IsValidValue(factory)).IsTrue();
        await Assert.That(CollectionViewSource.SourceProperty.IsValidValue(foreign)).IsFalse();
        await Assert.That(CollectionViewSource.SourceProperty.IsValidValue(concrete)).IsFalse();
        await Assert.That(CollectionViewSource.SourceProperty.IsValidValue(factoryOnly)).IsFalse();
        await Assert.That(CollectionViewSource.SourceProperty.IsValidValue(new())).IsFalse();
        await Assert.That(factory.Calls).IsEqualTo(0);
        await Assert.That(factoryOnly.Calls).IsEqualTo(0);
    }

    /// <summary>An enumerable factory remains an admitted configured source when its result is a foreign view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConfiguredForeignFactoryPreservesIdentityAndRegistration()
    {
        var items = new ArrayList { "item" };
        var foreign = new ForeignView(items);
        var factory = new ViewFactory(foreign);
        using var events = new RegistrationProbe(factory, items);
        var source = new CollectionViewSource { Source = factory };
        await Assert.That(source.Source).IsSameReferenceAs(factory);
        await Assert.That((object)source.View).IsSameReferenceAs(foreign);
        await Assert.That(factory.Calls).IsEqualTo(1);
        await Assert.That(events.Collections.Count).IsEqualTo(1);
        await Assert.That((object)events.Collections[0].Collection).IsSameReferenceAs(factory);
        await Assert.That(events.Views.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(events.Views[0].CollectionView, foreign)).IsFalse();
        await Assert.That((object)events.Views[0].CollectionView.SourceCollection).IsSameReferenceAs(items);
    }

    /// <summary>The actual registered proxy forwards projection, enumeration and currency to its foreign view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredProxyForwardsProjectionAndCurrency()
    {
        const string excludedItem = "excluded";
        const int projectedItemCount = 2;
        var items = new ArrayList { "b", "a", excludedItem };
        var foreign = new ForeignView(items);
        using var events = new RegistrationProbe(foreign, items);
        _ = CollectionViewSource.GetDefaultView(foreign);
        var proxy = events.Views[0].CollectionView;
        using (proxy.DeferRefresh())
        {
            proxy.Culture = CultureInfo.InvariantCulture;
            proxy.Filter = static item => !Equals(item, excludedItem);
            proxy.SortDescriptions.Add(new(string.Empty, ListSortDirection.Ascending));
            proxy.GroupDescriptions.Add(new PropertyGroupDescription(string.Empty));
        }

        await Assert.That(foreign.Culture.Name).IsEqualTo(CultureInfo.InvariantCulture.Name);
        await Assert.That(proxy.Filter).IsSameReferenceAs(foreign.Filter);
        await Assert.That((object)proxy.SortDescriptions).IsSameReferenceAs(foreign.SortDescriptions);
        await Assert.That((object)proxy.GroupDescriptions).IsSameReferenceAs(foreign.GroupDescriptions);
        await Assert.That((object)proxy.Groups).IsSameReferenceAs(foreign.Groups);
        await Assert.That(proxy.CanFilter && proxy.CanSort && proxy.CanGroup).IsTrue();
        await Assert.That(proxy.Count).IsEqualTo(projectedItemCount);
        await Assert.That(proxy.GetItemAt(0)).IsEqualTo("a");
        await Assert.That(proxy.IndexOf("b")).IsEqualTo(1);
        await Assert.That(proxy.Contains(excludedItem)).IsFalse();
        var enumerator = ((IEnumerable)proxy).GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current).IsEqualTo("a");
        await Assert.That(proxy.MoveCurrentToLast()).IsTrue();
        await Assert.That(proxy.CurrentItem).IsEqualTo("b");
        await Assert.That(foreign.CurrentPosition).IsEqualTo(proxy.CurrentPosition);
        await Assert.That(proxy.IsEmpty || proxy.IsCurrentBeforeFirst || proxy.IsCurrentAfterLast).IsFalse();
    }

    /// <summary>Proxy notifications use proxy senders and preserve cancellation through the foreign event path.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredProxyForwardsEventsAndCancellation()
    {
        const int expectedItemCount = 3;
        var items = new ObservableCollection<string> { "a", "b" };
        var foreign = new ForeignView(items);
        using var events = new RegistrationProbe(foreign, items);
        _ = CollectionViewSource.GetDefaultView(foreign);
        var proxy = events.Views[0].CollectionView;
        object? collectionSender = null;
        object? currencySender = null;
        object? propertySender = null;
        ((INotifyCollectionChanged)proxy).CollectionChanged += (sender, _) => collectionSender = sender;
        proxy.CurrentChanged += (sender, _) => currencySender = sender;
        ((INotifyPropertyChanged)proxy).PropertyChanged += (sender, _) => propertySender = sender;
        _ = proxy.MoveCurrentToLast();
        await Assert.That(currencySender).IsSameReferenceAs(proxy);
        await Assert.That(propertySender).IsSameReferenceAs(proxy);
        CurrentChangingEventHandler cancel = static (_, args) => args.Cancel = true;
        proxy.CurrentChanging += cancel;
        _ = proxy.MoveCurrentToFirst();
        await Assert.That(foreign.CurrentItem).IsEqualTo("b");
        proxy.CurrentChanging -= cancel;
        items.Add("c");
        await Assert.That(collectionSender).IsSameReferenceAs(proxy);
        await Assert.That(proxy.Count).IsEqualTo(expectedItemCount);
    }

    /// <summary>A foreign view without optional interfaces receives canonical capability fallbacks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredProxyOptionalInterfacesHaveStableFallbacks()
    {
        var items = new ArrayList { "item" };
        var foreign = new ForeignView(items);
        using var events = new RegistrationProbe(foreign, items);
        _ = CollectionViewSource.GetDefaultView(foreign);
        var proxy = events.Views[0].CollectionView;
        var editing = (IEditableCollectionViewAddNewItem)proxy;
        var live = (ICollectionViewLiveShaping)proxy;
        await Assert.That(editing.CanAddNew || editing.CanAddNewItem || editing.CanRemove || editing.CanCancelEdit).IsFalse();
        await Assert.That(editing.IsAddingNew || editing.IsEditingItem).IsFalse();
        await Assert.That(editing.CurrentAddItem).IsNull();
        await Assert.That(editing.CurrentEditItem).IsNull();
        await Assert.That(editing.NewItemPlaceholderPosition).IsEqualTo(NewItemPlaceholderPosition.None);
        await Assert.That(((IItemProperties)proxy).ItemProperties).IsNull();
        await Assert.That(live.CanChangeLiveSorting || live.CanChangeLiveFiltering || live.CanChangeLiveGrouping).IsFalse();
        await Assert.That(live.IsLiveSorting).IsNull();
        await Assert.That(live.IsLiveFiltering).IsNull();
        await Assert.That(live.IsLiveGrouping).IsNull();
        var sorting = live.LiveSortingProperties;
        sorting.Add("Name");
        await Assert.That((object)live.LiveSortingProperties).IsSameReferenceAs(sorting);
        await Assert.That(live.LiveFilteringProperties.Count).IsEqualTo(0);
        await Assert.That(live.LiveGroupingProperties.Count).IsEqualTo(0);
        await Assert.That(() => editing.AddNewItem("new")).Throws<InvalidOperationException>();
        await Assert.That(() => live.IsLiveSorting = true).Throws<InvalidOperationException>();
    }

    /// <summary>Throwing registration handlers leave the foreign cache available without repeated notifications.</summary>
    /// <param name="collectionFailure">Whether the collection event throws.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ForeignRegistrationFailurePreservesCache(bool collectionFailure)
    {
        var items = new ArrayList { "item" };
        var foreign = new ForeignView(items);
        using var events = new RegistrationProbe(foreign, items);
        var expected = new InvalidOperationException("registration failure");
        if (collectionFailure)
        {
            events.OnCollection = _ => throw expected;
        }
        else
        {
            events.OnView = _ => throw expected;
        }

        await Assert.That(() => CollectionViewSource.GetDefaultView(foreign)).Throws<InvalidOperationException>();
        events.OnCollection = null;
        events.OnView = null;
        await Assert.That((object)CollectionViewSource.GetDefaultView(foreign)).IsSameReferenceAs(foreign);
        await Assert.That(events.Collections.Count).IsEqualTo(1);
        await Assert.That(events.Views.Count).IsEqualTo(1);
    }

    /// <summary>Both list-source aliases are cached before the single view registration callback.</summary>
    /// <param name="configured">Whether discovery uses a configured source owner.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ListSourceAliasesArePublishedBeforeViewEvent(bool configured)
    {
        var items = new ArrayList { "item" };
        var outer = new ListSource(items);
        var source = new CollectionViewSource();
        using var events = new RegistrationProbe(outer, items);
        ICollectionView? fromOuter = null;
        ICollectionView? fromList = null;
        ICollectionView? beforeReentry = null;
        events.OnView = _ =>
        {
            outer.Failure = new InvalidOperationException("cached aliases must not call GetList");
            if (!configured)
            {
                fromOuter = CollectionViewSource.GetDefaultView(outer);
                fromList = CollectionViewSource.GetDefaultView(items);
                return;
            }

            beforeReentry = source.View;
            source.Source = items;
            fromList = source.View;
            source.Source = outer;
            fromOuter = source.View;
        };
        if (configured)
        {
            source.Source = outer;
        }

        var result = configured ? source.View : CollectionViewSource.GetDefaultView(outer);
        await Assert.That((object?)beforeReentry).IsNull();
        await Assert.That((object)result).IsSameReferenceAs(fromOuter);
        await Assert.That((object)result).IsSameReferenceAs(fromList);
        await Assert.That(outer.Calls).IsEqualTo(1);
        await Assert.That(events.Collections.Count).IsEqualTo(1);
        await Assert.That((object)events.Collections[0].Collection).IsSameReferenceAs(items);
        await Assert.That(events.Views.Count).IsEqualTo(1);
        await Assert.That((object)events.Views[0].CollectionView).IsSameReferenceAs(result);
    }

    /// <summary>An existing backing view gains an outer alias without another registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ListSourceUsesExistingBackingViewWithoutAnotherEvent()
    {
        var items = new ArrayList { "item" };
        var outer = new ListSource(items);
        using var events = new RegistrationProbe(outer, items);
        var backing = CollectionViewSource.GetDefaultView(items);
        var alias = CollectionViewSource.GetDefaultView(outer);
        await Assert.That((object)alias).IsSameReferenceAs(backing);
        await Assert.That((object)CollectionViewSource.GetDefaultView(outer)).IsSameReferenceAs(backing);
        await Assert.That(outer.Calls).IsEqualTo(1);
        await Assert.That(events.Collections.Count).IsEqualTo(1);
        await Assert.That(events.Views.Count).IsEqualTo(1);
    }

    /// <summary>A bound non-enumerable outer source raises only its backing collection event.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BoundListSourceRegistersOnlyBackingCollection()
    {
        var items = new ArrayList { "item" };
        var owner = new ListSourceOwner(new ListSource(items));
        using var events = new RegistrationProbe(owner.Items, items);
        var source = new CollectionViewSource();
        try
        {
            _ = BindingOperations.SetBinding(source, CollectionViewSource.SourceProperty, new Binding("Items") { Source = owner });
            await Assert.That(source.Source).IsSameReferenceAs(owner.Items);
            await Assert.That((object)source.View.SourceCollection).IsSameReferenceAs(items);
            await Assert.That(events.Collections.Count).IsEqualTo(1);
            await Assert.That((object)events.Collections[0].Collection).IsSameReferenceAs(items);
            await Assert.That(events.Collections[0].Parent).IsSameReferenceAs(owner);
            await Assert.That(events.Views.Count).IsEqualTo(1);
        }
        finally
        {
            BindingOperations.ClearBinding(source, CollectionViewSource.SourceProperty);
        }
    }

    /// <summary>GetList failures can retry and backing discovery during GetList reuses the created view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ListSourceGetListFailureAndBackingReentryRecover()
    {
        var items = new ArrayList { "item" };
        const int expectedRetrievalCount = 2;
        var outer = new ListSource(items) { Failure = new InvalidOperationException("GetList failure") };
        using var events = new RegistrationProbe(outer, items);
        await Assert.That(() => CollectionViewSource.GetDefaultView(outer)).Throws<InvalidOperationException>();
        outer.Failure = null;
        ICollectionView? nested = null;
        outer.BeforeReturn = () => nested = CollectionViewSource.GetDefaultView(items);
        var recovered = CollectionViewSource.GetDefaultView(outer);
        await Assert.That((object)recovered).IsSameReferenceAs(nested);
        await Assert.That(outer.Calls).IsEqualTo(expectedRetrievalCount);
        await Assert.That(events.Collections.Count).IsEqualTo(1);
        await Assert.That(events.Views.Count).IsEqualTo(1);
    }

    /// <summary>Observes only the assigned source identities and their view's backing collection.</summary>
    private sealed class RegistrationProbe : IDisposable
    {
        /// <summary>The collection identity.</summary>
        private readonly object _source;

        /// <summary>The view's backing identity.</summary>
        private readonly IEnumerable _items;

        /// <summary>Initializes a new instance of the <see cref="RegistrationProbe"/> class.</summary>
        /// <param name="source">The collection identity.</param>
        /// <param name="items">The backing collection.</param>
        public RegistrationProbe(object source, IEnumerable items)
        {
            _source = source;
            _items = items;
            BindingOperations.CollectionRegistering += OnCollectionRegistering;
            BindingOperations.CollectionViewRegistering += OnViewRegistering;
        }

        /// <summary>Gets collection notifications.</summary>
        public List<CollectionRegisteringEventArgs> Collections { get; } = [];

        /// <summary>Gets concrete view notifications.</summary>
        public List<CollectionViewRegisteringEventArgs> Views { get; } = [];

        /// <summary>Gets or sets a collection callback.</summary>
        public Action<CollectionRegisteringEventArgs>? OnCollection { get; set; }

        /// <summary>Gets or sets a view callback.</summary>
        public Action<CollectionViewRegisteringEventArgs>? OnView { get; set; }

        /// <inheritdoc/>
        public void Dispose()
        {
            BindingOperations.CollectionRegistering -= OnCollectionRegistering;
            BindingOperations.CollectionViewRegistering -= OnViewRegistering;
        }

        /// <summary>Records assigned collection identities.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="args">The notification.</param>
        private void OnCollectionRegistering(object? sender, CollectionRegisteringEventArgs args)
        {
            _ = sender;
            if (!ReferenceEquals(args.Collection, _source) && !ReferenceEquals(args.Collection, _items))
            {
                return;
            }

            Collections.Add(args);
            OnCollection?.Invoke(args);
        }

        /// <summary>Records views over the assigned backing identity.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="args">The notification.</param>
        private void OnViewRegistering(object? sender, CollectionViewRegisteringEventArgs args)
        {
            _ = sender;
            if (!ReferenceEquals(args.CollectionView.SourceCollection, _items))
            {
                return;
            }

            Views.Add(args);
            OnView?.Invoke(args);
        }
    }

    /// <summary>A non-enumerable list source with observable retrieval boundaries.</summary>
    /// <param name="items">The backing list.</param>
    private sealed class ListSource(IList items) : IListSource
    {
        /// <summary>Gets the retrieval count.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets or sets the retrieval failure.</summary>
        public Exception? Failure { get; set; }

        /// <summary>Gets or sets the callback before a successful return.</summary>
        public Action? BeforeReturn { get; set; }

        /// <inheritdoc/>
        public bool ContainsListCollection => false;

        /// <inheritdoc/>
        public IList GetList()
        {
            Calls++;
            if (Failure is not null)
            {
                throw Failure;
            }

            BeforeReturn?.Invoke();
            return items;
        }
    }

    /// <summary>Provides a real binding producer for a non-enumerable source.</summary>
    /// <param name="items">The outer list source.</param>
    private sealed class ListSourceOwner(ListSource items)
    {
        /// <summary>Gets the outer list source.</summary>
        public ListSource Items { get; } = items;
    }

    /// <summary>A factory without the enumerable source contract required for admission.</summary>
    /// <param name="view">The foreign result.</param>
    private sealed class NonEnumerableFactory(ICollectionView view) : ICollectionViewFactory
    {
        /// <summary>Gets the factory invocation count.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public ICollectionView CreateView()
        {
            Calls++;
            return view;
        }
    }

    /// <summary>An enumerable factory returning a foreign view.</summary>
    /// <param name="view">The foreign result.</param>
    private sealed class ViewFactory(ICollectionView view) : ICollectionViewFactory, IEnumerable
    {
        /// <summary>Gets the factory invocation count.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public ICollectionView CreateView()
        {
            Calls++;
            return view;
        }

        /// <inheritdoc/>
        public IEnumerator GetEnumerator() => view.GetEnumerator();
    }

    /// <summary>A real foreign interface implementation composed with a list view.</summary>
    /// <param name="items">The backing list.</param>
    private sealed class ForeignView(IList items) : ICollectionView, INotifyPropertyChanged
    {
        /// <summary>The underlying implementation, deliberately not exposed as this view's type.</summary>
        private readonly ListCollectionView _inner = new(items);

        /// <inheritdoc/>
        event NotifyCollectionChangedEventHandler? INotifyCollectionChanged.CollectionChanged
        {
            add => ((INotifyCollectionChanged)_inner).CollectionChanged += value;
            remove => ((INotifyCollectionChanged)_inner).CollectionChanged -= value;
        }

        /// <inheritdoc/>
        event EventHandler? ICollectionView.CurrentChanged
        {
            add => _inner.CurrentChanged += value;
            remove => _inner.CurrentChanged -= value;
        }

        /// <inheritdoc/>
        event CurrentChangingEventHandler? ICollectionView.CurrentChanging
        {
            add => _inner.CurrentChanging += value;
            remove => _inner.CurrentChanging -= value;
        }

        /// <inheritdoc/>
        event PropertyChangedEventHandler? INotifyPropertyChanged.PropertyChanged
        {
            add => ((INotifyPropertyChanged)_inner).PropertyChanged += value;
            remove => ((INotifyPropertyChanged)_inner).PropertyChanged -= value;
        }

        /// <inheritdoc/>
        public CultureInfo Culture { get => _inner.Culture; set => _inner.Culture = value; }

        /// <inheritdoc/>
        public IEnumerable SourceCollection => _inner.SourceCollection;

        /// <inheritdoc/>
        public Predicate<object> Filter { get => _inner.Filter; set => _inner.Filter = value; }

        /// <inheritdoc/>
        public bool CanFilter => _inner.CanFilter;

        /// <inheritdoc/>
        public SortDescriptionCollection SortDescriptions => _inner.SortDescriptions;

        /// <inheritdoc/>
        public bool CanSort => _inner.CanSort;

        /// <inheritdoc/>
        public bool CanGroup => _inner.CanGroup;

        /// <inheritdoc/>
        public ObservableCollection<GroupDescription> GroupDescriptions => _inner.GroupDescriptions;

        /// <inheritdoc/>
        public ReadOnlyObservableCollection<object> Groups => _inner.Groups;

        /// <inheritdoc/>
        public bool IsEmpty => _inner.IsEmpty;

        /// <inheritdoc/>
        public object CurrentItem => _inner.CurrentItem;

        /// <inheritdoc/>
        public int CurrentPosition => _inner.CurrentPosition;

        /// <inheritdoc/>
        public bool IsCurrentAfterLast => _inner.IsCurrentAfterLast;

        /// <inheritdoc/>
        public bool IsCurrentBeforeFirst => _inner.IsCurrentBeforeFirst;

        /// <inheritdoc/>
        public bool Contains(object item) => _inner.Contains(item);

        /// <inheritdoc/>
        public IDisposable DeferRefresh() => _inner.DeferRefresh();

        /// <inheritdoc/>
        public bool MoveCurrentTo(object item) => _inner.MoveCurrentTo(item);

        /// <inheritdoc/>
        public bool MoveCurrentToFirst() => _inner.MoveCurrentToFirst();

        /// <inheritdoc/>
        public bool MoveCurrentToLast() => _inner.MoveCurrentToLast();

        /// <inheritdoc/>
        public bool MoveCurrentToNext() => _inner.MoveCurrentToNext();

        /// <inheritdoc/>
        public bool MoveCurrentToPosition(int position) => _inner.MoveCurrentToPosition(position);

        /// <inheritdoc/>
        public bool MoveCurrentToPrevious() => _inner.MoveCurrentToPrevious();

        /// <inheritdoc/>
        public void Refresh() => _inner.Refresh();

        /// <inheritdoc/>
        public IEnumerator GetEnumerator() => ((IEnumerable)_inner).GetEnumerator();
    }
}
