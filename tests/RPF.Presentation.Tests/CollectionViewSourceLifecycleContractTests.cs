// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks source discovery and initialization against the collection-view source contract.</summary>
[NotInParallel]
public sealed class CollectionViewSourceLifecycleContractTests
{
    /// <summary>The size of a pair of lookups or values.</summary>
    private const int PairCount = 2;

    /// <summary>Bounds the physical-thread admission check.</summary>
    private const int WorkerTimeoutSeconds = 10;

    /// <summary>Initialization and deferral bookkeeping do not add dispatcher guards before deferred discovery.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeferredInitializationRetainsCanonicalGuardPlacement()
    {
        var source = new CollectionViewSource();
        var initialization = (ISupportInitialize)source;
        IDisposable? deferral = null;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                initialization.BeginInit();
                deferral = source.DeferRefresh();
                initialization.EndInit();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        worker.Start();
        var finished = worker.Join(TimeSpan.FromSeconds(WorkerTimeoutSeconds));
        deferral?.Dispose();
        await Assert.That(finished).IsTrue();
        await Assert.That((object?)failure).IsNull();
    }

    /// <summary>Configuration callbacks update pending settings without recursively looking up the unpublished candidate.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CandidateConfigurationDoesNotRecursivelyAcquireItsView()
    {
        var originalCulture = new CultureInfo("en-GB");
        var nextCulture = new CultureInfo("ja-JP");
        var source = new CollectionViewSource { Culture = originalCulture };
        var changed = false;
        var factory = new EnumerableFactory
        {
            Configuring = () =>
            {
                if (changed)
                {
                    return;
                }

                changed = true;
                source.Culture = nextCulture;
            },
        };
        source.Source = factory;
        await Assert.That(factory.Calls).IsEqualTo(1);
        await Assert.That(factory.Created!.CultureAssignments).IsEqualTo(1);
        await Assert.That(factory.Created.Culture.Name).IsEqualTo(originalCulture.Name);
        await Assert.That(source.Culture.Name).IsEqualTo(nextCulture.Name);
    }

    /// <summary>Invalid default-view inputs never enter collection registration or invoke a factory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidDefaultSourcesReturnNullWithoutRegistration()
    {
        var unsupported = new object();
        var factory = new FactoryOnly();
        using var events = new RegistrationProbe(unsupported, factory);
        await Assert.That(CollectionViewSource.GetDefaultView(null!)).IsNull();
        await Assert.That(CollectionViewSource.GetDefaultView(unsupported)).IsNull();
        await Assert.That(CollectionViewSource.GetDefaultView(factory)).IsNull();
        await Assert.That(factory.Calls).IsEqualTo(0);
        await Assert.That(events.Collections).IsEqualTo(0);
        await Assert.That(events.Views).IsEqualTo(0);
    }

    /// <summary>A null factory result leaves no cached view and later discovery can recover.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullFactoryResultsRetryWithoutViewRegistration()
    {
        var factory = new EnumerableFactory { ReturnNull = true };
        using var events = new RegistrationProbe(factory, factory.Items);
        await Assert.That(CollectionViewSource.GetDefaultView(factory)).IsNull();
        await Assert.That(CollectionViewSource.GetDefaultView(factory)).IsNull();
        await Assert.That(factory.Calls).IsEqualTo(PairCount);
        await Assert.That(events.Collections).IsEqualTo(1);
        await Assert.That(events.Views).IsEqualTo(0);
        factory.ReturnNull = false;
        var recovered = CollectionViewSource.GetDefaultView(factory);
        await Assert.That((object)recovered).IsSameReferenceAs(factory.Created);
        await Assert.That((object)CollectionViewSource.GetDefaultView(factory)).IsSameReferenceAs(recovered);
        await Assert.That(factory.Calls).IsEqualTo(PairCount + 1);
        await Assert.That(events.Views).IsEqualTo(1);
    }

