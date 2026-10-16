// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF.WindowsBase.Tests;

/// <summary>Distinguishes released description graphs from real active-collection and owner roots.</summary>
public sealed partial class GroupDescriptionFoundationTests
{
    /// <summary>The bounded number of collection attempts.</summary>
    private const int CollectionAttempts = 8;

    /// <summary>The length of an actual noninterned retained name payload.</summary>
    private const int PayloadLength = 64;

    /// <summary>Unrooted owner/collections/subscriber cycles release while their creating thread remains alive.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ReleasedGraphsCollectWhileTheirCreatingThreadRemainsIdle()
    {
        using var ready = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var state = new LifetimeState();
        var worker = new Thread(() => LifetimeWorker(state, ready, release)) { IsBackground = true };
        var joined = false;
        worker.Start();
        try
        {
            Require(ready.Wait(TimeSpan.FromSeconds(WorkerSeconds)) && state.Failure is null, "The real worker completed both graph setups.");
            Require(state.Released is not null && state.Retained is not null, "Both weak channels are genuine initialized graphs.");
            for (var index = 0; index < CollectionAttempts && !AllReleased(state.Released!); index++)
            {
                CollectReleasedGraphs();
            }

            Require(worker.IsAlive && AllReleased(state.Released!), "Every released owner, collection, comparer, payload, subscriber and argument collects before thread exit.");
            Require(AllAlive(state.Retained!), "The corresponding intentionally held owner retains all positive controls.");
            GC.KeepAlive(state.Held);
        }
        finally
        {
            release.Set();
            joined = worker.Join(TimeSpan.FromSeconds(WorkerSeconds));
        }

        Require(joined && state.Failure is null, "The background worker terminates finitely without replacing an earlier assertion error.");
        return Task.CompletedTask;
    }

    /// <summary>A detached escaped sort list retains its own items without retaining the discarded owner association.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task DetachedCriteriaDoNotRetainOwnerOrAcceptedComparer()
    {
        var detached = CreateDetachedGraph();
        for (var index = 0; index < CollectionAttempts && (detached.Owner.IsAlive || detached.Comparer.IsAlive); index++)
        {
            CollectReleasedGraphs();
        }

        Require(!detached.Owner.IsAlive && !detached.Comparer.IsAlive, "The detached list's removed private handler does not root its former owner or comparer.");
        Require(detached.Name.IsAlive && detached.Alias[0].IsSealed && detached.Alias.Count == 1, "The held old alias still retains its actual accepted item as a positive control.");
        GC.KeepAlive(detached.Alias);
        return Task.CompletedTask;
    }

    /// <summary>Escaping a currently associated collection legitimately keeps its owner alive through the active handler.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task EscapedActiveNamesAndCriteriaRetainTheirOwnersAsPositiveControls()
    {
        var names = CreateActiveRoot(names: true);
        var sorts = CreateActiveRoot(names: false);
        CollectReleasedGraphs();
        Require(names.Owner.IsAlive && sorts.Owner.IsAlive, "Active private subscriptions are genuine owner roots, not promised weak connections.");
        GC.KeepAlive(names.Collection);
        GC.KeepAlive(sorts.Collection);
        return Task.CompletedTask;
    }

    /// <summary>Creates weak-only and held-owner observations before waiting on an explicit finite release.</summary>
    /// <param name="state">The scalar/weak observations and one held positive root.</param>
    /// <param name="ready">The completed-setup signal.</param>
    /// <param name="release">The bounded exit signal.</param>
    private static void LifetimeWorker(LifetimeState state, ManualResetEventSlim ready, ManualResetEventSlim release)
    {
        try
        {
            CreateIdleGraphs(state);
            ready.Set();
            if (!release.Wait(TimeSpan.FromSeconds(WorkerSeconds)))
            {
                state.Failure = new TimeoutException("The idle lifetime worker was not released.");
            }
        }
        catch (Exception error)
        {
            state.Failure = error;
            ready.Set();
        }
    }

    /// <summary>Ends the temporary strong frames before the idle-thread observation.</summary>
    /// <param name="state">The weak result channels.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void CreateIdleGraphs(LifetimeState state)
    {
        state.Released = CreateGraph(new());
        var held = new Probe();
        state.Held = held;
        state.Retained = CreateGraph(held);
    }

