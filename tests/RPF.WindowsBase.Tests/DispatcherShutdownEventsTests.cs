// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>Verifies shutdown phase ordering and reclamation despite callback faults.</summary>
public sealed class DispatcherShutdownEventsTests
{
    /// <summary>The bounded wait for shutdown completion.</summary>
    private const int ShutdownTimeoutSeconds = 5;

    /// <summary>The bounded duration of owner pumping.</summary>
    private const int PumpTimeoutMilliseconds = 5000;

    /// <summary>The bounded wait for the foreign caller to return.</summary>
    private const int WorkerJoinTimeoutSeconds = 10;

    /// <summary>The bounded wait for the physical owner thread.</summary>
    private const int OwnerJoinTimeoutSeconds = 20;

    /// <summary>Both phases run once, reentrant shutdown is harmless, and pending callbacks are aborted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShutdownIsOrderedAndReentrant()
    {
        var dispatcher = new Dispatcher();
        var phases = new List<string>();
        var pendingRan = false;
        var operation = dispatcher.BeginInvoke(() => pendingRan = true);
        var startedSawFinished = true;
        var finishedSawCompleted = true;
        dispatcher.ShutdownStarted += (_, _) =>
        {
            phases.Add("started");
            startedSawFinished = dispatcher.HasShutdownFinished;
            dispatcher.InvokeShutdown();
        };
        dispatcher.ShutdownFinished += (_, _) =>
        {
            phases.Add("finished");
            finishedSawCompleted = dispatcher.HasShutdownFinished;
        };
        dispatcher.InvokeShutdown();
        dispatcher.InvokeShutdown();
        var phaseOrder = string.Join(",", phases);
        var operationStatus = operation.Status;
        await Assert.That(phaseOrder).IsEqualTo("started,finished");
        await Assert.That(startedSawFinished).IsFalse();

        // https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/Threading/Dispatcher.cs
        // WPF Dispatcher.ShutdownImplInSecurityContext raises the event before setting the finished flag.
        await Assert.That(finishedSawCompleted).IsFalse();
        await Assert.That(dispatcher.HasShutdownFinished).IsTrue();
        await Assert.That(operation.Task.IsCanceled).IsTrue();
        await Assert.That(pendingRan).IsFalse();
        await Assert.That(operationStatus).IsEqualTo(DispatcherOperationStatus.Aborted);
    }

    /// <summary>A failing handler cannot skip another owner or callback reclamation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShutdownFaultPreservesFirstErrorAndCompletesCleanup()
    {
        var dispatcher = new Dispatcher();
        var original = new InvalidOperationException("first");
        var secondOwnerRan = false;
        var finishedRan = false;
        var operation = dispatcher.BeginInvoke(static () => throw new InvalidOperationException("must never run"));
        dispatcher.ShutdownStarted += (_, _) => throw original;
        dispatcher.ShutdownStarted += (_, _) => secondOwnerRan = true;
        dispatcher.ShutdownFinished += (_, _) =>
        {
            finishedRan = true;
            throw new InvalidOperationException("later");
        };
        Exception? observed = null;
        try
        {
            dispatcher.InvokeShutdown();
        }
        catch (Exception error)
        {
            observed = error;
        }

        var finished = dispatcher.HasShutdownFinished;
        var canceled = operation.Task.IsCanceled;
        await Assert.That(ReferenceEquals(original, observed)).IsTrue();
        await Assert.That(secondOwnerRan).IsTrue();
        await Assert.That(finishedRan).IsTrue();
        await Assert.That(finished).IsTrue();
        await Assert.That(canceled).IsTrue();
    }

    /// <summary>Foreign shutdown marshals lifecycle handlers to the owner and late requests are harmless.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShutdownMarshalsForeignThreadAndIgnoresLateRequests()
    {
        var starts = 0;
        var finishes = 0;
        var startedOnOwner = false;
        var returned = false;
        var finished = false;
        var pumpedShutdown = false;
        var workerJoined = false;
        Exception? observed = null;
        Exception? ownerError = null;
        var owner = new Thread(() =>
        {
            try
            {
                var dispatcher = Dispatcher.CurrentDispatcher;
                var ownerThread = Environment.CurrentManagedThreadId;
                dispatcher.ShutdownStarted += (_, _) =>
                {
                    starts++;
                    startedOnOwner = Environment.CurrentManagedThreadId == ownerThread;
                };
                dispatcher.ShutdownFinished += (_, _) => finishes++;
                var worker = new Thread(() =>
                {
                    try
                    {
                        InvokeShutdownFromWorker(dispatcher, out returned);
                    }
                    catch (Exception error)
                    {
                        observed = error;
                    }
                }) { IsBackground = true };
                worker.Start();
                PumpShutdownAndJoinWorker(dispatcher, worker, out pumpedShutdown, out workerJoined);

                finished = dispatcher.HasShutdownFinished;
            }
            catch (Exception error)
            {
                ownerError = error;
            }
        }) { IsBackground = true };
        owner.Start();
        var ownerJoined = owner.Join(TimeSpan.FromSeconds(OwnerJoinTimeoutSeconds));
        await Assert.That(ownerJoined).IsTrue();
        await Assert.That(workerJoined).IsTrue();
        await Assert.That(ownerError).IsNull();
        await Assert.That(observed).IsNull();
        await Assert.That(startedOnOwner).IsTrue();
        await Assert.That(returned).IsTrue();
        await Assert.That(pumpedShutdown).IsTrue();
        await Assert.That(finished).IsTrue();
        await Assert.That(starts).IsEqualTo(1);
        await Assert.That(finishes).IsEqualTo(1);
    }

    /// <summary>Requests foreign shutdown, waits for completion, and issues the late request.</summary>
    /// <param name="dispatcher">The dispatcher owned by the other thread.</param>
    /// <param name="returned">Whether the synchronous request returned after shutdown started.</param>
    private static void InvokeShutdownFromWorker(Dispatcher dispatcher, out bool returned)
    {
        dispatcher.InvokeShutdown();
        returned = dispatcher.HasShutdownStarted;
        if (!SpinWait.SpinUntil(() => dispatcher.HasShutdownFinished, TimeSpan.FromSeconds(ShutdownTimeoutSeconds)))
        {
            throw new TimeoutException("Owner shutdown did not finish.");
        }

        dispatcher.InvokeShutdown();
    }

    /// <summary>Pumps on the physical owner and releases the foreign caller before joining it.</summary>
    /// <param name="dispatcher">The dispatcher owned by the calling thread.</param>
    /// <param name="worker">The foreign shutdown caller.</param>
    /// <param name="pumpedShutdown">Whether bounded pumping completed shutdown.</param>
    /// <param name="workerJoined">Whether the foreign caller returned within the bound.</param>
    private static void PumpShutdownAndJoinWorker(Dispatcher dispatcher, Thread worker, out bool pumpedShutdown, out bool workerJoined)
    {
        pumpedShutdown = false;
        workerJoined = false;
        try
        {
            var deadline = Environment.TickCount64 + PumpTimeoutMilliseconds;
            while (!dispatcher.HasShutdownFinished && Environment.TickCount64 < deadline)
            {
                dispatcher.Pump();
                _ = Thread.Yield();
            }

            pumpedShutdown = dispatcher.HasShutdownFinished;
        }
        finally
        {
            // Release a queued synchronous caller even if the bounded pump fails.
            try
            {
                dispatcher.InvokeShutdown();
            }
            finally
            {
                workerJoined = worker.Join(TimeSpan.FromSeconds(WorkerJoinTimeoutSeconds));
            }
        }
    }
}