    /// <summary>A configured null result remains unchanged on reads and retries when initialization ends.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConfiguredNullFactoryRetriesOnlyOnAnEnsureTrigger()
    {
        var factory = new EnumerableFactory { ReturnNull = true };
        using var events = new RegistrationProbe(factory, factory.Items);
        var source = new CollectionViewSource { Source = factory };
        await Assert.That(factory.Calls).IsEqualTo(1);
        await Assert.That(source.View).IsNull();
        await Assert.That(factory.Calls).IsEqualTo(1);
        await Assert.That(events.Views).IsEqualTo(0);
        factory.ReturnNull = false;
        await Assert.That(source.View).IsNull();
        await Assert.That(factory.Calls).IsEqualTo(1);
        ((ISupportInitialize)source).EndInit();
        var recovered = source.View;
        await Assert.That((object)recovered).IsSameReferenceAs(factory.Created);
        await Assert.That((object)source.View).IsSameReferenceAs(recovered);
        await Assert.That(factory.Calls).IsEqualTo(PairCount);
        await Assert.That(events.Collections).IsEqualTo(1);
        await Assert.That(events.Views).IsEqualTo(1);
    }

    /// <summary>The virtual source callback observes the prior view before discovery or notifications.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceOverrideRunsBeforeLookupAndRegistration()
    {
        var original = new ArrayList { "previous" };
        var source = new ObservingSource { Source = original };
        var oldView = source.View;
        var factory = new EnumerableFactory();
        using var events = new RegistrationProbe(factory, factory.Items);
        ICollectionView? observed = null;
        var callsDuringOverride = -1;
        var eventsDuringOverride = -1;
        source.OnChange = (_, _) =>
        {
            observed = source.View;
            callsDuringOverride = factory.Calls;
            eventsDuringOverride = events.Collections + events.Views;
        };
        source.Source = factory;
        await Assert.That((object?)observed).IsSameReferenceAs(oldView);
        await Assert.That(callsDuringOverride).IsEqualTo(0);
        await Assert.That(eventsDuringOverride).IsEqualTo(0);
        await Assert.That((object)source.View).IsSameReferenceAs(factory.Created);
        await Assert.That(events.Collections).IsEqualTo(1);
        await Assert.That(events.Views).IsEqualTo(1);
    }

    /// <summary>A failed virtual callback leaves the accepted Source available for later discovery.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingSourceOverrideDoesNotDiscoverBeforeFailure()
    {
        var source = new ObservingSource();
        var factory = new EnumerableFactory();
        var expected = new InvalidOperationException("source callback failure");
        using var events = new RegistrationProbe(factory, factory.Items);
        source.OnChange = (_, _) => throw expected;
        var failure = await Assert.That(() => source.Source = factory).Throws<InvalidOperationException>();
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(source.Source).IsSameReferenceAs(factory);
        await Assert.That(factory.Calls).IsEqualTo(0);
        await Assert.That(events.Collections).IsEqualTo(0);
        source.OnChange = null;
        await Assert.That(source.View).IsNull();
        ((ISupportInitialize)source).EndInit();
        await Assert.That((object)source.View).IsSameReferenceAs(factory.Created);
        await Assert.That(factory.Calls).IsEqualTo(1);
        await Assert.That(events.Views).IsEqualTo(1);
    }

    /// <summary>Reentry into the virtual callback supersedes the outer source before its lookup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantOverrideDiscoversOnlyTheLatestSource()
    {
        var first = new EnumerableFactory();
        var latest = new EnumerableFactory();
        var source = new ObservingSource();
        using var firstEvents = new RegistrationProbe(first, first.Items);
        using var latestEvents = new RegistrationProbe(latest, latest.Items);
        source.OnChange = (_, value) =>
        {
            if (!ReferenceEquals(value, first))
            {
                return;
            }

            source.Source = latest;
        };
        source.Source = first;
        await Assert.That(source.Source).IsSameReferenceAs(latest);
        await Assert.That((object)source.View).IsSameReferenceAs(latest.Created);
        await Assert.That(first.Calls).IsEqualTo(0);
        await Assert.That(firstEvents.Collections + firstEvents.Views).IsEqualTo(0);
        await Assert.That(latest.Calls).IsEqualTo(1);
        await Assert.That(latestEvents.Views).IsEqualTo(1);
    }

    /// <summary>An outer callback failure cannot restore a source superseded by nested reentry.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantOverrideFailurePreservesTheLatestSource()
    {
        var first = new EnumerableFactory();
        var latest = new EnumerableFactory();
        var source = new ObservingSource();
        source.OnChange = (_, value) =>
        {
            if (!ReferenceEquals(value, first))
            {
                return;
            }

            source.Source = latest;
            throw new InvalidOperationException("outer source failure");
        };
        await Assert.That(() => source.Source = first).Throws<InvalidOperationException>();
        await Assert.That(source.Source).IsSameReferenceAs(latest);
        await Assert.That((object)source.View).IsSameReferenceAs(latest.Created);
        await Assert.That(first.Calls).IsEqualTo(0);
        await Assert.That(latest.Calls).IsEqualTo(1);
    }

