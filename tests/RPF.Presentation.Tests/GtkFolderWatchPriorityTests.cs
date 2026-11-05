// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks priority isolation and cancellation for shared watch preparation workers.</summary>
[NotInParallel]
public sealed class GtkFolderWatchPriorityTests
{
    /// <summary>The number of workers in each watch lane.</summary>
    private const int WorkersPerLane = 2;

    /// <summary>The first blocked periodic folder name.</summary>
    private const string FirstPeriodicName = "periodic-1";

    /// <summary>The second blocked periodic folder name.</summary>
    private const string SecondPeriodicName = "periodic-2";

    /// <summary>The maximum time to wait for worker progress.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>The maximum time a worker waits for its test gate.</summary>
    private static readonly TimeSpan GateTimeout = TimeSpan.FromSeconds(30);

    /// <summary>Two blocked periodic preparations do not consume foreground workers, including across dialogs.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BlockedPeriodicPreparationsDoNotBlockForegroundPreparations()
    {
        using var rig = new TestRig();
        var periodic = rig.Create();
        var foreground = rig.Create();
        var firstPeriodic = rig.Path(FirstPeriodicName);
        var secondPeriodic = rig.Path(SecondPeriodicName);
        var firstForeground = rig.Path("foreground-1");
        var secondForeground = rig.Path("foreground-2");
        periodic.Scheduler.Request(firstPeriodic, periodic.Monitor, periodic: true);
        periodic.Scheduler.Request(secondPeriodic, periodic.Monitor, periodic: true);
        await Assert.That(SpinWait.SpinUntil(() => periodic.Reader.Started == WorkersPerLane, Timeout)).IsTrue();
        foreground.Scheduler.Request(firstForeground, foreground.Monitor);
        foreground.Scheduler.Request(secondForeground, foreground.Monitor);
        await Assert.That(SpinWait.SpinUntil(() => foreground.Reader.Started == WorkersPerLane, Timeout)).IsTrue();
        await Assert.That(periodic.Reader.Finished).IsEqualTo(0);
        await Assert.That(foreground.Reader.Count(firstForeground)).IsEqualTo(1);
        await Assert.That(foreground.Reader.Count(secondForeground)).IsEqualTo(1);
    }

    /// <summary>A foreground request promotes a queued periodic preparation without duplicating it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForegroundRequestPromotesQueuedPeriodicPreparation()
    {
        using var rig = new TestRig();
        var blocker = rig.Create();
        var target = rig.Create();
        var sentinel = rig.Create();
        var targetPath = rig.Path(nameof(target));
        blocker.Scheduler.Request(rig.Path(FirstPeriodicName), blocker.Monitor, periodic: true);
        blocker.Scheduler.Request(rig.Path(SecondPeriodicName), blocker.Monitor, periodic: true);
        await Assert.That(SpinWait.SpinUntil(() => blocker.Reader.Started == WorkersPerLane, Timeout)).IsTrue();
        target.Scheduler.Request(targetPath, target.Monitor, periodic: true);
        target.Scheduler.Request(targetPath, target.Monitor);
        await Assert.That(SpinWait.SpinUntil(() => target.Reader.Started == 1, Timeout)).IsTrue();
        await Assert.That(blocker.Reader.Finished).IsEqualTo(0);
        target.Reader.Release();
        GtkFolderWatchScheduler.Result? result = null;
        await Assert.That(SpinWait.SpinUntil(() => target.Scheduler.TryTake(out result), Timeout)).IsTrue();
        await Assert.That(result!.Folder).IsEqualTo(targetPath);
        await Assert.That(result.Watched).IsTrue();
        await Assert.That(result.Periodic).IsFalse();
        sentinel.Scheduler.Request(rig.Path(nameof(sentinel)), sentinel.Monitor, periodic: true);
        blocker.Reader.Release();
        await Assert.That(SpinWait.SpinUntil(() => sentinel.Reader.Started == 1, Timeout)).IsTrue();
        sentinel.Reader.Release();
        TestRig.DrainWatchLanes();
        await Assert.That(target.Reader.Count(targetPath)).IsEqualTo(WorkersPerLane);
        await Assert.That(target.Scheduler.TryTake(out _)).IsFalse();
    }

