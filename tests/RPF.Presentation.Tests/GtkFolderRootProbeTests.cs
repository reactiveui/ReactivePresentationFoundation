// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks asynchronous root discovery without GTK objects.</summary>
[NotInParallel]
public sealed class GtkFolderRootProbeTests
{
    /// <summary>A child directory used by root path tests.</summary>
    private const string ChildName = "child";

    /// <summary>Sentinel used before a result is delivered.</summary>
    private const string InitialResult = "initial";

    /// <summary>The number of workers blocked in the disposal test.</summary>
    private const int WorkerCount = 2;

    /// <summary>The deadline for worker synchronization.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Root discovery uses the native-string prefix and ignores a malformed suffix.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RootUsesPrefixBeforeNull()
    {
        var root = Path.GetTempPath();
        using var probe = new GtkFolderRootProbe($"{root}\0\uD800", static _ => true, static (path, _) => path);
        string? result = null;
        await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out result), Timeout)).IsTrue();
        await Assert.That(result).IsEqualTo(Path.GetFullPath(root));

        using var empty = new GtkFolderRootProbe("\0\uD800", static _ => throw new InvalidOperationException(), static (_, _) => throw new InvalidOperationException());
        await Assert.That(empty.TryTake(out var noRoot)).IsTrue();
        await Assert.That(noRoot).IsNull();
    }

    /// <summary>Closing during path resolution prevents a subsequent root-existence check.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposalDuringResolutionSkipsExistenceCheck()
    {
        using var resolverStarted = new ManualResetEventSlim();
        using var resolverRelease = new ManualResetEventSlim();
        using var otherStarted = new ManualResetEventSlim();
        using var otherRelease = new ManualResetEventSlim();
        using var otherFinished = new ManualResetEventSlim();
        using var sentinel = new ManualResetEventSlim();
        var existenceChecks = 0;
        var other = GtkFolderRootProbe.ProbeExecutor.Enqueue(() =>
        {
            otherStarted.Set();
            _ = otherRelease.Wait(Timeout);
            otherFinished.Set();
        });
        using var probe = new GtkFolderRootProbe(
            Path.GetTempPath(),
            candidate =>
            {
                _ = candidate;
                _ = Interlocked.Increment(ref existenceChecks);
                return true;
            },
            (path, isCancelled) =>
            {
                _ = isCancelled;
                resolverStarted.Set();
                _ = resolverRelease.Wait(Timeout);
                return path;
            });
        try
        {
            await Assert.That(otherStarted.Wait(Timeout)).IsTrue();
            await Assert.That(resolverStarted.Wait(Timeout)).IsTrue();
            probe.Dispose();
            _ = GtkFolderRootProbe.ProbeExecutor.Enqueue(sentinel.Set);
            resolverRelease.Set();
            await Assert.That(sentinel.Wait(Timeout)).IsTrue();
            await Assert.That(Volatile.Read(ref existenceChecks)).IsEqualTo(0);
            await Assert.That(probe.TryTake(out _)).IsFalse();
        }
        finally
        {
            resolverRelease.Set();
            otherRelease.Set();
            _ = other.Cancel();
            _ = otherFinished.Wait(Timeout);
        }
    }

    /// <summary>A cancelled hint stops after parent traversal and before the existence lookup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelledHintStopsBeforeExistenceLookup()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Unix parent traversal requires a Unix filesystem.");
            return;
        }

        const int existenceCheck = 3;
        var checks = 0;
        bool IsCancelled()
        {
            checks++;
            return checks == existenceCheck;
        }

        var path = Path.Combine(Path.GetTempPath(), "..");
        await Assert.That(() => UnixFileSystemPath.ResolveDirectoryHintCancellable(path, IsCancelled)).Throws<OperationCanceledException>();
        await Assert.That(checks).IsEqualTo(existenceCheck);
    }

    /// <summary>A hint lookup completed after cancellation does not return a late result.</summary>
    /// <param name="found">The result returned by the blocked filesystem lookup.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CancelledHintDiscardsLateExistenceResult(bool found)
    {
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var cancelled = 0;
        bool Exists(string? path)
        {
            _ = path;
            started.Set();
            _ = release.Wait(Timeout);
            return found;
        }

        var operation = Task.Run(() =>
        {
            try
            {
                _ = UnixFileSystemPath.ResolveDirectoryHintCore(Path.GetTempPath(), () => Volatile.Read(ref cancelled) != 0, Exists);
                return false;
            }
            catch (OperationCanceledException)
            {
                return true;
            }
        });
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            Volatile.Write(ref cancelled, 1);
            release.Set();
            await Assert.That(await operation).IsTrue();
        }
        finally
        {
            release.Set();
        }
    }

    /// <summary>Root existence is checked after filesystem-aware normalization.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExistingRootIsResolvedBeforeExistenceCheck()
    {
        var directory = Directory.CreateTempSubdirectory("rpf-probe-");
        _ = Directory.CreateDirectory(Path.Combine(directory.FullName, ChildName));
        var input = Path.Combine(directory.FullName, ChildName, "..");
        string? checkedPath = null;
        using var probe = new GtkFolderRootProbe(input, path =>
        {
            checkedPath = path;
            return true;
        });

        try
        {
            string? result = null;
            await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out result), Timeout)).IsTrue();
            await Assert.That(checkedPath).IsEqualTo(Path.GetFullPath(input));
            await Assert.That(result).IsEqualTo(Path.GetFullPath(input));
            await Assert.That(probe.TryTake(out _)).IsFalse();
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Parent traversal follows a symbolic link instead of a lexical decoy.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RootParentTraversalFollowsDirectoryLinks()
    {
        const string Decoy = "decoy";
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var directory = GtkFolderTestPaths.CreateTempSubdirectory("rpf-probe-link-");
        try
        {
            var target = Directory.CreateDirectory(Path.Combine(directory.FullName, "target"));
            var inner = Directory.CreateDirectory(Path.Combine(target.FullName, "inner"));
            var actual = Directory.CreateDirectory(Path.Combine(target.FullName, "leaf"));
            var link = Path.Combine(directory.FullName, "link");
            _ = Directory.CreateSymbolicLink(link, inner.FullName);
            using var probe = new GtkFolderRootProbe(Path.Combine(link, "..", "leaf"));
            string? result = null;
            await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out result), Timeout)).IsTrue();
            await Assert.That(result).IsEqualTo(actual.FullName);
            _ = Directory.CreateDirectory(Path.Combine(directory.FullName, Decoy));
            using var absent = new GtkFolderRootProbe(Path.Combine(link, "..", Decoy));
            using var missing = new GtkFolderRootProbe(Path.Combine(directory.FullName, "missing", "..", Decoy));
            string? absentResult = InitialResult;
            string? missingResult = InitialResult;
            await Assert.That(SpinWait.SpinUntil(() => absent.TryTake(out absentResult), Timeout)).IsTrue();
            await Assert.That(SpinWait.SpinUntil(() => missing.TryTake(out missingResult), Timeout)).IsTrue();
            await Assert.That(absentResult).IsNull();
            await Assert.That(missingResult).IsNull();
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>A relative root retains the working directory captured before the worker runs.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RelativeRootCapturesWorkingDirectory()
    {
        var previous = Environment.CurrentDirectory;
        var directory = GtkFolderTestPaths.CreateTempSubdirectory("rpf-probe-relative-");
        var expected = Directory.CreateDirectory(Path.Combine(directory.FullName, ChildName));
        using var release = new ManualResetEventSlim();
        using var started = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        GtkFolderRootProbe? probe = null;
        try
        {
            Environment.CurrentDirectory = directory.FullName;
            probe = new(ChildName, path =>
            {
                started.Set();
                try
                {
                    _ = release.Wait(Timeout);
                    return Directory.Exists(path);
                }
                finally
                {
                    finished.Set();
                }
            });
            await Assert.That(started.Wait(Timeout)).IsTrue();
            Environment.CurrentDirectory = previous;
            release.Set();
            string? result = null;
            await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out result), Timeout)).IsTrue();
            await Assert.That(result).IsEqualTo(expected.FullName);
        }
        finally
        {
            Environment.CurrentDirectory = previous;
            release.Set();
            probe?.Dispose();
            if (started.IsSet)
            {
                _ = finished.Wait(Timeout);
            }

            directory.Delete(recursive: true);
        }
    }

    /// <summary>Absent roots and filesystem I/O failures yield an empty result.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingRootAndIoFailureProduceEmptyResult()
    {
        var path = Path.Combine(Path.GetTempPath(), "rpf-probe-missing");
        using var missing = new GtkFolderRootProbe(path, static _ => false);
        using var failed = new GtkFolderRootProbe(path, static _ => throw new IOException("unavailable"));
        string? missingResult = InitialResult;
        string? failedResult = InitialResult;
        await Assert.That(SpinWait.SpinUntil(() => missing.TryTake(out missingResult), Timeout)).IsTrue();
        await Assert.That(SpinWait.SpinUntil(() => failed.TryTake(out failedResult), Timeout)).IsTrue();
        await Assert.That(missingResult).IsNull();
        await Assert.That(failedResult).IsNull();
    }

    /// <summary>A root created after the missing result is delivered does not start another lookup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RootCreatedAfterMissingResultIsNotReprobed()
    {
        var parent = Directory.CreateTempSubdirectory("rpf-root-appearance-");
        var root = Path.Combine(parent.FullName, ChildName);
        try
        {
            using var probe = new GtkFolderRootProbe(root);
            string? result = InitialResult;
            await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out result), Timeout)).IsTrue();
            await Assert.That(result).IsNull();
            _ = Directory.CreateDirectory(root);
            await Assert.That(probe.TryTake(out var later)).IsFalse();
            await Assert.That(later).IsNull();
        }
        finally
        {
            parent.Delete(recursive: true);
        }
    }

    /// <summary>Malformed and empty hints never reach the filesystem operation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnrepresentableAndEmptyHintsCompleteWithoutReading()
    {
        var reads = 0;
        bool Exists(string path)
        {
            ArgumentNullException.ThrowIfNull(path);
            _ = Interlocked.Increment(ref reads);
            return true;
        }

        using var invalid = new GtkFolderRootProbe("\ud800", Exists);
        using var empty = new GtkFolderRootProbe(string.Empty, Exists);
        using var malformed = new GtkFolderRootProbe("\ud800\0root", Exists);
        await Assert.That(invalid.TryTake(out var invalidResult)).IsTrue();
        await Assert.That(empty.TryTake(out var emptyResult)).IsTrue();
        await Assert.That(invalidResult).IsNull();
        await Assert.That(emptyResult).IsNull();
        string? malformedResult = InitialResult;
        await Assert.That(SpinWait.SpinUntil(() => malformed.TryTake(out malformedResult), Timeout)).IsTrue();
        await Assert.That(malformedResult).IsNull();
        await Assert.That(invalid.TryTake(out _)).IsFalse();
        await Assert.That(reads).IsEqualTo(0);
    }

    /// <summary>Unexpected worker failures are rethrown on delivery.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnexpectedFailureIsDeliveredToOwner()
    {
        var failure = new InvalidOperationException("unexpected");
        using var probe = new GtkFolderRootProbe(Path.GetTempPath(), _ => throw failure);
        Exception? observed = null;
        var completed = SpinWait.SpinUntil(
            () =>
            {
                try
                {
                    _ = probe.TryTake(out _);
                    return false;
                }
                catch (InvalidOperationException exception)
                {
                    observed = exception;
                    return true;
                }
            },
            Timeout);
        await Assert.That(completed).IsTrue();
        await Assert.That(observed).IsSameReferenceAs(failure);
        await Assert.That(probe.TryTake(out _)).IsFalse();
    }

    /// <summary>An injected existence-check argument failure is not mistaken for an invalid path.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExistenceCheckArgumentFailureIsDelivered()
    {
        var failure = new ArgumentException("injected check failure");
        using var probe = new GtkFolderRootProbe(Path.GetTempPath(), _ => throw failure);
        Exception? observed = null;
        var completed = SpinWait.SpinUntil(
            () =>
            {
                try
                {
                    _ = probe.TryTake(out _);
                    return false;
                }
                catch (ArgumentException exception)
                {
                    observed = exception;
                    return true;
                }
            }, Timeout);
        await Assert.That(completed).IsTrue();
        await Assert.That(observed).IsSameReferenceAs(failure);
    }

    /// <summary>Closing blocked and queued probes returns promptly and discards their work.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposeCancelsQueuedAndSuppressesBlockedCompletion()
    {
        using var started = new CountdownEvent(WorkerCount);
        using var release = new ManualResetEventSlim();
        using var finished = new CountdownEvent(WorkerCount);
        var queuedReads = 0;
        bool BlockingRead(string pathToRead)
        {
            ArgumentNullException.ThrowIfNull(pathToRead);
            _ = started.Signal();
            try
            {
                _ = release.Wait(Timeout);
                return true;
            }
            finally
            {
                _ = finished.Signal();
            }
        }

        var path = Path.GetTempPath();
        using var first = new GtkFolderRootProbe(path, BlockingRead);
        using var second = new GtkFolderRootProbe(path, BlockingRead);
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            using var queued = new GtkFolderRootProbe(path, candidate =>
            {
                ArgumentNullException.ThrowIfNull(candidate);
                _ = Interlocked.Increment(ref queuedReads);
                return true;
            });
            await Assert.That(first.TryTake(out _)).IsFalse();
            var dispose = Task.Run(() =>
            {
                first.Dispose();
                second.Dispose();
                queued.Dispose();
            });
            await dispose.WaitAsync(Timeout);
            release.Set();
            await Assert.That(finished.Wait(Timeout)).IsTrue();
            using var sentinel = new GtkFolderRootProbe(path, static _ => true);
            await Assert.That(SpinWait.SpinUntil(() => sentinel.TryTake(out _), Timeout)).IsTrue();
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

    /// <summary>Blocked root checks do not consume folder snapshot workers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BlockedRootsDoNotBlockSnapshots()
    {
        using var rootStarted = new CountdownEvent(WorkerCount);
        using var rootFinished = new CountdownEvent(WorkerCount);
        using var releaseRoots = new ManualResetEventSlim();
        var path = Path.GetTempPath();

        bool BlockingRoot(string candidate)
        {
            ArgumentNullException.ThrowIfNull(candidate);
            _ = rootStarted.Signal();
            try
            {
                _ = releaseRoots.Wait(Timeout);
                return true;
            }
            finally
            {
                _ = rootFinished.Signal();
            }
        }

        using var firstRoot = new GtkFolderRootProbe(path, BlockingRoot);
        using var secondRoot = new GtkFolderRootProbe(path, BlockingRoot);
        try
        {
            await Assert.That(rootStarted.Wait(Timeout)).IsTrue();
            using var snapshot = new GtkFolderSnapshotScheduler(
                static (string folder, bool showHidden, out string[] paths, out bool hasLinks) =>
                {
                    paths = [folder];
                    hasLinks = showHidden;
                    return true;
                },
                false);
            snapshot.Request(path);
            await Assert.That(SpinWait.SpinUntil(() => snapshot.TryDeliver(static (_, _) => { }), Timeout)).IsTrue();
        }
        finally
        {
            releaseRoots.Set();
            _ = rootFinished.Wait(Timeout);
        }
    }

    /// <summary>Blocked snapshots do not consume root discovery workers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BlockedSnapshotsDoNotBlockRoots()
    {
        using var started = new CountdownEvent(WorkerCount);
        using var finished = new CountdownEvent(WorkerCount);
        using var release = new ManualResetEventSlim();
        var path = Path.GetTempPath();
        bool BlockingSnapshot(string folder, bool showHidden, out string[] paths, out bool hasLinks)
        {
            ArgumentNullException.ThrowIfNull(folder);
            paths = [];
            hasLinks = showHidden;
            _ = started.Signal();
            try
            {
                _ = release.Wait(Timeout);
                return true;
            }
            finally
            {
                _ = finished.Signal();
            }
        }

        using var snapshots = new GtkFolderSnapshotScheduler(BlockingSnapshot, false);
        try
        {
            snapshots.Request(Path.Combine(path, "rpf-probe-isolation-first"));
            snapshots.Request(Path.Combine(path, "rpf-probe-isolation-second"));
            await Assert.That(started.Wait(Timeout)).IsTrue();
            using var root = new GtkFolderRootProbe(path, static _ => true);
            await Assert.That(SpinWait.SpinUntil(() => root.TryTake(out _), Timeout)).IsTrue();
        }
        finally
        {
            release.Set();
            _ = finished.Wait(Timeout);
        }
    }
}
