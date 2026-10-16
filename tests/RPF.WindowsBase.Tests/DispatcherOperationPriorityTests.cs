// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>Exercises real priority changes without duplicate heap entries or callback equality.</summary>
public sealed partial class DispatcherOperationPriorityTests
{
    /// <summary>Moving an old entry changes its heap position while preserving admission FIFO.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RepeatedMovesPreserveOriginalSequenceAndExecuteOnce()
    {
        List<(bool Condition, string Message)> observations = [];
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

        observations.Add((Ready(dispatcher).Count == PoolFixedEntries, "Ready(dispatcher).Count IsEqualTo PoolFixedEntries"));
        observations.Add((Sequence(dispatcher) == sequence, "Sequence(dispatcher) IsEqualTo sequence"));
        dispatcher.Pump();
        observations.Add((calls.SequenceEqual([FirstCallback, SecondCallback]), "calls IsEquivalentTo [FirstCallback, SecondCallback], TUnit.Assertions.Enums.CollectionOrdering.Matching"));
        observations.Add((first.Status == DispatcherOperationStatus.Completed, "first.Status IsEqualTo DispatcherOperationStatus.Completed"));
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }

    /// <summary>Inactive work must not block another active entry with its obsolete heap key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InactiveCycleRetainsWorkAndDoesNotBlockActiveCallbacks()
    {
        List<(bool Condition, string Message)> observations = [];
        var dispatcher = new Dispatcher();
        var calls = new List<int>();
        var parked = dispatcher.BeginInvoke(() => calls.Add(FirstCallback), DispatcherPriority.Send);
        _ = dispatcher.BeginInvoke(() => calls.Add(SecondCallback), DispatcherPriority.Background);
        parked.Priority = DispatcherPriority.Inactive;
        dispatcher.Pump();
        observations.Add((calls.SequenceEqual([SecondCallback]), "calls IsEquivalentTo [SecondCallback]"));
        observations.Add((parked.Status == DispatcherOperationStatus.Pending, "parked.Status IsEqualTo DispatcherOperationStatus.Pending"));
        parked.Priority = DispatcherPriority.Normal;
        dispatcher.Pump();
        observations.Add((calls.SequenceEqual([SecondCallback, FirstCallback]), "calls IsEquivalentTo [SecondCallback, FirstCallback], TUnit.Assertions.Enums.CollectionOrdering.Matching"));
        observations.Add((Ready(dispatcher).Count == 0, "Ready(dispatcher).Count IsEqualTo 0"));
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }

    /// <summary>Priority changes retain the exact delayed due key and sequence.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DelayedMovesPreserveDeadlineAndQueueCounts()
    {
        List<(bool Condition, string Message)> observations = [];
        var clock = new PriorityClock();
        var dispatcher = new Dispatcher(clock);
        var calls = 0;
        var operation = dispatcher.Schedule(() => calls++, DispatcherPriority.Background, TimeSpan.TicksPerSecond);
        var before = Delayed(dispatcher).Peek();
        _ = Delayed(dispatcher).TryPeek(out _, out var key);
        operation.Priority = DispatcherPriority.Inactive;
        operation.Priority = DispatcherPriority.Send;
        observations.Add((Delayed(dispatcher).Count == 1, "Delayed(dispatcher).Count IsEqualTo 1"));
        observations.Add((ReferenceEquals(before, operation), "ReferenceEquals(before, operation) IsTrue "));
        _ = Delayed(dispatcher).TryPeek(out _, out var after);
        observations.Add((after == key, "after IsEqualTo key"));
        dispatcher.Pump();
        observations.Add((calls == 0, "calls IsEqualTo 0"));
        clock.Advance(TimeSpan.TicksPerSecond);
        dispatcher.Pump();
        observations.Add((calls == 1, "calls IsEqualTo 1"));
        observations.Add((operation.Status == DispatcherOperationStatus.Completed, "operation.Status IsEqualTo DispatcherOperationStatus.Completed"));
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }

    /// <summary>Ready lookup never invokes derived operation equality while the dispatcher is locked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IdentityLookupSkipsApplicationEqualityAndRestoresAbsentPrefixes()
    {
        List<(bool Condition, string Message)> observations = [];
        var dispatcher = new Dispatcher();
        var calls = 0;
        var tracked = new EqualityTrackingOperation(dispatcher);
        Ready(dispatcher).Enqueue(tracked, (-(int)DispatcherPriority.Normal, -1));
        var target = dispatcher.BeginInvoke(() => calls++, DispatcherPriority.Background);
        target.Priority = DispatcherPriority.Send;
        var unqueued = new DispatcherOperation(dispatcher, static () => { }, DispatcherPriority.Background, false);
        unqueued.Priority = DispatcherPriority.Normal;
        observations.Add((unqueued.Priority == DispatcherPriority.Background, "unqueued.Priority IsEqualTo DispatcherPriority.Background"));
        observations.Add((Ready(dispatcher).Count == PoolFixedEntries, "Ready(dispatcher).Count IsEqualTo PoolFixedEntries"));
        dispatcher.Pump();
        observations.Add((calls == 1, "calls IsEqualTo 1"));
        observations.Add((tracked.Status == DispatcherOperationStatus.Completed, "tracked.Status IsEqualTo DispatcherOperationStatus.Completed"));
        await Assert.That(tracked.EqualityCalls).IsEqualTo(0);
        await Assert.That(tracked.HashCalls).IsEqualTo(0);
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }

    /// <summary>Both generic and base references address the same pending priority and completion.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GenericBaseAndTerminalPoliciesShareTheSameStorage()
    {
        List<(bool Condition, string Message)> observations = [];
        var dispatcher = new Dispatcher();
        var operation = dispatcher.InvokeAsync(static () => ExpectedResult, DispatcherPriority.Inactive);
        DispatcherOperation baseOperation = operation;
        baseOperation.Priority = DispatcherPriority.Normal;
        observations.Add((operation.Priority == DispatcherPriority.Normal, "operation.Priority IsEqualTo DispatcherPriority.Normal"));
        dispatcher.Pump();
        baseOperation.Priority = DispatcherPriority.Send;
        observations.Add((operation.Priority == DispatcherPriority.Normal, "operation.Priority IsEqualTo DispatcherPriority.Normal"));
        observations.Add((operation.Result == ExpectedResult, "operation.Result IsEqualTo ExpectedResult"));
        observations.Add((ReferenceEquals(operation.Task, baseOperation.Task), "ReferenceEquals(operation.Task, baseOperation.Task) IsTrue "));
        Exception? invalidPriority = null;
        try
        {
            baseOperation.Priority = DispatcherPriority.Invalid;
        }
        catch (Exception error)
        {
            invalidPriority = error;
        }

        observations.Add((invalidPriority is System.ComponentModel.InvalidEnumArgumentException, "An invalid priority throws the canonical exception."));
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }

    /// <summary>Inline canceled registration and shutdown-drained claims remain abortable.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CancellationAndShutdownClaimsDoNotRequireQueueMembership()
    {
        List<(bool Condition, string Message)> observations = [];
        using var source = new CancellationTokenSource();
        await source.CancelAsync();
        var dispatcher = new Dispatcher();
        var canceled = dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Normal, source.Token);
        canceled.Priority = DispatcherPriority.Send;
        observations.Add((canceled.Status == DispatcherOperationStatus.Aborted, "canceled.Status IsEqualTo DispatcherOperationStatus.Aborted"));
        observations.Add((canceled.Priority == DispatcherPriority.Normal, "canceled.Priority IsEqualTo DispatcherPriority.Normal"));
        var pending = dispatcher.InvokeAsync(static () => { });
        var events = 0;
        pending.Aborted += (_, _) =>
        {
            events++;
            pending.Priority = DispatcherPriority.Send;
        };
        dispatcher.InvokeShutdown();
        observations.Add((pending.Status == DispatcherOperationStatus.Aborted, "pending.Status IsEqualTo DispatcherOperationStatus.Aborted"));
        observations.Add((pending.Priority == DispatcherPriority.Normal, "pending.Priority IsEqualTo DispatcherPriority.Normal"));
        var deliveredEvents = events;
        var unqueued = new DispatcherOperation(dispatcher, static () => { }, DispatcherPriority.Normal, false);
        observations.Add((unqueued.Abort(), "unqueued.Abort() IsTrue "));
        await Assert.That(deliveredEvents).IsEqualTo(1).Because("events IsEqualTo 1");
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }
}