    /// <summary>A completed periodic bracket is reused when foreground demand arrives before delivery.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForegroundRequestReusesCompletedPeriodicPreparation()
    {
        using var rig = new TestRig();
        var dialog = rig.Create();
        var folder = rig.Path("completed");
        dialog.Reader.Release();
        dialog.Scheduler.Request(folder, dialog.Monitor, periodic: true);
        await Assert.That(SpinWait.SpinUntil(() => HasCompletion(dialog.Scheduler), Timeout)).IsTrue();
        await Assert.That(dialog.Scheduler.RequestForeground(folder, dialog.Monitor)).IsFalse();
        await Assert.That(dialog.Scheduler.TryTake(out var result)).IsTrue();
        await Assert.That(result!.Periodic).IsFalse();
        await Assert.That(result.Watched).IsTrue();
        await Assert.That(dialog.Reader.Count(folder)).IsEqualTo(WorkersPerLane);
    }

    /// <summary>A promoted ticket can still be cancelled before either lane can execute it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForgetTreeCancelsPromotedQueuedPreparation()
    {
        using var rig = new TestRig();
        var periodic = rig.Create();
        var foreground = rig.Create();
        var target = rig.Create();
        var sentinel = rig.Create();
        periodic.Scheduler.Request(rig.Path(FirstPeriodicName), periodic.Monitor, periodic: true);
        periodic.Scheduler.Request(rig.Path(SecondPeriodicName), periodic.Monitor, periodic: true);
        foreground.Scheduler.Request(rig.Path("foreground-1"), foreground.Monitor);
        foreground.Scheduler.Request(rig.Path("foreground-2"), foreground.Monitor);
        await Assert.That(SpinWait.SpinUntil(() => periodic.Reader.Started == WorkersPerLane && foreground.Reader.Started == WorkersPerLane, Timeout)).IsTrue();
        var targetPath = rig.Path("cancelled");
        target.Scheduler.Request(targetPath, target.Monitor, periodic: true);
        target.Scheduler.Request(targetPath, target.Monitor);
        target.Scheduler.ForgetTree(targetPath);
        sentinel.Scheduler.Request(rig.Path("periodic-sentinel"), sentinel.Monitor, periodic: true);
        sentinel.Scheduler.Request(rig.Path("foreground-sentinel"), sentinel.Monitor);
        periodic.Reader.Release();
        foreground.Reader.Release();
        await Assert.That(SpinWait.SpinUntil(() => sentinel.Reader.Started == WorkersPerLane, Timeout)).IsTrue();
        sentinel.Reader.Release();
        TestRig.DrainWatchLanes();
        await Assert.That(target.Reader.Started).IsEqualTo(0);
        await Assert.That(target.Scheduler.IsPending(targetPath)).IsFalse();
        await Assert.That(target.Scheduler.TryTake(out _)).IsFalse();
    }

    /// <summary>Checks whether a watch completion is queued under the scheduler gate.</summary>
    /// <param name="scheduler">The scheduler to inspect.</param>
    /// <returns>Whether at least one completion awaits delivery.</returns>
    private static bool HasCompletion(GtkFolderWatchScheduler scheduler)
    {
        var type = typeof(GtkFolderWatchScheduler);
        var gate = (Lock)type.GetField("_gate", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scheduler)!;
        lock (gate)
        {
            var queue = (System.Collections.ICollection)type.GetField("_completed", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scheduler)!;
            return queue.Count != 0;
        }
    }

    /// <summary>Owns independent dialogs using the same process-wide executor.</summary>
    private sealed class TestRig : IDisposable
    {
        /// <summary>The root containing the test folders.</summary>
        private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("rpf-watch-priority-");

        /// <summary>The dialogs whose resources are owned by this rig.</summary>
        private readonly List<Dialog> _dialogs = [];

        /// <summary>Waits for both watch lanes to reach their barriers.</summary>
        public static void DrainWatchLanes()
        {
            Drain(static (action, periodic) => GtkFolderWatchExecutor.Enqueue(action, periodic).Cancel, false);
            Drain(static (action, periodic) => GtkFolderWatchExecutor.Enqueue(action, periodic).Cancel, true);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            foreach (var dialog in _dialogs)
            {
                dialog.Scheduler.Dispose();
                dialog.Reader.Release();
            }

            DrainWatchLanes();
            foreach (var dialog in _dialogs)
            {
                dialog.Monitor.Dispose();
            }

            Drain(static (action, _) => GtkFolderMaintenanceExecutor.Enqueue(action).Cancel, false);
            foreach (var dialog in _dialogs)
            {
                dialog.Dispose();
            }

            _root.Delete(recursive: true);
        }

