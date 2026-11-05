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
        using var initial = new FolderDialogHistoryCommit(history, client, first);
        try
        {
            await Assert.That(entered.Wait(Timeout)).IsTrue();
            using var next = new FolderDialogHistoryCommit(history, client, second);
            using var cancelled = new FolderDialogHistoryCommit(history, client, skipped);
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

    /// <summary>Persistence errors are delivered on the owner rather than escaping the worker.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WorkerFailureIsDeliveredToOwner()
    {
        var expected = new IOException("history write failed");
        var store = new DialogClientStateStore(null, "history-commit-test", static _ => null, (_, _) => throw expected);
        using var commit = new FolderDialogHistoryCommit(new(store), Guid.NewGuid(), Path.GetFullPath("folder"));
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
