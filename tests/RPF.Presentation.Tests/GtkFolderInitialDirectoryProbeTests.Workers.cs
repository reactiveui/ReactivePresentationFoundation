// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks bounded asynchronous startup work and cancellation without GTK state.</summary>
public sealed partial class GtkFolderInitialDirectoryProbeTests
{
    /// <summary>Both state and filesystem reads run off the caller while polling remains nonblocking.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RememberedAndFilesystemReadsRunOnBackgroundWorker()
    {
        var ownerThread = Environment.CurrentManagedThreadId;
        var readerThread = ownerThread;
        var resolverThread = ownerThread;
        var background = false;
        var threadPool = true;
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        var path = Path.GetTempPath();
        using var probe = new GtkFolderInitialDirectoryProbe(
            string.Empty,
            string.Empty,
            Guid.NewGuid(),
            path,
            candidate =>
            {
                resolverThread = Environment.CurrentManagedThreadId;
                background = Thread.CurrentThread.IsBackground;
                threadPool = Thread.CurrentThread.IsThreadPoolThread;
                started.Set();
                try
                {
                    _ = release.Wait(Timeout);
                    return candidate;
                }
                finally
                {
                    finished.Set();
                }
            },
            key =>
            {
                readerThread = Environment.CurrentManagedThreadId;
                return path;
            });
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            await Assert.That(probe.TryTake(out var pending)).IsFalse();
            await Assert.That(pending).IsEmpty();
            release.Set();
            await Assert.That(await TakeAsync(probe)).IsEqualTo(path);
            await Assert.That(readerThread).IsNotEqualTo(ownerThread);
            await Assert.That(resolverThread).IsEqualTo(readerThread);
            await Assert.That(background).IsTrue();
            await Assert.That(threadPool).IsFalse();
        }
        finally
        {
            release.Set();
            _ = finished.Wait(Timeout);
        }
    }

    /// <summary>Disposal during any blocking stage suppresses every later operation.</summary>
    /// <param name="stage">The default, initial or remembered stage to block.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task DisposeStopsLaterPrecedenceSteps(int stage)
    {
        const int RememberedStage = 2;

        // The sentinel must run on the same worker after the cancelled read returns.
        using var occupied = new StartupWorkerBlocker();
        await occupied.Started.WaitAsync(Timeout);
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        var filesystemReads = 0;
        var rememberedReads = 0;
        using var probe = new GtkFolderInitialDirectoryProbe(
            "initial",
            "fallback",
            Guid.NewGuid(),
            Path.GetTempPath(),
            candidate =>
            {
                var reads = Interlocked.Increment(ref filesystemReads);
                return reads == stage + 1 ? BlockStartupRead(started, release, finished) : null;
            },
            key =>
            {
                _ = Interlocked.Increment(ref rememberedReads);
                return BlockStartupRead(started, release, finished);
            });
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            await Task.Run(probe.Dispose).WaitAsync(Timeout);
            await Assert.That(probe.TryTake(out _)).IsFalse();
            release.Set();
            await Assert.That(finished.Wait(Timeout)).IsTrue();
            var path = Path.GetTempPath();
            using var sentinel = new GtkFolderInitialDirectoryProbe(path, string.Empty, null, path, static candidate => candidate);
            _ = await TakeAsync(sentinel);
            await Assert.That(filesystemReads).IsEqualTo(stage == 0 ? 1 : RememberedStage);
            await Assert.That(rememberedReads).IsEqualTo(stage == RememberedStage ? 1 : 0);
            await Assert.That(probe.TryTake(out _)).IsFalse();
        }
        finally
        {
            release.Set();
            _ = finished.Wait(Timeout);
        }
    }

    /// <summary>The shared two-worker bound holds across probes and queued work is cancellable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WorkerPoolIsBoundedAndQueuedDisposalSkipsAllReads()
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
                _ = release.Wait(Timeout);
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
            await AssertQueuedDisposalAsync(path, first, second, release, finished);
        }
        finally
        {
            release.Set();
            _ = finished.Wait(Timeout);
        }
    }

    /// <summary>Disposal clears a completed result and remains safe when repeated.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposalAfterDeliveryPreventsFurtherDelivery()
    {
        using var probe = new GtkFolderInitialDirectoryProbe(string.Empty, string.Empty, null, Path.GetTempPath());
        await Assert.That(await TakeAsync(probe)).IsEmpty();
        probe.Dispose();
        probe.Dispose();
        await Assert.That(probe.TryTake(out var result)).IsFalse();
        await Assert.That(result).IsEmpty();
    }

    /// <summary>Checks that a queued probe never performs work after disposal.</summary>
    /// <param name="path">The test path.</param>
    /// <param name="first">The first blocked probe.</param>
    /// <param name="second">The second blocked probe.</param>
    /// <param name="release">Releases the blocked workers.</param>
    /// <param name="finished">Tracks completion of the blocked workers.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertQueuedDisposalAsync(
        string path,
        GtkFolderInitialDirectoryProbe first,
        GtkFolderInitialDirectoryProbe second,
        ManualResetEventSlim release,
        CountdownEvent finished)
    {
        const int QueueObservationMilliseconds = 100;
        using var queuedStarted = new ManualResetEventSlim();
        var queuedReads = 0;
        using var queued = new GtkFolderInitialDirectoryProbe(
            path,
            path,
            Guid.NewGuid(),
            path,
            candidate =>
            {
                _ = Interlocked.Increment(ref queuedReads);
                queuedStarted.Set();
                return candidate;
            },
            key =>
            {
                _ = Interlocked.Increment(ref queuedReads);
                queuedStarted.Set();
                return path;
            });
        await Assert.That(queuedStarted.Wait(TimeSpan.FromMilliseconds(QueueObservationMilliseconds))).IsFalse();
        await Assert.That(queued.TryTake(out _)).IsFalse();
        await Task.Run(() =>
        {
            first.Dispose();
            second.Dispose();
            queued.Dispose();
        }).WaitAsync(Timeout);
        release.Set();
        await Assert.That(finished.Wait(Timeout)).IsTrue();
        using var sentinel = new GtkFolderInitialDirectoryProbe(path, string.Empty, null, path, static candidate => candidate);
        await Assert.That(await TakeAsync(sentinel)).IsEqualTo(path);
        await Assert.That(queuedReads).IsEqualTo(0);
        await Assert.That(first.TryTake(out _)).IsFalse();
        await Assert.That(second.TryTake(out _)).IsFalse();
        await Assert.That(queued.TryTake(out _)).IsFalse();
    }

    /// <summary>Blocks one startup read until the test releases it.</summary>
    /// <param name="started">Signals that the read started.</param>
    /// <param name="release">Allows the read to finish.</param>
    /// <param name="finished">Signals that the read finished.</param>
    /// <returns>No resolved hint.</returns>
    private static string? BlockStartupRead(ManualResetEventSlim started, ManualResetEventSlim release, ManualResetEventSlim finished)
    {
        started.Set();
        try
        {
            _ = release.Wait(Timeout);
            return null;
        }
        finally
        {
            finished.Set();
        }
    }

    /// <summary>Keeps one executor worker occupied while the other drains its FIFO.</summary>
    private sealed class StartupWorkerBlocker : IDisposable
    {
        /// <summary>Releases the occupied worker even after setup fails.</summary>
        private readonly ManualResetEventSlim _release = new();

        /// <summary>Signals that the resolver has exited.</summary>
        private readonly TaskCompletionSource _finished = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Signals that the worker has entered its resolver.</summary>
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>The cancellable worker operation.</summary>
        private readonly GtkFolderInitialDirectoryProbe _probe;

        /// <summary>Initializes a new instance of the <see cref="StartupWorkerBlocker"/> class.</summary>
        internal StartupWorkerBlocker()
        {
            var path = Path.GetTempPath();
            _probe = new(path, string.Empty, null, path, Block);
        }

        /// <summary>Gets the signal that the worker is occupied.</summary>
        internal Task Started => _started.Task;

        /// <inheritdoc />
        public void Dispose()
        {
            _probe.Dispose();
            _release.Set();
            if (!_started.Task.IsCompleted || !_finished.Task.Wait(Timeout))
            {
                return;
            }

            _release.Dispose();
        }

        /// <summary>Holds the executor worker until the test ends.</summary>
        /// <param name="path">The original path.</param>
        /// <returns>The path passed to the resolver.</returns>
        private string Block(string path)
        {
            _ = _started.TrySetResult();
            try
            {
                _release.Wait();
                return path;
            }
            finally
            {
                _ = _finished.TrySetResult();
            }
        }
    }
}