    /// <summary>Connects real collection, comparer, user payload and subscriber lifetimes.</summary>
    /// <param name="owner">The actual description.</param>
    /// <returns>Only weak observations of the connected graph.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakGraph CreateGraph(Probe owner)
    {
        var names = owner.GroupNames;
        var payload = new string('g', PayloadLength);
        names.Add(payload);
        var comparer = new ForbiddenComparer();
        owner.CustomSort = comparer;
        var sorts = owner.SortDescriptions;
        var subscriber = new LifetimeSubscriber();
        ((INotifyPropertyChanged)owner).PropertyChanged += subscriber.OnChanged;
        var args = new PropertyChangedEventArgs(new string('e', PayloadLength));
        owner.Raise(args);
        Require(ReferenceEquals(subscriber.Last, args), "The event graph contains an actually published caller-owned argument.");
        return new(new(owner), new(names), new(sorts), new(payload), new(comparer), new(subscriber), new(args));
    }

    /// <summary>Returns only the old escaped list and weak former-owner/comparer observations.</summary>
    /// <returns>The detached graph.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static DetachedGraph CreateDetachedGraph()
    {
        var owner = new Probe();
        var old = owner.SortDescriptions;
        var name = new string('d', PayloadLength);
        old.Add(new(name, ListSortDirection.Ascending));
        var comparer = new ForbiddenComparer();
        owner.CustomSort = comparer;
        return new(old, new(owner), new(comparer), new(name));
    }

    /// <summary>Returns an escaped active collection whose private handler retains the owner.</summary>
    /// <param name="names">Whether to expose the names or sort collection.</param>
    /// <returns>The deliberately held collection and weak owner.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ActiveRoot CreateActiveRoot(bool names)
    {
        var owner = new Probe();
        object collection = names ? owner.GroupNames : owner.SortDescriptions;
        return new(collection, new(owner));
    }

    /// <summary>Checks weak observations without retaining any target.</summary>
    /// <param name="graph">The actual graph.</param>
    /// <returns>Whether all targets released.</returns>
    private static bool AllReleased(WeakGraph graph) => Array.TrueForAll(graph.Values, static value => !value.IsAlive);

    /// <summary>Checks that the matching intentionally held graph is a real positive control.</summary>
    /// <param name="graph">The actual graph.</param>
    /// <returns>Whether all targets remain live.</returns>
    private static bool AllAlive(WeakGraph graph) => Array.TrueForAll(graph.Values, static value => value.IsAlive);

    /// <summary>Separates unreachable cycles from intentionally held active roots.</summary>
    [SuppressMessage("Performance", "PSH1021", Justification = "Forced GC verifies released graphs against held positive roots while the creating physical thread remains idle.")]
    private static void CollectReleasedGraphs()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Transfers weak observations plus one explicit positive root between synchronized workers.</summary>
    private sealed class LifetimeState
    {
        /// <summary>Gets or sets the released graph.</summary>
        public WeakGraph? Released { get; set; }

        /// <summary>Gets or sets the held graph's weak observations.</summary>
        public WeakGraph? Retained { get; set; }

        /// <summary>Gets or sets the only deliberately held description.</summary>
        public Probe? Held { get; set; }

        /// <summary>Gets or sets the original worker failure.</summary>
        public Exception? Failure { get; set; }
    }

    /// <summary>Retains an actual published event argument while subscribed.</summary>
    private sealed class LifetimeSubscriber
    {
        /// <summary>Gets the actual last arguments.</summary>
        public PropertyChangedEventArgs? Last { get; private set; }

        /// <summary>Captures the original arguments without adding a publisher root.</summary>
        /// <param name="sender">The actual publisher.</param>
        /// <param name="e">The published arguments.</param>
        public void OnChanged(object? sender, PropertyChangedEventArgs e) => Last = e;
    }

    /// <summary>Contains weak references only.</summary>
    /// <param name="Values">Owner, names, sorts, payload, comparer, subscriber and arguments.</param>
    private sealed record WeakGraph(params WeakReference[] Values);

    /// <summary>Holds only the old list strongly.</summary>
    /// <param name="Alias">The escaped detached list.</param>
    /// <param name="Owner">The former owner.</param>
    /// <param name="Comparer">The formerly accepted comparer.</param>
    /// <param name="Name">The actual name still held in the old list.</param>
    private sealed record DetachedGraph(SortDescriptionCollection Alias, WeakReference Owner, WeakReference Comparer, WeakReference Name);

    /// <summary>Holds an actual active collection strongly and observes its owner weakly.</summary>
    /// <param name="Collection">The names or criteria collection.</param>
    /// <param name="Owner">The corresponding description.</param>
    private sealed record ActiveRoot(object Collection, WeakReference Owner);
}
