// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks cached owner configuration versions through real view callbacks.</summary>
[NotInParallel]
public sealed class CollectionViewConfigurationVersionTests
{
    /// <summary>The French culture used for configuration changes.</summary>
    private const string FrenchCultureName = "fr-FR";

    /// <summary>Returning to a configured source without changes does not replay configuration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReturningUnchangedSourceSkipsConfiguration()
    {
        var view = new CountingView();
        var factory = new ViewFactory(view);
        var source = new CollectionViewSource { Culture = CultureInfo.InvariantCulture, Source = factory };
        source.Source = new ArrayList();
        source.Source = factory;
        ((ISupportInitialize)source).EndInit();
        await Assert.That((object)source.View).IsSameReferenceAs(view);
        await Assert.That(view.Deferrals).IsEqualTo(1);
        await Assert.That(view.CultureAssignments).IsEqualTo(1);
        await Assert.That(view.FilterAssignments).IsEqualTo(1);
        await Assert.That(factory.Calls).IsEqualTo(1);
    }

    /// <summary>Culture and filter changes reach a dormant cached view when its source returns.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DormantSourceReceivesLatestConfigurationOnce()
    {
        const int expectedApplications = 2;
        var view = new CountingView();
        var factory = new ViewFactory(view);
        var source = new CollectionViewSource { Culture = CultureInfo.InvariantCulture, Source = factory };
        source.Source = new ArrayList();
        source.Culture = CultureInfo.GetCultureInfo(FrenchCultureName);
        source.Filter += static (_, args) => args.Accepted = false;
        await Assert.That(view.CultureAssignments).IsEqualTo(1);
        await Assert.That(view.FilterAssignments).IsEqualTo(1);
        source.Source = factory;
        ((ISupportInitialize)source).EndInit();
        await Assert.That(view.Culture.Name).IsEqualTo(FrenchCultureName);
        await Assert.That(view.Filter!("item")).IsFalse();
        await Assert.That(view.Deferrals).IsEqualTo(expectedApplications);
        await Assert.That(view.CultureAssignments).IsEqualTo(expectedApplications);
        await Assert.That(view.FilterAssignments).IsEqualTo(expectedApplications);
        await Assert.That(factory.Calls).IsEqualTo(1);
    }

    /// <summary>Backing-list aliases share a configuration record in either discovery order.</summary>
    /// <param name="outerFirst">Whether initial discovery starts at the list source.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ListSourceAliasesShareConfigurationVersion(bool outerFirst)
    {
        var view = new CountingView();
        var backing = new FactoryList(view);
        var outer = new ListSource(backing);
        var source = new CollectionViewSource
        {
            Culture = CultureInfo.InvariantCulture,
            Source = outerFirst ? outer : backing,
        };
        source.Source = outerFirst ? backing : outer;
        source.Source = outerFirst ? outer : backing;
        await Assert.That((object)source.View).IsSameReferenceAs(view);
        await Assert.That(view.Deferrals).IsEqualTo(1);
        await Assert.That(view.CultureAssignments).IsEqualTo(1);
        await Assert.That(view.FilterAssignments).IsEqualTo(1);
        await Assert.That(backing.Calls).IsEqualTo(1);
    }

    /// <summary>A concrete view shared by two owners still receives each owner's initial configuration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SharedViewRetainsIndependentOwnerVersions()
    {
        const int expectedApplications = 2;
        var view = new CountingView();
        var factory = new ViewFactory(view);
        var first = new CollectionViewSource { Culture = CultureInfo.InvariantCulture, Source = factory };
        var second = new CollectionViewSource { Culture = CultureInfo.GetCultureInfo(FrenchCultureName), Source = factory };
        first.Source = new ArrayList();
        first.Source = factory;
        ((ISupportInitialize)second).EndInit();
        await Assert.That((object)first.View).IsSameReferenceAs(view);
        await Assert.That((object)second.View).IsSameReferenceAs(view);
        await Assert.That(view.Culture.Name).IsEqualTo(FrenchCultureName);
        await Assert.That(view.Deferrals).IsEqualTo(expectedApplications);
        await Assert.That(view.CultureAssignments).IsEqualTo(expectedApplications);
        await Assert.That(factory.Calls).IsEqualTo(expectedApplications);
    }

