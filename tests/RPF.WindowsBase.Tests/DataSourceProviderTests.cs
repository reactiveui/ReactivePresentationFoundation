// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Threading;

namespace RPF.WindowsBase.Tests;

/// <summary>Compares <see cref="DataSourceProvider"/> with WindowsBase DataSourceProvider.cs of dotnet/wpf v11.0.0.</summary>
public sealed class DataSourceProviderTests
{
    /// <summary>The finite wait for a worker thread.</summary>
    private const int WaitSeconds = 10;

    /// <summary>The number of queries expected after an error allowed the initial load again.</summary>
    private const int TwoQueries = 2;

    /// <summary>The data that the tests publish.</summary>
    private const string Published = "value";

    /// <summary>InitialLoad (DataSourceProvider.InitialLoad) queries once and ignores later calls.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task InitialLoadQueriesOnlyOnce()
    {
        var provider = new RecordingProvider();

        provider.InitialLoad();
        provider.InitialLoad();

        await Assert.That(provider.Queries).IsEqualTo(1);
    }

    /// <summary>InitialLoad is ignored while IsInitialLoadEnabled is false, and Refresh still queries (DataSourceProvider.Refresh).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DisabledInitialLoadIsIgnoredButRefreshQueries()
    {
        var provider = new RecordingProvider { IsInitialLoadEnabled = false };

        provider.InitialLoad();
        var afterInitial = provider.Queries;
        var deferredBeforeRefresh = provider.Deferred;
        provider.Refresh();

        await Assert.That(afterInitial).IsEqualTo(0);
        await Assert.That(deferredBeforeRefresh).IsTrue();
        await Assert.That(provider.Queries).IsEqualTo(1);
        await Assert.That(provider.Deferred).IsFalse();
    }

    /// <summary>Refresh queries on every call, and a Refresh counts as the initial load (DataSourceProvider.Refresh).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task RefreshQueriesEveryTimeAndCountsAsInitialLoad()
    {
        var provider = new RecordingProvider();

        provider.Refresh();
        provider.Refresh();
        provider.InitialLoad();

        await Assert.That(provider.Queries).IsEqualTo(TwoQueries);
    }

    /// <summary>IsInitialLoadEnabled raises PropertyChanged (DataSourceProvider.IsInitialLoadEnabled).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task IsInitialLoadEnabledRaisesPropertyChanged()
    {
        var provider = new RecordingProvider();
        List<string?> names = [];
        ((INotifyPropertyChanged)provider).PropertyChanged += (_, e) => names.Add(e.PropertyName);

        provider.IsInitialLoadEnabled = false;

        await Assert.That(names.Count).IsEqualTo(1);
        await Assert.That(names[0]).IsEqualTo(nameof(DataSourceProvider.IsInitialLoadEnabled));
        await Assert.That(provider.IsInitialLoadEnabled).IsFalse();
    }

    /// <summary>Nested DeferRefresh scopes refresh once, when the outermost scope ends (DataSourceProvider.DeferRefresh and EndDefer).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task NestedDeferRefreshRefreshesWhenTheOutermostScopeEnds()
    {
        var provider = new RecordingProvider();
        var outer = provider.DeferRefresh();
        var inner = provider.DeferRefresh();
        var deferredInside = provider.Deferred;

        inner.Dispose();
        var queriesAfterInner = provider.Queries;
        var stillDeferred = provider.Deferred;
        outer.Dispose();

        await Assert.That(deferredInside).IsTrue();
        await Assert.That(queriesAfterInner).IsEqualTo(0);
        await Assert.That(stillDeferred).IsTrue();
        await Assert.That(provider.Queries).IsEqualTo(1);
        await Assert.That(provider.Deferred).IsFalse();
    }

    /// <summary>Disposing a deferral twice ends the scope only once (DataSourceProvider.DeferHelper.Dispose).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DisposingADeferralTwiceEndsItOnce()
    {
        var provider = new RecordingProvider();
        var outer = provider.DeferRefresh();
        var inner = provider.DeferRefresh();

        inner.Dispose();
        inner.Dispose();

        await Assert.That(provider.Deferred).IsTrue();
        outer.Dispose();
        await Assert.That(provider.Queries).IsEqualTo(1);
    }

    /// <summary>BeginInit and EndInit defer the refresh until EndInit (DataSourceProvider.BeginInit and EndInit).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task EndInitRefreshesWhenNoOtherDeferralIsOutstanding()
    {
        var provider = new RecordingProvider();
        ISupportInitialize init = provider;
        init.BeginInit();
        var scope = provider.DeferRefresh();

        init.EndInit();
        var afterEndInit = provider.Queries;
        scope.Dispose();

        await Assert.That(afterEndInit).IsEqualTo(0);
        await Assert.That(provider.Queries).IsEqualTo(1);
    }