        /// <summary>Creates and tracks a dialog.</summary>
        /// <returns>The new dialog.</returns>
        internal Dialog Create()
        {
            var dialog = new Dialog();
            _dialogs.Add(dialog);
            return dialog;
        }

        /// <summary>Creates a named folder in the test root.</summary>
        /// <param name="name">The folder name.</param>
        /// <returns>The full folder path.</returns>
        internal string Path(string name) => Directory.CreateDirectory(System.IO.Path.Combine(_root.FullName, name)).FullName;

        /// <summary>Waits for both workers of an executor lane to reach and leave a barrier.</summary>
        /// <param name="enqueue">Queues a barrier and returns its cancellation delegate.</param>
        /// <param name="periodic">Whether to use the periodic lane.</param>
        private static void Drain(Func<Action, bool, Func<bool>> enqueue, bool periodic)
        {
            using var entered = new CountdownEvent(WorkersPerLane);
            using var release = new ManualResetEventSlim();
            using var finished = new CountdownEvent(WorkersPerLane);
            Action barrier = () =>
            {
                _ = entered.Signal();
                _ = release.Wait(GateTimeout);
                _ = finished.Signal();
            };
            var first = enqueue(barrier, periodic);
            var second = enqueue(barrier, periodic);
            var laneDrained = false;
            var barriersFinished = false;
            try
            {
                laneDrained = entered.Wait(Timeout);
            }
            finally
            {
                release.Set();
                var cancelled = (first() ? 1 : 0) + (second() ? 1 : 0);
                if (cancelled != 0)
                {
                    _ = finished.Signal(cancelled);
                }

                barriersFinished = finished.Wait(Timeout);
            }

            if (!barriersFinished)
            {
                throw new TimeoutException("The watch worker barriers did not finish.");
            }

            if (laneDrained)
            {
                return;
            }

            throw new TimeoutException("The watch worker lane did not drain.");
        }
    }

    /// <summary>Groups one scheduler, monitor, and controlled identity reader.</summary>
    private sealed class Dialog : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="Dialog"/> class.</summary>
        internal Dialog() => Scheduler = new(Reader.Read);

        /// <summary>Gets the controlled identity reader.</summary>
        internal GatedReader Reader { get; } = new();

        /// <summary>Gets the root monitor.</summary>
        internal GtkFolderRootMonitor Monitor { get; } = new(static _ => { });

        /// <summary>Gets the watch scheduler.</summary>
        internal GtkFolderWatchScheduler Scheduler { get; }

        /// <inheritdoc/>
        public void Dispose() => Reader.Dispose();
    }

    /// <summary>Records identity calls and holds them behind a bounded gate.</summary>
    private sealed class GatedReader : IDisposable
    {
        /// <summary>The gate that holds identity reads.</summary>
        private readonly ManualResetEventSlim _release = new();

        /// <summary>The identity read counts by path.</summary>
        private readonly ConcurrentDictionary<string, int> _counts = new(StringComparer.Ordinal);

        /// <summary>The number of reads started.</summary>
        private int _started;

        /// <summary>The number of reads completed.</summary>
        private int _finished;

        /// <summary>Gets the number of reads started.</summary>
        internal int Started => Volatile.Read(ref _started);

        /// <summary>Gets the number of reads completed.</summary>
        internal int Finished => Volatile.Read(ref _finished);

        /// <inheritdoc/>
        public void Dispose() => _release.Dispose();

        /// <summary>Gets the read count for a path.</summary>
        /// <param name="path">The path to inspect.</param>
        /// <returns>The number of reads.</returns>
        internal int Count(string path) => _counts.TryGetValue(path, out var count) ? count : 0;

        /// <summary>Releases blocked identity reads.</summary>
        internal void Release() => _release.Set();

        /// <summary>Records and gates an identity read.</summary>
        /// <param name="folder">The folder being read.</param>
        /// <param name="identity">The synthetic identity.</param>
        /// <returns>The identity status.</returns>
        internal GtkFolderIdentity.Status Read(string folder, out GtkFolderIdentity identity)
        {
            _ = _counts.AddOrUpdate(folder, 1, static (_, count) => count + 1);
            _ = Interlocked.Increment(ref _started);
            if (!_release.Wait(GateTimeout))
            {
                throw new TimeoutException("The test did not release its identity reader.");
            }

            const int deviceMinor = 2;
            const int inode = 3;
            identity = new(1, deviceMinor, inode);
            _ = Interlocked.Increment(ref _finished);
            return GtkFolderIdentity.Status.Available;
        }
    }
}
