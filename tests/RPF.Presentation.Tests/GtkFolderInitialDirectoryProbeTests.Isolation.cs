// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks startup-worker independence from tree roots and snapshots.</summary>
public sealed partial class GtkFolderInitialDirectoryProbeTests
{
    /// <summary>Slow startup hints leave root and folder snapshot workers available.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BlockedInitialHintsDoNotBlockRootsOrSnapshots()
    {
        const int WorkerCount = 2;
        using var started = new CountdownEvent(WorkerCount);
        using var finished = new CountdownEvent(WorkerCount);
        using var release = new ManualResetEventSlim();
        var path = Path.GetTempPath();
        string BlockingRead(string candidate)
        {
            _ = started.Signal();
            try
            {
                _ = release.Wait(Timeout + Timeout + Timeout);
                return candidate;
            }
            finally
            {
                _ = finished.Signal();
            }
        }

        using var first = new GtkFolderInitialDirectoryProbe(path, string.Empty, null, path, BlockingRead);
        using var second = new GtkFolderInitialDirectoryProbe(path, string.Empty, null, path, BlockingRead);
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            using var root = new GtkFolderRootProbe(path, static _ => true);
            await Assert.That(SpinWait.SpinUntil(() => root.TryTake(out _), Timeout)).IsTrue();
            using var snapshots = new GtkFolderSnapshotScheduler(
                static (string folder, bool showHidden, out string[] paths, out bool hasLinks) =>
                {
                    paths = [folder];
                    hasLinks = showHidden;
                    return true;
                },
                false);
            snapshots.Request(path);
            await Assert.That(SpinWait.SpinUntil(() => snapshots.TryDeliver(static (_, _) => { }), Timeout)).IsTrue();
        }
        finally
        {
            release.Set();
            _ = finished.Wait(Timeout);
        }
    }

    /// <summary>Blocked roots and snapshots leave startup hints available on their own pool.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BlockedRootsAndSnapshotsDoNotBlockInitialHints()
    {
        const int WorkerCount = 4;
        using var started = new CountdownEvent(WorkerCount);
        using var finished = new CountdownEvent(WorkerCount);
        using var release = new ManualResetEventSlim();
        var path = Path.GetTempPath();
        bool Block()
        {
            _ = started.Signal();
            try
            {
                _ = release.Wait(Timeout + Timeout + Timeout);
                return true;
            }
            finally
            {
                _ = finished.Signal();
            }
        }

        static bool BlockingSnapshot(string folder, bool showHidden, out string[] paths, out bool hasLinks, Func<bool> block)
        {
            paths = [folder];
            hasLinks = showHidden;
            return block();
        }

        using var firstRoot = new GtkFolderRootProbe(path, _ => Block());
        using var secondRoot = new GtkFolderRootProbe(path, _ => Block());
        using var snapshots = new GtkFolderSnapshotScheduler(
            (string folder, bool showHidden, out string[] paths, out bool hasLinks) => BlockingSnapshot(folder, showHidden, out paths, out hasLinks, Block),
            false);
        try
        {
            snapshots.Request(Path.Combine(path, "rpf-initial-isolation-first"));
            snapshots.Request(Path.Combine(path, "rpf-initial-isolation-second"));
            await Assert.That(started.Wait(Timeout)).IsTrue();
            using var probe = new GtkFolderInitialDirectoryProbe(path, string.Empty, null, path, static candidate => candidate);
            await Assert.That(await TakeAsync(probe)).IsEqualTo(path);
        }
        finally
        {
            release.Set();
            _ = finished.Wait(Timeout);
        }
    }
}
