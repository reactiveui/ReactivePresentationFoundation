// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks watch continuity when foreground demand meets an in-flight periodic preparation.</summary>
[NotInParallel]
public sealed class GtkFolderWatchContinuityTests
{
    /// <summary>The identity samples in a completed watch bracket.</summary>
    private const int BracketSamples = 2;

    /// <summary>The maximum time to wait for test progress.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Foreground demand supersedes a blocked refresh without interrupting established watches.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForegroundSupersedesRunningPeriodicWorkWithoutReplacingConfirmedWatches()
    {
        using var fixture = new WatchFixture();
        var initial = await fixture.PrepareAsync(fixture.Root);
        var child = await fixture.PrepareAsync(fixture.Child);
        fixture.Monitor.ConfirmWatch(fixture.Root, initial.Generation!, true);
        fixture.Monitor.ConfirmWatch(fixture.Child, child.Generation!, true);
        var rootWatcher = fixture.Watchers[fixture.Root];
        var childWatcher = fixture.Watchers[fixture.Child];

        fixture.BlockRootRead(BracketSamples + 1);
        fixture.Scheduler.Request(fixture.Root, fixture.Monitor, periodic: true);
        await fixture.Entered.Task.WaitAsync(Timeout);
        await Assert.That(fixture.Scheduler.RequestForeground(fixture.Root, fixture.Monitor)).IsFalse();
        var promoted = await fixture.TakeAsync();

        await Assert.That(promoted.Watched).IsTrue();
        await Assert.That(promoted.Periodic).IsFalse();
        await Assert.That(promoted.Error).IsNull();
        await Assert.That(fixture.Monitor.IsCurrent(fixture.Root, initial.Generation!)).IsFalse();
        await Assert.That(fixture.Monitor.IsCurrent(fixture.Root, promoted.Generation!)).IsTrue();
        await Assert.That(fixture.Monitor.IsCurrent(fixture.Child, child.Generation!)).IsTrue();
        await Assert.That(fixture.Watchers[fixture.Root]).IsSameReferenceAs(rootWatcher);
        await Assert.That(fixture.Watchers[fixture.Child]).IsSameReferenceAs(childWatcher);

        _ = Directory.CreateDirectory(Path.Combine(fixture.Root, "root-change"));
        _ = Directory.CreateDirectory(Path.Combine(fixture.Child, "child-change"));
        await fixture.RootChanged.Task.WaitAsync(Timeout);
        await fixture.ChildChanged.Task.WaitAsync(Timeout);

        fixture.ReleaseAndDrain();
        await Assert.That(fixture.RootReads).IsEqualTo(BracketSamples + 1 + BracketSamples);
        await Assert.That(fixture.Scheduler.TryTake(out _)).IsFalse();
    }

    /// <summary>An activated watcher still awaiting identity confirmation cannot be superseded.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForegroundWaitsForRunningPeriodicWorkWithUnconfirmedWatcher()
    {
        using var fixture = new WatchFixture();
        var generation = fixture.Monitor.GetGeneration(fixture.Root)!;
        fixture.BlockRootRead(BracketSamples);
        fixture.Scheduler.Request(fixture.Root, fixture.Monitor, periodic: true);
        await fixture.Entered.Task.WaitAsync(Timeout);
        var watcher = fixture.Watchers[fixture.Root];
        await Assert.That(watcher.EnableRaisingEvents).IsTrue();

        await Assert.That(fixture.Scheduler.RequestForeground(fixture.Root, fixture.Monitor)).IsTrue();
        await Assert.That(fixture.Scheduler.IsPending(fixture.Root)).IsTrue();
        await Assert.That(fixture.Monitor.IsCurrent(fixture.Root, generation)).IsTrue();
        await Assert.That(fixture.Scheduler.TryTake(out _)).IsFalse();

        fixture.ReleaseAndDrain();
        var completed = await fixture.TakeAsync();
        await Assert.That(completed.Generation).IsSameReferenceAs(generation);
        await Assert.That(completed.Watched).IsTrue();
        await Assert.That(completed.Periodic).IsTrue();
        await Assert.That(completed.Error).IsNull();
        await Assert.That(fixture.RootReads).IsEqualTo(BracketSamples);
        await Assert.That(fixture.Watchers[fixture.Root]).IsSameReferenceAs(watcher);
        await Assert.That(fixture.Scheduler.TryTake(out _)).IsFalse();
    }

    /// <summary>Owns real watchers and provides a deterministic identity read gate.</summary>
    private sealed class WatchFixture : IDisposable
    {
        /// <summary>The worker count in the periodic lane.</summary>
        private const int PeriodicWorkers = 2;

        /// <summary>The watchdog for a test-controlled worker gate.</summary>
        private static readonly TimeSpan GateTimeout = TimeSpan.FromSeconds(30);

        /// <summary>The isolated directory tree.</summary>
        private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("rpf-watch-continuity-");

        /// <summary>Releases the selected root identity read.</summary>
        private readonly ManualResetEventSlim _release = new();

        /// <summary>The root identity read number to block.</summary>
        private int _blockAt;

        /// <summary>The number of root identity reads.</summary>
        private int _rootReads;

