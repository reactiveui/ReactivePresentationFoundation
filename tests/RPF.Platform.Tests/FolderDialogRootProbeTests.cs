// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;

namespace RPF.Platform.Tests;

/// <summary>Checks background root probing and disposal without a native window.</summary>
[NotInParallel]
public sealed class FolderDialogRootProbeTests
{
    /// <summary>The maximum time allowed for an asynchronous test operation.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>The maximum allowed disposal time while a reader is blocked.</summary>
    private static readonly TimeSpan DisposalLimit = TimeSpan.FromSeconds(5);

    /// <summary>Existing directories are distinguished from files and missing paths.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChecksExistingAndMissingRoots()
    {
        var root = Directory.CreateTempSubdirectory("rpf-root-probe-");
        try
        {
            var file = Path.Combine(root.FullName, "file");
            await File.WriteAllTextAsync(file, string.Empty);
            using var present = new FolderDialogRootProbe(root.FullName);
            using var missing = new FolderDialogRootProbe(Path.Combine(root.FullName, "missing"));
            using var nonDirectory = new FolderDialogRootProbe(file);
            var presentReady = WaitForResult(present, out var presentResult);
            var missingReady = WaitForResult(missing, out var missingResult);
            var fileReady = WaitForResult(nonDirectory, out var fileResult);
            await Assert.That(presentReady).IsTrue();
            await Assert.That(presentResult).IsTrue();
            await Assert.That(missingReady).IsTrue();
            await Assert.That(missingResult).IsFalse();
            await Assert.That(fileReady).IsTrue();
            await Assert.That(fileResult).IsFalse();
            await Assert.That(present.TryTake(out _)).IsFalse();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>A running check does not block its owner and is discarded after disposal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposeDoesNotWaitForBlockedCheckOrDeliverItsResult()
    {
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        using var probe = new FolderDialogRootProbe("root", _ =>
        {
            started.Set();
            try
            {
                return release.Wait(Timeout);
            }
            finally
            {
                finished.Set();
            }
        });

        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            await Assert.That(probe.TryTake(out _)).IsFalse();
            var start = Stopwatch.GetTimestamp();
            probe.Dispose();
            var elapsed = Stopwatch.GetElapsedTime(start);
            release.Set();
            await Assert.That(elapsed < DisposalLimit).IsTrue();
            await Assert.That(finished.Wait(Timeout)).IsTrue();
            await Assert.That(probe.TryTake(out _)).IsFalse();
        }
        finally
        {
            release.Set();
            _ = finished.Wait(Timeout);
        }
    }

    /// <summary>A queued check is removed before either occupied worker becomes available.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposalCancelsAQueuedCheck()
    {
        const int WorkerCount = 2;
        const int ObservationMilliseconds = 100;
        using var started = new CountdownEvent(WorkerCount);
        using var release = new ManualResetEventSlim();
        using var finished = new CountdownEvent(WorkerCount);
        using var queuedCalled = new ManualResetEventSlim();
        bool Block(string path)
        {
            ArgumentException.ThrowIfNullOrEmpty(path);
            _ = started.Signal();
            try
            {
                return release.Wait(Timeout);
            }
            finally
            {
                _ = finished.Signal();
            }
        }

        using var first = new FolderDialogRootProbe("first", Block);
        using var second = new FolderDialogRootProbe("second", Block);
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            using var queued = new FolderDialogRootProbe("queued", _ =>
            {
                queuedCalled.Set();
                return true;
            });
            queued.Dispose();
            release.Set();
            await Assert.That(finished.Wait(Timeout)).IsTrue();
            await Assert.That(queuedCalled.Wait(TimeSpan.FromMilliseconds(ObservationMilliseconds))).IsFalse();
            await Assert.That(queued.TryTake(out _)).IsFalse();
        }
        finally
        {
            release.Set();
            _ = finished.Wait(Timeout);
        }
    }

    /// <summary>Unexpected worker errors are delivered on the polling thread.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WorkerFailureIsRethrownWhenPolled()
    {
        var expected = new InvalidOperationException("root probe failed");
        using var probe = new FolderDialogRootProbe("root", _ => throw expected);
        Exception? observed = null;
        try
        {
            _ = WaitForResult(probe, out _);
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        await Assert.That(observed).IsSameReferenceAs(expected);
    }

    /// <summary>Polls without moving delivery off the test's owning thread.</summary>
    /// <param name="probe">The probe.</param>
    /// <param name="result">Whether the root exists.</param>
    /// <returns>Whether a result arrived before the deadline.</returns>
    private static bool WaitForResult(FolderDialogRootProbe probe, out bool result)
    {
        var found = false;
        var ready = SpinWait.SpinUntil(() => probe.TryTake(out found), Timeout);
        result = found;
        return ready;
    }
}
