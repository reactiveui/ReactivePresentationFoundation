// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks owner-scoped lazy currency initialization through real collection views.</summary>
[NotInParallel]
public sealed class CollectionViewCurrencyInitializationTests
{
    /// <summary>The first item in each isolated fixture.</summary>
    private const string FirstItem = "first";

    /// <summary>The last item in each isolated fixture.</summary>
    private const string LastItem = "last";

    /// <summary>Registration currency survives source publication until the first public getter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FirstGetterInitializesOnceAfterRegistration()
    {
        var items = new ArrayList { FirstItem, LastItem };
        var view = new CountingView(items);
        var factory = new ViewFactory(view);
        using var probe = new RegistrationProbe(items);
        var source = new CollectionViewSource { Source = factory };
        await Assert.That(source.GetValue(CollectionViewSource.ViewProperty)).IsSameReferenceAs(view);
        await Assert.That(view.CurrentItem).IsEqualTo(LastItem);
        await Assert.That(view.FirstCalls).IsEqualTo(0);
        await Assert.That((object)source.View).IsSameReferenceAs(view);
        await Assert.That(view.FirstCalls).IsEqualTo(1);
        await Assert.That(view.CurrentItem).IsEqualTo(FirstItem);
        _ = view.MoveCurrentToLast();
        await Assert.That((object)source.View).IsSameReferenceAs(view);
        await Assert.That(view.FirstCalls).IsEqualTo(1);
        await Assert.That(view.CurrentItem).IsEqualTo(LastItem);
        await Assert.That(probe.Count).IsEqualTo(1);
        await Assert.That(probe.Sender).IsNull();
    }

    /// <summary>Returning to an initialized source retains its record and current item.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReturningSourceRetainsInitializedRecord()
    {
        var items = new ArrayList { FirstItem, LastItem };
        var view = new CountingView(items);
        var factory = new ViewFactory(view);
        var source = new CollectionViewSource { Source = factory };
        _ = source.View;
        _ = view.MoveCurrentToLast();
        source.Source = new ArrayList { "other" };
        source.Source = factory;
        await Assert.That((object)source.View).IsSameReferenceAs(view);
        await Assert.That(view.FirstCalls).IsEqualTo(1);
        await Assert.That(view.CurrentItem).IsEqualTo(LastItem);
        await Assert.That(factory.Calls).IsEqualTo(1);
    }

    /// <summary>List-source and backing aliases share their owner's initialization state.</summary>
    /// <param name="outerFirst">Whether discovery starts with the outer list source.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ListAliasesRetainInitializedRecord(bool outerFirst)
    {
        var items = new ArrayList { FirstItem, LastItem };
        var outer = new ListSource(items);
        using var probe = new RegistrationProbe(items);
        var source = new CollectionViewSource { Source = outerFirst ? outer : items };
        var view = source.View;
        await Assert.That(view.CurrentItem).IsEqualTo(FirstItem);
        _ = view.MoveCurrentToLast();
        source.Source = outerFirst ? items : outer;
        await Assert.That((object)source.View).IsSameReferenceAs(view);
        await Assert.That(view.CurrentItem).IsEqualTo(LastItem);
        source.Source = outerFirst ? outer : items;
        await Assert.That((object)source.View).IsSameReferenceAs(view);
        await Assert.That(view.CurrentItem).IsEqualTo(LastItem);
        await Assert.That(outer.Calls).IsEqualTo(1);
        await Assert.That(probe.Count).IsEqualTo(1);
    }

    /// <summary>Two owners initialize independently even when a factory returns the same concrete view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SharedConcreteViewHasIndependentOwnerRecords()
    {
        const int expectedOwners = 2;
        var view = new CountingView(new ArrayList { FirstItem, LastItem });
        var factory = new ViewFactory(view);
        var first = new CollectionViewSource { Source = factory };
        var second = new CollectionViewSource { Source = factory };
        _ = first.View;
        _ = view.MoveCurrentToLast();
        await Assert.That((object)second.View).IsSameReferenceAs(view);
        await Assert.That(view.FirstCalls).IsEqualTo(expectedOwners);
        await Assert.That(view.CurrentItem).IsEqualTo(FirstItem);
        _ = view.MoveCurrentToLast();
        _ = first.View;
        _ = second.View;
        await Assert.That(view.FirstCalls).IsEqualTo(expectedOwners);
        await Assert.That(view.CurrentItem).IsEqualTo(LastItem);
        await Assert.That(factory.Calls).IsEqualTo(expectedOwners);
    }

