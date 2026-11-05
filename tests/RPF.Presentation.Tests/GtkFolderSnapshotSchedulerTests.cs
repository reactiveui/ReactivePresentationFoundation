// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Concurrent;
using System.IO;
using Microsoft.Win32;
using RPF.Platform.MacOS;

namespace RPF.Presentation.Tests;

/// <summary>Checks bounded, coalesced background directory snapshots.</summary>
[NotInParallel]
public sealed class GtkFolderSnapshotSchedulerTests
{
    /// <summary>The maximum number of simultaneous reads.</summary>
    private const int WorkerLimit = 2;

    /// <summary>The first snapshot folder name.</summary>
    private const string FirstFolder = "first";

    /// <summary>The second snapshot folder name.</summary>
    private const string SecondFolder = "second";

    /// <summary>The number of distinct paths used to exercise churn.</summary>
    private const int ChurnCount = 256;

    /// <summary>The timeout for deterministic worker synchronization.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>The Cocoa visibility refresh rejects old results and reloads every loaded folder.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CocoaVisibilityRefreshReloadsLoadedFolders()
    {
        using var reader = new BlockingReader();
        using var scheduler = new GtkFolderSnapshotScheduler(reader.Read, false);
        var first = Path.Combine(Path.GetTempPath(), "rpf-cocoa-visibility-first");
        var second = Path.Combine(Path.GetTempPath(), "rpf-cocoa-visibility-second");
        scheduler.Request(first);
        try
        {
            await Assert.That(SpinWait.SpinUntil(() => reader.Started == 1, Timeout)).IsTrue();
            FolderTreeVisibility.Refresh(scheduler, true, [first, second]);
            FolderTreeVisibility.Refresh(scheduler, true, [first, second]);
            reader.Release();
            List<(string Folder, bool Current, bool ShowHidden)> results = [];
            var completed = SpinWait.SpinUntil(
                () =>
                {
                    while (scheduler.TryDeliver((result, current) => results.Add((result.Folder, current, result.HasLinks))))
                    {
                        // Drain completed snapshots.
                    }

                    return results.Count == 3;
                },
                Timeout);
            await Assert.That(completed).IsTrue();
            await Assert.That(results.Contains((first, false, false))).IsTrue();
            await Assert.That(results.Contains((first, true, true))).IsTrue();
            await Assert.That(results.Contains((second, true, true))).IsTrue();
            await Assert.That(reader.Count(first)).IsEqualTo(WorkerLimit);
            await Assert.That(reader.Count(second)).IsEqualTo(1);
        }
        finally
        {
            reader.Release();
        }
    }

    /// <summary>Visibility changes invalidate in-flight work, including a change back to the original value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HiddenVisibilityChangeRejectsOldSnapshotAndRereads()
    {
        using var reader = new BlockingReader();
        using var scheduler = new GtkFolderSnapshotScheduler(reader.Read, false);
        var folder = Path.Combine(Path.GetTempPath(), "rpf-snapshot-hidden");
        scheduler.Request(folder);
        try
        {
            await Assert.That(SpinWait.SpinUntil(() => reader.Started == 1, Timeout)).IsTrue();
            await Assert.That(scheduler.SetShowHidden(true)).IsTrue();
            await Assert.That(scheduler.SetShowHidden(false)).IsTrue();
            await Assert.That(scheduler.SetShowHidden(true)).IsTrue();
            await Assert.That(scheduler.SetShowHidden(true)).IsFalse();
            scheduler.Request(folder);
            reader.Release();
            List<(bool Current, bool ShowHidden)> results = [];
            var completed = SpinWait.SpinUntil(
                () =>
                {
                    _ = scheduler.TryDeliver((result, current) => results.Add((current, result.HasLinks)));
                    return results.Count == 2;
                },
                Timeout);
            await Assert.That(completed).IsTrue();
            await Assert.That(results[0].Current).IsFalse();
            await Assert.That(results[0].ShowHidden).IsFalse();
            await Assert.That(results[1].Current).IsTrue();
            await Assert.That(results[1].ShowHidden).IsTrue();
        }
        finally
        {
            reader.Release();
        }
    }