    /// <summary>Initialization is a boolean state, so one EndInit ends repeated BeginInit calls.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RepeatedBeginInitEndsAtTheFirstEndInit()
    {
        var factory = new EnumerableFactory();
        var source = new CollectionViewSource();
        var initialization = (ISupportInitialize)source;
        using var events = new RegistrationProbe(factory, factory.Items);
        initialization.BeginInit();
        initialization.BeginInit();
        source.Source = factory;
        await Assert.That(source.View).IsNull();
        await Assert.That(factory.Calls).IsEqualTo(0);
        await Assert.That(events.Collections + events.Views).IsEqualTo(0);
        initialization.EndInit();
        await Assert.That((object)source.View).IsSameReferenceAs(factory.Created);
        await Assert.That(factory.Calls).IsEqualTo(1);
        initialization.EndInit();
        await Assert.That(factory.Calls).IsEqualTo(1);
    }

    /// <summary>Nested deferral publishes only the latest source and copies its final configuration once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedDeferralCoalescesSourceAndConfiguration()
    {
        var abandoned = new EnumerableFactory();
        var latest = new EnumerableFactory();
        var source = new CollectionViewSource();
        using var abandonedEvents = new RegistrationProbe(abandoned, abandoned.Items);
        using var latestEvents = new RegistrationProbe(latest, latest.Items);
        var publishedDuringConfiguration = false;
        latest.Configuring = () => publishedDuringConfiguration |= source.View is not null;
        using (source.DeferRefresh())
        {
            source.Source = abandoned;
            using (source.DeferRefresh())
            {
                source.Source = latest;
                source.Culture = CultureInfo.InvariantCulture;
                source.SortDescriptions.Add(new(string.Empty, ListSortDirection.Descending));
                source.Filter += static (_, args) => args.Accepted = !Equals(args.Item, "excluded");
                await Assert.That(source.View).IsNull();
            }

            await Assert.That(source.View).IsNull();
            await Assert.That(latest.Calls).IsEqualTo(0);
            await Assert.That(latestEvents.Collections + latestEvents.Views).IsEqualTo(0);
        }

        var view = latest.Created!;
        await Assert.That((object)source.View).IsSameReferenceAs(view);
        await Assert.That(abandoned.Calls).IsEqualTo(0);
        await Assert.That(abandonedEvents.Collections + abandonedEvents.Views).IsEqualTo(0);
        await Assert.That(latest.Calls).IsEqualTo(1);
        await Assert.That(latestEvents.Views).IsEqualTo(1);
        await Assert.That(publishedDuringConfiguration).IsFalse();
        await Assert.That(view.CultureAssignments).IsEqualTo(1);
        await Assert.That(view.FilterAssignments).IsEqualTo(1);
        await Assert.That(view.Culture.Name).IsEqualTo(CultureInfo.InvariantCulture.Name);
        await Assert.That(string.Join(",", view.Assignments)).IsEqualTo("culture,filter-after-sort");
        await Assert.That(view.GetItemAt(0)).IsEqualTo("b");
        await Assert.That(view.Count).IsEqualTo(PairCount);
    }

    /// <summary>Changing a deferred source keeps its previous view and configuration until publication.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeferredReplacementRetainsThePreviouslyPublishedView()
    {
        var original = new EnumerableFactory();
        var latest = new EnumerableFactory();
        var source = new CollectionViewSource { Source = original };
        var oldView = source.View;
        using var events = new RegistrationProbe(latest, latest.Items);
        using (source.DeferRefresh())
        {
            source.Source = latest;
            source.Culture = CultureInfo.InvariantCulture;
            await Assert.That((object)source.View).IsSameReferenceAs(oldView);
            await Assert.That(latest.Calls).IsEqualTo(0);
            await Assert.That(original.Created!.CultureAssignments).IsEqualTo(0);
            await Assert.That(events.Collections + events.Views).IsEqualTo(0);
        }

        await Assert.That((object)source.View).IsSameReferenceAs(latest.Created);
        await Assert.That(latest.Created!.CultureAssignments).IsEqualTo(1);
        await Assert.That(original.Created!.CultureAssignments).IsEqualTo(0);
        await Assert.That(latest.Calls).IsEqualTo(1);
        await Assert.That(events.Views).IsEqualTo(1);
    }

