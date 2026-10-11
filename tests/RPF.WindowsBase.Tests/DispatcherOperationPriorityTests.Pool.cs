// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NET9_0_OR_GREATER

namespace RPF.WindowsBase.Tests;

/// <summary>Requires real net8 pool diagnostics before accepting the fallback reentry controls.</summary>
public sealed partial class DispatcherOperationPriorityTests
{
    /// <summary>Names the runtime event emitted by an actual pool rental.</summary>
    private const string BufferRentedEvent = "BufferRented";

    /// <summary>Rental-time growth cannot overrun the snapshot and occurs before any partial drain.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PoolRentListenerGrowthRevalidatesCapacityOutsideQueueScope()
    {
        List<(bool Condition, string Message)> observations = [];
        var dispatcher = new Dispatcher();
        var calls = 0;
        var operation = dispatcher.BeginInvoke(() => calls++, DispatcherPriority.Inactive);
        var accessible = false;
        using var listener = new PriorityPoolListener(BufferRentedEvent);
        listener.CalibrateTypedPool();
        listener.Arm(() =>
        {
            accessible = CanPostFromWorker(dispatcher);
            if (listener.RentalLength is <= 0 or > MaximumPoolLength)
            {
                throw new InvalidOperationException("A real bounded rental size was not observed.");
            }

            for (var index = 0; index < listener.RentalLength + PoolGrowth; index++)
            {
                _ = dispatcher.BeginInvoke(static () => { });
            }
        });
        operation.Priority = DispatcherPriority.Send;
        observations.Add((listener.Observed == 1, "listener.Observed IsEqualTo 1"));
        observations.Add((listener.Failure is null, "listener.Failure IsNull "));
        observations.Add((accessible, "accessible IsTrue "));
        observations.Add((Ready(dispatcher).Count == listener.RentalLength + PoolGrowth + PoolFixedEntries, "Ready(dispatcher).Count IsEqualTo listener.RentalLength + PoolGrowth + PoolFixedEntries"));
        dispatcher.Pump();
        observations.Add((calls == 1, "calls IsEqualTo 1"));
        observations.Add((Ready(dispatcher).Count == 0, "Ready(dispatcher).Count IsEqualTo 0"));
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }

    /// <summary>Return-time nested publication must survive because no outer priority store follows Return.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PoolReturnListenerSeesCommittedQueueAndKeepsNestedPriority()
    {
        List<(bool Condition, string Message)> observations = [];
        var dispatcher = new Dispatcher();
        var operation = dispatcher.BeginInvoke(static () => { }, DispatcherPriority.Inactive);
        var observed = DispatcherPriority.Invalid;
        var accessible = false;
        using var listener = new PriorityPoolListener("BufferReturned");
        listener.CalibrateTypedPool();
        listener.Arm(() =>
        {
            observed = operation.Priority;
            accessible = CanPostFromWorker(dispatcher);
            operation.Priority = DispatcherPriority.Background;
        });
        operation.Priority = DispatcherPriority.Send;
        observations.Add((listener.Observed == 1, "listener.Observed IsEqualTo 1"));
        observations.Add((listener.Failure is null, "listener.Failure IsNull "));
        observations.Add((accessible, "accessible IsTrue "));
        observations.Add((observed == DispatcherPriority.Send, "observed IsEqualTo DispatcherPriority.Send"));
        observations.Add((operation.Priority == DispatcherPriority.Background, "operation.Priority IsEqualTo DispatcherPriority.Background"));
        dispatcher.Pump();
        observations.Add((operation.Status == DispatcherOperationStatus.Completed, "operation.Status IsEqualTo DispatcherOperationStatus.Completed"));
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }

    /// <summary>Holds an explicitly witnessed returned buffer; unsupported diagnostic correlation fails the control.</summary>
    /// <param name="changePriority">The actual setter calls to observe.</param>
    /// <returns>The caller-owned rental that must stay rooted throughout collection.</returns>
    private static (DispatcherOperation Element, long First, long Sequence)[] HoldWitnessedPriorityBuffer(Action changePriority)
    {
        using var rented = new PriorityPoolListener(BufferRentedEvent);
        using var returned = new PriorityPoolListener("BufferReturned");
        rented.CalibrateTypedPool();
        returned.CalibrateTypedPool();
        var pool = System.Buffers.ArrayPool<(DispatcherOperation, long, long)>.Shared;
        var seed = pool.Rent(1);
        var seedId = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(seed);
        pool.Return(seed, clearArray: true);
        rented.Arm(static () => { });
        returned.Arm(static () => { });
        changePriority();
        var held = pool.Rent(1);
        if (rented.Observed != 1 || returned.Observed != 1 || rented.Failure is not null || returned.Failure is not null ||
            rented.BufferId != seedId || returned.BufferId != seedId || !ReferenceEquals(seed, held) ||
            Array.Exists(held, static cell => cell.Item1 is not null || cell.Item2 != 0 || cell.Item3 != 0))
        {
            pool.Return(held, clearArray: true);
            throw new InvalidOperationException("The actual tuple-pool rental/return and cleared held-buffer witness did not match.");
        }

        return held;
    }
}
#endif
