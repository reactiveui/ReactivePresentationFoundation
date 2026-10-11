// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks canonical requested collection-view types and initialization callbacks.</summary>
[NotInParallel]
public sealed partial class CollectionViewSourceTypeSelectionTests
{
    /// <summary>The last item used to detect unwanted currency resets.</summary>
    private const string LastItem = "last";

    /// <summary>The first item used by source fixtures.</summary>
    private const string FirstItem = "first";

    /// <summary>The number of expected constructor-hook parameters.</summary>
    private const int HookParameterCount = 2;

    /// <summary>The number of changes made by the reentrant hook.</summary>
    private const int ReentrantChanges = 2;

    /// <summary>The dependency property and its virtual hook expose the canonical public surface.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MetadataAndHookHaveCanonicalShape()
    {
        var property = CollectionViewSource.CollectionViewTypeProperty;
        var hook = typeof(CollectionViewSource).GetMethod("OnCollectionViewTypeChanged", BindingFlags.Instance | BindingFlags.NonPublic);
        await Assert.That(property.Name).IsEqualTo(nameof(CollectionViewSource.CollectionViewType));
        await Assert.That(property.PropertyType).IsEqualTo(typeof(Type));
        await Assert.That(property.OwnerType).IsEqualTo(typeof(CollectionViewSource));
        await Assert.That(property.DefaultMetadata.DefaultValue).IsNull();
        await Assert.That(property.GetMetadata(typeof(CollectionViewSource))).IsTypeOf<FrameworkPropertyMetadata>();
        await Assert.That(CollectionViewSource.SourceProperty.GetMetadata(typeof(CollectionViewSource))).IsTypeOf<FrameworkPropertyMetadata>();
        await Assert.That(CollectionViewSource.ViewProperty.GetMetadata(typeof(CollectionViewSource))).IsTypeOf<FrameworkPropertyMetadata>();
        await Assert.That(property.ReadOnly).IsFalse();
        await Assert.That(new CollectionViewSource().CollectionViewType).IsNull();
        await Assert.That(hook).IsNotNull();
        await Assert.That(hook!.IsFamily && hook.IsVirtual && !hook.IsFinal).IsTrue();
        await Assert.That(hook.ReturnType).IsEqualTo(typeof(void));
        var parameters = hook.GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(HookParameterCount);
        await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(Type));
        await Assert.That(parameters[1].ParameterType).IsEqualTo(typeof(Type));
    }

    /// <summary>Types outside the view interface fail validation without publishing or calling the hook.</summary>
    /// <param name="type">The rejected type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(typeof(string))]
    [Arguments(typeof(object))]
    public async Task InvalidTypeIsRejectedBeforePublication(Type type)
    {
        var source = new ObservingSource();
        ((ISupportInitialize)source).BeginInit();
        await Assert.That(() => source.CollectionViewType = type).Throws<ArgumentException>();
        await Assert.That(source.CollectionViewType).IsNull();
        await Assert.That(source.Changes).IsEqualTo(0);
    }

    /// <summary>Refresh deferral does not authorize changing an initialization-only property.</summary>
    /// <param name="deferred">Whether refresh is deferred.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TypeChangeOutsideInitializationThrowsAfterPublication(bool deferred)
    {
        var source = new ObservingSource();
        using var token = deferred ? source.DeferRefresh() : null;
        var failure = await Assert.That(() => source.CollectionViewType = typeof(EnumerableView)).Throws<InvalidOperationException>();
        await Assert.That(failure!.Message).IsEqualTo("CollectionViewType property can only be set during initialization.");
        await Assert.That(source.CollectionViewType).IsEqualTo(typeof(EnumerableView));
        await Assert.That(source.Changes).IsEqualTo(0);
    }

    /// <summary>An equal value has no callback even after initialization has ended.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EqualTypeAssignmentDoesNotInvokeHook()
    {
        var source = new ObservingSource();
        var initialization = (ISupportInitialize)source;
        initialization.BeginInit();
        source.CollectionViewType = typeof(EnumerableView);
        initialization.EndInit();
        source.CollectionViewType = typeof(EnumerableView);
        await Assert.That(source.Changes).IsEqualTo(1);
    }

    /// <summary>Repeated BeginInit calls end at the first EndInit.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RepeatedBeginInitDoesNotNestTypePermission()
    {
        var source = new CollectionViewSource();
        var initialization = (ISupportInitialize)source;
        initialization.BeginInit();
        initialization.BeginInit();
        source.CollectionViewType = typeof(EnumerableView);
        initialization.EndInit();
        await Assert.That(() => source.CollectionViewType = typeof(ListView)).Throws<InvalidOperationException>();
    }

    /// <summary>The hook sees the accepted type and previous view before deferred creation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TypeHookRunsBeforeDiscovery()
    {
        var source = new ObservingSource();
        var initialization = (ISupportInitialize)source;
        var items = new ArrayList { FirstItem };
        Type? oldType = typeof(object);
        Type? newType = null;
        object? observedView = items;
        initialization.BeginInit();
        source.Source = items;
        source.Changed = (oldValue, newValue) =>
        {
            oldType = oldValue;
            newType = newValue;
            observedView = source.GetValue(CollectionViewSource.ViewProperty);
        };
        source.CollectionViewType = typeof(EnumerableView);
        await Assert.That(oldType).IsNull();
        await Assert.That(newType).IsEqualTo(typeof(EnumerableView));
        await Assert.That(observedView).IsNull();
        await Assert.That(source.View).IsNull();
        initialization.EndInit();
        await Assert.That(source.View.GetType()).IsEqualTo(typeof(EnumerableView));
    }

    /// <summary>A throwing hook leaves the accepted type available for later initialization completion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingTypeHookPreservesAcceptedTypeWithoutDiscovery()
    {
        var source = new ObservingSource();
        var initialization = (ISupportInitialize)source;
        var expected = new InvalidOperationException("hook failure");
        initialization.BeginInit();
        source.Source = new ArrayList { FirstItem };
        source.Changed = (_, _) => throw expected;
        var failure = await Assert.That(() => source.CollectionViewType = typeof(EnumerableView)).Throws<InvalidOperationException>();
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(source.CollectionViewType).IsEqualTo(typeof(EnumerableView));
        await Assert.That(source.GetValue(CollectionViewSource.ViewProperty)).IsNull();
        source.Changed = null;
        initialization.EndInit();
        await Assert.That(source.View.GetType()).IsEqualTo(typeof(EnumerableView));
    }

    /// <summary>Nested type changes supersede the outer hook before view selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantTypeHookSelectsLatestType()
    {
        var source = new ObservingSource();
        var initialization = (ISupportInitialize)source;
        initialization.BeginInit();
        source.Source = new ArrayList { FirstItem };
        source.Changed = (_, newType) =>
        {
            if (newType != typeof(EnumerableView))
            {
                return;
            }

            source.CollectionViewType = typeof(ListView);
        };
        source.CollectionViewType = typeof(EnumerableView);
        initialization.EndInit();
        await Assert.That(source.CollectionViewType).IsEqualTo(typeof(ListView));
        await Assert.That(source.View.GetType()).IsEqualTo(typeof(ListView));
        await Assert.That(source.Changes).IsEqualTo(ReentrantChanges);
    }
}

