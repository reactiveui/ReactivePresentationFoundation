// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks asynchronous, bounded GTK watch preparation without a GTK host.</summary>
[NotInParallel]
public sealed class GtkFolderWatchSchedulerTests
{
    /// <summary>The number of identity samples in one preparation.</summary>
    private const int IdentitySamples = 2;

    /// <summary>The number of preparations when retrying or replacing one path.</summary>
    private const int PreparationAttempts = 2;

    /// <summary>The worker count on each bounded executor lane.</summary>
    private const int WorkerCount = 2;

    /// <summary>The synthetic device's minor identifier.</summary>
    private const uint DeviceMinor = 2;

    /// <summary>The initial synthetic inode.</summary>
    private const ulong BeforeInode = 3;

    /// <summary>The final synthetic inode.</summary>
    private const ulong AfterInode = 4;

    /// <summary>The synthetic identity observed before watcher activation.</summary>
    private static readonly GtkFolderIdentity BeforeIdentity = new(1, DeviceMinor, BeforeInode);

    /// <summary>The synthetic identity observed after watcher activation.</summary>
    private static readonly GtkFolderIdentity AfterIdentity = new(1, DeviceMinor, AfterInode);

    /// <summary>The upper bound for worker and cleanup synchronization.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>The upper bound for operations that must remain responsive.</summary>
    private static readonly TimeSpan PromptTimeout = TimeSpan.FromSeconds(1);

    /// <summary>Every blocking phase runs off the caller, in identity/watch/identity order.</summary>
    /// <param name="phase">The phase to block: first identity, factory, or final identity.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task BlockedPhasePreservesOrderingAndCallerResponsiveness(int phase)
    {
        using var fixture = new Preparation(phase);
        await Task.Run(() => fixture.Scheduler.Request(fixture.Path, fixture.Monitor)).WaitAsync(PromptTimeout);
        await Assert.That(fixture.Entered.Wait(Timeout)).IsTrue();
        await Assert.That(fixture.Scheduler.IsPending(fixture.Path)).IsTrue();
        await Assert.That(fixture.Scheduler.TryTake(out _)).IsFalse();

        await Task.Run(() =>
        {
            fixture.Scheduler.Request(fixture.Path, fixture.Monitor);
            fixture.Scheduler.ForgetTree(Path.Combine(fixture.Path, "unrelated"));
        }).WaitAsync(PromptTimeout);
        using var snapshot = new ManualResetEventSlim();
        _ = GtkFolderSnapshotExecutor.Enqueue(snapshot.Set);
        await Assert.That(snapshot.Wait(PromptTimeout)).IsTrue();
        await Assert.That(fixture.CompletedPhases).IsEqualTo(phase);

        fixture.Release();
        var result = await TakeAsync(fixture.Scheduler);
        await Assert.That(string.Join(',', fixture.Order)).IsEqualTo("before,watch,after");
        await Assert.That(fixture.FinalIdentityObservedEnabledWatcher).IsTrue();
        await Assert.That(fixture.IdentityCalls).IsEqualTo(IdentitySamples);
        await Assert.That(fixture.FactoryCalls).IsEqualTo(1);
        await Assert.That(result.Folder).IsEqualTo(fixture.Path);
        await Assert.That(result.Watched).IsTrue();
        await Assert.That(result.BeforeStatus).IsEqualTo(GtkFolderIdentity.Status.Available);
        await Assert.That(result.BeforeIdentity).IsEqualTo(BeforeIdentity);
        await Assert.That(result.AfterStatus).IsEqualTo(GtkFolderIdentity.Status.Available);
        await Assert.That(result.AfterIdentity).IsEqualTo(AfterIdentity);
        await Assert.That(result.Error).IsNull();
        await Assert.That(fixture.Scheduler.IsPending(fixture.Path)).IsFalse();
        await Assert.That(fixture.Scheduler.TryTake(out _)).IsFalse();
    }

