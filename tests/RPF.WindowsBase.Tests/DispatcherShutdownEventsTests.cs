// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>Verifies shutdown phase ordering and reclamation despite callback faults.</summary>
public sealed class DispatcherShutdownEventsTests
{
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
        var finishedSawCompleted = false;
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
        await Assert.That(finishedSawCompleted).IsTrue();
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

    /// <summary>Foreign threads cannot trigger owner lifecycle handlers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShutdownRejectsForeignThread()
    {
        var dispatcher = new Dispatcher();
        var fired = false;
        dispatcher.ShutdownStarted += (_, _) => fired = true;
        Exception? observed = null;
        var worker = new Thread(() =>
        {
            try
            {
                dispatcher.InvokeShutdown();
            }
            catch (Exception error)
            {
                observed = error;
            }
        });
        worker.Start();
        worker.Join();
        var started = dispatcher.HasShutdownStarted;
        dispatcher.InvokeShutdown();
        await Assert.That(observed is InvalidOperationException).IsTrue();
        await Assert.That(started).IsFalse();
        await Assert.That(fired).IsTrue();
    }
}
