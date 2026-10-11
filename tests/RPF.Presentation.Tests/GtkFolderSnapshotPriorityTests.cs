// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks isolation and promotion of periodic folder snapshots.</summary>
[NotInParallel]
public sealed class GtkFolderSnapshotPriorityTests
{
    /// <summary>The number of foreground workers.</summary>
    private const int ForegroundCount = 2;

    /// <summary>The total number of reads in the serialization scenario.</summary>
    private const int TotalReadCount = 3;

    /// <summary>The number of simultaneous periodic and foreground reads.</summary>
    private const int CombinedReadCount = 4;

    /// <summary>The first periodic folder.</summary>
    private const string FirstPeriodic = "periodic-1";

    /// <summary>The second periodic folder.</summary>
    private const string SecondPeriodic = "periodic-2";

    /// <summary>The first foreground folder.</summary>
    private const string FirstForeground = "foreground-1";

    /// <summary>The second foreground folder.</summary>
    private const string SecondForeground = "foreground-2";

    /// <summary>The folder whose queued request is promoted.</summary>
    private const string Target = "target";

    /// <summary>Maximum wait for an expected scheduling transition.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>A blocked periodic snapshot does not consume the foreground workers of another dialog.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BlockedPeriodicReadDoesNotBlockOtherDialogsForegroundReads()
    {
        using var periodicReader = new GatedReader();
        using var foregroundReader = new GatedReader();
        using var periodic = new GtkFolderSnapshotScheduler(periodicReader.Read, false);
        using var foreground = new GtkFolderSnapshotScheduler(foregroundReader.Read, false);
        try
        {
            periodic.Request(FirstPeriodic, periodic: true);
            periodic.Request(SecondPeriodic, periodic: true);
            await Assert.That(SpinWait.SpinUntil(() => periodicReader.Started == ForegroundCount, Timeout)).IsTrue();
            foreground.Request(FirstForeground);
            foreground.Request(SecondForeground);
            await Assert.That(SpinWait.SpinUntil(() => foregroundReader.Started == ForegroundCount, Timeout)).IsTrue();
            await Assert.That(periodicReader.Finished).IsEqualTo(0);
            await Assert.That(foregroundReader.Count(FirstForeground)).IsEqualTo(1);
            await Assert.That(foregroundReader.Count(SecondForeground)).IsEqualTo(1);
        }
        finally
        {
            periodic.Dispose();
            foreground.Dispose();
            periodicReader.ReleaseAndWait();
            foregroundReader.ReleaseAndWait();
        }
    }

    /// <summary>A dialog can run two foreground snapshots while its own periodic snapshot is blocked.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BlockedPeriodicReadDoesNotBlockSameDialogsForegroundReads()
    {
        using var reader = new GatedReader();
        using var scheduler = new GtkFolderSnapshotScheduler(reader.Read, false);
        try
        {
            scheduler.Request(FirstPeriodic, periodic: true);
            scheduler.Request(SecondPeriodic, periodic: true);
            await Assert.That(SpinWait.SpinUntil(() => reader.Started == ForegroundCount, Timeout)).IsTrue();
            scheduler.Request(FirstForeground);
            scheduler.Request(SecondForeground);
            await Assert.That(SpinWait.SpinUntil(() => reader.Started == CombinedReadCount, Timeout)).IsTrue();
            await Assert.That(reader.Finished).IsEqualTo(0);
        }
        finally
        {
            scheduler.Dispose();
            reader.ReleaseAndWait();
        }
    }

    /// <summary>A foreground request promotes an already globally queued periodic ticket.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForegroundRequestPromotesGloballyQueuedPeriodicSnapshot()
    {
        using var blockerReader = new GatedReader();
        using var targetReader = new GatedReader();
        using var sentinelReader = new GatedReader();
        using var blocker = new GtkFolderSnapshotScheduler(blockerReader.Read, false);
        using var target = new GtkFolderSnapshotScheduler(targetReader.Read, false);
        using var sentinel = new GtkFolderSnapshotScheduler(sentinelReader.Read, false);
        try
        {
            blocker.Request(FirstPeriodic, periodic: true);
            blocker.Request(SecondPeriodic, periodic: true);
            await Assert.That(SpinWait.SpinUntil(() => blockerReader.Started == ForegroundCount, Timeout)).IsTrue();
            target.Request(Target, periodic: true);
            target.Request(Target);
            await Assert.That(SpinWait.SpinUntil(() => targetReader.Started == 1, Timeout)).IsTrue();
            await Assert.That(blockerReader.Finished).IsEqualTo(0);
            targetReader.Release();
            await Assert.That(SpinWait.SpinUntil(() => targetReader.Finished == 1, Timeout)).IsTrue();
            List<bool> results = [];
            await Assert.That(SpinWait.SpinUntil(() => target.TryDeliver((_, current) => results.Add(current)), Timeout)).IsTrue();
            sentinel.Request("sentinel", periodic: true);
            blockerReader.Release();
            await Assert.That(SpinWait.SpinUntil(() => sentinelReader.Started == 1, Timeout)).IsTrue();
            await Assert.That(targetReader.Count(Target)).IsEqualTo(1);
            await Assert.That(results[0]).IsTrue();
        }
        finally
        {
            blocker.Dispose();
            target.Dispose();
            sentinel.Dispose();
            blockerReader.ReleaseAndWait();
            targetReader.ReleaseAndWait();
            sentinelReader.ReleaseAndWait();
        }
    }

