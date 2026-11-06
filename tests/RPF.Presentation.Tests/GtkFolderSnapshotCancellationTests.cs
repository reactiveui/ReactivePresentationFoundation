// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks cooperative cancellation of active GTK snapshot readers.</summary>
[NotInParallel]
public sealed class GtkFolderSnapshotCancellationTests
{
    /// <summary>A nonzero simulated native error.</summary>
    private const int InterferenceError = 5;

    /// <summary>Number of shared foreground worker slots.</summary>
    private const int WorkerCount = 2;

    /// <summary>The hidden-visibility invalidation test mode.</summary>
    private const int HiddenMode = 2;

    /// <summary>A foreground path outside the invalidated subtree.</summary>
    private const string UnrelatedFolder = "unrelated";

    /// <summary>Maximum wait for a scheduling transition.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Matches the internal cancellable native directory reader.</summary>
    /// <param name="folder">The directory to enumerate.</param>
    /// <param name="showHidden">Whether hidden entries are included.</param>
    /// <param name="isCancelled">The cancellation predicate.</param>
    /// <param name="paths">The discovered directories.</param>
    /// <param name="hasLinks">Whether links require rechecking.</param>
    /// <returns>Whether enumeration succeeded.</returns>
    private delegate bool CancellableReader(string folder, bool showHidden, Func<bool> isCancelled, out string[] paths, out bool hasLinks);