    /// <summary>An ancestor invalidation rejects in-flight snapshots and coalesces repeated requests.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LimitsWorkersAndRejectsStaleAncestorSnapshots()
    {
        using var reader = new BlockingReader();
        using var scheduler = new GtkFolderSnapshotScheduler(reader.Read, false);
        var root = Path.Combine(Path.GetTempPath(), "rpf-snapshot-root");
        var first = Path.Combine(root, FirstFolder);
        var second = Path.Combine(root, SecondFolder);
        var third = Path.Combine(root, "third");
        scheduler.Request(first);
        scheduler.Request(second);
        scheduler.Request(third);
        try
        {
            await Assert.That(SpinWait.SpinUntil(() => reader.Started >= WorkerLimit, Timeout)).IsTrue();
            await Assert.That(reader.Finished).IsEqualTo(0);
            scheduler.Invalidate(root);
            scheduler.Request(first);
            scheduler.Request(first);
            reader.Release();
            List<(string Folder, bool Current)> results = [];
            var complete = SpinWait.SpinUntil(() => DrainResults(scheduler, results, WorkerLimit * WorkerLimit), Timeout);
            await Assert.That(complete).IsTrue();
            await Assert.That(reader.Maximum).IsLessThanOrEqualTo(WorkerLimit);
            await Assert.That(reader.Count(first)).IsEqualTo(WorkerLimit);
            await Assert.That(reader.Count(second)).IsEqualTo(1);
            await Assert.That(reader.Count(third)).IsEqualTo(1);
            var currentCount = 0;
            foreach (var result in results)
            {
                if (result.Current)
                {
                    currentCount++;
                }
            }

            await Assert.That(currentCount).IsEqualTo(WorkerLimit);
            await Assert.That(results.Count - currentCount).IsEqualTo(WorkerLimit);
        }
        finally
        {
            reader.Release();
        }
    }

    /// <summary>Closing does not wait for a blocked reader and suppresses late delivery.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposeDoesNotWaitForBlockedReader()
    {
        using var reader = new BlockingReader();
        var scheduler = new GtkFolderSnapshotScheduler(reader.Read, false);
        scheduler.Request(Path.Combine(Path.GetTempPath(), "rpf-snapshot-dispose"));
        try
        {
            await Assert.That(SpinWait.SpinUntil(() => reader.Started == 1, Timeout)).IsTrue();
            var disposal = Task.Run(scheduler.Dispose);
            await disposal.WaitAsync(Timeout);
            await Assert.That(disposal.IsCompletedSuccessfully).IsTrue();
            reader.Release();
            await Assert.That(SpinWait.SpinUntil(() => reader.Finished == 1, Timeout)).IsTrue();
            await Assert.That(scheduler.TryDeliver(static (_, _) => throw new InvalidOperationException())).IsFalse();
        }
        finally
        {
            reader.Release();
            scheduler.Dispose();
        }
    }

    /// <summary>Closed dialogs cannot accumulate blocked reads or retain queued snapshots across lifetimes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GlobalLimitSurvivesDisposedSchedulers()
    {
        const int DialogChurn = 32;
        const int ObservationMilliseconds = 200;
        using var firstReader = new BlockingReader();
        using var secondReader = new BlockingReader();
        using var laterReader = new BlockingReader();
        using var first = new GtkFolderSnapshotScheduler(firstReader.Read, false);
        using var second = new GtkFolderSnapshotScheduler(secondReader.Read, false);
        using var live = new GtkFolderSnapshotScheduler(laterReader.Read, false);
        var root = Path.Combine(Path.GetTempPath(), "rpf-snapshot-global-limit");
        first.Request(Path.Combine(root, FirstFolder));
        second.Request(Path.Combine(root, SecondFolder));
        laterReader.Release();
        try
        {
            await Assert.That(SpinWait.SpinUntil(() => firstReader.Started == 1 && secondReader.Started == 1, Timeout)).IsTrue();
            first.Dispose();
            second.Dispose();
            for (var index = 0; index < DialogChurn; index++)
            {
                using var abandoned = new GtkFolderSnapshotScheduler(laterReader.Read, false);
                abandoned.Request(Path.Combine(root, $"abandoned-{index}"));
            }

            var livePath = Path.Combine(root, "live");
            var forgottenPath = Path.Combine(root, "forgotten");
            live.Request(livePath);
            live.Request(forgottenPath);
            live.ForgetTree(forgottenPath);
            await Task.Delay(TimeSpan.FromMilliseconds(ObservationMilliseconds));
            await Assert.That(laterReader.Started).IsEqualTo(0);
            firstReader.Release();
            List<(string Folder, bool Current)> results = [];
            await Assert.That(SpinWait.SpinUntil(() => DrainResults(live, results, 1), Timeout)).IsTrue();
            await Assert.That(results[0]).IsEqualTo((livePath, true));
            await Assert.That(laterReader.Count(forgottenPath)).IsEqualTo(0);
            live.Request(forgottenPath);
            await Assert.That(SpinWait.SpinUntil(() => DrainResults(live, results, WorkerLimit), Timeout)).IsTrue();
            await Assert.That(results[1]).IsEqualTo((forgottenPath, true));
            secondReader.Release();
            await Assert.That(SpinWait.SpinUntil(() => firstReader.Finished == 1 && secondReader.Finished == 1, Timeout)).IsTrue();
            await Task.Delay(TimeSpan.FromMilliseconds(ObservationMilliseconds));
            await Assert.That(laterReader.Started).IsEqualTo(WorkerLimit);
            await Assert.That(first.TryDeliver(static (_, _) => throw new InvalidOperationException())).IsFalse();
            await Assert.That(second.TryDeliver(static (_, _) => throw new InvalidOperationException())).IsFalse();
        }
        finally
        {
            firstReader.Release();
            secondReader.Release();
            _ = SpinWait.SpinUntil(() => firstReader.Finished == firstReader.Started && secondReader.Finished == secondReader.Started, Timeout);
        }
    }

