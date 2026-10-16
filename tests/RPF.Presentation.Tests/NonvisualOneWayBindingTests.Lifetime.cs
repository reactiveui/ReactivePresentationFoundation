// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Uses actual physical producer/owner threads and held graphs to test weak queued notifications.</summary>
public sealed partial class NonvisualOneWayBindingTests
{
    /// <summary>A foreign producer queues weak work; clear before owner pumping makes the old notification inert.</summary>
    /// <param name="clear">Selects the clear test case.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ForeignProducerUpdatesOnlyOnOwnerAndHonorsClear(bool clear)
    {
        var ownerThread = Environment.CurrentManagedThreadId;
        var target = new DependencyObject();
        var source = new NotificationSource();
        _ = BindingOperations.SetBinding(target, ValueProperty, Define(source));
        Exception? failure = null;
        var worker = new Thread(() => failure = Capture(() => source.Number = ChangedValue)) { IsBackground = true };
        worker.Start();
        var joined = worker.Join(TimeSpan.FromSeconds(WorkerSeconds));
        var beforePump = target.GetValue(ValueProperty);
        var beforeReads = source.Reads;
        if (clear)
        {
            BindingOperations.ClearBinding(target, ValueProperty);
        }

        Dispatcher.CurrentDispatcher.Pump();
        var afterPump = target.GetValue(ValueProperty);
        var readThread = source.ReadThread;
        var afterReads = source.Reads;
        BindingOperations.ClearBinding(target, ValueProperty);
        await Assert.That(joined).IsTrue();
        await Assert.That(failure).IsNull();
        await Assert.That(beforePump).IsEqualTo(InitialValue);
        await Assert.That(beforeReads).IsEqualTo(1);
        await Assert.That(afterPump).IsEqualTo(clear ? 0 : ChangedValue);
        await Assert.That(afterReads).IsEqualTo(clear ? beforeReads : beforeReads + 1);
        await Assert.That(readThread).IsEqualTo(ownerThread);
        await Assert.That(source.Removes).IsEqualTo(1);
    }

    /// <summary>A cached foreign notification cannot revive an old binding after a live replacement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueuedOldProducerCannotPublishOverReplacement()
    {
        var target = new DependencyObject();
        var source = new NotificationSource();
        var next = new NotificationSource { Number = NewOwnerValue };
        _ = BindingOperations.SetBinding(target, ValueProperty, Define(source));
        Exception? failure = null;
        var worker = new Thread(() => failure = Capture(() => source.Number = ChangedValue)) { IsBackground = true };
        worker.Start();
        var joined = worker.Join(TimeSpan.FromSeconds(WorkerSeconds));
        var expression = BindingOperations.SetBinding(target, ValueProperty, Define(next));
        Dispatcher.CurrentDispatcher.Pump();
        var value = target.GetValue(ValueProperty);
        var raw = target.ReadLocalValue(ValueProperty);
        BindingOperations.ClearBinding(target, ValueProperty);
        await Assert.That(joined).IsTrue();
        await Assert.That(failure).IsNull();
        await Assert.That(value).IsEqualTo(NewOwnerValue);
        await Assert.That(raw).IsSameReferenceAs(expression);
        await Assert.That(source.Reads).IsEqualTo(1);
        await Assert.That(source.Removes).IsEqualTo(1);
        await Assert.That(next.Removes).IsEqualTo(1);
    }

    /// <summary>An idle LIVE owner and its unprocessed queue cannot retain a dropped receiving graph or its source.</summary>
    /// <param name="holdSource">Selects the holdSource test case.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    [SuppressMessage("Performance", "PSH1021", Justification = "Forced collection is the subject of the held-root and weak queued-graph lifetime assertions.")]
    public async Task UnprocessedQueueDoesNotRetainClientsAndPrunesOnlyOnOwner(bool holdSource)
    {
        var state = new LifetimeState();
        var worker = new Thread(() => RunLifetimeOwner(state)) { IsBackground = true };
        worker.Start();
        var ready = state.Ready.Wait(TimeSpan.FromSeconds(WorkerSeconds));
        var positive = false;
        var released = false;
        var aliveWhileIdle = false;
        var noForeignRemoval = false;
        try
        {
            if (ready && state.Failure is null)
            {
                CollectReleased();
                positive = HeldGraphAlive(state);
                QueueAndRelease(state, holdSource);
                CollectReleased();
                released = ReleasedGraphMatches(state, holdSource);
                aliveWhileIdle = worker.IsAlive;
                noForeignRemoval = !holdSource || state.Source?.Removes == 0;
            }
        }
        finally
        {
            state.Resume.Set();
        }

        var joined = worker.Join(TimeSpan.FromSeconds(WorkerSeconds));
        var failure = state.Failure;
        var ownerRemoval = !holdSource || (state.Removes == 1 && state.RemovalThread == state.OwnerThread);
        if (joined)
        {
            state.Dispose();
        }

        await Assert.That(ready).IsTrue();
        await Assert.That(joined).IsTrue();
        await Assert.That(failure).IsNull();
        await Assert.That(positive).IsTrue();
        await Assert.That(released).IsTrue();
        await Assert.That(aliveWhileIdle).IsTrue();
        await Assert.That(state.ReadsAfterQueue).IsEqualTo(1);
        await Assert.That(noForeignRemoval).IsTrue();
        await Assert.That(ownerRemoval).IsTrue();
    }