    /// <summary>Initialization and refresh deferral independently hold discovery until both have ended.</summary>
    /// <param name="endInitializationFirst">Whether initialization ends before the defer token is disposed.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InitializationAndDeferralHaveIndependentLifetimes(bool endInitializationFirst)
    {
        var factory = new EnumerableFactory();
        var source = new CollectionViewSource();
        var initialization = (ISupportInitialize)source;
        using var events = new RegistrationProbe(factory, factory.Items);
        initialization.BeginInit();
        using var defer = source.DeferRefresh();
        source.Source = factory;
        if (endInitializationFirst)
        {
            initialization.EndInit();
        }
        else
        {
            defer.Dispose();
        }

        await Assert.That(source.View).IsNull();
        await Assert.That(factory.Calls).IsEqualTo(0);
        await Assert.That(events.Collections + events.Views).IsEqualTo(0);
        initialization.EndInit();
        defer.Dispose();
        await Assert.That((object)source.View).IsSameReferenceAs(factory.Created);
        await Assert.That(factory.Calls).IsEqualTo(1);
        await Assert.That(events.Views).IsEqualTo(1);
    }

    /// <summary>List-source resolution itself is delayed, including reads of the public View getter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeferredListSourceDoesNotResolveItsBackingListEarly()
    {
        var items = new ArrayList { "item" };
        var listSource = new ListSource(items);
        var source = new CollectionViewSource();
        using var events = new RegistrationProbe(listSource, items);
        using (source.DeferRefresh())
        {
            source.Source = listSource;
            await Assert.That(source.View).IsNull();
            await Assert.That(listSource.Calls).IsEqualTo(0);
            await Assert.That(events.Collections + events.Views).IsEqualTo(0);
        }

        await Assert.That((object)source.View.SourceCollection).IsSameReferenceAs(items);
        await Assert.That(listSource.Calls).IsEqualTo(1);
        await Assert.That(events.Collections).IsEqualTo(1);
        await Assert.That(events.Views).IsEqualTo(1);
    }

    /// <summary>Absent culture and filtering leave an unsupported view's properties untouched.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AbsentConfigurationDoesNotWriteUnsupportedFilterOrCulture()
    {
        var factory = new EnumerableFactory { SupportsFilter = false };
        var source = new CollectionViewSource { Source = factory };
        var view = factory.Created!;
        await Assert.That((object)source.View).IsSameReferenceAs(view);
        await Assert.That(view.CultureAssignments).IsEqualTo(0);
        await Assert.That(view.FilterAssignments).IsEqualTo(0);
        await Assert.That(view.Count).IsEqualTo(PairCount + 1);
    }

    /// <summary>Unsupported explicit filtering fails configuration before publishing the candidate view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnsupportedFilterFailsBeforeViewPublication()
    {
        var factory = new EnumerableFactory { SupportsFilter = false };
        var source = new CollectionViewSource();
        source.Filter += static (_, _) => { };
        var failure = await Assert.That(() => source.Source = factory).Throws<InvalidOperationException>();
        await Assert.That(failure!.Message).IsEqualTo($"'{factory.Created}' view does not support filtering.");
        await Assert.That(source.GetValue(CollectionViewSource.ViewProperty)).IsNull();
        await Assert.That(factory.Created!.FilterAssignments).IsEqualTo(0);
    }

    /// <summary>A source callback whose observations can be supplied by each fixture.</summary>
    private sealed class ObservingSource : CollectionViewSource
    {
        /// <summary>Gets or sets the action invoked before base discovery.</summary>
        public Action<object, object>? OnChange { get; set; }

        /// <inheritdoc/>
        protected override void OnSourceChanged(object oldSource, object newSource) => OnChange?.Invoke(oldSource, newSource);
    }

    /// <summary>A factory lacking the enumerable contract required for default discovery.</summary>
    private sealed class FactoryOnly : ICollectionViewFactory
    {
        /// <summary>Gets the invocation count.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public ICollectionView CreateView()
        {
            Calls++;
            return null!;
        }
    }