    /// <summary>Removing a subtree cancels queued descendants without invalidating a sibling.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForgetTreeDropsQueuedDescendantsAndInvalidatesOnlyThatTree()
    {
        using var reader = new BlockingReader();
        using var scheduler = new GtkFolderSnapshotScheduler(reader.Read, false);
        var root = Path.Combine(Path.GetTempPath(), "rpf-snapshot-forget");
        var removed = Path.Combine(root, "removed");
        var sibling = Path.Combine(root, "sibling");
        var descendant = Path.Combine(removed, "nested");
        scheduler.Request(removed);
        scheduler.Request(sibling);
        scheduler.Request(descendant);
        try
        {
            await Assert.That(SpinWait.SpinUntil(() => reader.Started >= WorkerLimit, Timeout)).IsTrue();
            scheduler.ForgetTree(removed);
            reader.Release();
            List<(string Folder, bool Current)> results = [];
            await Assert.That(SpinWait.SpinUntil(() => DrainResults(scheduler, results, WorkerLimit), Timeout)).IsTrue();
            await Assert.That(reader.Count(descendant)).IsEqualTo(0);
            await Assert.That(results.Contains((removed, false))).IsTrue();
            await Assert.That(results.Contains((sibling, true))).IsTrue();
        }
        finally
        {
            reader.Release();
        }
    }

    /// <summary>Invalidation cannot interleave between the version check and delivery.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeliverySerializesConcurrentInvalidation()
    {
        using var reader = new BlockingReader();
        using var scheduler = new GtkFolderSnapshotScheduler(reader.Read, false);
        using var applying = new ManualResetEventSlim();
        using var finishApplying = new ManualResetEventSlim();
        using var invalidating = new ManualResetEventSlim();
        var folder = Path.Combine(Path.GetTempPath(), "rpf-snapshot-atomic");
        scheduler.Request(folder);
        reader.Release();
        try
        {
            Action<GtkFolderSnapshotScheduler.Result, bool> callback = (_, _) =>
            {
                applying.Set();
                _ = finishApplying.Wait(Timeout);
            };
            var delivery = Task.Run(() => SpinWait.SpinUntil(() => scheduler.TryDeliver(callback), Timeout));
            await Assert.That(applying.Wait(Timeout)).IsTrue();
            var invalidation = Task.Run(() =>
            {
                invalidating.Set();
                scheduler.Invalidate(folder);
            });
            await Assert.That(invalidating.Wait(Timeout)).IsTrue();
            await Assert.That(invalidation.IsCompleted).IsFalse();
            finishApplying.Set();
            await Assert.That(await delivery.WaitAsync(Timeout)).IsTrue();
            await invalidation.WaitAsync(Timeout);
        }
        finally
        {
            finishApplying.Set();
            reader.Release();
        }
    }