    /// <summary>Runs the CreateHeldGraph test operation.</summary>
    /// <param name="state">The state test input.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void CreateHeldGraph(LifetimeState state)
    {
        var target = new DependencyObject();
        var source = new NotificationSource();
        var expression = BindingOperations.SetBinding(target, ValueProperty, Define(source));
        state.Target = target;
        state.Source = source;
        state.Expression = expression;
        state.TargetReference = new(target);
        state.SourceReference = new(source);
        state.ExpressionReference = new(expression);
    }

    /// <summary>Runs the HeldGraphAlive test operation.</summary>
    /// <param name="state">The state test input.</param>
    /// <returns>The observed test result.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool HeldGraphAlive(LifetimeState state) =>
        state.TargetReference?.IsAlive == true && state.SourceReference?.IsAlive == true && state.ExpressionReference?.IsAlive == true;

    /// <summary>Runs the QueueAndRelease test operation.</summary>
    /// <param name="state">The state test input.</param>
    /// <param name="holdSource">The holdSource test input.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void QueueAndRelease(LifetimeState state, bool holdSource)
    {
        var source = state.Source ?? throw new InvalidOperationException("A real held source is required.");
        source.Number = ChangedValue;
        state.ReadsAfterQueue = source.Reads;
        state.Target = null;
        state.Expression = null;
        if (holdSource)
        {
            return;
        }

        state.Source = null;
    }

    /// <summary>Runs the ReleasedGraphMatches test operation.</summary>
    /// <param name="state">The state test input.</param>
    /// <param name="holdSource">The holdSource test input.</param>
    /// <returns>The observed test result.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool ReleasedGraphMatches(LifetimeState state, bool holdSource) =>
        state.TargetReference?.IsAlive == false && state.ExpressionReference?.IsAlive == false &&
        state.SourceReference?.IsAlive == holdSource;