    /// <summary>A result completed on the owner thread publishes Data, then DataChanged, and the completion work runs first (UpdateWithNewResult).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task SynchronousCompletionPublishesInUpstreamOrder()
    {
        var provider = new RecordingProvider();
        List<string> order = [];
        ((INotifyPropertyChanged)provider).PropertyChanged += (_, e) => order.Add($"property:{e.PropertyName}");
        provider.DataChanged += (_, _) => order.Add($"dataChanged:{provider.Data}");

        provider.Complete(Published, null, _ =>
        {
            order.Add($"completion:{provider.Data}");
            return null;
        });

        await Assert.That(string.Join(",", order)).IsEqualTo("completion:value,property:Data,dataChanged:value");
        await Assert.That(provider.Data).IsEqualTo(Published);
        await Assert.That(provider.Error).IsNull();
    }

    /// <summary>An error clears Data, allows InitialLoad again, and raises Error only when it changed (UpdateWithNewResult).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ErrorClearsDataAllowsInitialLoadAndNotifiesOnlyOnChange()
    {
        var provider = new RecordingProvider();
        List<string?> names = [];
        ((INotifyPropertyChanged)provider).PropertyChanged += (_, e) => names.Add(e.PropertyName);
        provider.InitialLoad();
        var failure = new InvalidOperationException("failed");

        provider.Complete(Published, failure, null);
        provider.Complete(Published, failure, null);
        provider.InitialLoad();

        await Assert.That(provider.Data).IsNull();
        await Assert.That(provider.Error).IsSameReferenceAs(failure);
        await Assert.That(string.Join(",", names)).IsEqualTo("Data,Error,Data");
        await Assert.That(provider.Queries).IsEqualTo(TwoQueries);
    }

    /// <summary>A successful result after an error raises Error again because it changed to null (UpdateWithNewResult).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ClearingTheErrorRaisesErrorChanged()
    {
        var provider = new RecordingProvider();
        provider.Complete(null, new InvalidOperationException("failed"), null);
        List<string?> names = [];
        ((INotifyPropertyChanged)provider).PropertyChanged += (_, e) => names.Add(e.PropertyName);

        provider.Complete("ok", null, null);

        await Assert.That(string.Join(",", names)).IsEqualTo("Data,Error");
        await Assert.That(provider.Error).IsNull();
    }

    /// <summary>The single-argument OnQueryFinished publishes without error and without completion work.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task SingleArgumentOverloadPublishesData()
    {
        var provider = new RecordingProvider();

        provider.CompleteSimple("simple");

        await Assert.That(provider.Data).IsEqualTo("simple");
        await Assert.That(provider.Error).IsNull();
    }

    /// <summary>A result finished on a worker thread is marshalled to the dispatcher of the creating thread (OnQueryFinished).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task WorkerThreadResultIsMarshalledToTheOwnerDispatcher()
    {
        var provider = new RecordingProvider();
        var ownerThread = Environment.CurrentManagedThreadId;
        var publishedOn = 0;
        provider.DataChanged += (_, _) => publishedOn = Environment.CurrentManagedThreadId;
        var worker = new Thread(() => provider.Complete("late", null, null)) { IsBackground = true };

        worker.Start();
        var joined = worker.Join(TimeSpan.FromSeconds(WaitSeconds));
        var beforePump = provider.Data;
        Dispatcher.CurrentDispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);

        await Assert.That(joined).IsTrue();
        await Assert.That(beforePump).IsNull();
        await Assert.That(provider.Data).IsEqualTo("late");
        await Assert.That(publishedOn).IsEqualTo(ownerThread);
    }

    /// <summary>The Dispatcher property defaults to the creating thread's dispatcher and can be replaced.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DispatcherDefaultsToTheCreatingThreadAndCanBeReplaced()
    {
        var provider = new RecordingProvider();
        var initial = provider.CurrentDispatcher;
        Dispatcher? other = null;
        var worker = new Thread(() => other = Dispatcher.CurrentDispatcher) { IsBackground = true };
        worker.Start();
        _ = worker.Join(TimeSpan.FromSeconds(WaitSeconds));

        provider.CurrentDispatcher = other!;

        await Assert.That(initial).IsSameReferenceAs(Dispatcher.CurrentDispatcher);
        await Assert.That(provider.CurrentDispatcher).IsSameReferenceAs(other);
    }

    /// <summary>Counts queries and exposes the protected members under test.</summary>
    private sealed class RecordingProvider : DataSourceProvider
    {
        /// <summary>Gets the number of started queries.</summary>
        internal int Queries { get; private set; }

        /// <summary>Gets a value indicating whether refresh is deferred.</summary>
        internal bool Deferred => IsRefreshDeferred;

        /// <summary>Gets or sets the dispatcher of the provider.</summary>
        internal Dispatcher CurrentDispatcher
        {
            get => Dispatcher;
            set => Dispatcher = value;
        }

        /// <summary>Finishes a query with all four arguments.</summary>
        /// <param name="data">The data.</param>
        /// <param name="error">The error.</param>
        /// <param name="work">The completion work.</param>
        internal void Complete(object? data, Exception? error, DispatcherOperationCallback? work) => OnQueryFinished(data!, error!, work!, null!);

        /// <summary>Finishes a query with data only.</summary>
        /// <param name="data">The data.</param>
        internal void CompleteSimple(object? data) => OnQueryFinished(data!);

        /// <inheritdoc/>
        protected override void BeginQuery() => Queries++;
    }
}