    /// <summary>Scheduler retirement rejects late setup and disposes provisional or installed resources.</summary>
    /// <param name="phase">The preparation phase to block.</param>
    /// <param name="close">Whether the whole lifetime is closed or just the subtree is forgotten.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0, false)]
    [Arguments(0, true)]
    [Arguments(1, false)]
    [Arguments(1, true)]
    [Arguments(2, false)]
    [Arguments(2, true)]
    public async Task StandaloneRetirementDuringAnyPhaseRejectsLatePreparation(int phase, bool close)
    {
        using var fixture = new Preparation(phase);
        var generation = fixture.Monitor.GetGeneration(fixture.Path)!;
        fixture.Scheduler.Request(fixture.Path, fixture.Monitor);
        await Assert.That(fixture.Entered.Wait(Timeout)).IsTrue();
        await Task.Run(() =>
        {
            if (close)
            {
                fixture.Scheduler.Dispose();
            }
            else
            {
                fixture.Scheduler.ForgetTree(fixture.Path);
            }
        }).WaitAsync(PromptTimeout);
        await Assert.That(fixture.Scheduler.IsPending(fixture.Path)).IsFalse();
        await Assert.That(fixture.Monitor.IsCurrent(fixture.Path, generation)).IsFalse();
        fixture.Release();
        DrainWorkers();
        DrainMaintenanceWorkers();

        await Assert.That(fixture.Scheduler.TryTake(out _)).IsFalse();
        await Assert.That(fixture.FactoryCalls).IsEqualTo(phase == 0 ? 0 : 1);
        if (fixture.Watcher is not { } watcher)
        {
            return;
        }

        await Assert.That(watcher.Disposals).IsEqualTo(1);
    }

    /// <summary>Retired cleanup cannot block replacement setup, snapshots, or identity completion.</summary>
    /// <param name="failCleanup">Whether detached cleanup reports an unexpected failure.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BlockedRetiredCleanupDoesNotBlockPreparationAndReportsFailure(bool failCleanup)
    {
        var root = Directory.CreateTempSubdirectory("rpf-watch-cleanup-");
        using var identityEntered = new ManualResetEventSlim();
        using var releaseIdentity = new ManualResetEventSlim();
        using var disposalEntered = new ManualResetEventSlim();
        using var releaseDisposal = new ManualResetEventSlim();
        using var disposalFinished = new ManualResetEventSlim();
        var failure = failCleanup ? new InvalidOperationException("Injected cleanup failure.") : null;
        BlockingDisposeWatcher? first = null;
        TrackedWatcher? replacement = null;
        var factories = 0;
        var reads = 0;
        using var scheduler = new GtkFolderWatchScheduler(Read);
        using var monitor = new GtkFolderRootMonitor(static _ => { }, path =>
        {
            if (Interlocked.Increment(ref factories) == 1)
            {
                first = new(path, disposalEntered, releaseDisposal, disposalFinished, failure);
                return first;
            }

            replacement = new(path);
            return replacement;
        });
        try
        {
            await VerifyRetiredCleanupProgressAsync(scheduler, monitor, root.FullName, identityEntered, releaseIdentity, disposalEntered, disposalFinished);
            await Assert.That(replacement!.EnableRaisingEvents).IsTrue();
            await Assert.That(replacement.Disposals).IsEqualTo(0);
            releaseDisposal.Set();
            DrainMaintenanceWorkers();
            await Assert.That(first!.Disposals).IsEqualTo(1);
            await Assert.That(disposalFinished.IsSet).IsTrue();
            await VerifyCleanupFailureAsync(scheduler, failure);
        }
        finally
        {
            scheduler.Dispose();
            monitor.Dispose();
            releaseIdentity.Set();
            releaseDisposal.Set();
            DrainWorkers();
            DrainMaintenanceWorkers();
            root.Delete(recursive: true);
        }

        GtkFolderIdentity.Status Read(string folder, out GtkFolderIdentity identity)
        {
            if (Interlocked.Increment(ref reads) == IdentitySamples)
            {
                identityEntered.Set();
                Wait(releaseIdentity);
            }

            return AvailableIdentity(folder, out identity);
        }
    }

