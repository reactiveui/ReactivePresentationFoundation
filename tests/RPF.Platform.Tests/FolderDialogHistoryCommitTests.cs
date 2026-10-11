// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.IO;
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks ordered detached persistence of accepted folder history.</summary>
[NotInParallel]
public sealed class FolderDialogHistoryCommitTests
{
    /// <summary>Bounds worker synchronization in these tests.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Allows an incorrectly unbounded worker to start before the bound assertion.</summary>
    private static readonly TimeSpan WorkerObservation = TimeSpan.FromMilliseconds(200);

    /// <summary>Writes retain queue order and an abandoned queued write never starts.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WritesAreOrderedAndQueuedWorkCanBeCancelled()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var first = Path.GetFullPath("first");
        var second = Path.GetFullPath("second");
        var skipped = Path.GetFullPath("skipped");
        var writes = new ConcurrentQueue<string>();
        bool Write(Guid client, string path)
        {
            _ = client;
            writes.Enqueue(path);
            if (path != first)
            {
                return true;
            }

            entered.Set();
            _ = release.Wait(Timeout);
            return true;
        }

        var store = new DialogClientStateStore(null, "history-commit-test", static _ => null, Write);
        var history = new FolderDialogHistory(store);
        var client = Guid.NewGuid();
        using var initial = new FolderDialogHistoryCommit(history.Remember, client, first);
        try
        {
            await Assert.That(entered.Wait(Timeout)).IsTrue();
            using var next = new FolderDialogHistoryCommit(history.Remember, client, second);
            using var cancelled = new FolderDialogHistoryCommit(history.Remember, client, skipped);
            cancelled.Dispose();
            release.Set();
            await Assert.That(SpinWait.SpinUntil(() => initial.TryTake() && next.TryTake(), Timeout)).IsTrue();
            await Assert.That(writes.ToArray().SequenceEqual([first, second], StringComparer.Ordinal)).IsTrue();
            await Assert.That(cancelled.TryTake()).IsFalse();
        }
        finally
        {
            release.Set();
        }
    }

    /// <summary>A stalled client does not prevent another client from committing.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OtherClientProgressesWhileSameClientWaits()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var first = Path.GetFullPath("first-blocked");
        var next = Path.GetFullPath("next-same-client");
        var other = Path.GetFullPath("other-client");
        var writes = new ConcurrentQueue<string>();
        bool Write(Guid client, string path)
        {
            _ = client;
            writes.Enqueue(path);
            if (path != first)
            {
                return true;
            }

            entered.Set();
            _ = release.Wait(Timeout);
            return true;
        }

        var history = new FolderDialogHistory(new DialogClientStateStore(null, "history-isolation-test", static _ => null, Write));
        var client = Guid.NewGuid();
        using var initial = new FolderDialogHistoryCommit(history.Remember, client, first);
        try
        {
            await Assert.That(entered.Wait(Timeout)).IsTrue();
            using var same = new FolderDialogHistoryCommit(history.Remember, client, next);
            using var independent = new FolderDialogHistoryCommit(history.Remember, Guid.NewGuid(), other);
            await Assert.That(SpinWait.SpinUntil(independent.TryTake, Timeout)).IsTrue();
            await Assert.That(same.TryTake()).IsFalse();
            await Assert.That(writes.ToArray().SequenceEqual([first, other], StringComparer.Ordinal)).IsTrue();
            release.Set();
            await Assert.That(SpinWait.SpinUntil(() => initial.TryTake() && same.TryTake(), Timeout)).IsTrue();
            await Assert.That(writes.ToArray().SequenceEqual([first, other, next], StringComparer.Ordinal)).IsTrue();
            await Assert.That(history.ChooseInitial(client, string.Empty, string.Empty, static path => string.IsNullOrEmpty(path) ? null : path)).IsEqualTo(next);
        }
        finally
        {
            release.Set();
        }
    }

    /// <summary>Disposing an in-flight failing write does not let the same client overtake it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisposedRunningFailureDoesNotReleaseClientEarly()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var nextStarted = new ManualResetEventSlim();
        var first = Path.GetFullPath("first-fails");
        var next = Path.GetFullPath("next-after-failure");
        var other = Path.GetFullPath("other-after-dispose");
        bool Write(Guid client, string path)
        {
            _ = client;
            if (path == next)
            {
                nextStarted.Set();
            }

            if (path != first)
            {
                return true;
            }

            entered.Set();
            _ = release.Wait(Timeout);
            throw new IOException("abandoned history write");
        }

        var history = new FolderDialogHistory(new DialogClientStateStore(null, "history-failure-test", static _ => null, Write));
        var client = Guid.NewGuid();
        using var initial = new FolderDialogHistoryCommit(history.Remember, client, first);
        try
        {
            await Assert.That(entered.Wait(Timeout)).IsTrue();
            initial.Dispose();
            using var same = new FolderDialogHistoryCommit(history.Remember, client, next);
            using var independent = new FolderDialogHistoryCommit(history.Remember, Guid.NewGuid(), other);
            await Assert.That(SpinWait.SpinUntil(independent.TryTake, Timeout)).IsTrue();
            await Assert.That(nextStarted.IsSet).IsFalse();
            release.Set();
            await Assert.That(SpinWait.SpinUntil(same.TryTake, Timeout)).IsTrue();
            await Assert.That(nextStarted.IsSet).IsTrue();
            await Assert.That(initial.TryTake()).IsFalse();
        }
        finally
        {
            release.Set();
        }
    }

    /// <summary>Two stalled clients consume the bounded workers until one completes.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TwoBlockedClientsBoundConcurrentWrites()
    {
        using var firstEntered = new ManualResetEventSlim();
        using var secondEntered = new ManualResetEventSlim();
        using var thirdEntered = new ManualResetEventSlim();
        using var firstRelease = new ManualResetEventSlim();
        using var secondRelease = new ManualResetEventSlim();
        var first = Path.GetFullPath("bounded-first");
        var second = Path.GetFullPath("bounded-second");
        var third = Path.GetFullPath("bounded-third");
        bool Write(Guid client, string path)
        {
            _ = client;
            if (path == first)
            {
                firstEntered.Set();
                return firstRelease.Wait(Timeout);
            }

            if (path == second)
            {
                secondEntered.Set();
                return secondRelease.Wait(Timeout);
            }

            thirdEntered.Set();
            return true;
        }

        var history = new FolderDialogHistory(new DialogClientStateStore(null, "history-bound-test", static _ => null, Write));
        using var firstCommit = new FolderDialogHistoryCommit(history.Remember, Guid.NewGuid(), first);
        using var secondCommit = new FolderDialogHistoryCommit(history.Remember, Guid.NewGuid(), second);
        try
        {
            await Assert.That(firstEntered.Wait(Timeout)).IsTrue();
            await Assert.That(secondEntered.Wait(Timeout)).IsTrue();
            using var thirdCommit = new FolderDialogHistoryCommit(history.Remember, Guid.NewGuid(), third);
            await Assert.That(thirdEntered.Wait(WorkerObservation)).IsFalse();
            firstRelease.Set();
            await Assert.That(thirdEntered.Wait(Timeout)).IsTrue();
            secondRelease.Set();
            await Assert.That(SpinWait.SpinUntil(() => firstCommit.TryTake() && secondCommit.TryTake() && thirdCommit.TryTake(), Timeout)).IsTrue();
        }
        finally
        {
            firstRelease.Set();
            secondRelease.Set();
        }
    }

    /// <summary>Persistence errors are delivered on the owner rather than escaping the worker.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WorkerFailureIsDeliveredToOwner()
    {
        var expected = new IOException("history write failed");
        var store = new DialogClientStateStore(null, "history-commit-test", static _ => null, (_, _) => throw expected);
        using var commit = new FolderDialogHistoryCommit(new FolderDialogHistory(store).Remember, Guid.NewGuid(), Path.GetFullPath("folder"));
        Exception? observed = null;
        var finished = SpinWait.SpinUntil(
            () =>
            {
                try
                {
                    return commit.TryTake();
                }
                catch (IOException exception)
                {
                    observed = exception;
                    return true;
                }
            },
            Timeout);
        await Assert.That(finished).IsTrue();
        await Assert.That(observed).IsSameReferenceAs(expected);
    }
}