    /// <summary>A cancellation check cannot replace the native end-of-directory error.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancellationCheckPreservesDirectoryReadError()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Requires Linux directory enumeration.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-snapshot-errno-");
        try
        {
            var reader = typeof(OpenFolderDialog).Assembly
                .GetType("Microsoft.Win32.GtkFolderRootEntries", throwOnError: true)!
                .GetMethod("TryGetChildrenWithLinksCancellable", BindingFlags.NonPublic | BindingFlags.Static)!
                .CreateDelegate<CancellableReader>();
            var success = reader(
                root.FullName,
                true,
                static () =>
                {
                    Marshal.SetLastPInvokeError(InterferenceError);
                    return false;
                },
                out var paths,
                out _);
            await Assert.That(success).IsTrue();
            await Assert.That(paths.Length).IsEqualTo(0);
        }
        finally
        {
            root.Delete();
        }
    }

    /// <summary>Retiring active work frees both shared workers for another dialog.</summary>
    /// <param name="retireTree">Whether to retire the subtree instead of disposing its scheduler.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CancellationReleasesActiveWorkersForLiveQueuedWork(bool retireTree)
    {
        using var reader = new CooperativeReader();
        using var abandoned = new GtkFolderSnapshotScheduler(reader.Read, false);
        using var live = new GtkFolderSnapshotScheduler(reader.Read, false);
        var root = Path.Combine(Path.GetTempPath(), "rpf-cancellable-snapshot");
        var first = Path.Combine(root, "first");
        var second = Path.Combine(root, "second");
        const string LiveFolder = "live-snapshot";
        try
        {
            abandoned.Request(first);
            abandoned.Request(second);
            await Assert.That(SpinWait.SpinUntil(() => reader.Started == WorkerCount, Timeout)).IsTrue();
            live.Request(LiveFolder);
            await Assert.That(reader.LiveStarted).IsFalse();

            if (retireTree)
            {
                abandoned.ForgetTree(root);
            }
            else
            {
                abandoned.Dispose();
            }

            await Assert.That(SpinWait.SpinUntil(() => reader.Cancelled == WorkerCount && reader.LiveStarted, Timeout)).IsTrue();
            await Assert.That(reader.ForcedReleases).IsEqualTo(0);
            List<(string Folder, bool Current, bool Retired)> results = [];
            if (retireTree)
            {
                await Assert.That(SpinWait.SpinUntil(
                    () =>
                    {
                        _ = abandoned.TryDeliver((result, current) => results.Add((result.Folder, current, result.Retired)));

                        return results.Count == WorkerCount;
                    }, Timeout)).IsTrue();
                await Assert.That(results.Contains((first, false, true))).IsTrue();
                await Assert.That(results.Contains((second, false, true))).IsTrue();
            }
            else
            {
                await Assert.That(abandoned.TryDeliver(static (_, _) => { })).IsFalse();
            }

            await Assert.That(SpinWait.SpinUntil(
                () => live.TryDeliver((result, current) => results.Add((result.Folder, current, result.Retired))),
                Timeout)).IsTrue();
            await Assert.That(results.Contains((LiveFolder, true, false))).IsTrue();
        }
        finally
        {
            abandoned.Dispose();
            live.Dispose();
            reader.ReleaseAndWait();
        }
    }

    /// <summary>Invalidating a running snapshot cancels it without overlapping its replacement.</summary>
    /// <param name="mode">The ancestor, global, or hidden-visibility invalidation.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task InvalidationCancelsRunningSnapshotBeforeReplacement(int mode)
    {
        using var reader = new InvalidatedReader();
        using var scheduler = new GtkFolderSnapshotScheduler(reader.Read, false);
        var root = Path.Combine(Path.GetTempPath(), "rpf-invalidation-cancel");
        var folder = Path.Combine(root, "child");
        scheduler.Request(folder);
        try
        {
            await Assert.That(reader.Started.Wait(Timeout)).IsTrue();
            await Assert.That(Invalidate(scheduler, root, mode)).IsTrue();
            scheduler.Request(folder);
            scheduler.Request(UnrelatedFolder);
            await Assert.That(reader.Cancelled.Wait(Timeout)).IsTrue();
            await Assert.That(reader.ReplacementStarted.IsSet).IsFalse();
            var unrelatedDelivered = false;
            await Assert.That(SpinWait.SpinUntil(
                () => scheduler.TryDeliver((result, current) => unrelatedDelivered = result.Folder == UnrelatedFolder && current && result.Success),
                Timeout)).IsTrue();
            await Assert.That(unrelatedDelivered).IsTrue();

            reader.Release();
            List<(bool Current, bool Success, bool Hidden, bool HasError)> results = [];
            await Assert.That(SpinWait.SpinUntil(
                () =>
                {
                    while (scheduler.TryDeliver((result, current) => results.Add((current, result.Success, result.HasLinks, result.Error is not null))))
                    {
                        // Deliver the stale result before the same-path replacement can start.
                    }

                    return results.Count == WorkerCount;
                },
                Timeout)).IsTrue();
            await Assert.That(results[0]).IsEqualTo((false, false, false, false));
            await Assert.That(results[1]).IsEqualTo((true, true, mode == HiddenMode, false));
            await Assert.That(reader.ReplacementStarted.IsSet).IsTrue();
        }
        finally
        {
            reader.Release();
            scheduler.Dispose();
            _ = reader.Finished.Wait(Timeout);
        }
    }

    /// <summary>Invalidation before enumeration starts keeps the queued read current and uncancelled.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task QueuedSnapshotUsesLatestSettingsWithoutCancellation()
    {
        using var blocker = new CooperativeReader();
        using var occupied = new GtkFolderSnapshotScheduler(blocker.Read, false);
        using var waiting = new GtkFolderSnapshotScheduler(Read, false);
        var root = Path.Combine(Path.GetTempPath(), "rpf-queued-invalidation");
        var folder = Path.Combine(root, "waiting");
        var observedCancellation = true;
        try
        {
            occupied.Request(Path.Combine(root, "block-one"));
            occupied.Request(Path.Combine(root, "block-two"));
            await Assert.That(SpinWait.SpinUntil(() => blocker.Started == WorkerCount, Timeout)).IsTrue();
            waiting.Request(folder);
            waiting.Invalidate(root);
            await Assert.That(waiting.SetShowHidden(true)).IsTrue();
            blocker.ReleaseAndWait();
            var accepted = false;
            await Assert.That(SpinWait.SpinUntil(
                () => waiting.TryDeliver((result, current) => accepted = current && result.Success && result.HasLinks),
                Timeout)).IsTrue();
            await Assert.That(accepted).IsTrue();
            await Assert.That(observedCancellation).IsFalse();
        }
        finally
        {
            occupied.Dispose();
            waiting.Dispose();
            blocker.ReleaseAndWait();
        }

        bool Read(string path, bool showHidden, Func<bool> isCancelled, out string[] paths, out bool hasLinks)
        {
            paths = [path];
            hasLinks = showHidden;
            observedCancellation = isCancelled();
            return true;
        }
    }

    /// <summary>Applies the selected kind of snapshot invalidation.</summary>
    /// <param name="scheduler">The snapshot scheduler.</param>
    /// <param name="root">The ancestor of the tested folder.</param>
    /// <param name="mode">The invalidation mode.</param>
    /// <returns>Whether the requested state change was accepted.</returns>
    private static bool Invalidate(GtkFolderSnapshotScheduler scheduler, string root, int mode)
    {
        if (mode == 0)
        {
            scheduler.Invalidate(root);
            return true;
        }

        if (mode == 1)
        {
            scheduler.InvalidateAll();
            return true;
        }

        return scheduler.SetShowHidden(true);
    }

    /// <summary>Holds an invalidated read after it observes cancellation.</summary>
    private sealed class InvalidatedReader : IDisposable
    {
        /// <summary>Releases the first reader after the no-overlap check.</summary>
        private readonly ManualResetEventSlim _release = new();

        /// <summary>Counts reads of the target folder.</summary>
        private int _reads;

        /// <summary>Gets the first-reader start signal.</summary>
        internal ManualResetEventSlim Started { get; } = new();

        /// <summary>Gets the first-reader cancellation signal.</summary>
        internal ManualResetEventSlim Cancelled { get; } = new();

        /// <summary>Gets the replacement-reader start signal.</summary>
        internal ManualResetEventSlim ReplacementStarted { get; } = new();

        /// <summary>Gets the first-reader completion signal.</summary>
        internal ManualResetEventSlim Finished { get; } = new();

        /// <inheritdoc/>
        public void Dispose()
        {
            _release.Dispose();
            Started.Dispose();
            Cancelled.Dispose();
            ReplacementStarted.Dispose();
            Finished.Dispose();
        }

        /// <summary>Allows the first read to finish.</summary>
        internal void Release() => _release.Set();

        /// <summary>Reads a test snapshot, blocking the first target read until cancellation.</summary>
        /// <param name="folder">The requested folder.</param>
        /// <param name="showHidden">The current hidden-file policy.</param>
        /// <param name="isCancelled">The scheduler cancellation predicate.</param>
        /// <param name="paths">The discovered paths.</param>
        /// <param name="hasLinks">Echoes the hidden policy for assertions.</param>
        /// <returns>Whether the snapshot succeeded.</returns>
        internal bool Read(string folder, bool showHidden, Func<bool> isCancelled, out string[] paths, out bool hasLinks)
        {
            paths = [];
            hasLinks = showHidden;
            if (folder == UnrelatedFolder)
            {
                return true;
            }

            if (Interlocked.Increment(ref _reads) != 1)
            {
                ReplacementStarted.Set();
                return true;
            }

            try
            {
                Started.Set();
                _ = SpinWait.SpinUntil(() => isCancelled() || _release.IsSet, Timeout);
                if (isCancelled())
                {
                    Cancelled.Set();
                    _ = _release.Wait(Timeout);
                    throw new OperationCanceledException();
                }

                return false;
            }
            finally
            {
                Finished.Set();
            }
        }
    }

    /// <summary>Holds two reads until their cancellation predicate changes or cleanup releases them.</summary>
    private sealed class CooperativeReader : IDisposable
    {
        /// <summary>Limits a reader's fail-safe wait.</summary>
        private static readonly TimeSpan ReaderTimeout = TimeSpan.FromSeconds(30);

        /// <summary>Failsafe release for cleanup.</summary>
        private readonly ManualResetEventSlim _release = new();

        /// <summary>Number of blocked reads entered.</summary>
        private int _started;

        /// <summary>Number of blocked reads finished.</summary>
        private int _finished;

        /// <summary>Number of reads that observed cancellation.</summary>
        private int _cancelled;

        /// <summary>Number of reads released without observing cancellation.</summary>
        private int _forcedReleases;

        /// <summary>Whether live work entered its reader.</summary>
        private int _liveStarted;

        /// <summary>Gets the number of blocked reads entered.</summary>
        internal int Started => Volatile.Read(ref _started);

        /// <summary>Gets the number of cancelled reads.</summary>
        internal int Cancelled => Volatile.Read(ref _cancelled);

        /// <summary>Gets the number of forced releases.</summary>
        internal int ForcedReleases => Volatile.Read(ref _forcedReleases);

        /// <summary>Gets whether the live read started.</summary>
        internal bool LiveStarted => Volatile.Read(ref _liveStarted) != 0;

        /// <inheritdoc />
        public void Dispose() => _release.Dispose();

        /// <summary>Releases blocked reads and waits for their exit.</summary>
        internal void ReleaseAndWait()
        {
            _release.Set();
            _ = SpinWait.SpinUntil(() => Volatile.Read(ref _finished) == Started, Timeout);
        }

        /// <summary>Waits cooperatively for cancellation on abandoned work.</summary>
        /// <param name="folder">The requested folder.</param>
        /// <param name="showHidden">Whether hidden entries are included.</param>
        /// <param name="isCancelled">The work cancellation predicate.</param>
        /// <param name="paths">The returned paths.</param>
        /// <param name="hasLinks">The returned link flag.</param>
        /// <returns>Whether the read completed.</returns>
        internal bool Read(string folder, bool showHidden, Func<bool> isCancelled, out string[] paths, out bool hasLinks)
        {
            _ = showHidden;
            paths = [];
            hasLinks = false;
            if (folder == "live-snapshot")
            {
                Volatile.Write(ref _liveStarted, 1);
                return true;
            }

            _ = Interlocked.Increment(ref _started);
            _ = SpinWait.SpinUntil(() => isCancelled() || _release.IsSet, ReaderTimeout);
            if (isCancelled())
            {
                _ = Interlocked.Increment(ref _cancelled);
            }
            else
            {
                _ = Interlocked.Increment(ref _forcedReleases);
            }

            _ = Interlocked.Increment(ref _finished);
            return false;
        }
    }
}