    /// <summary>Late setup cannot replace a new watcher at the same path or publish its completion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForgottenFactoryCompletionCannotReplaceNewPathLifetime()
    {
        var root = Directory.CreateTempSubdirectory("rpf-watch-aba-");
        using var firstEntered = new ManualResetEventSlim();
        using var releaseFirst = new ManualResetEventSlim();
        TrackedWatcher? first = null;
        TrackedWatcher? replacement = null;
        var calls = 0;
        using var scheduler = new GtkFolderWatchScheduler(AvailableIdentity);
        using var monitor = new GtkFolderRootMonitor(static _ => { }, path =>
        {
            if (Interlocked.Increment(ref calls) == 1)
            {
                firstEntered.Set();
                Wait(releaseFirst);
                first = new(path);
                return first;
            }

            replacement = new(path);
            return replacement;
        });
        try
        {
            scheduler.Request(root.FullName, monitor);
            await Assert.That(firstEntered.Wait(Timeout)).IsTrue();
            using (monitor.RetireTree(root.FullName))
            {
                scheduler.ForgetTree(root.FullName);
            }

            scheduler.Request(root.FullName, monitor);
            var current = await TakeAsync(scheduler);
            await Assert.That(current.Watched).IsTrue();
            releaseFirst.Set();
            DrainWorkers();
            await Assert.That(first!.Disposals).IsEqualTo(1);
            await Assert.That(replacement!.Disposals).IsEqualTo(0);
            await Assert.That(replacement.EnableRaisingEvents).IsTrue();
            await Assert.That(scheduler.TryTake(out _)).IsFalse();
            await Assert.That(scheduler.IsPending(root.FullName)).IsFalse();
            monitor.Dispose();
            await Assert.That(replacement.Disposals).IsEqualTo(1);
        }
        finally
        {
            scheduler.Dispose();
            monitor.Dispose();
            releaseFirst.Set();
            DrainWorkers();
            root.Delete(recursive: true);
        }
    }

    /// <summary>A failed watcher is reported with its identity bracket and can be retried.</summary>
    /// <param name="unexpected">Whether the injected factory failure is a programming error.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task WatcherFailureDoesNotLeavePendingStateAndAllowsRetry(bool unexpected)
    {
        var root = Directory.CreateTempSubdirectory("rpf-watch-failure-");
        var calls = 0;
        var reads = 0;
        var failure = unexpected ? (Exception)new InvalidOperationException("Injected setup failure.") : new IOException("Injected filesystem failure.");
        using var scheduler = new GtkFolderWatchScheduler(Read);
        using var monitor = new GtkFolderRootMonitor(static _ => { }, path => Interlocked.Increment(ref calls) == 1 ? throw failure : new FileSystemWatcher(path));
        try
        {
            scheduler.Request(root.FullName, monitor);
            var failed = await TakeAsync(scheduler);
            await Assert.That(failed.Watched).IsFalse();
            await Assert.That(failed.Error?.SourceException).IsSameReferenceAs(unexpected ? failure : null);
            await Assert.That(reads).IsEqualTo(unexpected ? 1 : IdentitySamples);
            await Assert.That(scheduler.IsPending(root.FullName)).IsFalse();
            scheduler.Request(root.FullName, monitor);
            var retried = await TakeAsync(scheduler);
            await Assert.That(retried.Watched).IsTrue();
            await Assert.That(retried.Error).IsNull();
            await Assert.That(calls).IsEqualTo(PreparationAttempts);
        }
        finally
        {
            scheduler.Dispose();
            monitor.Dispose();
            DrainWorkers();
            root.Delete(recursive: true);
        }

        GtkFolderIdentity.Status Read(string folder, out GtkFolderIdentity identity)
        {
            _ = Interlocked.Increment(ref reads);
            return AvailableIdentity(folder, out identity);
        }
    }

    /// <summary>An unexpected identity failure is delivered and does not attempt watch creation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IdentityFailureIsDeliveredWithoutAttemptingWatcherSetup()
    {
        var failure = new InvalidOperationException("Injected identity failure.");
        var calls = 0;
        using var scheduler = new GtkFolderWatchScheduler(Fail);
        using var monitor = new GtkFolderRootMonitor(static _ => { }, path =>
        {
            _ = Interlocked.Increment(ref calls);
            return new(path);
        });
        scheduler.Request(Path.Combine(Path.GetTempPath(), "rpf-watch-identity-failure"), monitor);
        var result = await TakeAsync(scheduler);
        await Assert.That(result.Error!.SourceException).IsSameReferenceAs(failure);
        await Assert.That(result.Watched).IsFalse();
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(scheduler.IsPending(result.Folder)).IsFalse();

        GtkFolderIdentity.Status Fail(string folder, out GtkFolderIdentity identity)
        {
            _ = folder;
            identity = default;
            throw failure;
        }
    }

