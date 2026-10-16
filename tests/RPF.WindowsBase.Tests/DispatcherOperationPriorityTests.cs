// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>Exercises real priority changes without duplicate heap entries or callback equality.</summary>
public sealed partial class DispatcherOperationPriorityTests
{
    /// <summary>Moving an old entry changes its heap position while preserving admission FIFO.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RepeatedMovesPreserveOriginalSequenceAndExecuteOnce()
    {
        var dispatcher = new Dispatcher();
        var calls = new List<int>();
        var first = dispatcher.BeginInvoke(() => calls.Add(FirstCallback), DispatcherPriority.Background);
        var second = dispatcher.BeginInvoke(() => calls.Add(SecondCallback), DispatcherPriority.Background);
        var sequence = Sequence(dispatcher);
        for (var index = 0; index < MoveCount; index++)
        {
            first.Priority = DispatcherPriority.Send;
            first.Priority = DispatcherPriority.Background;
            second.Priority = DispatcherPriority.Send;
            second.Priority = DispatcherPriority.Background;
        }

        await Assert.That(Ready(dispatcher).Count).IsEqualTo(PoolFixedEntries);
        await Assert.That(Sequence(dispatcher)).IsEqualTo(sequence);
        dispatcher.Pump();
        await Assert.That(calls).IsEquivalentTo([FirstCallback, SecondCallback], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(first.Status).IsEqualTo(DispatcherOperationStatus.Completed);
    }

    /// <summary>Inactive work must not block another active entry with its obsolete heap key.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InactiveCycleRetainsWorkAndDoesNotBlockActiveCallbacks()
    {
        var dispatcher = new Dispatcher();
        var calls = new List<int>();
        var parked = dispatcher.BeginInvoke(() => calls.Add(FirstCallback), DispatcherPriority.Send);
        _ = dispatcher.BeginInvoke(() => calls.Add(SecondCallback), DispatcherPriority.Background);
        parked.Priority = DispatcherPriority.Inactive;
        dispatcher.Pump();
        await Assert.That(calls).IsEquivalentTo([SecondCallback]);
        await Assert.That(parked.Status).IsEqualTo(DispatcherOperationStatus.Pending);
        parked.Priority = DispatcherPriority.Normal;
        dispatcher.Pump();
        await Assert.That(calls).IsEquivalentTo([SecondCallback, FirstCallback], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(Ready(dispatcher).Count).IsEqualTo(0);
    }

    /// <summary>Priority changes retain the exact delayed due key and sequence.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DelayedMovesPreserveDeadlineAndQueueCounts()
    {
        var clock = new PriorityClock();
        var dispatcher = new Dispatcher(clock);
        var calls = 0;
        var operation = dispatcher.Schedule(() => calls++, DispatcherPriority.Background, TimeSpan.TicksPerSecond);
        var before = Delayed(dispatcher).Peek();
        _ = Delayed(dispatcher).TryPeek(out _, out var key);
        operation.Priority = DispatcherPriority.Inactive;
        operation.Priority = DispatcherPriority.Send;
        await Assert.That(Delayed(dispatcher).Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(before, operation)).IsTrue();
        _ = Delayed(dispatcher).TryPeek(out _, out var after);
        await Assert.That(after).IsEqualTo(key);
        dispatcher.Pump();
        await Assert.That(calls).IsEqualTo(0);
        clock.Advance(TimeSpan.TicksPerSecond);
        dispatcher.Pump();
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(operation.Status).IsEqualTo(DispatcherOperationStatus.Completed);
    }

    /// <summary>Ready lookup never invokes derived operation equality while the dispatcher is locked.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task IdentityLookupSkipsApplicationEqualityAndRestoresAbsentPrefixes()
    {
        var dispatcher = new Dispatcher();
        var calls = 0;
        var hostile = new HostileOperation(dispatcher);
        Ready(dispatcher).Enqueue(hostile, (-(int)DispatcherPriority.Normal, -1));
        var target = dispatcher.BeginInvoke(() => calls++, DispatcherPriority.Background);
        target.Priority = DispatcherPriority.Send;
        var unqueued = new DispatcherOperation(dispatcher, static () => { }, DispatcherPriority.Background, false);
        unqueued.Priority = DispatcherPriority.Normal;
        await Assert.That(unqueued.Priority).IsEqualTo(DispatcherPriority.Background);
        await Assert.That(Ready(dispatcher).Count).IsEqualTo(PoolFixedEntries);
        dispatcher.Pump();
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(hostile.Status).IsEqualTo(DispatcherOperationStatus.Completed);
    }

    /// <summary>Both generic and base references address the same pending priority and completion.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GenericBaseAndTerminalPoliciesShareTheSameStorage()
    {
        var dispatcher = new Dispatcher();
        var operation = dispatcher.InvokeAsync(static () => ExpectedResult, DispatcherPriority.Inactive);
        DispatcherOperation baseOperation = operation;
        baseOperation.Priority = DispatcherPriority.Normal;
        await Assert.That(operation.Priority).IsEqualTo(DispatcherPriority.Normal);
        dispatcher.Pump();
        baseOperation.Priority = DispatcherPriority.Send;
        await Assert.That(operation.Priority).IsEqualTo(DispatcherPriority.Normal);
        await Assert.That(operation.Result).IsEqualTo(ExpectedResult);
        await Assert.That(ReferenceEquals(operation.Task, baseOperation.Task)).IsTrue();
        await Assert.That(() => baseOperation.Priority = DispatcherPriority.Invalid).Throws<System.ComponentModel.InvalidEnumArgumentException>();
    }

    /// <summary>Inline canceled registration and shutdown-drained claims remain abortable.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1313", Justification = "Synchronous cancellation before registration is the behavior under test.")]
    public async Task CancellationAndShutdownClaimsDoNotRequireQueueMembership()
    {
        var dispatcher = new Dispatcher();
        using var source = new CancellationTokenSource();
        source.Cancel();
        var canceled = dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Normal, source.Token);
        canceled.Priority = DispatcherPriority.Send;
        await Assert.That(canceled.Status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(canceled.Priority).IsEqualTo(DispatcherPriority.Normal);
        var pending = dispatcher.InvokeAsync(static () => { });
        var events = 0;
        pending.Aborted += (_, _) =>
        {
            events++;
            pending.Priority = DispatcherPriority.Send;
        };
        dispatcher.InvokeShutdown();
        await Assert.That(pending.Status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(pending.Priority).IsEqualTo(DispatcherPriority.Normal);
        await Assert.That(events).IsEqualTo(1);
        var unqueued = new DispatcherOperation(dispatcher, static () => { }, DispatcherPriority.Normal, false);
        await Assert.That(unqueued.Abort()).IsTrue();
    }
}
