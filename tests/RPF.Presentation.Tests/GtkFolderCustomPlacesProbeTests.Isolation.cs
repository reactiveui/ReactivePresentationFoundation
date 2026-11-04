// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;
using TUnit.Assertions.Enums;

namespace RPF.Presentation.Tests;

/// <summary>Checks independence from other folder-dialog worker lanes.</summary>
public sealed partial class GtkFolderCustomPlacesProbeTests
{
    /// <summary>Blocked shortcuts leave initial hints, roots, snapshots and maintenance available.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BlockedCustomPlacesDoNotBlockOtherFolderWorkers()
    {
        const int WorkerCount = 2;
        using var started = new CountdownEvent(WorkerCount);
        using var finished = new CountdownEvent(WorkerCount);
        using var release = new ManualResetEventSlim();
        using var maintenance = new ManualResetEventSlim();
        using var watch = new ManualResetEventSlim();
        bool Block()
        {
            WaitForRelease(started, release, finished);
            return true;
        }

        var path = Path.GetTempPath();
        using var first = new GtkFolderCustomPlacesProbe([new FileDialogCustomPlace(path)], directoryExists: _ => Block());
        using var second = new GtkFolderCustomPlacesProbe([new FileDialogCustomPlace(path)], directoryExists: _ => Block());
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            using var initial = new GtkFolderInitialDirectoryProbe(path, string.Empty, null, path, static candidate => candidate);
            await Assert.That(SpinWait.SpinUntil(() => initial.TryTake(out _), Timeout)).IsTrue();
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
            var maintenanceTicket = GtkFolderMaintenanceExecutor.Enqueue(maintenance.Set);
            var watchTicket = GtkFolderWatchExecutor.Enqueue(watch.Set);
            try
            {
                await Assert.That(maintenance.Wait(Timeout)).IsTrue();
                await Assert.That(watch.Wait(Timeout)).IsTrue();
            }
            finally
            {
                _ = maintenanceTicket.Cancel();
                _ = watchTicket.Cancel();
            }
        }
        finally
        {
            release.Set();
            _ = finished.Wait(Timeout);
        }
    }

    /// <summary>Shortcuts remain available while initial, root, snapshot and maintenance lanes are occupied.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OtherBlockedFolderWorkersDoNotBlockCustomPlaces()
    {
        const int WorkerCount = 10;
        using var started = new CountdownEvent(WorkerCount);
        using var finished = new CountdownEvent(WorkerCount);
        using var release = new ManualResetEventSlim();
        var path = Path.GetTempPath();
        bool Block()
        {
            WaitForRelease(started, release, finished);
            return true;
        }

        Func<string, string> blockInitial = candidate =>
        {
            _ = Block();
            return candidate;
        };
        Action blockMaintenance = () => _ = Block();

        using var firstInitial = new GtkFolderInitialDirectoryProbe(path, string.Empty, null, path, blockInitial);
        using var secondInitial = new GtkFolderInitialDirectoryProbe(path, string.Empty, null, path, blockInitial);
        using var firstRoot = new GtkFolderRootProbe(path, _ => Block());
        using var secondRoot = new GtkFolderRootProbe(path, _ => Block());
        using var snapshots = new GtkFolderSnapshotScheduler(
            (string folder, bool showHidden, out string[] paths, out bool hasLinks) =>
            {
                paths = [folder];
                hasLinks = showHidden;
                return Block();
            },
            false);
        var firstMaintenance = GtkFolderMaintenanceExecutor.Enqueue(blockMaintenance);
        var secondMaintenance = GtkFolderMaintenanceExecutor.Enqueue(blockMaintenance);
        var firstWatch = GtkFolderWatchExecutor.Enqueue(blockMaintenance);
        var secondWatch = GtkFolderWatchExecutor.Enqueue(blockMaintenance);
        try
        {
            snapshots.Request(Path.Combine(path, "rpf-places-isolation-first"));
            snapshots.Request(Path.Combine(path, "rpf-places-isolation-second"));
            await Assert.That(started.Wait(Timeout)).IsTrue();
            using var probe = new GtkFolderCustomPlacesProbe([new FileDialogCustomPlace(path)], directoryExists: static _ => true);
            await Assert.That(await TakeAsync(probe)).IsEquivalentTo([path], CollectionOrdering.Matching);
        }
        finally
        {
            release.Set();
            _ = firstMaintenance.Cancel();
            _ = secondMaintenance.Cancel();
            _ = firstWatch.Cancel();
            _ = secondWatch.Cancel();
            _ = finished.Wait(Timeout);
        }
    }
}