    /// <summary>Discarding an already completed unexpected failure preserves its owner-visible diagnostic.</summary>
    /// <param name="close">Whether completion is discarded by closing or forgetting.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RetirementPreservesUndeliveredUnexpectedFailure(bool close)
    {
        var failure = new InvalidOperationException("Injected undelivered preparation failure.");
        var path = Path.Combine(Path.GetTempPath(), "rpf-watch-undelivered-failure");
        using var scheduler = new GtkFolderWatchScheduler(Fail);
        using var monitor = new GtkFolderRootMonitor(static _ => { });
        scheduler.Request(path, monitor);
        DrainWorkers();
        await Assert.That(scheduler.IsPending(path)).IsTrue();
        if (close)
        {
            await Task.Run(scheduler.Dispose).WaitAsync(PromptTimeout);
        }
        else
        {
            await Task.Run(() => scheduler.ForgetTree(path)).WaitAsync(PromptTimeout);
        }

        await Assert.That(scheduler.TryTake(out _)).IsFalse();
        await Assert.That(scheduler.IsPending(path)).IsFalse();
        var observed = await Assert.That(scheduler.ThrowIfFailed).Throws<InvalidOperationException>();
        await Assert.That(observed).IsSameReferenceAs(failure);
        scheduler.Dispose();
        DrainMaintenanceWorkers();

        GtkFolderIdentity.Status Fail(string folder, out GtkFolderIdentity identity)
        {
            _ = folder;
            identity = default;
            throw failure;
        }
    }

    /// <summary>Two blocked preparations bound the global lane across disposed and forgotten owners.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GlobalLaneRemainsBoundedAcrossClosedOwnersAndDropsQueuedWork()
    {
        const int Churn = 32;
        using var first = new Preparation(0);
        using var second = new Preparation(0);
        using var later = new Preparation(-1);
        first.Scheduler.Request(first.Path, first.Monitor);
        second.Scheduler.Request(second.Path, second.Monitor);
        try
        {
            await Assert.That(first.Entered.Wait(Timeout)).IsTrue();
            await Assert.That(second.Entered.Wait(Timeout)).IsTrue();
            first.Scheduler.Dispose();
            second.Scheduler.Dispose();
            for (var index = 0; index < Churn; index++)
            {
                using var abandoned = new GtkFolderWatchScheduler(later.Read);
                abandoned.Request(Path.Combine(later.Path, $"abandoned-{index}"), later.Monitor);
            }

            var forgotten = Path.Combine(later.Path, "forgotten");
            later.Scheduler.Request(forgotten, later.Monitor);
            using (later.Monitor.RetireTree(forgotten))
            {
                later.Scheduler.ForgetTree(forgotten);
            }

            later.Scheduler.Request(later.Path, later.Monitor);
            await Assert.That(later.IdentityCalls).IsEqualTo(0);
            await Assert.That(later.FactoryCalls).IsEqualTo(0);
            first.Release();
            var result = await TakeAsync(later.Scheduler);
            await Assert.That(result.Folder).IsEqualTo(later.Path);
            await Assert.That(result.Watched).IsTrue();
            await Assert.That(later.IdentityCalls).IsEqualTo(IdentitySamples);
            await Assert.That(later.FactoryCalls).IsEqualTo(1);
            second.Release();
            DrainWorkers();
            await Assert.That(first.Scheduler.TryTake(out _)).IsFalse();
            await Assert.That(second.Scheduler.TryTake(out _)).IsFalse();
            await Assert.That(later.Scheduler.TryTake(out _)).IsFalse();
        }
        finally
        {
            first.Release();
            second.Release();
            DrainWorkers();
        }
    }

