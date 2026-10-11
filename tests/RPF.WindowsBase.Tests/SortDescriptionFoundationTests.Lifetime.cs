// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF.WindowsBase.Tests;

/// <summary>Distinguishes product roots from genuine subscribed-owner positive controls.</summary>
public sealed partial class SortDescriptionFoundationTests
{
    /// <summary>The finite number of collection attempts.</summary>
    private const int CollectionAttempts = 8;

    /// <summary>The noninterned payload string's length.</summary>
    private const int PayloadNameLength = 64;

    /// <summary>Objects released by a still-idle creating thread are not retained in product TLS or caches.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ReleasedCollectionAndPayloadsCollectWhileCreatingThreadIsIdle()
    {
        using var ready = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var state = new LifetimeState();
        var worker = new Thread(() => ObserveLifetimeWorker(state, ready, release)) { IsBackground = true };
        var joined = false;
        worker.Start();
        try
        {
            Require(
                ready.Wait(TimeSpan.FromSeconds(WorkerSeconds)),
                "The real worker produced both released and held graphs.");
            Require(
                state.Failure is null && state.Released is not null && state.Retained is not null,
                "The setup completed without a hidden worker exception.");
            for (var attempt = 0; attempt < CollectionAttempts && !AllReleased(state.Released!); attempt++)
            {
                CollectReleasedGraphs();
            }

            Require(
                worker.IsAlive && AllReleased(state.Released!),
                "The collection, subscriber, name and event payload collect before their creating thread exits.");
            Require(
                AllAlive(state.Retained!),
                "The deliberately held subscribed collection retains every corresponding positive control.");
            GC.KeepAlive(state.Held);
        }
        finally
        {
            release.Set();
            joined = worker.Join(TimeSpan.FromSeconds(WorkerSeconds));
        }

        Require(
            joined && state.Failure is null,
            "The background observer exits finitely without masking an original test failure.");
        return Task.CompletedTask;
    }

    /// <summary>Unsubscribing releases consumer-owned payloads while an empty publisher stays rooted.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task RemovedSubscriberAndEventPayloadReleaseWithPublisherHeld()
    {
        var removedPublisher = new SortDescriptionCollection();
        var retainedPublisher = new SortDescriptionCollection();
        var removed = CreateSubscriptionGraph(removedPublisher, remove: true);
        var retained = CreateSubscriptionGraph(retainedPublisher, remove: false);
        for (var attempt = 0; attempt < CollectionAttempts && !ConsumerReleased(removed); attempt++)
        {
            CollectReleasedGraphs();
        }

        Require(
            ConsumerReleased(removed) && removed.Collection.IsAlive && removedPublisher.Count == 0,
            "Removed handlers and their captured values release while the real publisher remains held.");
        Require(
            AllAlive(retained),
            "An attached publisher retains the subscriber, accepted name and last event as a positive control.");
        GC.KeepAlive(removedPublisher);
        GC.KeepAlive(retainedPublisher);
        return Task.CompletedTask;
    }

    /// <summary>Creates graphs in a separate frame and then stays idle with only scalar/weak observations.</summary>
    /// <param name="state">The weak observations and one deliberate held collection.</param>
    /// <param name="ready">Signals the completed setup.</param>
    /// <param name="release">The finite exit signal.</param>
    private static void ObserveLifetimeWorker(LifetimeState state, ManualResetEventSlim ready, ManualResetEventSlim release)
    {
        try
        {
            CreateIdleGraphs(state);
            ready.Set();
            if (!release.Wait(TimeSpan.FromSeconds(WorkerSeconds)))
            {
                state.Failure = new TimeoutException("The lifetime worker was not released within its deadline.");
            }
        }
        catch (Exception error)
        {
            state.Failure = error;
            ready.Set();
        }
    }

    /// <summary>Ends the local strong lifetimes before the live-idle observation.</summary>
    /// <param name="state">The weak/held result channels.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void CreateIdleGraphs(LifetimeState state)
    {
        state.Released = CreateSubscriptionGraph(new(), remove: false);
        var held = new SortDescriptionCollection();
        state.Held = held;
        state.Retained = CreateSubscriptionGraph(held, remove: false);
    }