    /// <summary>Default-view lookups never initialize currency, including cache hits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultLookupPreservesRegistrationAndUserCurrency()
    {
        var items = new ArrayList { FirstItem, LastItem };
        var view = new CountingView(items);
        var factory = new ViewFactory(view);
        using var probe = new RegistrationProbe(items);
        await Assert.That((object)CollectionViewSource.GetDefaultView(factory)).IsSameReferenceAs(view);
        await Assert.That(view.CurrentItem).IsEqualTo(LastItem);
        await Assert.That((object)CollectionViewSource.GetDefaultView(factory)).IsSameReferenceAs(view);
        await Assert.That(view.FirstCalls).IsEqualTo(0);
        _ = view.MoveCurrentToPosition(0);
        await Assert.That((object)CollectionViewSource.GetDefaultView(factory)).IsSameReferenceAs(view);
        await Assert.That(view.CurrentItem).IsEqualTo(FirstItem);
        await Assert.That(view.FirstCalls).IsEqualTo(0);
        await Assert.That(factory.Calls).IsEqualTo(1);
    }

    /// <summary>A throwing foreign initializer retains its proxy record and retries the next getter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignInitializationExceptionRetriesWithoutRegistration()
    {
        const int expectedAttempts = 2;
        var items = new ArrayList { FirstItem, LastItem };
        var foreign = new ForeignView(items) { Failure = new InvalidOperationException("currency failure") };
        var factory = new ViewFactory(foreign);
        using var probe = new RegistrationProbe(items);
        var source = new CollectionViewSource { Source = factory };
        var proxy = source.GetValue(CollectionViewSource.ViewProperty);
        await Assert.That(() => source.View).Throws<InvalidOperationException>();
        await Assert.That(foreign.FirstCalls).IsEqualTo(1);
        await Assert.That(source.GetValue(CollectionViewSource.ViewProperty)).IsSameReferenceAs(proxy);
        await Assert.That(foreign.CurrentItem).IsEqualTo(LastItem);
        foreign.Failure = null;
        await Assert.That((object)source.View).IsSameReferenceAs(foreign);
        await Assert.That(foreign.FirstCalls).IsEqualTo(expectedAttempts);
        await Assert.That(foreign.CurrentItem).IsEqualTo(FirstItem);
        _ = foreign.MoveCurrentToLast();
        _ = source.View;
        await Assert.That(foreign.FirstCalls).IsEqualTo(expectedAttempts);
        await Assert.That(foreign.CurrentItem).IsEqualTo(LastItem);
        await Assert.That(factory.Calls).IsEqualTo(1);
        await Assert.That(probe.Count).IsEqualTo(1);
        await Assert.That(probe.Sender).IsNull();
    }

    /// <summary>Foreign initialization notifications preserve the concrete proxy sender.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignInitializationUsesProxyCurrencySender()
    {
        var items = new ArrayList { FirstItem, LastItem };
        var foreign = new ForeignView(items);
        using var probe = new RegistrationProbe(items);
        var source = new CollectionViewSource { Source = new ViewFactory(foreign) };
        var proxy = (ICollectionView)source.GetValue(CollectionViewSource.ViewProperty);
        object? sender = null;
        EventHandler changed = (value, _) => sender = value;
        proxy.CurrentChanged += changed;
        try
        {
            await Assert.That((object)source.View).IsSameReferenceAs(foreign);
            await Assert.That(sender).IsSameReferenceAs(proxy);
            await Assert.That(ReferenceEquals(proxy, foreign)).IsFalse();
            await Assert.That(foreign.FirstCalls).IsEqualTo(1);
        }
        finally
        {
            proxy.CurrentChanged -= changed;
        }
    }