    /// <summary>A current completion remains pending until delivery and is invalidated by retirement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UndeliveredCompletionCannotSurvivePathRetirement()
    {
        using var fixture = new Preparation(-1);
        fixture.Scheduler.Request(fixture.Path, fixture.Monitor);
        DrainWorkers();
        await Assert.That(fixture.Scheduler.IsPending(fixture.Path)).IsTrue();
        using (fixture.Monitor.RetireTree(fixture.Path))
        {
            fixture.Scheduler.ForgetTree(fixture.Path);
        }

        fixture.Scheduler.Request(fixture.Path, fixture.Monitor);
        var result = await TakeAsync(fixture.Scheduler);
        await Assert.That(result.Watched).IsTrue();
        await Assert.That(fixture.IdentityCalls).IsEqualTo(IdentitySamples * PreparationAttempts);
        await Assert.That(fixture.FactoryCalls).IsEqualTo(PreparationAttempts);
        await Assert.That(fixture.Scheduler.TryTake(out _)).IsFalse();
    }

    /// <summary>Produces a deterministic identity without consulting the native filesystem.</summary>
    /// <param name="folder">The requested path.</param>
    /// <param name="identity">The supplied identity.</param>
    /// <returns>The identity status.</returns>
    private static GtkFolderIdentity.Status AvailableIdentity(string folder, out GtkFolderIdentity identity)
    {
        _ = folder;
        identity = BeforeIdentity;
        return GtkFolderIdentity.Status.Available;
    }