/// <summary>Checks custom constructor selection and owner-specific cache behavior.</summary>
public sealed partial class CollectionViewSourceTypeSelectionTests
{
    /// <summary>Public constructors accepting an enumerable, list, or object receive the actual source.</summary>
    /// <param name="type">The requested concrete view type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(typeof(EnumerableView))]
    [Arguments(typeof(ListView))]
    [Arguments(typeof(ObjectView))]
    public async Task PublicCompatibleConstructorReceivesSource(Type type)
    {
        var items = new ArrayList { FirstItem };
        var source = CreateSource(items, type);
        await Assert.That(source.View.GetType()).IsEqualTo(type);
        await Assert.That((object)source.View.SourceCollection).IsSameReferenceAs(items);
    }

    /// <summary>A requested type takes precedence over the source's default factory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RequestedTypePrecedesFactoryAndLeavesDefaultViewIndependent()
    {
        var factory = new ViewFactory();
        var source = CreateSource(factory, typeof(EnumerableView));
        await Assert.That(source.View.GetType()).IsEqualTo(typeof(EnumerableView));
        await Assert.That((object)source.View.SourceCollection).IsSameReferenceAs(factory);
        await Assert.That(factory.Calls).IsEqualTo(0);
        await Assert.That(CollectionViewSource.GetDefaultView(factory).GetType()).IsEqualTo(typeof(ListCollectionView));
        await Assert.That(factory.Calls).IsEqualTo(1);
        await Assert.That(source.View.GetType()).IsEqualTo(typeof(EnumerableView));
    }