    /// <summary>A failed delivery still admits work waiting behind the completed snapshot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeliveryFailureStartsPendingWork()
    {
        using var reader = new BlockingReader();
        using var scheduler = new GtkFolderSnapshotScheduler(reader.Read, false);
        var root = Path.Combine(Path.GetTempPath(), "rpf-snapshot-delivery-failure");
        var pending = Path.Combine(root, "pending");
        scheduler.Request(Path.Combine(root, FirstFolder));
        scheduler.Request(Path.Combine(root, SecondFolder));
        scheduler.Request(pending);
        try
        {
            await Assert.That(SpinWait.SpinUntil(() => reader.Started == WorkerLimit, Timeout)).IsTrue();
            reader.Release();
            await Assert.That(SpinWait.SpinUntil(() => HasQueuedCompletion(scheduler), Timeout)).IsTrue();
            await Assert.That(() => scheduler.TryDeliver(static (_, _) => throw new InvalidOperationException("delivery"))).Throws<InvalidOperationException>();
            await Assert.That(SpinWait.SpinUntil(() => reader.Count(pending) == 1, Timeout)).IsTrue();
        }
        finally
        {
            reader.Release();
        }
    }

    /// <summary>Invalidations before enumeration starts do not make the later snapshot stale.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidationWhileGloballyQueuedPrecedesSnapshot()
    {
        using var firstReader = new BlockingReader();
        using var secondReader = new BlockingReader();
        using var waitingReader = new BlockingReader();
        using var first = new GtkFolderSnapshotScheduler(firstReader.Read, false);
        using var second = new GtkFolderSnapshotScheduler(secondReader.Read, false);
        using var waiting = new GtkFolderSnapshotScheduler(waitingReader.Read, false);
        var root = Path.Combine(Path.GetTempPath(), "rpf-snapshot-before-read");
        var path = Path.Combine(root, "waiting");
        first.Request(Path.Combine(root, FirstFolder));
        second.Request(Path.Combine(root, SecondFolder));
        waitingReader.Release();
        try
        {
            await Assert.That(SpinWait.SpinUntil(() => firstReader.Started == 1 && secondReader.Started == 1, Timeout)).IsTrue();
            waiting.Request(path);
            waiting.Invalidate(root);
            firstReader.Release();
            List<(string Folder, bool Current)> results = [];
            await Assert.That(SpinWait.SpinUntil(() => DrainResults(waiting, results, 1), Timeout)).IsTrue();
            await Assert.That(results[0]).IsEqualTo((path, true));
            await Assert.That(waitingReader.Count(path)).IsEqualTo(1);
        }
        finally
        {
            firstReader.Release();
            secondReader.Release();
            _ = SpinWait.SpinUntil(() => firstReader.Finished == firstReader.Started && secondReader.Finished == secondReader.Started, Timeout);
        }
    }

    /// <summary>A forgotten path remains stale even if its read was dequeued but not started.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForgottenDequeuedWorkCannotBecomeCurrent()
    {
        using var reader = new BlockingReader();
        using var scheduler = new GtkFolderSnapshotScheduler(reader.Read, false);
        var folder = Path.Combine(Path.GetTempPath(), "rpf-snapshot-dequeued-forget");
        var gate = SchedulerGate(scheduler);
        var dequeued = false;
        reader.Release();
        lock (gate)
        {
            scheduler.Request(folder);
            dequeued = SpinWait.SpinUntil(() => IsDequeued(scheduler, folder), Timeout);
            scheduler.ForgetTree(folder);
            scheduler.Request(folder);
        }

        await Assert.That(dequeued).IsTrue();
        List<(string Folder, bool Current)> results = [];
        await Assert.That(SpinWait.SpinUntil(() => DrainResults(scheduler, results, WorkerLimit), Timeout)).IsTrue();
        await Assert.That(results[0]).IsEqualTo((folder, false));
        await Assert.That(results[1]).IsEqualTo((folder, true));
    }

    /// <summary>Failed reads and unexpected exceptions are delivered to the owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeliversFailedReadsAndCapturedExceptions()
    {
        using var scheduler = new GtkFolderSnapshotScheduler(FailingRead, false);
        var root = Path.Combine(Path.GetTempPath(), "rpf-snapshot-failures");
        scheduler.Request(Path.Combine(root, "failed"));
        scheduler.Request(Path.Combine(root, "thrown"));
        List<GtkFolderSnapshotScheduler.Result> results = [];
        await Assert.That(SpinWait.SpinUntil(() => DrainFailures(scheduler, results), Timeout)).IsTrue();
        var failures = 0;
        var exceptions = 0;
        foreach (var result in results)
        {
            if (!result.Success && result.Error is null)
            {
                failures++;
            }
            else if (!result.Success && result.Error?.SourceException is IOException)
            {
                exceptions++;
            }
        }

        await Assert.That(failures).IsEqualTo(1);
        await Assert.That(exceptions).IsEqualTo(1);
    }