    /// <summary>Checks that all preparation lanes can progress while retired disposal remains blocked.</summary>
    /// <param name="scheduler">The preparation owner.</param>
    /// <param name="monitor">The watcher owner.</param>
    /// <param name="path">The watched directory.</param>
    /// <param name="identityEntered">Signals the old final identity call.</param>
    /// <param name="releaseIdentity">Releases the old identity call.</param>
    /// <param name="disposalEntered">Signals retired cleanup entry.</param>
    /// <param name="disposalFinished">Signals retired cleanup completion.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRetiredCleanupProgressAsync(
        GtkFolderWatchScheduler scheduler,
        GtkFolderRootMonitor monitor,
        string path,
        ManualResetEventSlim identityEntered,
        ManualResetEventSlim releaseIdentity,
        ManualResetEventSlim disposalEntered,
        ManualResetEventSlim disposalFinished)
    {
        scheduler.Request(path, monitor);
        await Assert.That(identityEntered.Wait(Timeout)).IsTrue();
        await Task.Run(() => scheduler.ForgetTree(path)).WaitAsync(PromptTimeout);
        await Assert.That(disposalEntered.Wait(Timeout)).IsTrue();
        scheduler.Request(path, monitor);
        var current = await TakeAsync(scheduler);
        await Assert.That(current.Watched).IsTrue();
        using var snapshot = new ManualResetEventSlim();
        _ = GtkFolderSnapshotExecutor.Enqueue(snapshot.Set);
        await Assert.That(snapshot.Wait(PromptTimeout)).IsTrue();
        await Assert.That(disposalFinished.IsSet).IsFalse();
        releaseIdentity.Set();
        DrainWorkers();
        await Assert.That(scheduler.TryTake(out _)).IsFalse();
        await Assert.That(scheduler.IsPending(path)).IsFalse();
    }

    /// <summary>Checks exact propagation of an unexpected cleanup failure.</summary>
    /// <param name="scheduler">The preparation owner.</param>
    /// <param name="failure">The optional injected cleanup failure.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyCleanupFailureAsync(GtkFolderWatchScheduler scheduler, InvalidOperationException? failure)
    {
        if (failure is null)
        {
            scheduler.ThrowIfFailed();
            return;
        }

        var observed = await Assert.That(scheduler.ThrowIfFailed).Throws<InvalidOperationException>();
        await Assert.That(observed).IsSameReferenceAs(failure);
    }

    /// <summary>Takes the next result using a bounded asynchronous watchdog.</summary>
    /// <param name="scheduler">The owner whose result is expected.</param>
    /// <returns>The delivered result.</returns>
    private static async Task<GtkFolderWatchScheduler.Result> TakeAsync(GtkFolderWatchScheduler scheduler)
    {
        using var timeout = new CancellationTokenSource(Timeout);
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(1));
        while (true)
        {
            if (scheduler.TryTake(out var result))
            {
                return result;
            }

            _ = await timer.WaitForNextTickAsync(timeout.Token);
        }
    }

    /// <summary>Waits for a worker gate while ensuring a broken test cannot block a global worker forever.</summary>
    /// <param name="gate">The gate to wait for.</param>
    private static void Wait(ManualResetEventSlim gate)
    {
        if (gate.Wait(Timeout))
        {
            return;
        }

        throw new TimeoutException("The test did not release its watch preparation gate.");
    }

    /// <summary>Drains both fixed workers before gates or temporary paths are destroyed.</summary>
    private static void DrainWorkers() => DrainLane(
        static action =>
        {
            var ticket = GtkFolderWatchExecutor.Enqueue(action);
            return ticket.Cancel;
        });

    /// <summary>Drains detached cleanup before resources captured by cleanup actions are destroyed.</summary>
    private static void DrainMaintenanceWorkers() => DrainLane(
        static action =>
        {
            var ticket = GtkFolderMaintenanceExecutor.Enqueue(action);
            return ticket.Cancel;
        });

    /// <summary>Waits until each worker has crossed its queued barrier.</summary>
    /// <param name="enqueue">Queues a barrier and returns its cancellation operation.</param>
    private static void DrainLane(Func<Action, Func<bool>> enqueue)
    {
        using var entered = new CountdownEvent(WorkerCount);
        using var release = new ManualResetEventSlim();
        using var finished = new CountdownEvent(WorkerCount);
        Action barrier = () =>
        {
            _ = entered.Signal();
            _ = release.Wait(Timeout);
            _ = finished.Signal();
        };
        var first = enqueue(barrier);
        var second = enqueue(barrier);
        try
        {
            if (!entered.Wait(Timeout))
            {
                throw new TimeoutException("The folder worker lane did not drain.");
            }
        }
        finally
        {
            release.Set();
            var cancelled = (first() ? 1 : 0) + (second() ? 1 : 0);
            if (cancelled != 0)
            {
                _ = finished.Signal(cancelled);
            }

            _ = finished.Wait(Timeout);
        }
    }

    /// <summary>Provides one controllable complete preparation and owns all its resources.</summary>
    private sealed class Preparation : IDisposable
    {
        /// <summary>The phase in which the final identity is sampled.</summary>
        private const int FinalIdentityPhase = 2;

        /// <summary>The selected blocking phase.</summary>
        private readonly int _blockedPhase;

        /// <summary>The isolated watched directory.</summary>
        private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("rpf-watch-scheduler-");

        /// <summary>Allows the selected phase to continue.</summary>
        private readonly ManualResetEventSlim _release = new();

        /// <summary>The number of completed phases.</summary>
        private int _completedPhases;

        /// <summary>The number of identity calls.</summary>
        private int _identityCalls;

        /// <summary>The number of watcher factory calls.</summary>
        private int _factoryCalls;

        /// <summary>Initializes a new instance of the <see cref="Preparation"/> class.</summary>
        /// <param name="blockedPhase">The phase to block, or minus one for no blocking.</param>
        internal Preparation(int blockedPhase)
        {
            _blockedPhase = blockedPhase;
            Scheduler = new(Read);
            Monitor = new(static _ => { }, CreateWatcher);
        }

        /// <summary>Gets the watch preparation owner.</summary>
        internal GtkFolderWatchScheduler Scheduler { get; }

        /// <summary>Gets the watcher lifetime owner.</summary>
        internal GtkFolderRootMonitor Monitor { get; }

        /// <summary>Gets the watched directory.</summary>
        internal string Path => _root.FullName;

        /// <summary>Gets the selected phase's entry signal.</summary>
        internal ManualResetEventSlim Entered { get; } = new();

        /// <summary>Gets the observed phase ordering.</summary>
        internal ConcurrentQueue<string> Order { get; } = new();

        /// <summary>Gets the currently created watcher.</summary>
        internal TrackedWatcher? Watcher { get; private set; }

        /// <summary>Gets whether post-watch identity ran after watcher activation.</summary>
        internal bool FinalIdentityObservedEnabledWatcher { get; private set; }

        /// <summary>Gets the completed phase count.</summary>
        internal int CompletedPhases => Volatile.Read(ref _completedPhases);

        /// <summary>Gets the identity call count.</summary>
        internal int IdentityCalls => Volatile.Read(ref _identityCalls);

        /// <summary>Gets the watcher factory count.</summary>
        internal int FactoryCalls => Volatile.Read(ref _factoryCalls);

        /// <inheritdoc />
        public void Dispose()
        {
            Scheduler.Dispose();
            Monitor.Dispose();
            Release();
            DrainWorkers();
            DrainMaintenanceWorkers();
            Entered.Dispose();
            _release.Dispose();
            _root.Delete(recursive: true);
        }

        /// <summary>Releases the blocked phase.</summary>
        internal void Release() => _release.Set();

        /// <summary>Reads a synthetic identity with optional controlled blocking.</summary>
        /// <param name="folder">The requested path.</param>
        /// <param name="identity">The synthetic identity.</param>
        /// <returns>The available identity status.</returns>
        internal GtkFolderIdentity.Status Read(string folder, out GtkFolderIdentity identity)
        {
            _ = folder;
            var call = Interlocked.Increment(ref _identityCalls);
            var before = (call & 1) != 0;
            Phase(before ? 0 : FinalIdentityPhase, before ? "before" : "after");
            if (!before)
            {
                FinalIdentityObservedEnabledWatcher = Watcher?.EnableRaisingEvents == true;
            }

            identity = before ? BeforeIdentity : AfterIdentity;
            return GtkFolderIdentity.Status.Available;
        }

        /// <summary>Creates a tracked real watcher after the test releases its factory.</summary>
        /// <param name="path">The watched path.</param>
        /// <returns>The provisional watcher.</returns>
        private TrackedWatcher CreateWatcher(string path)
        {
            _ = Interlocked.Increment(ref _factoryCalls);
            Phase(1, "watch");
            Watcher = new(path);
            return Watcher;
        }

        /// <summary>Records and optionally blocks a single preparation phase.</summary>
        /// <param name="phase">The phase index.</param>
        /// <param name="name">The recorded phase name.</param>
        private void Phase(int phase, string name)
        {
            Order.Enqueue(name);
            if (_blockedPhase == phase)
            {
                Entered.Set();
                Wait(_release);
            }

            _ = Interlocked.Increment(ref _completedPhases);
        }
    }

    /// <summary>Records deterministic disposal of a real cross-platform filesystem watcher.</summary>
    /// <param name="path">The watched directory.</param>
    private sealed class TrackedWatcher(string path) : FileSystemWatcher(path)
    {
        /// <summary>The number of explicit disposals.</summary>
        private int _disposals;

        /// <summary>Gets the explicit disposal count.</summary>
        internal int Disposals => Volatile.Read(ref _disposals);

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _ = Interlocked.Increment(ref _disposals);
            }

            base.Dispose(disposing);
        }
    }

    /// <summary>Blocks detached disposal and optionally fails after releasing native resources.</summary>
    /// <param name="path">The watched directory.</param>
    /// <param name="entered">Signals disposal entry.</param>
    /// <param name="release">Allows disposal to proceed.</param>
    /// <param name="finished">Signals native cleanup completion.</param>
    /// <param name="failure">The optional cleanup failure.</param>
    private sealed class BlockingDisposeWatcher(
        string path,
        ManualResetEventSlim entered,
        ManualResetEventSlim release,
        ManualResetEventSlim finished,
        InvalidOperationException? failure) : FileSystemWatcher(path)
    {
        /// <summary>The number of explicit disposals.</summary>
        private int _disposals;

        /// <summary>Gets the explicit disposal count.</summary>
        internal int Disposals => Volatile.Read(ref _disposals);

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (!disposing)
            {
                base.Dispose(disposing);
                return;
            }

            _ = Interlocked.Increment(ref _disposals);
            entered.Set();
            Wait(release);
            base.Dispose(disposing);
            finished.Set();
            if (failure is null)
            {
                return;
            }

            throw failure;
        }
    }
}