    /// <summary>List sources pass their backing list to the requested constructor and share its cached view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ListSourceCustomConstructionUsesBackingListAndCachesBothAliases()
    {
        var backing = new ArrayList { FirstItem, LastItem };
        var outer = new ListSourceFactory(backing);
        var source = CreateSource(outer, typeof(ListView));
        var view = source.View;
        await Assert.That((object)view.SourceCollection).IsSameReferenceAs(backing);
        await Assert.That(outer.FactoryCalls).IsEqualTo(0);
        _ = view.MoveCurrentToLast();
        source.Source = backing;
        await Assert.That((object)source.View).IsSameReferenceAs(view);
        await Assert.That(source.View.CurrentItem).IsEqualTo(LastItem);
        source.Source = outer;
        await Assert.That((object)source.View).IsSameReferenceAs(view);
        await Assert.That(outer.ListCalls).IsEqualTo(1);
    }

    /// <summary>Without a requested type, the outer list source's factory wins after list resolution.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullRequestedTypeUsesOuterListSourceFactory()
    {
        var outer = new ListSourceFactory(new ArrayList { FirstItem });
        var source = new CollectionViewSource { Source = outer };
        await Assert.That((object)source.View).IsSameReferenceAs(outer.Created);
        await Assert.That(outer.FactoryCalls).IsEqualTo(1);
        await Assert.That(outer.ListCalls).IsEqualTo(1);
    }

    /// <summary>Changing the requested type rejects an incompatible owner cache, including assignable base types.</summary>
    /// <param name="requestedType">The incompatible requested type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(typeof(ListView))]
    [Arguments(typeof(CollectionView))]
    [Arguments(typeof(ICollectionView))]
    public async Task CachedConcreteTypeMustMatchExactly(Type requestedType)
    {
        var source = CreateSource(new ArrayList { FirstItem }, typeof(EnumerableView));
        var original = source.View;
        var initialization = (ISupportInitialize)source;
        initialization.BeginInit();
        source.CollectionViewType = requestedType;
        var failure = await Assert.That(initialization.EndInit).Throws<ArgumentException>();
        await Assert.That(failure!.Message).IsEqualTo($"Cannot get CollectionView of type '{requestedType}' for CollectionViewSource that already uses type '{typeof(EnumerableView)}'.");
        await Assert.That(source.GetValue(CollectionViewSource.ViewProperty)).IsSameReferenceAs(original);
    }

    /// <summary>An incompatible existing backing-list view fails before creating a list-source alias.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExistingBackingAliasRejectsMismatchedRequestedType()
    {
        var backing = new ArrayList { FirstItem };
        var source = CreateSource(backing, typeof(EnumerableView));
        var outer = new ListSourceFactory(backing);
        var initialization = (ISupportInitialize)source;
        initialization.BeginInit();
        source.Source = outer;
        source.CollectionViewType = typeof(ListView);
        await Assert.That(initialization.EndInit).Throws<ArgumentException>();
        await Assert.That(outer.ListCalls).IsEqualTo(1);
        await Assert.That(outer.FactoryCalls).IsEqualTo(0);
    }