    /// <summary>Uses a real event to connect a subscriber and its retained accepted payload.</summary>
    /// <param name="publisher">The actual collection.</param>
    /// <param name="remove">Whether to remove the subscription and stored criterion before returning.</param>
    /// <returns>Only weak observations of the resulting graph.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakGraph CreateSubscriptionGraph(SortDescriptionCollection publisher, bool remove)
    {
        var name = new string('p', PayloadNameLength);
        var subscriber = new LifetimeSubscriber();
        ((INotifyCollectionChanged)publisher).CollectionChanged += subscriber.OnChanged;
        publisher.Add(new(name, ListSortDirection.Ascending));
        Require(
            subscriber.Last?.NewItems?[0] is SortDescription { IsSealed: true },
            "The retained event actually came from an accepted collection insertion.");
        var graph = new WeakGraph(new(publisher), new(subscriber), new(name), new(subscriber.Last!));
        if (remove)
        {
            ((INotifyCollectionChanged)publisher).CollectionChanged -= subscriber.OnChanged;
            publisher.Clear();
        }

        return graph;
    }

    /// <summary>Checks all objects in a graph without extending any target's strong lifetime.</summary>
    /// <param name="graph">The weak observations.</param>
    /// <returns>Whether every object has been released.</returns>
    private static bool AllReleased(WeakGraph graph) => !graph.Collection.IsAlive && ConsumerReleased(graph);

    /// <summary>Checks the removable consumer graph separately from its intentionally held publisher.</summary>
    /// <param name="graph">The weak observations.</param>
    /// <returns>Whether all consumer-owned values have been released.</returns>
    private static bool ConsumerReleased(WeakGraph graph) => !graph.Subscriber.IsAlive && !graph.Name.IsAlive && !graph.Arguments.IsAlive;

    /// <summary>Checks corresponding real retained positive controls.</summary>
    /// <param name="graph">The weak observations.</param>
    /// <returns>Whether each target remains reachable.</returns>
    private static bool AllAlive(WeakGraph graph) => graph.Collection.IsAlive && graph.Subscriber.IsAlive && graph.Name.IsAlive && graph.Arguments.IsAlive;

    /// <summary>Separates genuine roots from temporary unreachable event cycles.</summary>
    [SuppressMessage("Performance", "PSH1021", Justification = "Forced GC distinguishes released event graphs from held positive controls while the creating physical thread remains idle.")]
    private static void CollectReleasedGraphs()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Holds scalar/weak observations and one intentional collection root.</summary>
    private sealed class LifetimeState
    {
        /// <summary>Gets or sets the graph whose strong frame has ended.</summary>
        public WeakGraph? Released { get; set; }

        /// <summary>Gets or sets the deliberately retained graph's observations.</summary>
        public WeakGraph? Retained { get; set; }

        /// <summary>Gets or sets its real strong collection root.</summary>
        public SortDescriptionCollection? Held { get; set; }

        /// <summary>Gets or sets the original worker error.</summary>
        public Exception? Failure { get; set; }
    }

    /// <summary>A genuine consumer retains the exact payload accepted through the public interface.</summary>
    private sealed class LifetimeSubscriber
    {
        /// <summary>Gets the most recent real event.</summary>
        public NotifyCollectionChangedEventArgs? Last { get; private set; }

        /// <summary>Retains a real accepted change until the subscriber becomes unreachable.</summary>
        /// <param name="sender">The collection.</param>
        /// <param name="e">The actual event argument.</param>
        public void OnChanged(object? sender, NotifyCollectionChangedEventArgs e) => Last = e;
    }

    /// <summary>Contains no strong product or consumer references.</summary>
    /// <param name="Collection">The collection.</param>
    /// <param name="Subscriber">The ordinary event target.</param>
    /// <param name="Name">The actual stored property-name string.</param>
    /// <param name="Arguments">The actual event argument retained by the target.</param>
    private sealed record WeakGraph(WeakReference Collection, WeakReference Subscriber, WeakReference Name, WeakReference Arguments);
}