    /// <summary>Cancellation still completes initialization and prevents a later retry.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanceledForeignInitializationIsNotRetried()
    {
        var items = new ArrayList { FirstItem, LastItem };
        var foreign = new ForeignView(items);
        using var probe = new RegistrationProbe(items);
        var source = new CollectionViewSource { Source = new ViewFactory(foreign) };
        CurrentChangingEventHandler cancel = static (_, args) => args.Cancel = true;
        ((ICollectionView)foreign).CurrentChanging += cancel;
        try
        {
            await Assert.That((object)source.View).IsSameReferenceAs(foreign);
            await Assert.That(foreign.FirstCalls).IsEqualTo(1);
            await Assert.That(foreign.CurrentItem).IsEqualTo(LastItem);
        }
        finally
        {
            ((ICollectionView)foreign).CurrentChanging -= cancel;
        }

        _ = source.View;
        await Assert.That(foreign.FirstCalls).IsEqualTo(1);
        await Assert.That(foreign.CurrentItem).IsEqualTo(LastItem);
    }

    /// <summary>A getter resolves the current source while returning the captured old published view.</summary>
    /// <param name="initialization">Whether the source change is inside initialization.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task DeferredSourceGetterInitializesNewRecordWithoutPublishing(bool initialization)
    {
        var oldView = new CountingView(new ArrayList { FirstItem, LastItem });
        var newView = new CountingView(new ArrayList { FirstItem, LastItem }) { Culture = CultureInfo.GetCultureInfo("fr-FR") };
        var newFactory = new ViewFactory(newView);
        var source = new CollectionViewSource { Culture = CultureInfo.InvariantCulture, Source = new ViewFactory(oldView) };
        using (DeferSource(source, initialization))
        {
            source.Source = newFactory;
            var originalCulture = newView.Culture;
            await Assert.That((object)source.View).IsSameReferenceAs(oldView);
            await Assert.That(source.GetValue(CollectionViewSource.ViewProperty)).IsSameReferenceAs(oldView);
            await Assert.That(newFactory.Calls).IsEqualTo(1);
            await Assert.That(newView.FirstCalls).IsEqualTo(1);
            await Assert.That(oldView.FirstCalls).IsEqualTo(0);
            await Assert.That(newView.Culture).IsSameReferenceAs(originalCulture);
            _ = newView.MoveCurrentToLast();
            _ = source.View;
            await Assert.That(newView.FirstCalls).IsEqualTo(1);
        }

        await Assert.That((object)source.View).IsSameReferenceAs(newView);
        await Assert.That(newView.FirstCalls).IsEqualTo(1);
        await Assert.That(newView.CurrentItem).IsEqualTo(LastItem);
        await Assert.That(newView.Culture.Name).IsEqualTo(CultureInfo.InvariantCulture.Name);
    }

    /// <summary>An already initialized old view prevents current-source lookup during a deferred change.</summary>
    /// <param name="initialization">Whether the source change is inside initialization.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task InitializedOldViewSkipsDeferredCurrentSourceLookup(bool initialization)
    {
        var oldView = new CountingView(new ArrayList { FirstItem, LastItem });
        var newView = new CountingView(new ArrayList { FirstItem, LastItem });
        var factory = new ViewFactory(newView);
        var source = new CollectionViewSource { Source = new ViewFactory(oldView) };
        _ = source.View;
        _ = oldView.MoveCurrentToLast();
        using (DeferSource(source, initialization))
        {
            source.Source = factory;
            await Assert.That((object)source.View).IsSameReferenceAs(oldView);
            await Assert.That(factory.Calls).IsEqualTo(0);
            await Assert.That(oldView.FirstCalls).IsEqualTo(1);
            await Assert.That(oldView.CurrentItem).IsEqualTo(LastItem);
        }

        await Assert.That(factory.Calls).IsEqualTo(1);
        await Assert.That(newView.FirstCalls).IsEqualTo(0);
        await Assert.That((object)source.View).IsSameReferenceAs(newView);
        await Assert.That(newView.FirstCalls).IsEqualTo(1);
    }

    /// <summary>Reentrant source publication during currency movement cannot replace the captured return value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CurrencyReentryReturnsCapturedView()
    {
        var oldView = new CountingView(new ArrayList { FirstItem, LastItem });
        var newView = new CountingView(new ArrayList { FirstItem, LastItem });
        var source = new CollectionViewSource { Source = new ViewFactory(oldView) };
        var factory = new ViewFactory(newView);
        oldView.BeforeFirst = () => source.Source = factory;
        await Assert.That((object)source.View).IsSameReferenceAs(oldView);
        await Assert.That(source.GetValue(CollectionViewSource.ViewProperty)).IsSameReferenceAs(newView);
        await Assert.That(oldView.FirstCalls).IsEqualTo(1);
        await Assert.That(newView.FirstCalls).IsEqualTo(0);
        await Assert.That((object)source.View).IsSameReferenceAs(newView);
        await Assert.That(newView.FirstCalls).IsEqualTo(0);
        await Assert.That(factory.Calls).IsEqualTo(1);
    }