    /// <summary>Changing a pending custom type back to null restores factory selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullTypeRestoresNormalSelectionBeforeDiscovery()
    {
        var factory = new ViewFactory();
        var source = new CollectionViewSource();
        var initialization = (ISupportInitialize)source;
        initialization.BeginInit();
        source.CollectionViewType = typeof(EnumerableView);
        source.CollectionViewType = null!;
        source.Source = factory;
        initialization.EndInit();
        await Assert.That((object)source.View).IsSameReferenceAs(factory.Created);
        await Assert.That(factory.Calls).IsEqualTo(1);
    }

    /// <summary>An existing concrete backing view is validated before the direct-view shortcut returns it.</summary>
    /// <param name="matching">Whether the requested type matches the concrete backing view.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ExistingConcreteBackingViewValidatesRequestedType(bool matching)
    {
        var view = new DirectListView(new ArrayList { FirstItem });
        var outer = new ListSourceFactory(view);
        if (matching)
        {
            var source = CreateSource(outer, typeof(DirectListView));
            await Assert.That((object)source.View).IsSameReferenceAs(view);
            await Assert.That(outer.FactoryCalls).IsEqualTo(0);
        }
        else
        {
            await Assert.That(() => CreateSource(outer, typeof(EnumerableView))).Throws<ArgumentException>();
            await Assert.That(outer.FactoryCalls).IsEqualTo(0);
        }
    }

    /// <summary>Initializes a source with its requested type without early discovery.</summary>
    /// <param name="items">The source collection.</param>
    /// <param name="type">The requested view type.</param>
    /// <returns>The initialized owner.</returns>
    private static CollectionViewSource CreateSource(object items, Type type)
    {
        var source = new CollectionViewSource();
        var initialization = (ISupportInitialize)source;
        initialization.BeginInit();
        source.CollectionViewType = type;
        source.Source = items;
        initialization.EndInit();
        return source;
    }
}

/// <summary>Checks failure wrappers, proxy cache validation and one-time registration.</summary>
public sealed partial class CollectionViewSourceTypeSelectionTests
{
    /// <summary>A missing compatible constructor is wrapped with the canonical argument exception.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingConstructorIsWrappedWithCollectionType()
    {
        var items = new ArrayList { FirstItem };
        var failure = await Assert.That(() => CreateSource(items, typeof(MissingConstructorView))).Throws<ArgumentException>();
        await Assert.That(failure!.Message).IsEqualTo($"'{nameof(MissingConstructorView)}' does not have a constructor that accepts collection type '{items.GetType()}'.");
        await Assert.That(failure.InnerException!.GetType()).IsEqualTo(typeof(MissingMethodException));
    }

    /// <summary>Constructor body failures retain the reflection invocation wrapper.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConstructorFailureRetainsTargetInvocationException()
    {
        var failure = await Assert.That(static () => CreateSource(new ArrayList(), typeof(ThrowingView))).Throws<TargetInvocationException>();
        await Assert.That(failure!.InnerException!.GetType()).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(failure.InnerException.Message).IsEqualTo("constructor failure");
    }

    /// <summary>Interface types pass property validation; construction is a separate discovery concern.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InterfaceTypePassesDependencyPropertyValidation()
    {
        var source = new CollectionViewSource();
        var initialization = (ISupportInitialize)source;
        initialization.BeginInit();
        source.CollectionViewType = typeof(ICollectionView);
        initialization.EndInit();
        await Assert.That(source.CollectionViewType).IsEqualTo(typeof(ICollectionView));
        await Assert.That(source.View).IsNull();
    }

    /// <summary>Cached foreign custom views are compared by their unwrapped exact runtime type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CachedForeignViewValidatesUnwrappedType()
    {
        var source = CreateSource(new ArrayList { FirstItem }, typeof(ForeignView));
        var original = source.View;
        var initialization = (ISupportInitialize)source;
        initialization.BeginInit();
        initialization.EndInit();
        await Assert.That((object)source.View).IsSameReferenceAs(original);
        await Assert.That(source.View.GetType()).IsEqualTo(typeof(ForeignView));
        initialization.BeginInit();
        source.CollectionViewType = typeof(ICollectionView);
        await Assert.That(initialization.EndInit).Throws<ArgumentException>();
    }