    /// <summary>A monitor-wide error invalidates an in-flight snapshot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GlobalInvalidationRejectsInFlightSnapshot()
    {
        using var reader = new BlockingReader();
        using var scheduler = new GtkFolderSnapshotScheduler(reader.Read, false);
        scheduler.Request(Path.Combine(Path.GetTempPath(), "rpf-snapshot-global"));
        try
        {
            await Assert.That(SpinWait.SpinUntil(() => reader.Started == 1, Timeout)).IsTrue();
            scheduler.InvalidateAll();
            reader.Release();
            List<(string Folder, bool Current)> results = [];
            await Assert.That(SpinWait.SpinUntil(() => DrainResults(scheduler, results, 1), Timeout)).IsTrue();
            await Assert.That(results[0].Current).IsFalse();
        }
        finally
        {
            reader.Release();
        }
    }

    /// <summary>Reusing a path cannot make an old completed snapshot current.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RecreatedPathDoesNotAcceptPreviousCompletion()
    {
        using var reader = new BlockingReader();
        using var scheduler = new GtkFolderSnapshotScheduler(reader.Read, false);
        var folder = Path.Combine(Path.GetTempPath(), "rpf-snapshot-recreated");
        scheduler.Request(folder);
        try
        {
            await Assert.That(SpinWait.SpinUntil(() => reader.Started == 1, Timeout)).IsTrue();
            reader.Release();
            await Assert.That(SpinWait.SpinUntil(() => reader.Finished == 1, Timeout)).IsTrue();
            await Assert.That(SpinWait.SpinUntil(() => HasQueuedCompletion(scheduler), Timeout)).IsTrue();
            scheduler.ForgetTree(folder);
            scheduler.Request(folder);
            List<(string Folder, bool Current)> results = [];
            await Assert.That(SpinWait.SpinUntil(() => DrainResults(scheduler, results, WorkerLimit), Timeout)).IsTrue();
            await Assert.That(results[0].Current).IsFalse();
            await Assert.That(results[1].Current).IsTrue();
            await Assert.That(reader.Count(folder)).IsEqualTo(WorkerLimit);
        }
        finally
        {
            reader.Release();
        }
    }

    /// <summary>Invalidated idle paths do not accumulate in scheduler bookkeeping.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForgottenIdlePathsDoNotAccumulate()
    {
        using var scheduler = new GtkFolderSnapshotScheduler(FailingRead, false);
        for (var index = 0; index < ChurnCount; index++)
        {
            var folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            scheduler.Invalidate(folder);
            scheduler.ForgetTree(folder);
        }

        foreach (var field in typeof(GtkFolderSnapshotScheduler).GetFields(BindingFlags.Instance | BindingFlags.NonPublic))
        {
            if (field.GetValue(scheduler) is IDictionary dictionary)
            {
                await Assert.That(dictionary.Count).IsEqualTo(0);
            }
        }
    }

    /// <summary>Checks completion availability while holding the scheduler gate.</summary>
    /// <param name="scheduler">The scheduler.</param>
    /// <returns>Whether a result is waiting for delivery.</returns>
    private static bool HasQueuedCompletion(GtkFolderSnapshotScheduler scheduler)
    {
        var type = typeof(GtkFolderSnapshotScheduler);
        var gate = SchedulerGate(scheduler);
        lock (gate)
        {
            var queue = (ICollection)type.GetField("_completed", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scheduler)!;
            return queue.Count != 0;
        }
    }

    /// <summary>Gets the scheduler gate for deterministic race setup.</summary>
    /// <param name="scheduler">The scheduler.</param>
    /// <returns>The scheduler gate.</returns>
    private static Lock SchedulerGate(GtkFolderSnapshotScheduler scheduler) =>
        (Lock)typeof(GtkFolderSnapshotScheduler).GetField("_gate", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scheduler)!;

