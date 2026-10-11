// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.CompilerServices;
using Microsoft.Win32;

namespace RPF.FolderLinkAot;

/// <summary>Exercises bounded watcher cleanup in a Native AOT executable.</summary>
public sealed class FolderCleanupTests
{
    /// <summary>Bounds the Native AOT cleanup probe.</summary>
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(10);

    /// <summary>Detaching a watcher returns before its gated cleanup completes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WatcherCleanupRunsOnWorker()
    {
        await Assert.That(RuntimeFeature.IsDynamicCodeSupported).IsFalse();
        var root = Directory.CreateTempSubdirectory("rpf-cleanup-aot-");
        using var gate = new ManualResetEventSlim();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var monitor = new GtkFolderRootMonitor(
            static _ => { },
            path => new BlockingWatcher(path, gate, started),
            cleanup => _ = GtkFolderMaintenanceExecutor.Enqueue(() =>
            {
                cleanup.Dispose();
                finished.SetResult();
            }));
        var closed = false;
        try
        {
            await Assert.That(monitor.Watch(root.FullName)).IsTrue();
            monitor.Dispose();
            closed = true;
            await started.Task.WaitAsync(WaitTimeout);
            await Assert.That(finished.Task.IsCompleted).IsFalse();
        }
        finally
        {
            gate.Set();
            if (!closed)
            {
                monitor.Dispose();
            }

            await finished.Task.WaitAsync(WaitTimeout);
            root.Delete(recursive: true);
        }
    }

    /// <summary>Blocks deterministic watcher cleanup.</summary>
    /// <param name="path">The watched directory.</param>
    /// <param name="gate">Releases cleanup.</param>
    /// <param name="started">Signals cleanup entry.</param>
    private sealed class BlockingWatcher(string path, ManualResetEventSlim gate, TaskCompletionSource started) : FileSystemWatcher(path)
    {
        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                started.SetResult();
                _ = gate.Wait(WaitTimeout);
            }

            base.Dispose(disposing);
        }
    }
}