    /// <summary>An admitted factory with unique backing storage and observable creation.</summary>
    private sealed class EnumerableFactory : IEnumerable, ICollectionViewFactory
    {
        /// <summary>Gets the unique backing storage.</summary>
        public ArrayList Items { get; } = ["a", "b", "excluded"];

        /// <summary>Gets the invocation count.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets or sets whether discovery should find no view.</summary>
        public bool ReturnNull { get; set; }

        /// <summary>Gets the latest created view.</summary>
        public TrackingView? Created { get; private set; }

        /// <summary>Gets or sets whether created views support filtering.</summary>
        public bool SupportsFilter { get; set; } = true;

        /// <summary>Gets or sets the configuration observation callback.</summary>
        public Action? Configuring { get; set; }

        /// <inheritdoc/>
        public ICollectionView CreateView()
        {
            Calls++;
            if (ReturnNull)
            {
                return null!;
            }

            Created = new(Items) { SupportsFilter = SupportsFilter, Configuring = Configuring };
            return Created;
        }

        /// <inheritdoc/>
        public IEnumerator GetEnumerator() => Items.GetEnumerator();
    }

    /// <summary>A view exposing virtual property assignment counts without changing projection behavior.</summary>
    /// <param name="items">The backing list.</param>
    private sealed class TrackingView(IList items) : ListCollectionView(items)
    {
        /// <summary>Gets the culture assignment count.</summary>
        public int CultureAssignments { get; private set; }

        /// <summary>Gets the filter assignment count.</summary>
        public int FilterAssignments { get; private set; }

        /// <summary>Gets or sets whether filtering is supported.</summary>
        public bool SupportsFilter { get; set; } = true;

        /// <inheritdoc/>
        public override bool CanFilter => SupportsFilter;

        /// <summary>Gets or sets the configuration observation callback.</summary>
        public Action? Configuring { get; set; }

        /// <summary>Gets property-assignment observations.</summary>
        public List<string> Assignments { get; } = [];

        /// <inheritdoc/>
        public override CultureInfo Culture
        {
            get => base.Culture;
            set
            {
                Configuring?.Invoke();
                CultureAssignments++;
                Assignments.Add("culture");
                base.Culture = value;
            }
        }

        /// <inheritdoc/>
        public override Predicate<object>? Filter
        {
            get => base.Filter;
            set
            {
                Configuring?.Invoke();
                FilterAssignments++;
                Assignments.Add(SortDescriptions.Count == 1 ? "filter-after-sort" : "filter-before-sort");
                base.Filter = value;
            }
        }
    }

    /// <summary>A non-enumerable source that records backing-list resolution.</summary>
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

    /// <summary>Records only the fixture's identities and always releases global handlers.</summary>
    private sealed class RegistrationProbe : IDisposable
    {
        /// <summary>The requested identity.</summary>
        private readonly object _source;

        /// <summary>The backing identity.</summary>
        private readonly object _backing;

        /// <summary>Initializes a new instance of the <see cref="RegistrationProbe"/> class.</summary>
        /// <param name="source">The requested identity.</param>
        /// <param name="backing">The backing identity.</param>
        public RegistrationProbe(object source, object backing)
        {
            _source = source;
            _backing = backing;
            BindingOperations.CollectionRegistering += OnCollection;
            BindingOperations.CollectionViewRegistering += OnView;
        }

        /// <summary>Gets the collection notification count.</summary>
        public int Collections { get; private set; }

        /// <summary>Gets the view notification count.</summary>
        public int Views { get; private set; }

        /// <inheritdoc/>
        public void Dispose()
        {
            BindingOperations.CollectionRegistering -= OnCollection;
            BindingOperations.CollectionViewRegistering -= OnView;
        }

        /// <summary>Counts only the requested source or its backing list.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="args">The collection event.</param>
        private void OnCollection(object? sender, CollectionRegisteringEventArgs args)
        {
            _ = sender;
            if (!ReferenceEquals(args.Collection, _source) && !ReferenceEquals(args.Collection, _backing))
            {
                return;
            }

            Collections++;
        }

        /// <summary>Counts only views over the fixture's backing list.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="args">The view event.</param>
        private void OnView(object? sender, CollectionViewRegisteringEventArgs args)
        {
            _ = sender;
            if (!ReferenceEquals(args.CollectionView.SourceCollection, _source) && !ReferenceEquals(args.CollectionView.SourceCollection, _backing))
            {
                return;
            }

            Views++;
        }
    }
}