    /// <summary>Runs the CollectReleased test operation.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [SuppressMessage("Performance", "PSH1021", Justification = "The bounded collection helper establishes independently held and released graph controls.")]
    private static void CollectReleased()
    {
        for (var round = 0; round < CollectionRounds; round++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }

    /// <summary>Runs the RunLifetimeOwner test operation.</summary>
    /// <param name="state">The state test input.</param>
    private static void RunLifetimeOwner(LifetimeState state)
    {
        try
        {
            state.OwnerThread = Environment.CurrentManagedThreadId;
            var dispatcher = Dispatcher.CurrentDispatcher;
            CreateHeldGraph(state);
            state.Ready.Set();
            if (!state.Resume.Wait(TimeSpan.FromSeconds(WorkerSeconds)))
            {
                throw new TimeoutException("Finite owner resume wait expired.");
            }

            dispatcher.Pump();
            state.Removes = state.Source?.Removes ?? 0;
            state.RemovalThread = state.Source?.RemoveThread ?? 0;
            if (state.Target is { } held)
            {
                BindingOperations.ClearBinding(held, ValueProperty);
            }

            dispatcher.InvokeShutdown();
        }
        catch (Exception error)
        {
            state.Failure = error;
            state.Ready.Set();
        }
    }

    /// <summary>Supplies the LifetimeState ownership test fixture.</summary>
    private sealed class LifetimeState : IDisposable
    {
        /// <summary>Gets the Ready test operation.</summary>
        internal ManualResetEventSlim Ready { get; } = new(false);

        /// <summary>Gets the Resume test operation.</summary>
        internal ManualResetEventSlim Resume { get; } = new(false);

        /// <summary>Gets or sets the Target test state.</summary>
        internal DependencyObject? Target { get; set; }

        /// <summary>Gets or sets the Source test state.</summary>
        internal NotificationSource? Source { get; set; }

        /// <summary>Gets or sets the Expression test state.</summary>
        internal BindingExpressionBase? Expression { get; set; }

        /// <summary>Gets or sets the TargetReference test state.</summary>
        internal WeakReference? TargetReference { get; set; }

        /// <summary>Gets or sets the SourceReference test state.</summary>
        internal WeakReference? SourceReference { get; set; }

        /// <summary>Gets or sets the ExpressionReference test state.</summary>
        internal WeakReference? ExpressionReference { get; set; }

        /// <summary>Gets or sets the Failure test state.</summary>
        internal Exception? Failure { get; set; }

        /// <summary>Gets or sets the OwnerThread test state.</summary>
        internal int OwnerThread { get; set; }

        /// <summary>Gets or sets the RemovalThread test state.</summary>
        internal int RemovalThread { get; set; }

        /// <summary>Gets or sets the Removes test state.</summary>
        internal int Removes { get; set; }

        /// <summary>Gets or sets the ReadsAfterQueue test state.</summary>
        internal int ReadsAfterQueue { get; set; }

        /// <inheritdoc/>
        public void Dispose()
        {
            Ready.Dispose();
            Resume.Dispose();
        }
    }
}

/// <summary>Checks that a real dependency-source token also lacks a strong receiving graph.</summary>
public sealed partial class NonvisualOneWayBindingTests
{
    /// <summary>A held dependency producer keeps its own value alive while its unrooted target/expression collect.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "PSH1021", Justification = "The test compares a genuinely held dependency-source graph with returned release frames.")]
    public async Task HeldDependencySourceCannotRetainReleasedTarget()
    {
        var lease = CreateDependencyLease();
        CollectReleased();
        var held = DependencyLeaseAlive(lease);
        ReleaseDependencyLease(lease);
        CollectReleased();
        var dead = DependencyLeaseDead(lease);
        lease.Source.Number = ChangedValue;
        var sourceValue = lease.Source.Number;
        await Assert.That(held).IsTrue();
        await Assert.That(dead).IsTrue();
        await Assert.That(sourceValue).IsEqualTo(ChangedValue);
        GC.KeepAlive(lease.Source);
    }

    /// <summary>Runs the CreateDependencyLease test operation.</summary>
    /// <returns>The observed test result.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static DependencyLease CreateDependencyLease()
    {
        var source = new NumberSource();
        var target = new DependencyObject();
        var expression = BindingOperations.SetBinding(target, ValueProperty, Define(source));
        return new() { Source = source, Target = target, Expression = expression, TargetReference = new(target), ExpressionReference = new(expression) };
    }

    /// <summary>Runs the DependencyLeaseAlive test operation.</summary>
    /// <param name="lease">The lease test input.</param>
    /// <returns>The observed test result.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool DependencyLeaseAlive(DependencyLease lease) => lease.TargetReference.IsAlive && lease.ExpressionReference.IsAlive;

    /// <summary>Runs the DependencyLeaseDead test operation.</summary>
    /// <param name="lease">The lease test input.</param>
    /// <returns>The observed test result.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool DependencyLeaseDead(DependencyLease lease) => !lease.TargetReference.IsAlive && !lease.ExpressionReference.IsAlive;

    /// <summary>Runs the ReleaseDependencyLease test operation.</summary>
    /// <param name="lease">The lease test input.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ReleaseDependencyLease(DependencyLease lease)
    {
        lease.Target = null;
        lease.Expression = null;
    }

    /// <summary>Supplies the DependencyLease ownership test fixture.</summary>
    private sealed class DependencyLease
    {
        /// <summary>Gets the Source test state.</summary>
        internal required NumberSource Source { get; init; }

        /// <summary>Gets or sets the Target test state.</summary>
        internal DependencyObject? Target { get; set; }

        /// <summary>Gets or sets the Expression test state.</summary>
        internal BindingExpressionBase? Expression { get; set; }

        /// <summary>Gets the TargetReference test state.</summary>
        internal required WeakReference TargetReference { get; init; }

        /// <summary>Gets the ExpressionReference test state.</summary>
        internal required WeakReference ExpressionReference { get; init; }
    }
}
