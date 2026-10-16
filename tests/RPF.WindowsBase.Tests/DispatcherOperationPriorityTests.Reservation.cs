// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>Checks exact queue ownership and the private reservation's terminal cutoff.</summary>
public sealed partial class DispatcherOperationPriorityTests
{
    /// <summary>A dequeued pending operation remains executable and is never reserved by a setter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DequeuedPendingSetterCannotDropTheExecutingCallback()
    {
        List<(bool Condition, string Message)> observations = [];
        var dispatcher = new Dispatcher();
        var calls = 0;
        var operation = dispatcher.InvokeAsync(() => calls++, DispatcherPriority.Background);
        var dequeued = Ready(dispatcher).Dequeue();
        operation.Priority = DispatcherPriority.Send;
        observations.Add((ReferenceEquals(operation, dequeued), "ReferenceEquals(operation, dequeued) IsTrue "));
        observations.Add((operation.Status == DispatcherOperationStatus.Pending, "operation.Status IsEqualTo DispatcherOperationStatus.Pending"));
        observations.Add((operation.Priority == DispatcherPriority.Background, "operation.Priority IsEqualTo DispatcherPriority.Background"));
        observations.Add((operation.Execute() is null, "operation.Execute() IsNull "));
        observations.Add((calls == FirstCallback, "calls IsEqualTo FirstCallback"));
        observations.Add((operation.Status == DispatcherOperationStatus.Completed, "operation.Status IsEqualTo DispatcherOperationStatus.Completed"));
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }

    /// <summary>An abort-winning removed entry is restored with its exact original key and priority.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AbortWinningReservationRestoresReadyAndDelayedKeys()
    {
        List<(bool Condition, string Message)> observations = [];
        var clock = new PriorityClock();
        var dispatcher = new Dispatcher(clock);
        var ready = dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
        var delayed = dispatcher.Schedule(static () => { }, DispatcherPriority.Background, TimeSpan.TicksPerSecond);
        _ = Ready(dispatcher).TryPeek(out _, out var originalReady);
        _ = Delayed(dispatcher).TryPeek(out _, out var originalDelayed);
        RestoreAbortWinner(dispatcher, ready, false, originalReady);
        RestoreAbortWinner(dispatcher, delayed, true, originalDelayed);
        _ = Ready(dispatcher).TryPeek(out _, out var afterReady);
        _ = Delayed(dispatcher).TryPeek(out _, out var afterDelayed);
        observations.Add((afterReady == originalReady, "afterReady IsEqualTo originalReady"));
        observations.Add((afterDelayed == originalDelayed, "afterDelayed IsEqualTo originalDelayed"));
        observations.Add((ready.Priority == DispatcherPriority.Background, "ready.Priority IsEqualTo DispatcherPriority.Background"));
        observations.Add((delayed.Priority == DispatcherPriority.Background, "delayed.Priority IsEqualTo DispatcherPriority.Background"));
        observations.Add((ready.Status == DispatcherOperationStatus.Aborted, "ready.Status IsEqualTo DispatcherOperationStatus.Aborted"));
        observations.Add((delayed.Status == DispatcherOperationStatus.Aborted, "delayed.Status IsEqualTo DispatcherOperationStatus.Aborted"));
        clock.Advance(TimeSpan.TicksPerSecond);
        dispatcher.Pump();
        observations.Add((Ready(dispatcher).Count == 0, "Ready(dispatcher).Count IsEqualTo 0"));
        observations.Add((Delayed(dispatcher).Count == 0, "Delayed(dispatcher).Count IsEqualTo 0"));
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }

    /// <summary>A real abort waits through the private reservation while its public state remains Pending.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReservedPendingStatusAndEventCutoffRemainCanonical()
    {
        List<(bool Condition, string Message)> observations = [];
        var dispatcher = new Dispatcher();
        var operation = dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Inactive);
        var delivered = 0;
        operation.Aborted += (_, _) => delivered++;
        var completion = typeof(DispatcherOperation).GetField("_completion", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var state = completion.GetValue(operation)!;
        var eventGate = state.GetType().GetProperty("Gate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(state)!;
        var observation = ExerciseReservedAbort(dispatcher, operation, eventGate);
        var late = 0;
        operation.Aborted += (_, _) => late++;
        observations.Add((observation.Pending, "observation.Pending IsTrue "));
        observations.Add((observation.EventGateHeld, "observation.EventGateHeld IsTrue "));
        observations.Add((observation.Won, "observation.Won IsTrue "));
        observations.Add((observation.Joined, "observation.Joined IsTrue "));
        observations.Add((observation.Failure is null, "observation.Failure IsNull "));
        observations.Add((operation.Status == DispatcherOperationStatus.Aborted, "operation.Status IsEqualTo DispatcherOperationStatus.Aborted"));
        observations.Add((!operation.Abort(), "operation.Abort() IsFalse "));
        var deliveredCallbacks = delivered;
        var lateCallbacks = late;
        dispatcher.Pump();
        await Assert.That(deliveredCallbacks).IsEqualTo(FirstCallback).Because("delivered IsEqualTo FirstCallback");
        await Assert.That(lateCallbacks).IsEqualTo(0).Because("late IsEqualTo 0");
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }
}