        /// <summary>Initializes a new instance of the <see cref="WatchFixture"/> class.</summary>
        internal WatchFixture()
        {
            Child = _directory.CreateSubdirectory("child").FullName;
            Monitor = new(OnChanged, CreateWatcher);
            Scheduler = new(ReadIdentity);
        }

        /// <summary>Gets the root path.</summary>
        internal string Root => _directory.FullName;

        /// <summary>Gets the descendant path.</summary>
        internal string Child { get; }

        /// <summary>Gets the watch scheduler.</summary>
        internal GtkFolderWatchScheduler Scheduler { get; }

        /// <summary>Gets the monitor.</summary>
        internal GtkFolderRootMonitor Monitor { get; }

        /// <summary>Gets the latest watcher created for each path.</summary>
        internal ConcurrentDictionary<string, FileSystemWatcher> Watchers { get; } = new(StringComparer.Ordinal);

        /// <summary>Gets the signal that the chosen identity read started.</summary>
        internal TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Gets the signal that a root watch notification was received.</summary>
        internal TaskCompletionSource RootChanged { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Gets the signal that a descendant watch notification was received.</summary>
        internal TaskCompletionSource ChildChanged { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Gets the number of root identity reads.</summary>
        internal int RootReads => Volatile.Read(ref _rootReads);

        /// <inheritdoc />
        public void Dispose()
        {
            Scheduler.Dispose();
            Monitor.Dispose();
            try
            {
                ReleaseAndDrain();
            }
            finally
            {
                _release.Dispose();
                _directory.Delete(recursive: true);
            }
        }

        /// <summary>Selects the next root identity read to gate.</summary>
        /// <param name="sample">The one-based sample number.</param>
        internal void BlockRootRead(int sample) => Volatile.Write(ref _blockAt, sample);

        /// <summary>Queues a watch preparation and waits for its result.</summary>
        /// <param name="path">The watched path.</param>
        /// <returns>The watch result.</returns>
        internal Task<GtkFolderWatchScheduler.Result> PrepareAsync(string path)
        {
            Scheduler.Request(path, Monitor);
            return TakeAsync();
        }

        /// <summary>Takes one result from the scheduler.</summary>
        /// <returns>The delivered result.</returns>
        internal async Task<GtkFolderWatchScheduler.Result> TakeAsync()
        {
            using var timeout = new CancellationTokenSource(Timeout);
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(1));
            while (true)
            {
                if (Scheduler.TryTake(out var result))
                {
                    return result;
                }

                _ = await timer.WaitForNextTickAsync(timeout.Token);
            }
        }

        /// <summary>Releases the blocked read and waits for both periodic workers to reach a barrier.</summary>
        internal void ReleaseAndDrain()
        {
            using var entered = new CountdownEvent(PeriodicWorkers);
            using var releaseBarriers = new ManualResetEventSlim();
            using var finished = new CountdownEvent(PeriodicWorkers);
            var first = GtkFolderWatchExecutor.Enqueue(Arrive, periodic: true);
            var second = GtkFolderWatchExecutor.Enqueue(Arrive, periodic: true);
            _release.Set();
            try
            {
                if (!entered.Wait(Timeout))
                {
                    throw new TimeoutException("The periodic watch worker lane did not drain.");
                }
            }
            finally
            {
                releaseBarriers.Set();
                var cancelled = (first.Cancel() ? 1 : 0) + (second.Cancel() ? 1 : 0);
                if (cancelled != 0)
                {
                    _ = finished.Signal(cancelled);
                }

                _ = finished.Wait(Timeout);
            }

            void Arrive()
            {
                _ = entered.Signal();
                _ = releaseBarriers.Wait(GateTimeout);
                _ = finished.Signal();
            }
        }

        /// <summary>Returns a stable identity after applying the selected gate.</summary>
        /// <param name="path">The sampled path.</param>
        /// <param name="identity">The synthetic directory identity.</param>
        /// <returns>The available identity status.</returns>
        private GtkFolderIdentity.Status ReadIdentity(string path, out GtkFolderIdentity identity)
        {
            if (string.Equals(path, Root, StringComparison.Ordinal) &&
                Interlocked.Increment(ref _rootReads) == Volatile.Read(ref _blockAt))
            {
                Entered.SetResult();
                if (!_release.Wait(GateTimeout))
                {
                    throw new TimeoutException("The test did not release its watch identity read.");
                }
            }

            identity = new(1, 1, 1);
            return GtkFolderIdentity.Status.Available;
        }

        /// <summary>Creates and records a real filesystem watcher.</summary>
        /// <param name="path">The watched path.</param>
        /// <returns>The created watcher.</returns>
        private FileSystemWatcher CreateWatcher(string path)
        {
            var watcher = new FileSystemWatcher(path);
            Watchers[path] = watcher;
            return watcher;
        }

        /// <summary>Signals directory notifications from the original watches.</summary>
        /// <param name="path">The watched path, or null on error.</param>
        private void OnChanged(string? path)
        {
            if (string.Equals(path, Root, StringComparison.Ordinal))
            {
                _ = RootChanged.TrySetResult();
            }
            else if (string.Equals(path, Child, StringComparison.Ordinal))
            {
                _ = ChildChanged.TrySetResult();
            }
        }
    }
}
