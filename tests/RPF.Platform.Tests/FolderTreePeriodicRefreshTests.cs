// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks isolation of the Cocoa folder tree's periodic refresh work.</summary>
[NotInParallel]
public sealed class FolderTreePeriodicRefreshTests
{
    /// <summary>The number of periodic workers to hold.</summary>
    private const int WorkerCount = 2;

    /// <summary>The maximum wait for a scheduling transition.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Blocked periodic reads leave foreground work available in the same and a later dialog.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BlockedPeriodicRefreshesDoNotStarveForegroundReads()
    {
        using var release = new ManualResetEventSlim();
        var started = 0;
        var finished = 0;
        using var tree = new GtkFolderSnapshotScheduler(Read, false);
        using var later = new GtkFolderSnapshotScheduler(Read, false);
        try
        {
            FolderTreePeriodicRefresh.Request(tree, ["periodic-first", "periodic-second"]);
            await Assert.That(SpinWait.SpinUntil(() => Volatile.Read(ref started) == WorkerCount, Timeout)).IsTrue();
            tree.Request("foreground-same");
            await Assert.That(SpinWait.SpinUntil(() => tree.TryDeliver(static (_, _) => { }), Timeout)).IsTrue();
            await Assert.That(Volatile.Read(ref finished)).IsEqualTo(0);

            tree.Dispose();
            later.Request("foreground-later");
            await Assert.That(SpinWait.SpinUntil(() => later.TryDeliver(static (_, _) => { }), Timeout)).IsTrue();
            await Assert.That(Volatile.Read(ref finished)).IsEqualTo(0);
        }
        finally
        {
            tree.Dispose();
            later.Dispose();
            release.Set();
            _ = SpinWait.SpinUntil(() => Volatile.Read(ref finished) == Volatile.Read(ref started), Timeout);
        }

        bool Read(string folder, bool showHidden, out string[] paths, out bool hasLinks)
        {
            if (folder.StartsWith("periodic-", StringComparison.Ordinal))
            {
                _ = Interlocked.Increment(ref started);
                _ = release.Wait(Timeout);
                _ = Interlocked.Increment(ref finished);
            }

            paths = [];
            hasLinks = showHidden;
            return true;
        }
    }
}