    /// <summary>A failed property application leaves the cached record stale for an explicit retry.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedConfigurationRetriesBeforeRecordingVersion()
    {
        const int expectedAttempts = 2;
        var expected = new InvalidOperationException("configuration failure");
        var view = new CountingView { CultureFailure = expected };
        var factory = new ViewFactory(view);
        var source = new CollectionViewSource { Culture = CultureInfo.InvariantCulture };
        var failure = await Assert.That(() => source.Source = factory).Throws<InvalidOperationException>();
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(source.GetValue(CollectionViewSource.ViewProperty)).IsNull();
        await Assert.That(view.CultureAssignments).IsEqualTo(1);
        view.CultureFailure = null;
        ((ISupportInitialize)source).EndInit();
        ((ISupportInitialize)source).EndInit();
        await Assert.That((object)source.View).IsSameReferenceAs(view);
        await Assert.That(view.CultureAssignments).IsEqualTo(expectedAttempts);
        await Assert.That(view.Deferrals).IsEqualTo(expectedAttempts);
        await Assert.That(view.FilterAssignments).IsEqualTo(1);
        await Assert.That(factory.Calls).IsEqualTo(1);
    }

    /// <summary>Deferred creation applies the final configuration version once after either scope ends.</summary>
    /// <param name="initialization">Whether to defer through initialization.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task DeferredVersionChangesAreAppliedOnce(bool initialization)
    {
        var view = new CountingView();
        var factory = new ViewFactory(view);
        var source = new CollectionViewSource();
        using (DeferSource(source, initialization))
        {
            source.Source = factory;
            source.Culture = CultureInfo.InvariantCulture;
            source.Culture = CultureInfo.GetCultureInfo(FrenchCultureName);
            source.Filter += static (_, args) => args.Accepted = false;
            await Assert.That(view.Deferrals).IsEqualTo(0);
            await Assert.That(factory.Calls).IsEqualTo(0);
        }

        ((ISupportInitialize)source).EndInit();
        await Assert.That((object)source.View).IsSameReferenceAs(view);
        await Assert.That(view.Culture.Name).IsEqualTo(FrenchCultureName);
        await Assert.That(view.Filter!("item")).IsFalse();
        await Assert.That(view.Deferrals).IsEqualTo(1);
        await Assert.That(view.FilterAssignments).IsEqualTo(1);
    }

    /// <summary>Immediate forwarding does not mark the cached record as configured at the new version.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ImmediateForwardingLeavesRecordStaleUntilEnsureView()
    {
        const int afterForwarding = 2;
        const int afterEnsure = 3;
        var view = new CountingView();
        var source = new CollectionViewSource { Source = new ViewFactory(view) };
        source.Culture = CultureInfo.InvariantCulture;
        await Assert.That(view.Deferrals).IsEqualTo(afterForwarding);
        await Assert.That(view.CultureAssignments).IsEqualTo(1);
        ((ISupportInitialize)source).EndInit();
        await Assert.That(view.Deferrals).IsEqualTo(afterEnsure);
        await Assert.That(view.CultureAssignments).IsEqualTo(afterForwarding);
        ((ISupportInitialize)source).EndInit();
        await Assert.That(view.Deferrals).IsEqualTo(afterEnsure);
    }

    /// <summary>Assigning the same culture still forwards and invalidates the owner's cached record.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EqualCultureAssignmentsAdvanceConfigurationVersion()
    {
        const int expectedApplications = 3;
        var view = new CountingView();
        var source = new CollectionViewSource { Culture = CultureInfo.InvariantCulture, Source = new ViewFactory(view) };
        source.Culture = CultureInfo.InvariantCulture;
        ((ISupportInitialize)source).EndInit();
        await Assert.That(view.CultureAssignments).IsEqualTo(expectedApplications);
        await Assert.That(view.Deferrals).IsEqualTo(expectedApplications);
    }