    /// <summary>Repeated discovery and lazy currency initialization do not recreate or re-register a custom view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CustomViewRegistersOnceAndRetainsInitializedCurrency()
    {
        var items = new ArrayList { FirstItem, LastItem };
        var registrations = 0;
        CollectionView? registered = null;
        EventHandler<CollectionViewRegisteringEventArgs> handler = (_, args) =>
        {
            if (!ReferenceEquals(args.CollectionView.SourceCollection, items))
            {
                return;
            }

            registrations++;
            registered = args.CollectionView;
            _ = registered.MoveCurrentToLast();
        };
        BindingOperations.CollectionViewRegistering += handler;
        try
        {
            var source = CreateSource(items, typeof(EnumerableView));
            await Assert.That(registered!.CurrentItem).IsEqualTo(LastItem);
            var view = source.View;
            await Assert.That(view.CurrentPosition).IsEqualTo(0);
            _ = view.MoveCurrentToLast();
            ((ISupportInitialize)source).EndInit();
            await Assert.That((object)source.View).IsSameReferenceAs(view);
            await Assert.That(source.View.CurrentItem).IsEqualTo(LastItem);
            await Assert.That(source.View.GetType()).IsEqualTo(typeof(EnumerableView));
            await Assert.That(registrations).IsEqualTo(1);
        }
        finally
        {
            BindingOperations.CollectionViewRegistering -= handler;
        }
    }

    /// <summary>A custom view with a public enumerable constructor.</summary>
    /// <param name="items">The collection constructor argument.</param>
    public sealed class EnumerableView(IEnumerable items) : CollectionView(items)
    {
        /// <summary>Gets the constructor input.</summary>
        public object Input { get; } = items;
    }

    /// <summary>A custom view with a public list constructor.</summary>
    /// <param name="items">The collection constructor argument.</param>
    public sealed class ListView(IList items) : ListCollectionView(items)
    {
        /// <summary>Gets the constructor input.</summary>
        public object Input { get; } = items;
    }

    /// <summary>A custom view with a public object constructor.</summary>
    /// <param name="items">The collection constructor argument.</param>
    public sealed class ObjectView(object items) : CollectionView((IEnumerable)items)
    {
        /// <summary>Gets the constructor input.</summary>
        public object Input { get; } = items;
    }

    /// <summary>A valid view type lacking the required constructor signature.</summary>
    public sealed class MissingConstructorView : CollectionView
    {
        /// <summary>Initializes a new instance of the <see cref="MissingConstructorView"/> class.</summary>
        public MissingConstructorView()
            : base(new ArrayList())
        {
        }
    }

    /// <summary>A view whose compatible public constructor fails.</summary>
    public sealed class ThrowingView : CollectionView
    {
        /// <summary>Initializes a new instance of the <see cref="ThrowingView"/> class.</summary>
        /// <param name="items">The constructor collection.</param>
        public ThrowingView(IEnumerable items)
            : base(items) => throw new InvalidOperationException("constructor failure");
    }
}

/// <summary>Provides isolated source and foreign-view fixtures.</summary>
public sealed partial class CollectionViewSourceTypeSelectionTests
{
    /// <summary>An enumerable factory whose calls expose selection precedence.</summary>
    private sealed class ViewFactory : ICollectionViewFactory, IEnumerable
    {
        /// <summary>The factory's backing list.</summary>
        private readonly ArrayList _items = [FirstItem, LastItem];

        /// <summary>Gets the factory invocation count.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last factory-created view.</summary>
        public ICollectionView? Created { get; private set; }

        /// <inheritdoc/>
        public ICollectionView CreateView()
        {
            Calls++;
            return Created = new ListCollectionView(_items);
        }

        /// <inheritdoc/>
        public IEnumerator GetEnumerator() => _items.GetEnumerator();
    }