    /// <summary>Checks whether a scheduled path has left the executor queue.</summary>
    /// <param name="scheduler">The scheduler whose gate is held by the caller.</param>
    /// <param name="folder">The scheduled path.</param>
    /// <returns>Whether a worker has selected the operation.</returns>
    private static bool IsDequeued(GtkFolderSnapshotScheduler scheduler, string folder)
    {
        var active = (IDictionary)typeof(GtkFolderSnapshotScheduler).GetField("_active", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scheduler)!;
        var work = active[folder]!;
        var ticket = work.GetType().GetProperty("Ticket", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(work)!;
        var gate = (Lock)typeof(GtkFolderSnapshotExecutor).GetField("Gate", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        lock (gate)
        {
            return ticket.GetType().GetProperty("Node", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(ticket) is null;
        }
    }

    /// <summary>Produces a failed read or an unexpected exception.</summary>
    /// <param name="folder">The path.</param>
    /// <param name="showHidden">Whether hidden entries are included.</param>
    /// <param name="paths">The result paths.</param>
    /// <param name="hasLinks">Whether links exist.</param>
    /// <returns>False for the failed read.</returns>
    private static bool FailingRead(string folder, bool showHidden, out string[] paths, out bool hasLinks)
    {
        paths = [];
        hasLinks = showHidden;
        if (Path.GetFileName(folder) != "thrown")
        {
            return false;
        }

        throw new IOException("Injected snapshot failure.");
    }

    /// <summary>Collects completed failed reads.</summary>
    /// <param name="scheduler">The scheduler.</param>
    /// <param name="results">The delivered results.</param>
    /// <returns>Whether both results arrived.</returns>
    private static bool DrainFailures(GtkFolderSnapshotScheduler scheduler, List<GtkFolderSnapshotScheduler.Result> results)
    {
        while (scheduler.TryDeliver((result, _) => results.Add(result)))
        {
            if (results.Count == WorkerLimit)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Delivers available results until the expected number is reached.</summary>
    /// <param name="scheduler">The scheduler.</param>
    /// <param name="results">The delivered results.</param>
    /// <param name="expected">The expected number of results.</param>
    /// <returns>Whether all expected results arrived.</returns>
    private static bool DrainResults(GtkFolderSnapshotScheduler scheduler, List<(string Folder, bool Current)> results, int expected)
    {
        while (scheduler.TryDeliver((result, current) => results.Add((result.Folder, current))))
        {
            if (results.Count == expected)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Provides a controllable synchronous filesystem reader.</summary>
    private sealed class BlockingReader : IDisposable
    {
        /// <summary>Controls completion of the test reads.</summary>
        private readonly ManualResetEventSlim _release = new();

        /// <summary>Counts reads by path.</summary>
        private readonly ConcurrentDictionary<string, int> _counts = new(StringComparer.Ordinal);

        /// <summary>Number of started reads.</summary>
        private int _started;

        /// <summary>Number of finished reads.</summary>
        private int _finished;

        /// <summary>Number of active reads.</summary>
        private int _active;

        /// <summary>Maximum simultaneous reads.</summary>
        private int _maximum;

        /// <summary>Gets the number of started reads.</summary>
        public int Started => Volatile.Read(ref _started);

        /// <summary>Gets the number of completed reads.</summary>
        public int Finished => Volatile.Read(ref _finished);

        /// <summary>Gets the maximum concurrent read count.</summary>
        public int Maximum => Volatile.Read(ref _maximum);

        /// <summary>Unblocks all reads.</summary>
        public void Release() => _release.Set();

        /// <summary>Gets the number of reads for a path.</summary>
        /// <param name="path">The path.</param>
        /// <returns>The read count.</returns>
        public int Count(string path) => _counts.TryGetValue(path, out var count) ? count : 0;

        /// <summary>Reads a snapshot after the test permits it.</summary>
        /// <param name="folder">The path.</param>
        /// <param name="showHidden">Whether hidden entries are included.</param>
        /// <param name="paths">The result paths.</param>
        /// <param name="hasLinks">Whether links exist.</param>
        /// <returns>Whether the read succeeded.</returns>
        public bool Read(string folder, bool showHidden, out string[] paths, out bool hasLinks)
        {
            _ = _counts.AddOrUpdate(folder, 1, static (_, value) => value + 1);
            var active = Interlocked.Increment(ref _active);
            UpdateMaximum(active);
            _ = Interlocked.Increment(ref _started);
            _ = _release.Wait(Timeout);
            _ = Interlocked.Decrement(ref _active);
            _ = Interlocked.Increment(ref _finished);
            paths = [];
            hasLinks = showHidden;
            return true;
        }

        /// <inheritdoc />
        public void Dispose() => _release.Dispose();

        /// <summary>Records the largest number of simultaneous readers.</summary>
        /// <param name="value">The current reader count.</param>
        private void UpdateMaximum(int value)
        {
            var previous = Volatile.Read(ref _maximum);
            while (value > previous)
            {
                var observed = Interlocked.CompareExchange(ref _maximum, value, previous);
                if (observed == previous)
                {
                    return;
                }

                previous = observed;
            }
        }
    }
}
