// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks retirement of foreground and periodic folder snapshots.</summary>
[NotInParallel]
public sealed class GtkFolderSnapshotRetirementTests
{
    /// <summary>The number of blocked foreground and periodic reads.</summary>
    private const int BlockedReadCount = 4;

    /// <summary>Maximum wait for a scheduling transition.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>A root scan can be foreground while its maintenance descendants remain periodic.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForegroundRootDoesNotPromotePeriodicDescendants()
    {
        const byte foregroundRoot = 0;
        const byte foregroundRecursive = 1;
        const byte periodicRecursive = 7;
        const byte foregroundRootPeriodicDescendants = 5;
        var treeType = typeof(FileDialog).Assembly.GetType("Microsoft.Win32.GtkFolderRootTree", throwOnError: true)!;
        var merge = treeType.GetMethod("MergeInvalidation", BindingFlags.Static | BindingFlags.NonPublic)!;
        var first = (byte)merge.Invoke(null, [foregroundRoot, periodicRecursive])!;
        var reverse = (byte)merge.Invoke(null, [periodicRecursive, foregroundRoot])!;
        var recursive = (byte)merge.Invoke(null, [periodicRecursive, foregroundRecursive])!;
        await Assert.That(first).IsEqualTo(foregroundRootPeriodicDescendants);
        await Assert.That(reverse).IsEqualTo(foregroundRootPeriodicDescendants);
        await Assert.That(recursive).IsEqualTo(foregroundRecursive);
    }

    /// <summary>Retirement returns distinct foreground paths and makes old results stale.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetirementPreservesForegroundPathsAcrossBothLanes()
    {
        using var reader = new GatedReader();
        using var scheduler = new GtkFolderSnapshotScheduler(reader.Read, false);
        var root = Path.Combine(Path.GetTempPath(), "rpf-snapshot-retirement");
        var activeChild = Path.Combine(root, "active");
        var queuedChild = Path.Combine(root, "queued");
        var paired = Path.Combine(root, "paired");
        var periodicOnly = Path.Combine(root, "periodic");
        var queuedPeriodic = Path.Combine(root, "periodic-queued");
        var outside = $"{root}-sibling";
        try
        {
            scheduler.Request(root);
            scheduler.Request(activeChild);
            scheduler.Request(paired, periodic: true);
            scheduler.Request(periodicOnly, periodic: true);
            await Assert.That(SpinWait.SpinUntil(() => reader.Started == BlockedReadCount, Timeout)).IsTrue();

            scheduler.Request(root);
            scheduler.Request(root);
            scheduler.Request(queuedChild);
            scheduler.Request(paired);
            scheduler.Request(queuedPeriodic, periodic: true);
            scheduler.Request(outside);

            await Assert.That(scheduler.HasQueuedForeground(root)).IsTrue();
            await Assert.That(scheduler.HasQueuedForeground(paired)).IsTrue();
            await Assert.That(scheduler.HasQueuedForeground(queuedPeriodic)).IsFalse();
            var preserved = scheduler.ForgetTreePreservingForeground(root);
            HashSet<string> expected = [root, activeChild, queuedChild, paired];
            await Assert.That(preserved.Length).IsEqualTo(expected.Count);
            await Assert.That(expected.SetEquals(preserved)).IsTrue();

            reader.Release();
            List<(string Folder, bool Current, bool Retired)> results = [];
            var completed = SpinWait.SpinUntil(
                () =>
                {
                    while (scheduler.TryDeliver((result, current) => results.Add((result.Folder, current, result.Retired))))
                    {
                        // Delivering opens slots for remaining work.
                    }

                    return results.Count == 5;
                },
                Timeout);
            await Assert.That(completed).IsTrue();
            await Assert.That(results.Contains((root, false, true))).IsTrue();
            await Assert.That(results.Contains((activeChild, false, true))).IsTrue();
            await Assert.That(results.Contains((paired, false, true))).IsTrue();
            await Assert.That(results.Contains((periodicOnly, false, true))).IsTrue();
            await Assert.That(results.Contains((outside, true, false))).IsTrue();
            await Assert.That(reader.Count(root)).IsEqualTo(1);
            await Assert.That(reader.Count(queuedChild)).IsEqualTo(0);
            await Assert.That(reader.Count(paired)).IsEqualTo(1);
            await Assert.That(reader.Count(queuedPeriodic)).IsEqualTo(0);
        }
        finally
        {
            scheduler.Dispose();
            reader.ReleaseAndWait();
        }
    }

    /// <summary>Records reads and blocks until released by the test.</summary>
    private sealed class GatedReader : IDisposable
    {
        /// <summary>Independent watchdog for blocked readers.</summary>
        private static readonly TimeSpan ReaderTimeout = TimeSpan.FromSeconds(30);

        /// <summary>Releases all reads.</summary>
        private readonly ManualResetEventSlim _release = new();

        /// <summary>Read counts by path.</summary>
        private readonly ConcurrentDictionary<string, int> _counts = new(StringComparer.Ordinal);

        /// <summary>Number of entered reads.</summary>
        private int _started;

        /// <summary>Number of completed reads.</summary>
        private int _finished;

        /// <summary>Gets the number of entered reads.</summary>
        internal int Started => Volatile.Read(ref _started);

        /// <inheritdoc />
        public void Dispose() => _release.Dispose();

        /// <summary>Returns the count for a path.</summary>
        /// <param name="folder">The requested path.</param>
        /// <returns>The number of reads.</returns>
        internal int Count(string folder) => _counts.TryGetValue(folder, out var count) ? count : 0;

        /// <summary>Unblocks all reads.</summary>
        internal void Release() => _release.Set();

        /// <summary>Unblocks reads and waits for them to exit.</summary>
        internal void ReleaseAndWait()
        {
            Release();
            _ = SpinWait.SpinUntil(() => Volatile.Read(ref _finished) == Started, Timeout);
        }

        /// <summary>Records and blocks a snapshot read.</summary>
        /// <param name="folder">The requested path.</param>
        /// <param name="showHidden">Whether hidden entries are included.</param>
        /// <param name="paths">The empty result.</param>
        /// <param name="hasLinks">The captured visibility option.</param>
        /// <returns>Always true.</returns>
        internal bool Read(string folder, bool showHidden, out string[] paths, out bool hasLinks)
        {
            _ = _counts.AddOrUpdate(folder, 1, static (_, count) => count + 1);
            _ = Interlocked.Increment(ref _started);
            _ = _release.Wait(ReaderTimeout);
            paths = [];
            hasLinks = showHidden;
            _ = Interlocked.Increment(ref _finished);
            return true;
        }
    }
}