    /// <summary>Creates the requested real source deferral.</summary>
    /// <param name="source">The source owner.</param>
    /// <param name="initialization">Whether to use initialization.</param>
    /// <returns>The scope that ends the source deferral.</returns>
    private static IDisposable DeferSource(CollectionViewSource source, bool initialization)
    {
        if (!initialization)
        {
            return source.DeferRefresh();
        }

        var target = (ISupportInitialize)source;
        target.BeginInit();
        return new InitializationScope(target);
    }

    /// <summary>Ends a real initialization scope.</summary>
    /// <param name="target">The initialized source.</param>
    private sealed class InitializationScope(ISupportInitialize target) : IDisposable
    {
        /// <inheritdoc/>
        public void Dispose() => target.EndInit();
    }

    /// <summary>Counts actual first-item requests while retaining real view behavior.</summary>
    /// <param name="items">The unique backing collection.</param>
    private sealed class CountingView(IList items) : CollectionView(items)
    {
        /// <summary>Gets the number of initialization requests.</summary>
        public int FirstCalls { get; private set; }

        /// <summary>Gets or sets a callback before the actual currency move.</summary>
        public Action? BeforeFirst { get; set; }

        /// <inheritdoc/>
        public override bool MoveCurrentToFirst()
        {
            FirstCalls++;
            BeforeFirst?.Invoke();
            return base.MoveCurrentToFirst();
        }
    }

    /// <summary>Returns a real view through the admitted enumerable factory source contract.</summary>
    /// <param name="view">The view result.</param>
    private sealed class ViewFactory(ICollectionView view) : ICollectionViewFactory, IEnumerable
    {
        /// <summary>Gets the number of factory calls.</summary>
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

    /// <summary>Exposes a backing list through the canonical list-source contract.</summary>
    /// <param name="items">The backing list.</param>
    private sealed class ListSource(IList items) : IListSource
    {
        /// <summary>Gets the retrieval count.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public bool ContainsListCollection => false;

        /// <inheritdoc/>
        public IList GetList()
        {
            Calls++;
            return items;
        }
    }

    /// <summary>Observes registration only for a unique backing identity and selects its last item.</summary>
    private sealed class RegistrationProbe : IDisposable
    {
        /// <summary>The unique backing identity.</summary>
        private readonly IEnumerable _items;

        /// <summary>Initializes a new instance of the <see cref="RegistrationProbe"/> class.</summary>
        /// <param name="items">The unique backing identity.</param>
        public RegistrationProbe(IEnumerable items)
        {
            _items = items;
            BindingOperations.CollectionViewRegistering += OnView;
        }

        /// <summary>Gets the registration count.</summary>
        public int Count { get; private set; }

        /// <summary>Gets the actual canonical event sender.</summary>
        public object? Sender { get; private set; }

        /// <inheritdoc/>
        public void Dispose() => BindingOperations.CollectionViewRegistering -= OnView;

        /// <summary>Records the matching concrete registration and establishes pre-getter currency.</summary>
        /// <param name="sender">The actual event sender.</param>
        /// <param name="args">The registered concrete view.</param>
        private void OnView(object? sender, CollectionViewRegisteringEventArgs args)
        {
            if (!ReferenceEquals(args.CollectionView.SourceCollection, _items))
            {
                return;
            }

            Sender = sender;
            Count++;
            _ = args.CollectionView.MoveCurrentToLast();
        }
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

        /// <summary>Gets initialization attempts, including failures.</summary>
        public int FirstCalls { get; private set; }

        /// <summary>Gets or sets the failure injected at the foreign currency boundary.</summary>
        public Exception? Failure { get; set; }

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
        public bool MoveCurrentToFirst()
        {
            FirstCalls++;
            if (Failure is not null)
            {
                throw Failure;
            }

            return _inner.MoveCurrentToFirst();
        }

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