    /// <summary>Forwarded changes initialize existing currency even when publication is deferred.</summary>
    /// <param name="initialization">Whether the owner is initializing rather than deferring refresh.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ForwardedChangeInitializesPublishedViewDuringDelay(bool initialization)
    {
        const int initializationApplications = 2;
        var view = new CountingView();
        var source = new CollectionViewSource { Source = new ViewFactory(view) };
        await Assert.That(view.FirstCalls).IsEqualTo(0);
        using (DeferSource(source, initialization))
        {
            source.Culture = CultureInfo.InvariantCulture;
            await Assert.That(view.FirstCalls).IsEqualTo(1);
            await Assert.That(view.Deferrals).IsEqualTo(initialization ? initializationApplications : 1);
        }

        _ = source.View;
        await Assert.That(view.FirstCalls).IsEqualTo(1);
    }

    /// <summary>Creates a real source deferral or initialization scope.</summary>
    /// <param name="source">The source owner.</param>
    /// <param name="initialization">Whether initialization is requested.</param>
    /// <returns>The scope that ends the delay.</returns>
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

    /// <summary>Ends initialization on disposal.</summary>
    /// <param name="target">The initialized owner.</param>
    private sealed class InitializationScope(ISupportInitialize target) : IDisposable
    {
        /// <inheritdoc/>
        public void Dispose() => target.EndInit();
    }

    /// <summary>Counts real configuration callbacks on the ordinary collection view.</summary>
    private sealed class CountingView() : CollectionView(new ArrayList { "item" })
    {
        /// <summary>Gets the number of refresh deferrals.</summary>
        public int Deferrals { get; private set; }

        /// <summary>Gets the number of culture setter calls.</summary>
        public int CultureAssignments { get; private set; }

        /// <summary>Gets the number of filter setter calls.</summary>
        public int FilterAssignments { get; private set; }

        /// <summary>Gets the number of explicit first-item currency initialization calls.</summary>
        public int FirstCalls { get; private set; }

        /// <summary>Gets or sets a failure raised by the culture setter.</summary>
        public Exception? CultureFailure { get; set; }

        /// <inheritdoc/>
        public override CultureInfo Culture
        {
            get => base.Culture;
            set
            {
                CultureAssignments++;
                if (CultureFailure is not null)
                {
                    throw CultureFailure;
                }

                base.Culture = value;
            }
        }

        /// <inheritdoc/>
        public override Predicate<object> Filter
        {
            get => base.Filter;
            set
            {
                FilterAssignments++;
                base.Filter = value;
            }
        }

        /// <inheritdoc/>
        public override bool MoveCurrentToFirst()
        {
            FirstCalls++;
            return base.MoveCurrentToFirst();
        }

        /// <inheritdoc/>
        public override IDisposable DeferRefresh()
        {
            Deferrals++;
            return base.DeferRefresh();
        }
    }

    /// <summary>Supplies an admitted enumerable factory source with a fixed real view.</summary>
    /// <param name="view">The view returned to each owner.</param>
    private sealed class ViewFactory(ICollectionView view) : IEnumerable, ICollectionViewFactory
    {
        /// <summary>Gets the number of discoveries.</summary>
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

    /// <summary>Supplies a list identity whose factory exposes configuration callbacks.</summary>
    /// <param name="view">The real view returned from the backing list.</param>
    private sealed class FactoryList(ICollectionView view) : ArrayList, ICollectionViewFactory
    {
        /// <summary>Gets the number of factory discoveries.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public ICollectionView CreateView()
        {
            Calls++;
            return view;
        }
    }

    /// <summary>Exposes the factory list through a second canonical source identity.</summary>
    /// <param name="items">The backing list identity.</param>
    private sealed class ListSource(IList items) : IListSource
    {
        /// <inheritdoc/>
        public bool ContainsListCollection => false;

        /// <inheritdoc/>
        public IList GetList() => items;
    }
}
