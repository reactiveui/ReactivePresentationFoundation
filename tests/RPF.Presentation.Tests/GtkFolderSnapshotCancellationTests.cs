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
