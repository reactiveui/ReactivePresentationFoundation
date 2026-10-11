// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks provider discovery, notification, reentry and lifetime through real collection-view sources.</summary>
[NotInParallel]
public sealed class CollectionViewSourceProviderTests
{
    /// <summary>Bounds a physical dispatcher owner.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Identifies the first published item.</summary>
    private const string FirstItem = "first";

    /// <summary>Identifies the latest published item.</summary>
    private const string LatestItem = "latest";

    /// <summary>Synchronous initial publication is observed and starts only one query.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SynchronousInitialLoadPublishesTheProviderDataOnce()
    {
        var result = await OnOwner(static () =>
        {
            var data = new ArrayList { FirstItem, "last" };
            var provider = new Provider { NextData = data };
            var source = new CollectionViewSource { Source = provider };
            var view = source.View;
            ((ISupportInitialize)source).EndInit();
            return (provider.Queries, ProviderSource: ReferenceEquals(source.Source, provider),
                DataSource: ReferenceEquals(view.SourceCollection, data), SameView: ReferenceEquals(source.View, view));
        });
        await Assert.That(result.Queries).IsEqualTo(1);
        await Assert.That(result.ProviderSource).IsTrue();
        await Assert.That(result.DataSource).IsTrue();
        await Assert.That(result.SameView).IsTrue();
    }

    /// <summary>Disabled automatic loading still subscribes for subsequently published results.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisabledInitialLoadWaitsForPublicationWithoutQuerying()
    {
        var result = await OnOwner(static () =>
        {
            var provider = new Provider { IsInitialLoadEnabled = false };
            var source = new CollectionViewSource { Source = provider };
            var initiallyNull = source.View is null;
            var data = new ArrayList { "published" };
            provider.Publish(data);
            return (initiallyNull, provider.Queries, DataSource: ReferenceEquals(source.View!.SourceCollection, data));
        });
        await Assert.That(result.initiallyNull).IsTrue();
        await Assert.That(result.Queries).IsEqualTo(0);
        await Assert.That(result.DataSource).IsTrue();
    }

    /// <summary>Already published disabled providers expose their existing data without loading.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisabledProviderUsesPreviouslyPublishedData()
    {
        var result = await OnOwner(static () =>
        {
            var data = new ArrayList { "existing" };
            var provider = new Provider { IsInitialLoadEnabled = false };
            provider.Publish(data);
            var source = new CollectionViewSource { Source = provider };
            return (provider.Queries, DataSource: ReferenceEquals(source.View.SourceCollection, data));
        });
        await Assert.That(result.Queries).IsEqualTo(0);
        await Assert.That(result.DataSource).IsTrue();
    }

    /// <summary>Initialization and refresh deferral delay provider loading and coalesce replacement.</summary>
    /// <param name="initialize">Whether the hold uses initialization.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DeferredDiscoveryLoadsOnlyTheLatestProvider(bool initialize)
    {
        var result = await OnOwner(() =>
        {
            var abandoned = new Provider { NextData = new ArrayList { "abandoned" } };
            var data = new ArrayList { LatestItem };
            var latest = new Provider { NextData = data };
            var source = new CollectionViewSource();
            var initialization = (ISupportInitialize)source;
            IDisposable? hold = null;
            if (initialize)
            {
                initialization.BeginInit();
            }
            else
            {
                hold = source.DeferRefresh();
            }

            source.Source = abandoned;
            source.Source = latest;
            var deferred = latest.Queries == 0 && source.View is null;
            if (initialize)
            {
                initialization.EndInit();
            }
            else
            {
                hold!.Dispose();
            }

            return (deferred, AbandonedQueries: abandoned.Queries, LatestQueries: latest.Queries,
                DataSource: ReferenceEquals(source.View!.SourceCollection, data));
        });
        await Assert.That(result.deferred).IsTrue();
        await Assert.That(result.AbandonedQueries).IsEqualTo(0);
        await Assert.That(result.LatestQueries).IsEqualTo(1);
        await Assert.That(result.DataSource).IsTrue();
    }

