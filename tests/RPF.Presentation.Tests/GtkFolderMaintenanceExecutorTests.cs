// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks the independent bounded GTK folder maintenance queue.</summary>
[NotInParallel]
public sealed class GtkFolderMaintenanceExecutorTests
{
    /// <summary>The timeout for synchronizing with worker threads.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Pending operations are cancellable and snapshots are independent of blocked maintenance.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MaintenanceIsBoundedAndDoesNotBlockSnapshots()
    {
        const int WorkerCount = 2;
        using var started = new CountdownEvent(WorkerCount);
        using var finished = new CountdownEvent(WorkerCount);
        using var releaseFirst = new ManualResetEventSlim();
        using var releaseSecond = new ManualResetEventSlim();
        using var queuedStarted = new ManualResetEventSlim();
        using var queuedFinished = new ManualResetEventSlim();
        using var releaseQueued = new ManualResetEventSlim();
        using var lastStarted = new ManualResetEventSlim();
        using var snapshotStarted = new ManualResetEventSlim();
        var cancelledRuns = 0;
        GtkFolderMaintenanceExecutor.Ticket? queued = null;
        GtkFolderMaintenanceExecutor.Ticket? last = null;
        GtkFolderSnapshotExecutor.Ticket? snapshot = null;
        var running = BlockWorker(started, finished, releaseFirst);
        _ = BlockWorker(started, finished, releaseSecond);

        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            await Assert.That(running.Cancel()).IsFalse();
            queued = GtkFolderMaintenanceExecutor.Enqueue(() =>
            {
                queuedStarted.Set();
                releaseQueued.Wait();
                queuedFinished.Set();
            });
            var cancelled = GtkFolderMaintenanceExecutor.Enqueue(() => Interlocked.Increment(ref cancelledRuns));
            last = GtkFolderMaintenanceExecutor.Enqueue(lastStarted.Set);
            await Assert.That(cancelled.Cancel()).IsTrue();
            await Assert.That(cancelled.Cancel()).IsFalse();
            snapshot = GtkFolderSnapshotExecutor.Enqueue(snapshotStarted.Set);
            await Assert.That(snapshotStarted.Wait(Timeout)).IsTrue();
            await Assert.That(queuedStarted.IsSet).IsFalse();
            await Assert.That(lastStarted.IsSet).IsFalse();

            releaseFirst.Set();
            await Assert.That(queuedStarted.Wait(Timeout)).IsTrue();
            await Assert.That(lastStarted.IsSet).IsFalse();
            releaseQueued.Set();
            await Assert.That(lastStarted.Wait(Timeout)).IsTrue();
            await Assert.That(cancelledRuns).IsEqualTo(0);
        }
        finally
        {
            releaseFirst.Set();
            releaseSecond.Set();
            releaseQueued.Set();
            _ = finished.Wait(Timeout);
            Finish(queued, last, snapshot, queuedFinished, lastStarted, snapshotStarted);
        }
    }

    /// <summary>Waits for any already-running queued actions before disposing their gates.</summary>
    /// <param name="queued">The first queued maintenance ticket.</param>
    /// <param name="last">The final maintenance ticket.</param>
    /// <param name="snapshot">The snapshot ticket.</param>
    /// <param name="queuedFinished">The first completion signal.</param>
    /// <param name="lastStarted">The final completion signal.</param>
    /// <param name="snapshotStarted">The snapshot completion signal.</param>
    private static void Finish(
        GtkFolderMaintenanceExecutor.Ticket? queued,
        GtkFolderMaintenanceExecutor.Ticket? last,
        GtkFolderSnapshotExecutor.Ticket? snapshot,
        ManualResetEventSlim queuedFinished,
        ManualResetEventSlim lastStarted,
        ManualResetEventSlim snapshotStarted)
    {
        if (queued?.Cancel() == false)
        {
            _ = queuedFinished.Wait(Timeout);
        }

        if (last?.Cancel() == false)
        {
            _ = lastStarted.Wait(Timeout);
        }

        if (snapshot?.Cancel() != false)
        {
            return;
        }

        _ = snapshotStarted.Wait(Timeout);
    }

    /// <summary>Starts one controlled maintenance worker.</summary>
    /// <param name="started">The worker-start counter.</param>
    /// <param name="finished">The worker-finish counter.</param>
    /// <param name="release">The release signal.</param>
    /// <returns>The queued ticket.</returns>
    private static GtkFolderMaintenanceExecutor.Ticket BlockWorker(CountdownEvent started, CountdownEvent finished, ManualResetEventSlim release) =>
        GtkFolderMaintenanceExecutor.Enqueue(() =>
        {
            _ = started.Signal();
            release.Wait();
            _ = finished.Signal();
        });
}
