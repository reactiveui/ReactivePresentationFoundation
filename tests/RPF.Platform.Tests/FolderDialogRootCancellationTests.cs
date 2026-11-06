// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks cancellation through the folder tree's platform reader.</summary>
[NotInParallel]
public sealed class FolderDialogRootCancellationTests
{
    /// <summary>The second cancellation check, used to pause a live reader.</summary>
    private const int SecondCheck = 2;

    /// <summary>The maximum wait for a worker transition.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Disposing the tree's scheduler interrupts its active platform reader.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SchedulerDisposalCancelsTheActivePlatformReader()
    {
        var root = Directory.CreateTempSubdirectory("rpf-folder-scheduler-cancel-");
        using var started = new ManualResetEventSlim();
        using var resume = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        using var cancelled = new ManualResetEventSlim();
        var checks = 0;
        using var scheduler = new GtkFolderSnapshotScheduler(Read, true);
        try
        {
            scheduler.Request(root.FullName);
            await Assert.That(started.Wait(Timeout)).IsTrue();
            scheduler.Dispose();
            resume.Set();
            await Assert.That(finished.Wait(Timeout)).IsTrue();
            await Assert.That(cancelled.IsSet).IsTrue();
        }
        finally
        {
            scheduler.Dispose();
            resume.Set();
            _ = finished.Wait(Timeout);
            root.Delete(true);
        }

        bool Read(string folder, bool showHidden, Func<bool> isCancelled, out string[] paths, out bool hasLinks)
        {
            try
            {
                return FolderDialogRootEntries.ReadCancellable(folder, showHidden, CheckCancellation, out paths, out hasLinks);
            }
            finally
            {
                finished.Set();
            }

            bool CheckCancellation()
            {
                checks++;
                if (checks == SecondCheck)
                {
                    started.Set();
                    _ = resume.Wait(Timeout);
                }

                if (!isCancelled())
                {
                    return false;
                }

                cancelled.Set();
                return true;
            }
        }
    }

    /// <summary>An abandoned snapshot stops during enumeration and a later snapshot still succeeds.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CancellationStopsAnActiveSnapshotAndLeavesReaderUsable()
    {
        var root = Directory.CreateTempSubdirectory("rpf-folder-tree-cancel-");
        try
        {
            const int directoryCount = 12;
            for (var index = 0; index < directoryCount; index++)
            {
                _ = Directory.CreateDirectory(Path.Combine(root.FullName, $"folder-{index}"));
            }

            var checks = 0;
            await Assert.That(FolderDialogRootEntries.ReadCancellable(root.FullName, true, CountChecks, out var children, out _)).IsTrue();
            await Assert.That(children.Length).IsEqualTo(directoryCount);
            await Assert.That(checks).IsGreaterThan(SecondCheck);
            var cancelAt = checks / SecondCheck;
            checks = 0;
            await Assert.That(() => FolderDialogRootEntries.ReadCancellable(root.FullName, true, IsCancelled, out _, out _)).Throws<OperationCanceledException>();
            await Assert.That(checks).IsEqualTo(cancelAt);

            await Assert.That(FolderDialogRootEntries.ReadCancellable(root.FullName, true, static () => false, out children, out _)).IsTrue();
            await Assert.That(children.Length).IsEqualTo(directoryCount);
            await Assert.That(FolderDialogRootEntries.ReadCancellable(Path.Combine(root.FullName, "missing"), true, static () => false, out children, out _)).IsTrue();
            await Assert.That(children.Length).IsEqualTo(0);

            bool CountChecks()
            {
                checks++;
                return false;
            }

            bool IsCancelled()
            {
                checks++;
                return checks >= cancelAt;
            }
        }
        finally
        {
            root.Delete(true);
        }
    }
}