    /// <summary>Switching providers and then direct or null sources ignores every detached provider.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacedProvidersCannotChangeProviderDirectOrNullViews()
    {
        var result = await OnOwner(static () =>
        {
            var first = new Provider { NextData = new ArrayList { FirstItem } };
            var second = new Provider { NextData = new ArrayList { "second" } };
            var source = new CollectionViewSource { Source = first };
            source.Source = second;
            var secondView = source.View;
            first.Publish(new ArrayList { "stale first" });
            var retainedSecond = ReferenceEquals(source.View, secondView);
            source.Source = new ArrayList { "direct" };
            var directView = source.View;
            second.Publish(new ArrayList { "stale second" });
            var retainedDirect = ReferenceEquals(source.View, directView);
            source.Source = null!;
            first.Publish(new ArrayList { "stale after null" });
            second.Publish(new ArrayList { "stale after null" });
            return (retainedSecond, retainedDirect, NullView: source.View is null,
                FirstQueries: first.Queries, SecondQueries: second.Queries);
        });
        await Assert.That(result.retainedSecond).IsTrue();
        await Assert.That(result.retainedDirect).IsTrue();
        await Assert.That(result.NullView).IsTrue();
        await Assert.That(result.FirstQueries).IsEqualTo(1);
        await Assert.That(result.SecondQueries).IsEqualTo(1);
    }

    /// <summary>Every publication resolves current data, including null and failed query results.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DataNullErrorAndRecoveryReplaceThePublishedView()
    {
        var result = await OnOwner(static () =>
        {
            var provider = new Provider { NextData = new ArrayList { "initial" } };
            var source = new CollectionViewSource { Source = provider };
            var first = source.View;
            var data = new ArrayList { "replacement" };
            provider.Publish(data);
            var replaced = !ReferenceEquals(source.View, first) && ReferenceEquals(source.View.SourceCollection, data);
            provider.Publish(null);
            var nullView = source.View is null;
            provider.Publish(data, new InvalidOperationException("query failure"));
            var errorView = source.View is null;
            provider.Publish(data);
            return (replaced, nullView, errorView, Recovered: ReferenceEquals(source.View!.SourceCollection, data), provider.Queries);
        });
        await Assert.That(result.replaced).IsTrue();
        await Assert.That(result.nullView).IsTrue();
        await Assert.That(result.errorView).IsTrue();
        await Assert.That(result.Recovered).IsTrue();
        await Assert.That(result.Queries).IsEqualTo(1);
    }

    /// <summary>Notifications received while refresh is deferred preserve the installed view until disposal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeferredPublicationRetainsTheOldViewUntilTheHoldEnds()
    {
        var result = await OnOwner(static () =>
        {
            var provider = new Provider { NextData = new ArrayList { "initial" } };
            var source = new CollectionViewSource { Source = provider };
            var original = source.View;
            var data = new ArrayList { LatestItem };
            bool retained;
            using (source.DeferRefresh())
            {
                provider.Publish(new ArrayList { "intermediate" });
                provider.Publish(data);
                retained = ReferenceEquals(source.View, original);
            }

            return (retained, Latest: ReferenceEquals(source.View.SourceCollection, data), provider.Queries);
        });
        await Assert.That(result.retained).IsTrue();
        await Assert.That(result.Latest).IsTrue();
        await Assert.That(result.Queries).IsEqualTo(1);
    }

    /// <summary>A source replacement during the initial query supersedes the stale synchronous result.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantInitialLoadKeepsTheLatestSource()
    {
        var result = await OnOwner(static () =>
        {
            var source = new CollectionViewSource();
            var latest = new ArrayList { LatestItem };
            var stale = new Factory(new ArrayList { "stale" });
            var provider = new Provider { NextData = stale, Querying = () => source.Source = latest };
            source.Source = provider;
            provider.Publish(stale);
            return (provider.Queries, stale.Calls, Source: ReferenceEquals(source.Source, latest),
                View: ReferenceEquals(source.View.SourceCollection, latest));
        });
        await Assert.That(result.Queries).IsEqualTo(1);
        await Assert.That(result.Calls).IsEqualTo(0);
        await Assert.That(result.Source).IsTrue();
        await Assert.That(result.View).IsTrue();
    }

    /// <summary>A provider replacement during candidate acquisition cannot be overwritten by the outer publication.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantViewCreationKeepsTheLatestProvider()
    {
        var result = await OnOwner(static () =>
        {
            var source = new CollectionViewSource();
            var latestData = new ArrayList { LatestItem };
            var latest = new Provider { NextData = latestData };
            var stale = new Factory(new ArrayList { "stale" }) { Creating = () => source.Source = latest };
            var first = new Provider { NextData = stale };
            source.Source = first;
            return (FirstQueries: first.Queries, LatestQueries: latest.Queries, stale.Calls,
                Source: ReferenceEquals(source.Source, latest), View: ReferenceEquals(source.View.SourceCollection, latestData));
        });
        await Assert.That(result.FirstQueries).IsEqualTo(1);
        await Assert.That(result.LatestQueries).IsEqualTo(1);
        await Assert.That(result.Calls).IsEqualTo(1);
        await Assert.That(result.Source).IsTrue();
        await Assert.That(result.View).IsTrue();
    }

