// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>Checks exact queue ownership and the private reservation's terminal cutoff.</summary>
public sealed partial class DispatcherOperationPriorityTests
{
    /// <summary>Invokes the real post-removal helper after a real cancellation claim, without a product hook.</summary>
    /// <typeparam name="TKey">The exact original built-in heap key.</typeparam>
    /// <param name="dispatcher">The actual queue owner.</param>
    /// <param name="operation">The queued identity.</param>
    /// <param name="delayed">Whether this is the delayed queue.</param>
    /// <param name="original">The saved original key.</param>
    private static void RestoreAbortWinner<TKey>(Dispatcher dispatcher, DispatcherOperation operation, bool delayed, TKey original)
    {
#if NET9_0_OR_GREATER
        lock ((Lock)Field("_gate").GetValue(dispatcher)!)
#else
        lock (Field("_gate").GetValue(dispatcher)!)
#endif
        {
            var removed = delayed ? Delayed(dispatcher).Dequeue() : Ready(dispatcher).Dequeue();
            if (!ReferenceEquals(removed, operation) || !operation.Abort())
            {
                throw new InvalidOperationException("The actual removed identity did not lose its reservation to Abort.");
            }

            var name = delayed ? "RequeueDelayedPriority" : "RequeueReadyPriority";
            var helper = typeof(Dispatcher).GetMethod(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            _ = helper.Invoke(dispatcher, [operation, DispatcherPriority.Send, original]);
        }
    }

    /// <summary>Uses only existing reservation helpers and a real event-gated Abort thread.</summary>
    /// <param name="dispatcher">The actual owner.</param>
    /// <param name="operation">The queued identity.</param>
    /// <param name="eventGate">The actual existing event carrier's gate.</param>
    /// <returns>The bounded raw-state and terminal observations.</returns>
    private static (bool Pending, bool EventGateHeld, bool Won, bool Joined, Exception? Failure) ExerciseReservedAbort(
        Dispatcher dispatcher,
        DispatcherOperation operation,
        object eventGate)
    {
        using var entered = new ManualResetEventSlim();
        var won = false;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                entered.Set();
                won = operation.Abort();
            }
            catch (Exception error)
            {
                failure = error;
            }
        }) { IsBackground = true };
        bool pending;
        bool eventGateHeld;
#if NET9_0_OR_GREATER
        lock ((Lock)Field("_gate").GetValue(dispatcher)!)
#else
        lock (Field("_gate").GetValue(dispatcher)!)
#endif
        {
            _ = Ready(dispatcher).TryDequeue(out var removed, out var key);
            if (!ReferenceEquals(operation, removed) || !operation.TryBeginPriorityChange())
            {
                throw new InvalidOperationException("The actual removed identity was not reserved.");
            }

            try
            {
                worker.Start();
                if (!entered.Wait(TimeSpan.FromSeconds(TimeoutSeconds)))
                {
                    throw new TimeoutException("The actual Abort worker did not start.");
                }

                eventGateHeld = SpinWait.SpinUntil(() => GateUnavailable(eventGate), TimeSpan.FromSeconds(TimeoutSeconds));
                pending = operation.Status == DispatcherOperationStatus.Pending && !operation.Task.IsCompleted;
            }
            finally
            {
                Ready(dispatcher).Enqueue(operation, key);
                operation.EndPriorityChange();
            }
        }

        var joined = worker.Join(TimeSpan.FromSeconds(TimeoutSeconds));
        return (pending, eventGateHeld, won, joined, failure);
    }

    /// <summary>Observes a foreign held gate without retaining it or invoking any callbacks.</summary>
    /// <param name="gate">The existing carrier gate.</param>
    /// <returns>Whether another thread currently owns it.</returns>
    private static bool GateUnavailable(object gate)
    {
#if NET9_0_OR_GREATER
        if (gate is Lock threadGate)
        {
            if (!threadGate.TryEnter())
            {
                return true;
            }

            threadGate.Exit();
            return false;
        }
#endif
        if (!Monitor.TryEnter(gate))
        {
            return true;
        }

        Monitor.Exit(gate);
        return false;
    }
}