    /// <summary>A list source with an independent default factory.</summary>
    /// <param name="items">The backing list.</param>
    private sealed class ListSourceFactory(IList items) : IListSource, ICollectionViewFactory
    {
        /// <summary>Gets the list retrieval count.</summary>
        public int ListCalls { get; private set; }

        /// <summary>Gets the factory invocation count.</summary>
        public int FactoryCalls { get; private set; }

        /// <summary>Gets the last factory-created view.</summary>
        public ICollectionView? Created { get; private set; }

        /// <inheritdoc/>
        public bool ContainsListCollection => false;

        /// <inheritdoc/>
        public IList GetList()
        {
            ListCalls++;
            return items;
        }

        /// <inheritdoc/>
        public ICollectionView CreateView()
        {
            FactoryCalls++;
            return Created = new ListCollectionView(items);
        }
    }

    /// <summary>Observes the virtual type-change callback.</summary>
    private sealed class ObservingSource : CollectionViewSource
    {
        /// <summary>Gets the hook invocation count.</summary>
        public int Changes { get; private set; }

        /// <summary>Gets or sets the callback invoked by the hook.</summary>
        public Action<Type?, Type?>? Changed { get; set; }

        /// <inheritdoc/>
        protected override void OnCollectionViewTypeChanged(Type oldCollectionViewType, Type newCollectionViewType)
        {
            Changes++;
            Changed?.Invoke(oldCollectionViewType, newCollectionViewType);
        }
    }
}

/// <summary>Provides a public custom interface implementation for proxy-backed selection.</summary>
public sealed partial class CollectionViewSourceTypeSelectionTests
{
    /// <summary>A foreign collection view composed with the standard view implementation.</summary>
    /// <param name="items">The constructor collection.</param>
    public sealed class ForeignView(IEnumerable items) : ICollectionView
    {
        /// <summary>The composed implementation.</summary>
        private readonly CollectionView _inner = new(items);

        /// <inheritdoc/>
        public event NotifyCollectionChangedEventHandler? CollectionChanged
        {
            add => ((INotifyCollectionChanged)_inner).CollectionChanged += value;
            remove => ((INotifyCollectionChanged)_inner).CollectionChanged -= value;
        }

        /// <inheritdoc/>
        public event EventHandler? CurrentChanged
        {
            add => _inner.CurrentChanged += value;
            remove => _inner.CurrentChanged -= value;
        }

        /// <inheritdoc/>
        public event CurrentChangingEventHandler? CurrentChanging
        {
            add => _inner.CurrentChanging += value;
            remove => _inner.CurrentChanging -= value;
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

/// <summary>Provides a concrete view that can also be returned through IListSource.</summary>
public sealed partial class CollectionViewSourceTypeSelectionTests
{
    /// <summary>A concrete view with a read-only list surface over its source.</summary>
    /// <param name="items">The backing list.</param>
    private sealed class DirectListView(IList items) : CollectionView(items), IList
    {
        /// <inheritdoc/>
        public bool IsFixedSize => items.IsFixedSize;

        /// <inheritdoc/>
        public bool IsReadOnly => items.IsReadOnly;

        /// <inheritdoc/>
        public bool IsSynchronized => items.IsSynchronized;

        /// <inheritdoc/>
        public object SyncRoot => items.SyncRoot;

        /// <inheritdoc/>
        public object? this[int index] { get => items[index]; set => items[index] = value; }

        /// <inheritdoc/>
        public int Add(object? value) => items.Add(value);

        /// <inheritdoc/>
        public void Clear() => items.Clear();

        /// <inheritdoc/>
        bool IList.Contains(object? value) => items.Contains(value);

        /// <inheritdoc/>
        public override int IndexOf(object? item) => items.IndexOf(item);

        /// <inheritdoc/>
        public void Insert(int index, object? value) => items.Insert(index, value);

        /// <inheritdoc/>
        public void Remove(object? value) => items.Remove(value);

        /// <inheritdoc/>
        public void RemoveAt(int index) => items.RemoveAt(index);

        /// <inheritdoc/>
        public void CopyTo(Array array, int index) => items.CopyTo(array, index);
    }
}