    /// <summary>Provider data uses its own lazy initialization record on the first public View read.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProviderViewCurrencyInitializesOnlyOnTheFirstPublicRead()
    {
        var result = await OnOwner(static () =>
        {
            var factory = new Factory(new ArrayList { FirstItem, "last" });
            var provider = new Provider { NextData = factory };
            var source = new CollectionViewSource { Source = provider };
            var installed = source.GetValue(CollectionViewSource.ViewProperty);
            var before = factory.View.FirstCalls;
            var view = source.View;
            var after = factory.View.FirstCalls;
            var again = source.View;
            return (before, after, Final: factory.View.FirstCalls, factory.Calls,
                Installed: ReferenceEquals(installed, view), Same: ReferenceEquals(view, again), view.CurrentItem);
        });
        await Assert.That(result.before).IsEqualTo(0);
        await Assert.That(result.after).IsEqualTo(1);
        await Assert.That(result.Final).IsEqualTo(1);
        await Assert.That(result.Calls).IsEqualTo(1);
        await Assert.That(result.Installed).IsTrue();
        await Assert.That(result.Same).IsTrue();
        await Assert.That(result.CurrentItem).IsEqualTo(FirstItem);
    }

    /// <summary>A provider that remains alive cannot retain its abandoned collection-view source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveProviderDoesNotRootTheCollectionViewSource()
    {
        var alive = await OnOwner(static () =>
        {
            var provider = new Provider { NextData = new ArrayList { "item" } };
            var source = CreateCollectibleSource(provider);
            Collect();
            provider.Publish(new ArrayList { "replacement" });
            GC.KeepAlive(provider);
            return source.IsAlive;
        });
        await Assert.That(alive).IsFalse();
    }

    /// <summary>Runs a real dispatcher owner and shuts it down before returning.</summary>
    /// <typeparam name="T">The observation type.</typeparam>
    /// <param name="action">The owner scenario.</param>
    /// <returns>The observations.</returns>
    private static async Task<T> OnOwner<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var owner = new Thread(() =>
        {
            try
            {
                var result = action();
                Dispatcher.CurrentDispatcher.InvokeShutdown();
                completion.SetResult(result);
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        }) { IsBackground = true };
        owner.Start();
        var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        if (!owner.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("The provider view test owner did not finish.");
        }

        return result;
    }

    /// <summary>Creates a source without retaining it on the caller stack.</summary>
    /// <param name="provider">The live provider.</param>
    /// <returns>The weak source observation.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateCollectibleSource(Provider provider)
    {
        var source = new CollectionViewSource { Source = provider };
        return new(source);
    }

    /// <summary>Completes collection of weak targets and finalizable intermediates.</summary>
    [SuppressMessage("Performance", "PSH1021", Justification = "Weak-registration lifetime regressions require explicit collection while the real manager or source remains alive.")]
    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Supplies controllable synchronous provider results.</summary>
    private sealed class Provider : DataSourceProvider
    {
        /// <summary>Gets the query count.</summary>
        internal int Queries { get; private set; }

        /// <summary>Gets or sets the synchronous result.</summary>
        internal object? NextData { get; set; }

        /// <summary>Gets or sets work performed before the result is published.</summary>
        internal Action? Querying { get; set; }

        /// <summary>Publishes an actual query completion.</summary>
        /// <param name="data">The result.</param>
        /// <param name="error">The failure, if any.</param>
        internal void Publish(object? data, Exception? error = null) => OnQueryFinished(data!, error!, null!, null!);

        /// <inheritdoc/>
        protected override void BeginQuery()
        {
            Queries++;
            Querying?.Invoke();
            Publish(NextData);
        }
    }

    /// <summary>Supplies a real view with observable acquisition and currency initialization.</summary>
    /// <param name="items">The backing collection.</param>
    private sealed class Factory(IList items) : ICollectionViewFactory, IEnumerable
    {
        /// <summary>Gets the real view.</summary>
        internal CountingView View { get; } = new(items);

        /// <summary>Gets the creation count.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets or sets the acquisition callback.</summary>
        internal Action? Creating { get; set; }

        /// <inheritdoc/>
        public ICollectionView CreateView()
        {
            Calls++;
            Creating?.Invoke();
            return View;
        }

        /// <inheritdoc/>
        public IEnumerator GetEnumerator() => items.GetEnumerator();
    }

    /// <summary>Counts real initial currency movement.</summary>
    /// <param name="items">The backing collection.</param>
    private sealed class CountingView(IList items) : CollectionView(items)
    {
        /// <summary>Gets the first-item movement count.</summary>
        internal int FirstCalls { get; private set; }

        /// <inheritdoc/>
        public override bool MoveCurrentToFirst()
        {
            FirstCalls++;
            return base.MoveCurrentToFirst();
        }
    }
}
