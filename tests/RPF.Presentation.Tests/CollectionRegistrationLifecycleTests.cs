// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks the first-noticed collection record and cached-view event lifecycle.</summary>
[NotInParallel]
public sealed class CollectionRegistrationLifecycleTests
{
    /// <summary>The shared first source item.</summary>
    private const string FirstItem = "first";

    /// <summary>The logged source enumeration operation.</summary>
    private const string EnumerationOperation = "enumerate";

    /// <summary>The nested collection property path.</summary>
    private const string ChildItemsPath = "Child.Items";

    /// <summary>The internal producer lookup member.</summary>
    private const string SourceItemMethod = "GetSourceItem";

    /// <summary>The expected number of independent views or thread observations.</summary>
    private const int ExpectedPairCount = 2;

    /// <summary>Bounds fixture thread coordination.</summary>
    private const int WorkerTimeoutSeconds = 10;

    /// <summary>Public events have canonical static accessors and oblivious delegate metadata.</summary>
    /// <param name="collectionEvent">Whether to inspect the collection event.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task EventsHaveCanonicalMetadata(bool collectionEvent)
    {
        var name = collectionEvent ? "CollectionRegistering" : "CollectionViewRegistering";
        var expected = collectionEvent ? typeof(EventHandler<CollectionRegisteringEventArgs>) : typeof(EventHandler<CollectionViewRegisteringEventArgs>);
        var registration = typeof(BindingOperations).GetEvent(name)!;
        await Assert.That(registration.EventHandlerType).IsEqualTo(expected);
        foreach (var accessor in new[] { registration.AddMethod!, registration.RemoveMethod! })
        {
            await Assert.That(accessor.Attributes).IsEqualTo(MethodAttributes.Public | MethodAttributes.Static | MethodAttributes.HideBySig | MethodAttributes.SpecialName);
            await Assert.That(accessor.ReturnType).IsEqualTo(typeof(void));
            var parameters = accessor.GetParameters();
            await Assert.That(parameters.Length).IsEqualTo(1);
            await Assert.That(parameters[0].Name).IsEqualTo("value");
            await Assert.That(new NullabilityInfoContext().Create(parameters[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
        }
    }

    /// <summary>Registration precedes source reads, supplies exact payloads, and occurs once on cache hits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultViewRegistrationPrecedesEnumerationAndCacheHitsAreSilent()
    {
        var source = new ObservedEnumerable();
        using var events = new RegistrationProbe(source);
        events.OnCollection = _ => source.Log.Add("collection");
        events.OnView = _ => source.Log.Add("view");
        var view = CollectionViewSource.GetDefaultView(source);
        var repeated = CollectionViewSource.GetDefaultView(source);
        await Assert.That(source.Log[0]).IsEqualTo("collection");
        await Assert.That(source.Log.IndexOf(EnumerationOperation)).IsGreaterThan(0);
        await Assert.That(source.Log.IndexOf("view") > source.Log.IndexOf(EnumerationOperation)).IsTrue();
        await Assert.That(events.Collections.Count).IsEqualTo(1);
        await Assert.That((object)events.Collections[0].Collection).IsSameReferenceAs(source);
        await Assert.That(events.Collections[0].Parent).IsNull();
        await Assert.That(events.CollectionSender).IsNull();
        await Assert.That(events.ViewSender).IsNull();
        await Assert.That(events.Views.Count).IsEqualTo(1);
        await Assert.That((object)events.Views[0].CollectionView).IsSameReferenceAs(view);
        await Assert.That((object)repeated).IsSameReferenceAs(view);
    }

    /// <summary>Independent sources get distinct cached views and recover their previous view after returning.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IndependentSourcesRaiseTwoViewsAndReuseTheirOwnCache()
    {
        var items = new ArrayList { FirstItem };
        using var events = new RegistrationProbe(items);
        var first = new CollectionViewSource { Source = items };
        var second = new CollectionViewSource { Source = items };
        var original = first.View;
        first.Source = null!;
        first.Source = items;
        await Assert.That(events.Collections.Count).IsEqualTo(1);
        await Assert.That(events.Views.Count).IsEqualTo(ExpectedPairCount);
        await Assert.That(ReferenceEquals(original, second.View)).IsFalse();
        await Assert.That((object)first.View).IsSameReferenceAs(original);
        await Assert.That((object)events.Views[0].CollectionView).IsSameReferenceAs(first.View);
        await Assert.That((object)events.Views[1].CollectionView).IsSameReferenceAs(second.View);
    }

    /// <summary>The view callback observes the created view before source configuration is applied.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ViewEventPrecedesCollectionViewSourceConfiguration()
    {
        var items = new ArrayList { "second", FirstItem };
        using var events = new RegistrationProbe(items);
        var configured = new CollectionViewSource { Culture = CultureInfo.InvariantCulture };
        configured.SortDescriptions.Add(new(string.Empty, ListSortDirection.Ascending));
        var observedSortCount = -1;
        events.OnView = args => observedSortCount = args.CollectionView.SortDescriptions.Count;
        configured.Source = items;
        await Assert.That(observedSortCount).IsEqualTo(0);
        await Assert.That(configured.View.SortDescriptions.Count).IsEqualTo(1);
        await Assert.That(configured.View.Culture.Name).IsEqualTo(CultureInfo.InvariantCulture.Name);
    }

    /// <summary>Synchronization registration first notices the record exactly once, including disable first.</summary>
    /// <param name="disableFirst">Whether disable is the first noticing operation.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task SynchronizationFirstCreatesOneRecord(bool disableFirst)
    {
        var items = new ArrayList();
        using var events = new RegistrationProbe(items);
        if (disableFirst)
        {
            BindingOperations.DisableCollectionSynchronization(items);
        }
        else
        {
            BindingOperations.EnableCollectionSynchronization(items, new());
        }

        BindingOperations.EnableCollectionSynchronization(items, new());
        BindingOperations.DisableCollectionSynchronization(items);
        _ = CollectionViewSource.GetDefaultView(items);
        await Assert.That(events.Collections.Count).IsEqualTo(1);
        await Assert.That(events.Collections[0].Parent).IsNull();
        await Assert.That(events.Views.Count).IsEqualTo(1);
    }

    /// <summary>Access alone does not create a collection record or a view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AccessAloneDoesNotRaiseEvents()
    {
        var items = new ArrayList();
        using var events = new RegistrationProbe(items);
        var calls = 0;
        BindingOperations.AccessCollection(items, () => calls++, false);
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(events.Collections.Count).IsEqualTo(0);
        await Assert.That(events.Views.Count).IsEqualTo(0);
    }

    /// <summary>A collection callback can install synchronization before the first source read.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionCallbackCanSynchronizeInitialEnumeration()
    {
        var source = new ObservedEnumerable { RequiredGate = new() };
        using var events = new RegistrationProbe(source);
        events.OnCollection = _ => BindingOperations.EnableCollectionSynchronization(source, source.RequiredGate);
        var view = CollectionViewSource.GetDefaultView(source);
        await Assert.That(view.IsEmpty).IsFalse();
        await Assert.That(source.Log.Contains(EnumerationOperation)).IsTrue();
        await Assert.That(source.AllReadsHeldMonitor).IsTrue();
        await Assert.That(events.Collections.Count).IsEqualTo(1);
    }

    /// <summary>Record insertion before callbacks makes recursive discovery reuse the inner-created view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionCallbackReentryReusesCachedView()
    {
        var items = new ArrayList { FirstItem };
        using var events = new RegistrationProbe(items);
        ICollectionView? nested = null;
        events.OnCollection = _ => nested = CollectionViewSource.GetDefaultView(items);
        var outer = CollectionViewSource.GetDefaultView(items);
        await Assert.That((object)outer).IsSameReferenceAs(nested);
        await Assert.That(events.Collections.Count).IsEqualTo(1);
        await Assert.That(events.Views.Count).IsEqualTo(1);
    }

    /// <summary>A throwing collection callback preserves the inserted record for the next retrieval.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionCallbackFailurePropagatesAndRetainsRecord()
    {
        var items = new ArrayList { FirstItem };
        using var events = new RegistrationProbe(items);
        var expected = new InvalidOperationException("collection callback failure");
        events.OnCollection = _ => throw expected;
        var actual = Capture(() => CollectionViewSource.GetDefaultView(items));
        events.OnCollection = null;
        var view = CollectionViewSource.GetDefaultView(items);
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(events.Collections.Count).IsEqualTo(1);
        await Assert.That(events.Views.Count).IsEqualTo(1);
        await Assert.That((object)events.Views[0].CollectionView).IsSameReferenceAs(view);
    }

    /// <summary>The view is cached before its callback, and recursive discovery returns that exact instance.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ViewCallbackReentryReturnsPublishedView()
    {
        var items = new ArrayList { FirstItem };
        using var events = new RegistrationProbe(items);
        ICollectionView? nested = null;
        events.OnView = _ => nested = CollectionViewSource.GetDefaultView(items);
        var outer = CollectionViewSource.GetDefaultView(items);
        await Assert.That((object)outer).IsSameReferenceAs(nested);
        await Assert.That((object)events.Views[0].CollectionView).IsSameReferenceAs(outer);
        await Assert.That(events.Views.Count).IsEqualTo(1);
    }

    /// <summary>A throwing view callback leaves the published cache intact and is not retried.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ViewCallbackFailurePropagatesAndRetainsCachedView()
    {
        var items = new ArrayList { FirstItem };
        using var events = new RegistrationProbe(items);
        var expected = new InvalidOperationException("view callback failure");
        events.OnView = _ => throw expected;
        var actual = Capture(() => CollectionViewSource.GetDefaultView(items));
        events.OnView = null;
        var view = CollectionViewSource.GetDefaultView(items);
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(events.Collections.Count).IsEqualTo(1);
        await Assert.That(events.Views.Count).IsEqualTo(1);
        await Assert.That((object)events.Views[0].CollectionView).IsSameReferenceAs(view);
    }

    /// <summary>Single-source bindings report the leaf property owner rather than the target or root.</summary>
    /// <param name="nested">Whether the path traverses a child.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task BoundSourceReportsLeafOwner(bool nested)
    {
        var leaf = new CollectionOwner();
        var root = new OwnerRoot { Child = leaf };
        using var events = new RegistrationProbe(leaf.Items);
        var source = new CollectionViewSource();
        var binding = new Binding(nested ? ChildItemsPath : "Items") { Source = nested ? root : leaf };
        try
        {
            _ = BindingOperations.SetBinding(source, CollectionViewSource.SourceProperty, binding);
            await Assert.That(events.Collections.Count).IsEqualTo(1);
            await Assert.That(events.Collections[0].Parent).IsSameReferenceAs(leaf);
            await Assert.That((object)source.View.SourceCollection).IsSameReferenceAs(leaf.Items);
        }
        finally
        {
            BindingOperations.ClearBinding(source, CollectionViewSource.SourceProperty);
        }
    }

    /// <summary>An attached priority expression identifies the active child's collection leaf owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AttachedPriorityExpressionReportsActiveChildLeafOwner()
    {
        var leaf = new CollectionOwner();
        var root = new OwnerRoot { Child = leaf };
        var target = new Border();
        var binding = new PriorityBinding();
        binding.Bindings.Add(new Binding("Missing") { Source = root });
        binding.Bindings.Add(new Binding(ChildItemsPath) { Source = root });
        using var expression = target.SetBinding(FrameworkElement.TagProperty, binding);
        var getSourceItem = typeof(BindingExpressionBase).GetMethod(SourceItemMethod, BindingFlags.Instance | BindingFlags.NonPublic)!;
        await Assert.That(target.Tag).IsSameReferenceAs(leaf.Items);
        await Assert.That(getSourceItem.Invoke(expression, [leaf.Items])).IsSameReferenceAs(leaf);
    }

    /// <summary>An attached multi expression identifies the matching child's leaf owner without converting again.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AttachedMultiExpressionReportsMatchingLeafOwnerWithoutRepeatingChildConversion()
    {
        var leaf = new CollectionOwner();
        var other = new CollectionOwner();
        var root = new OwnerRoot { Child = leaf };
        var target = new Border();
        var childConverter = new CountingValueConverter();
        var binding = new MultiBinding { Converter = new LastValueConverter() };
        binding.Bindings.Add(new Binding("Items") { Source = other });
        binding.Bindings.Add(new Binding(ChildItemsPath) { Source = root, Converter = childConverter });
        using var expression = target.SetBinding(FrameworkElement.TagProperty, binding);
        var getSourceItem = typeof(BindingExpressionBase).GetMethod(SourceItemMethod, BindingFlags.Instance | BindingFlags.NonPublic)!;
        await Assert.That(target.Tag).IsSameReferenceAs(leaf.Items);
        var initialConversions = childConverter.Count;
        await Assert.That(initialConversions).IsGreaterThan(0);
        await Assert.That(getSourceItem.Invoke(expression, [leaf.Items])).IsSameReferenceAs(leaf);
        await Assert.That(getSourceItem.Invoke(expression, [leaf.Items])).IsSameReferenceAs(leaf);
        await Assert.That(childConverter.Count).IsEqualTo(initialConversions);
        await Assert.That(target.Tag).IsSameReferenceAs(leaf.Items);
    }

    /// <summary>A directly assigned source has no binding producer parent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnboundSourceReportsNullParent()
    {
        var owner = new CollectionOwner();
        using var events = new RegistrationProbe(owner.Items);
        var source = new CollectionViewSource { Source = owner.Items };
        await Assert.That(events.Collections.Count).IsEqualTo(1);
        await Assert.That(events.Collections[0].Parent).IsNull();
        await Assert.That((object)events.Views[0].CollectionView).IsSameReferenceAs(source.View);
    }

    /// <summary>A nested source replacement during registration remains the source's published view.</summary>
    /// <param name="fromCollection">Whether replacement happens in the collection callback.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task RegistrationCallbackSourceReplacementPreservesNestedView(bool fromCollection)
    {
        var initial = new ArrayList { "initial" };
        var replacement = new ArrayList { "replacement" };
        using var initialEvents = new RegistrationProbe(initial);
        using var replacementEvents = new RegistrationProbe(replacement);
        var source = new CollectionViewSource();
        ICollectionView? nested = null;
        void ReplaceSource()
        {
            source.Source = replacement;
            nested = source.View;
        }

        if (fromCollection)
        {
            initialEvents.OnCollection = _ => ReplaceSource();
        }
        else
        {
            initialEvents.OnView = _ => ReplaceSource();
        }

        source.Source = initial;
        await Assert.That(source.Source).IsSameReferenceAs(replacement);
        await Assert.That((object)source.View).IsSameReferenceAs(nested);
        await Assert.That((object)source.View.SourceCollection).IsSameReferenceAs(replacement);
        await Assert.That(replacementEvents.Collections.Count).IsEqualTo(1);
        await Assert.That(replacementEvents.Views.Count).IsEqualTo(1);
    }

    /// <summary>Public discovery returns concrete views while configured sources reject them before registration.</summary>
    /// <param name="configured">Whether discovery occurs through an independent source.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ExistingConcreteViewBypassesRegistration(bool configured)
    {
        var items = new ArrayList { FirstItem };
        using var events = new RegistrationProbe(items);
        var existing = new ListCollectionView(items);
        if (configured)
        {
            var previous = new ArrayList { "previous" };
            var source = new CollectionViewSource { Source = previous };
            var original = source.View;
            await Assert.That(() => source.Source = existing).Throws<ArgumentException>();
            await Assert.That(source.Source).IsSameReferenceAs(previous);
            await Assert.That((object)source.View).IsSameReferenceAs(original);
        }
        else
        {
            await Assert.That((object)CollectionViewSource.GetDefaultView(existing)).IsSameReferenceAs(existing);
        }

        await Assert.That(events.Collections.Count).IsEqualTo(0);
        await Assert.That(events.Views.Count).IsEqualTo(0);
    }

    /// <summary>Each physical thread notices the same collection independently and creates its own view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PhysicalThreadsHaveIndependentRecordsAndViews()
    {
        var items = new ArrayList { FirstItem };
        using var events = new RegistrationProbe(items);
        var first = new ThreadObservation();
        var second = new ThreadObservation();
        RunWorker(items, first);
        RunWorker(items, second);
        await Assert.That(first.Failure).IsNull();
        await Assert.That(second.Failure).IsNull();
        await Assert.That(first.ThreadId == second.ThreadId).IsFalse();
        await Assert.That(ReferenceEquals(first.View, second.View)).IsFalse();
        await Assert.That(events.Collections.Count).IsEqualTo(ExpectedPairCount);
        await Assert.That(events.Views.Count).IsEqualTo(ExpectedPairCount);
        await Assert.That(events.ThreadIds[0]).IsEqualTo(first.ThreadId);
        await Assert.That(events.ThreadIds[1]).IsEqualTo(second.ThreadId);
    }

    /// <summary>Runs retrieval and cleanup on a fresh physical thread.</summary>
    /// <param name="items">The shared source identity.</param>
    /// <param name="observation">The worker result.</param>
    private static void RunWorker(IEnumerable items, ThreadObservation observation)
    {
        var worker = new Thread(() =>
        {
            observation.ThreadId = Environment.CurrentManagedThreadId;
            try
            {
                observation.Failure = Capture(() => observation.View = CollectionViewSource.GetDefaultView(items));
            }
            finally
            {
                BindingOperations.DisableCollectionSynchronization(items);
            }
        });
        worker.Start();
        if (worker.Join(TimeSpan.FromSeconds(WorkerTimeoutSeconds)))
        {
            return;
        }

        throw new TimeoutException("Registration fixture thread did not finish.");
    }

    /// <summary>Captures the original exception without invocation wrapping.</summary>
    /// <param name="action">The attempted operation.</param>
    /// <returns>The exception, or null when successful.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception failure)
        {
            return failure;
        }
    }

    /// <summary>Filters process-wide events to one unique source and always removes its handlers.</summary>
    private sealed class RegistrationProbe : IDisposable
    {
        /// <summary>Stores the exact observed source.</summary>
        private readonly IEnumerable _source;

        /// <summary>Initializes a new instance of the <see cref="RegistrationProbe"/> class.</summary>
        /// <param name="source">The source identity to observe.</param>
        internal RegistrationProbe(IEnumerable source)
        {
            _source = source;
            BindingOperations.CollectionRegistering += CollectionRegistering;
            BindingOperations.CollectionViewRegistering += ViewRegistering;
        }

        /// <summary>Gets the observed collection payloads.</summary>
        internal List<CollectionRegisteringEventArgs> Collections { get; } = [];

        /// <summary>Gets the observed view payloads.</summary>
        internal List<CollectionViewRegisteringEventArgs> Views { get; } = [];

        /// <summary>Gets the collection callback thread identifiers.</summary>
        internal List<int> ThreadIds { get; } = [];

        /// <summary>Gets the last collection sender.</summary>
        internal object? CollectionSender { get; private set; } = new();

        /// <summary>Gets the last view sender.</summary>
        internal object? ViewSender { get; private set; } = new();

        /// <summary>Gets or sets additional collection callback behavior.</summary>
        internal Action<CollectionRegisteringEventArgs>? OnCollection { get; set; }

        /// <summary>Gets or sets additional view callback behavior.</summary>
        internal Action<CollectionViewRegisteringEventArgs>? OnView { get; set; }

        /// <inheritdoc/>
        public void Dispose()
        {
            BindingOperations.CollectionRegistering -= CollectionRegistering;
            BindingOperations.CollectionViewRegistering -= ViewRegistering;
            BindingOperations.DisableCollectionSynchronization(_source);
        }

        /// <summary>Captures only events for the fixture collection.</summary>
        /// <param name="sender">The canonical null sender.</param>
        /// <param name="args">The collection payload.</param>
        private void CollectionRegistering(object? sender, CollectionRegisteringEventArgs args)
        {
            if (!ReferenceEquals(args.Collection, _source))
            {
                return;
            }

            CollectionSender = sender;
            Collections.Add(args);
            ThreadIds.Add(Environment.CurrentManagedThreadId);
            OnCollection?.Invoke(args);
        }

        /// <summary>Captures only views whose source is the fixture collection.</summary>
        /// <param name="sender">The canonical null sender.</param>
        /// <param name="args">The cached-view payload.</param>
        private void ViewRegistering(object? sender, CollectionViewRegisteringEventArgs args)
        {
            if (!ReferenceEquals(args.CollectionView.SourceCollection, _source))
            {
                return;
            }

            ViewSender = sender;
            Views.Add(args);
            OnView?.Invoke(args);
        }
    }

    /// <summary>Records enumeration order and real monitor ownership without notifications.</summary>
    private sealed class ObservedEnumerable : IEnumerable
    {
        /// <summary>Gets the ordered source and event observations.</summary>
        internal List<string> Log { get; } = [];

        /// <summary>Gets or sets the monitor required for source enumeration.</summary>
        internal object? RequiredGate { get; set; }

        /// <summary>Gets whether every read held the required monitor.</summary>
        internal bool AllReadsHeldMonitor { get; private set; } = true;

        /// <inheritdoc/>
        public IEnumerator GetEnumerator()
        {
            Log.Add(EnumerationOperation);
            AllReadsHeldMonitor &= RequiredGate is null || Monitor.IsEntered(RequiredGate);
            return new object[] { FirstItem }.GetEnumerator();
        }
    }

    /// <summary>Exposes a collection-producing leaf property.</summary>
    private sealed class CollectionOwner
    {
        /// <summary>Gets the unique collection.</summary>
        public ArrayList Items { get; } = new() { FirstItem };
    }

    /// <summary>Provides a root that differs from the collection's leaf property owner.</summary>
    private sealed class OwnerRoot
    {
        /// <summary>Gets or sets the leaf owner.</summary>
        public required CollectionOwner Child { get; set; }
    }

    /// <summary>Counts child conversions while preserving the original collection value.</summary>
    private sealed class CountingValueConverter : IValueConverter
    {
        /// <summary>Gets the number of target conversions.</summary>
        public int Count { get; private set; }

        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            Count++;
            return value;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>Selects the final source value without manufacturing a new collection.</summary>
    private sealed class LastValueConverter : IMultiValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) => values[^1];

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>Stores one physical thread's result without asynchronous continuation migration.</summary>
    private sealed class ThreadObservation
    {
        /// <summary>Gets or sets the worker thread identifier.</summary>
        internal int ThreadId { get; set; }

        /// <summary>Gets or sets the returned view.</summary>
        internal ICollectionView? View { get; set; }

        /// <summary>Gets or sets the captured worker failure.</summary>
        internal Exception? Failure { get; set; }
    }
}
