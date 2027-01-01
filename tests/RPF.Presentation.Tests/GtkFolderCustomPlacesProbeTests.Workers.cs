// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;
using TUnit.Assertions.Enums;

namespace RPF.Presentation.Tests;

/// <summary>Checks bounded custom-place workers and cancellation without GTK objects.</summary>
public sealed partial class GtkFolderCustomPlacesProbeTests
{
    /// <summary>The queued sentinel used to observe worker completion.</summary>
    private const string SentinelPath = "sentinel";

    /// <summary>Descriptor and filesystem work run on one dedicated background thread.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResolutionAndFilesystemReadsUseBackgroundWorker()
    {
        var ownerThread = Environment.CurrentManagedThreadId;
        var resolverThread = ownerThread;
        var filesystemThread = ownerThread;
        var background = false;
        var threadPool = true;
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        using var probe = new GtkFolderCustomPlacesProbe(
            [FileDialogCustomPlaces.Documents],
            (_, _) =>
            {
                resolverThread = Environment.CurrentManagedThreadId;
                background = Thread.CurrentThread.IsBackground;
                threadPool = Thread.CurrentThread.IsThreadPoolThread;
                started.Set();
                try
                {
                    _ = release.Wait(Timeout);
                    return "resolved";
                }
                finally
                {
                    finished.Set();
                }
            },
            candidate =>
            {
                filesystemThread = Environment.CurrentManagedThreadId;
                return true;
            });
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            await Assert.That(probe.TryTake(out var pending)).IsFalse();
            await Assert.That(pending).IsEmpty();
            release.Set();
            await Assert.That(await TakeAsync(probe)).IsEquivalentTo(["resolved"], CollectionOrdering.Matching);
            await Assert.That(resolverThread).IsNotEqualTo(ownerThread);
            await Assert.That(filesystemThread).IsEqualTo(resolverThread);
            await Assert.That(background).IsTrue();
            await Assert.That(threadPool).IsFalse();
        }
        finally
        {
            release.Set();
            _ = finished.Wait(Timeout);
        }
    }

    /// <summary>Standard shortcut collections keep their presentation-time references.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StandardCollectionsAreStableAcrossOwnerEdits()
    {
        var first = new FileDialogCustomPlace(FirstPath);
        var second = new FileDialogCustomPlace(SecondPath);
        IList<FileDialogCustomPlace>[] collections =
        [
            new List<FileDialogCustomPlace> { first, second },
            new FileDialogCustomPlace[] { first, second },
            new ObservableCollection<FileDialogCustomPlace> { first, second },
        ];
        foreach (var places in collections)
        {
            var captured = GtkFolderCustomPlacesProbe.CaptureForDialog(places)!;
            places[1] = first;
            await Assert.That(captured[1]).IsSameReferenceAs(second);
        }

        await Assert.That(GtkFolderCustomPlacesProbe.CaptureForDialog(null)).IsNull();
    }

    /// <summary>Collection edits after construction cannot change pending descriptor work.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DescriptorsAreSnapshottedBeforeWorkerReadsThem()
    {
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        List<FileDialogCustomPlace> places = [new(FirstPath), new(SecondPath)];
        var resolved = new List<string?>();
        using var probe = new GtkFolderCustomPlacesProbe(
            places,
            (knownFolder, path) =>
            {
                _ = knownFolder;
                resolved.Add(path);
                if (path == FirstPath)
                {
                    started.Set();
                    try
                    {
                        _ = release.Wait(Timeout);
                    }
                    finally
                    {
                        finished.Set();
                    }
                }

                return path;
            },
            static _ => true);
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            places.Clear();
            places.Add(new("replacement"));
            release.Set();
            await Assert.That(await TakeAsync(probe)).IsEquivalentTo([FirstPath, SecondPath], CollectionOrdering.Matching);
            await Assert.That(resolved).IsEquivalentTo(TwoExpected, CollectionOrdering.Matching);
        }
        finally
        {
            release.Set();
            _ = finished.Wait(Timeout);
        }
    }

    /// <summary>Disposal also cancels the secondary Desktop query used to anchor a bare shortcut.</summary>
    /// <param name="throwOnRelease">Whether the abandoned Desktop query faults on return.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DisposeDuringDesktopResolutionAbandonsBareShortcut(bool throwOnRelease)
    {
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        var calls = 0;
        var desktop = FileDialogCustomPlaces.Desktop.KnownFolder;
        using var probe = new GtkFolderCustomPlacesProbe(
            [new FileDialogCustomPlace(FirstPath), new FileDialogCustomPlace(SecondPath)],
            (knownFolder, path) =>
            {
                _ = Interlocked.Increment(ref calls);
                if (knownFolder != desktop)
                {
                    return path;
                }

                WaitForRelease(started, release, finished, throwOnRelease);
                return Environment.CurrentDirectory;
            });
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            await Task.Run(probe.Dispose).WaitAsync(Timeout);
            await Assert.That(probe.TryTake(out _)).IsFalse();
            release.Set();
            await Assert.That(finished.Wait(Timeout)).IsTrue();
            using var sentinel = new GtkFolderCustomPlacesProbe([new FileDialogCustomPlace(SentinelPath)], directoryExists: static _ => true);
            await Assert.That(await TakeAsync(sentinel)).IsEquivalentTo([SentinelPath], CollectionOrdering.Matching);
            const int ShortcutAndDesktopCalls = 2;
            await Assert.That(Volatile.Read(ref calls)).IsEqualTo(ShortcutAndDesktopCalls);
            await Assert.That(probe.TryTake(out _)).IsFalse();
        }
        finally
        {
            release.Set();
            _ = finished.Wait(Timeout);
        }
    }

    /// <summary>Disposal while either stage is blocked returns promptly and stops later operations.</summary>
    /// <param name="blockResolver">Whether descriptor resolution blocks instead of the filesystem.</param>
    /// <param name="throwOnRelease">Whether abandoned work fails after it is released.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task DisposeStopsBlockedWorkWithoutDeliveringLateResult(bool blockResolver, bool throwOnRelease)
    {
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        var resolutions = 0;
        var reads = 0;
        void Block() => WaitForRelease(started, release, finished, throwOnRelease);

        using var probe = new GtkFolderCustomPlacesProbe(
            [new FileDialogCustomPlace(FirstPath), new FileDialogCustomPlace("later")],
            (knownFolder, path) =>
            {
                _ = knownFolder;
                _ = Interlocked.Increment(ref resolutions);
                if (blockResolver)
                {
                    Block();
                }

                return path;
            },
            candidate =>
            {
                _ = Interlocked.Increment(ref reads);
                Block();
                return true;
            });
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            await Task.Run(probe.Dispose).WaitAsync(Timeout);
            await Assert.That(probe.TryTake(out _)).IsFalse();
            release.Set();
            await Assert.That(finished.Wait(Timeout)).IsTrue();
            using var sentinel = new GtkFolderCustomPlacesProbe([new FileDialogCustomPlace(SentinelPath)], directoryExists: static _ => true);
            _ = await TakeAsync(sentinel);
            await Assert.That(resolutions).IsEqualTo(1);
            await Assert.That(reads).IsEqualTo(blockResolver ? 0 : 1);
            await Assert.That(probe.TryTake(out _)).IsFalse();
        }
        finally
        {
            release.Set();
            _ = finished.Wait(Timeout);
        }
    }

    /// <summary>Disposal during a rooted parent lookup prevents later lookups and publication.</summary>
    /// <param name="fileDialog">Whether to use file-dialog semantics.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DisposeDuringRootedParentLookupStopsLaterWork(bool fileDialog)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("The fixture uses Unix literal backslash and colon characters.");
            return;
        }

        using var otherStarted = new ManualResetEventSlim();
        using var otherRelease = new ManualResetEventSlim();
        using var otherFinished = new ManualResetEventSlim();
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        var resolutions = 0;
        var reads = 0;
        using var other = HoldOtherWorker(otherStarted, otherRelease, otherFinished);
        try
        {
            await Assert.That(otherStarted.Wait(Timeout)).IsTrue();
            using var probe = new GtkFolderCustomPlacesProbe(
                [new FileDialogCustomPlace("C:\\first\\second\\child:first"), new FileDialogCustomPlace("later")],
                (knownFolder, path) =>
                {
                    _ = knownFolder;
                    _ = Interlocked.Increment(ref resolutions);
                    return path;
                },
                candidate =>
                {
                    _ = candidate;
                    _ = Interlocked.Increment(ref reads);
                    WaitForRelease(started, release, finished, throwOnRelease: false);
                    return true;
                },
                fileDialog: fileDialog ? new GtkFolderCustomPlacesProbe.FileDialogOptions() : null);
            await Assert.That(started.Wait(Timeout)).IsTrue();
            probe.Dispose();
            release.Set();
            await Assert.That(finished.Wait(Timeout)).IsTrue();

            // The other worker remains occupied, so this completes only after the disposed read returns.
            using var sentinel = new GtkFolderCustomPlacesProbe([new FileDialogCustomPlace(SentinelPath)], directoryExists: static _ => true);
            _ = await TakeAsync(sentinel);
            await Assert.That(resolutions).IsEqualTo(1);
            await Assert.That(reads).IsEqualTo(1);
            await Assert.That(probe.TryTake(out _)).IsFalse();
        }
        finally
        {
            release.Set();
            _ = finished.Wait(Timeout);
            otherRelease.Set();
            _ = otherFinished.Wait(Timeout);
        }
    }

    /// <summary>Disposing one blocked probe does not cancel another probe's filesystem work.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisposingBlockedProbeDoesNotCancelAnotherProbe()
    {
        var root = Directory.CreateTempSubdirectory("rpf-gtk-probe-lifetime-");
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        using var first = new GtkFolderCustomPlacesProbe(
            [new FileDialogCustomPlace("blocked")],
            (_, path) =>
            {
                WaitForRelease(started, release, finished, throwOnRelease: false);
                return path;
            },
            directoryExists: static _ => true);
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            first.Dispose();
            using var second = new GtkFolderCustomPlacesProbe(
                [new FileDialogCustomPlace(root.FullName)],
                useCapturedDirectory: true,
                capturedDirectory: root.FullName);
            await Assert.That(await TakeAsync(second)).IsEquivalentTo([root.FullName], CollectionOrdering.Matching);
            release.Set();
            await Assert.That(finished.Wait(Timeout)).IsTrue();
            await Assert.That(first.TryTake(out _)).IsFalse();
        }
        finally
        {
            release.Set();
            _ = finished.Wait(Timeout);
            root.Delete(recursive: true);
        }
    }

    /// <summary>Two occupied workers bound concurrency and queued disposal skips every callback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WorkerPoolIsBoundedAndQueuedDisposalSkipsReads()
    {
        const int WorkerCount = 2;
        const int QueueObservationMilliseconds = 100;
        using var started = new CountdownEvent(WorkerCount);
        using var finished = new CountdownEvent(WorkerCount);
        using var release = new ManualResetEventSlim();
        using var queuedStarted = new ManualResetEventSlim();
        var queuedResolutions = 0;
        var queuedReads = 0;
        Func<Guid, string?, string?> blockingResolve = (knownFolder, path) =>
        {
            _ = knownFolder;
            WaitForRelease(started, release, finished);
            return path;
        };

        using var first = new GtkFolderCustomPlacesProbe([new FileDialogCustomPlace(FirstPath)], blockingResolve, static _ => true);
        using var second = new GtkFolderCustomPlacesProbe([new FileDialogCustomPlace(SecondPath)], blockingResolve, static _ => true);
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            using var queued = new GtkFolderCustomPlacesProbe(
                [new FileDialogCustomPlace("queued")],
                (knownFolder, path) =>
                {
                    _ = knownFolder;
                    _ = Interlocked.Increment(ref queuedResolutions);
                    queuedStarted.Set();
                    return path;
                },
                candidate =>
                {
                    _ = Interlocked.Increment(ref queuedReads);
                    return true;
                });
            await Assert.That(queuedStarted.Wait(TimeSpan.FromMilliseconds(QueueObservationMilliseconds))).IsFalse();
            await Assert.That(queued.TryTake(out _)).IsFalse();
            await Task.Run(first.Dispose).WaitAsync(Timeout);
            first.Dispose();
            await Assert.That(queued.TryTake(out _)).IsFalse();
            using var waiting = new GtkFolderCustomPlacesProbe([new(SecondPath)], blockingResolve, static _ => true);
            await AssertExhaustedWorkers(waiting, blockingResolve, finished, queued, second);
            release.Set();
            await Assert.That(finished.Wait(Timeout)).IsTrue();
            await AssertWorkerRecovery();
            await Assert.That(queuedResolutions).IsEqualTo(0);
            await Assert.That(queuedReads).IsEqualTo(0);
            await Assert.That(first.TryTake(out _)).IsFalse();
            await Assert.That(second.TryTake(out _)).IsFalse();
            await Assert.That(queued.TryTake(out _)).IsFalse();
        }
        finally
        {
            release.Set();
            _ = finished.Wait(Timeout);
        }
    }

    /// <summary>Multi-component relative paths use the directory captured before asynchronous resolution.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RelativePlaceUsesCapturedCurrentDirectory()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("The fallback fixture requires a Unix filename containing a colon.");
            return;
        }

        var original = Environment.CurrentDirectory;
        var root = GtkFolderTestPaths.CreateTempSubdirectory("rpf-places-cwd-");
        var firstParent = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(root.FullName, "a"));
        var secondParent = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(root.FullName, "b"));
        var first = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(firstParent.FullName, "current"));
        var second = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(secondParent.FullName, "current"));
        const string relative = $"{FirstPath}:fallback";
        _ = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(first.FullName, relative));
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        try
        {
            Environment.CurrentDirectory = first.FullName;
            using var probe = new GtkFolderCustomPlacesProbe(
                [new FileDialogCustomPlace(relative)],
                (knownFolder, path) =>
                {
                    _ = knownFolder;
                    started.Set();
                    _ = release.Wait(Timeout);
                    return path;
                });
            await Assert.That(started.Wait(Timeout)).IsTrue();
            Environment.CurrentDirectory = second.FullName;
            release.Set();
            await Assert.That(await TakeAsync(probe)).IsEquivalentTo([System.IO.Path.Combine(first.FullName, relative)], CollectionOrdering.Matching);
        }
        finally
        {
            release.Set();
            Environment.CurrentDirectory = original;
            root.Delete(recursive: true);
        }
    }

    /// <summary>Waits for a worker to return before checking that shortcuts resume.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task AssertWorkerRecovery()
    {
        var recovered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _ = GtkFolderCustomPlacesExecutor.Enqueue(recovered.SetResult);
        await recovered.Task.WaitAsync(Timeout);
        using var sentinel = new GtkFolderCustomPlacesProbe([new FileDialogCustomPlace(SentinelPath)], directoryExists: static _ => true);
        await Assert.That(await TakeAsync(sentinel)).IsEquivalentTo([SentinelPath], CollectionOrdering.Matching);
    }

    /// <summary>Checks pending and fresh shortcut requests while both workers are abandoned.</summary>
    /// <param name="waiting">The existing pending request.</param>
    /// <param name="blockingResolve">The callback that must stay queued.</param>
    /// <param name="finished">The worker completion counter.</param>
    /// <param name="queued">The pending read to cancel.</param>
    /// <param name="second">The remaining active read to abandon.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertExhaustedWorkers(
        GtkFolderCustomPlacesProbe waiting,
        Func<Guid, string?, string?> blockingResolve,
        CountdownEvent finished,
        GtkFolderCustomPlacesProbe queued,
        GtkFolderCustomPlacesProbe second)
    {
        await Task.Run(() =>
        {
            queued.Dispose();
            second.Dispose();
        }).WaitAsync(Timeout);

        // Both readers are still held by closed dialogs. Existing and new
        // choosers can finish preparation without starting another worker.
        await Assert.That(waiting.TryTake(out var pendingPaths)).IsTrue();
        await Assert.That(pendingPaths).IsEmpty();
        await Assert.That(waiting.TryTake(out _)).IsFalse();
        using var fresh = new GtkFolderCustomPlacesProbe([new(FirstPath)], blockingResolve, static _ => true);
        await Assert.That(fresh.TryTake(out var freshPaths)).IsTrue();
        await Assert.That(freshPaths).IsEmpty();
        await Assert.That(finished.IsSet).IsFalse();
    }

    /// <summary>Occupies the second worker until the owner releases it.</summary>
    /// <param name="started">Signals that the worker is occupied.</param>
    /// <param name="release">Releases the worker.</param>
    /// <param name="finished">Signals that the callback returned.</param>
    /// <returns>The probe holding the worker.</returns>
    private static GtkFolderCustomPlacesProbe HoldOtherWorker(ManualResetEventSlim started, ManualResetEventSlim release, ManualResetEventSlim finished) => new(
        [new FileDialogCustomPlace("held-worker")],
        directoryExists: candidate =>
        {
            _ = candidate;
            started.Set();
            try
            {
                _ = release.Wait(Timeout + Timeout + Timeout + Timeout);
                return true;
            }
            finally
            {
                finished.Set();
            }
        });

    /// <summary>Blocks a single worker until its owner releases it.</summary>
    /// <param name="started">The worker entry signal.</param>
    /// <param name="release">The owner release signal.</param>
    /// <param name="finished">The worker exit signal.</param>
    /// <param name="throwOnRelease">Whether to fail after release.</param>
    private static void WaitForRelease(ManualResetEventSlim started, ManualResetEventSlim release, ManualResetEventSlim finished, bool throwOnRelease)
    {
        started.Set();
        try
        {
            _ = release.Wait(Timeout);
            if (throwOnRelease)
            {
                throw new InvalidOperationException("Abandoned place resolution failed.");
            }
        }
        finally
        {
            finished.Set();
        }
    }

    /// <summary>Blocks a counted worker until its owner releases it.</summary>
    /// <param name="started">The worker entry counter.</param>
    /// <param name="release">The owner release signal.</param>
    /// <param name="finished">The worker exit counter.</param>
    private static void WaitForRelease(CountdownEvent started, ManualResetEventSlim release, CountdownEvent finished)
    {
        _ = started.Signal();
        try
        {
            _ = release.Wait(Timeout + Timeout + Timeout);
        }
        finally
        {
            _ = finished.Signal();
        }
    }
}