    /// <summary>A running periodic read stays exclusive for its path and its invalidated result is stale.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RunningPeriodicReadRemainsExclusiveAndInvalidationMakesItStale()
    {
        using var reader = new GatedReader();
        using var scheduler = new GtkFolderSnapshotScheduler(reader.Read, false);
        try
        {
            scheduler.Request("same", periodic: true);
            await Assert.That(SpinWait.SpinUntil(() => reader.Started == 1, Timeout)).IsTrue();
            scheduler.Invalidate("same");
            scheduler.Request("same");
            scheduler.Request("other");
            await Assert.That(SpinWait.SpinUntil(() => reader.Count("other") == 1, Timeout)).IsTrue();
            await Assert.That(reader.Count("same")).IsEqualTo(1);
            reader.Release();
            List<(string Folder, bool Current)> results = [];
            await Assert.That(SpinWait.SpinUntil(
                () =>
                {
                    while (scheduler.TryDeliver((result, current) => results.Add((result.Folder, current))))
                    {
                        // Drain every available completion before checking the count.
                    }

                    return results.Count == TotalReadCount;
                }, Timeout)).IsTrue();
            await Assert.That(results.Contains(("same", false))).IsTrue();
            await Assert.That(results.Contains(("same", true))).IsTrue();
            await Assert.That(reader.Count("same")).IsEqualTo(ForegroundCount);
        }
        finally
        {
            scheduler.Dispose();
            reader.ReleaseAndWait();
        }
    }

    /// <summary>Disposing a dialog cancels its queued work in both executor lanes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposeCancelsQueuedForegroundAndPeriodicReads()
    {
        using var periodicReader = new GatedReader();
        using var foregroundReader = new GatedReader();
        using var abandonedReader = new GatedReader();
        using var sentinelReader = new GatedReader();
        using var periodic = new GtkFolderSnapshotScheduler(periodicReader.Read, false);
        using var foreground = new GtkFolderSnapshotScheduler(foregroundReader.Read, false);
        using var abandoned = new GtkFolderSnapshotScheduler(abandonedReader.Read, false);
        using var sentinel = new GtkFolderSnapshotScheduler(sentinelReader.Read, false);
        try
        {
            periodic.Request(FirstPeriodic, periodic: true);
            periodic.Request(SecondPeriodic, periodic: true);
            foreground.Request("foreground-blocker-1");
            foreground.Request("foreground-blocker-2");
            await Assert.That(SpinWait.SpinUntil(() => periodicReader.Started == ForegroundCount && foregroundReader.Started == ForegroundCount, Timeout)).IsTrue();
            abandoned.Request("abandoned-periodic", periodic: true);
            abandoned.Request("abandoned-foreground");
            abandoned.Dispose();
            sentinel.Request("sentinel-periodic", periodic: true);
            sentinel.Request("sentinel-foreground");
            periodicReader.Release();
            foregroundReader.Release();
            await Assert.That(SpinWait.SpinUntil(() => sentinelReader.Started == ForegroundCount, Timeout)).IsTrue();
            await Assert.That(abandonedReader.Started).IsEqualTo(0);
        }
        finally
        {
            periodic.Dispose();
            foreground.Dispose();
            abandoned.Dispose();
            sentinel.Dispose();
            periodicReader.ReleaseAndWait();
            foregroundReader.ReleaseAndWait();
            abandonedReader.ReleaseAndWait();
            sentinelReader.ReleaseAndWait();
        }
    }

    /// <summary>Records worker entries and holds them until released.</summary>
    private sealed class GatedReader : IDisposable
    {
        /// <summary>Longer independent watchdog for a blocked test reader.</summary>
        private static readonly TimeSpan ReaderTimeout = TimeSpan.FromSeconds(30);

        /// <summary>Releases all held reads.</summary>
        private readonly ManualResetEventSlim _release = new();

        /// <summary>Read counts by path.</summary>
        private readonly ConcurrentDictionary<string, int> _counts = new(StringComparer.Ordinal);

        /// <summary>Number of reads that entered.</summary>
        private int _started;

        /// <summary>Number of reads that exited.</summary>
        private int _finished;

        /// <summary>Gets the number of entered reads.</summary>
        internal int Started => Volatile.Read(ref _started);

        /// <summary>Gets the number of completed reads.</summary>
        internal int Finished => Volatile.Read(ref _finished);

        /// <inheritdoc />
        public void Dispose() => _release.Dispose();

        /// <summary>Gets the number of reads for one path.</summary>
        /// <param name="folder">The path.</param>
        /// <returns>The read count.</returns>
        internal int Count(string folder) => _counts.TryGetValue(folder, out var count) ? count : 0;

        /// <summary>Unblocks all reads.</summary>
        internal void Release() => _release.Set();

        /// <summary>Unblocks reads and waits for entered operations to finish.</summary>
        internal void ReleaseAndWait()
        {
            Release();
            _ = SpinWait.SpinUntil(() => Finished == Started, Timeout);
        }

        /// <summary>Records and blocks a snapshot read.</summary>
        /// <param name="folder">The requested folder.</param>
        /// <param name="showHidden">The visibility option.</param>
        /// <param name="paths">The empty result.</param>
        /// <param name="hasLinks">The captured visibility option.</param>
        /// <returns>Always true.</returns>
        internal bool Read(string folder, bool showHidden, out string[] paths, out bool hasLinks)
        {
            _ = _counts.AddOrUpdate(folder, 1, static (_, count) => count + 1);
            _ = Interlocked.Increment(ref _started);
            _ = _release.Wait(ReaderTimeout);
            _ = Interlocked.Increment(ref _finished);
            paths = [];
            hasLinks = showHidden;
            return true;
        }
    }
}
