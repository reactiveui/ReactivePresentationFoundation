// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks bounded asynchronous file startup and cancellation between operations.</summary>
public sealed partial class GtkFileInitialSelectionProbeTests
{
    /// <summary>The directory resolver marker.</summary>
    private const string DirectoryCall = "directory";

    /// <summary>Cancellation during each blocking stage prevents all later readers and result delivery.</summary>
    /// <param name="stage">The initial, history or file-name stage to block.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task DisposalStopsSubsequentPreparationOperations(int stage)
    {
        using var occupied = new StartupLaneBlocker();
        await occupied.Started.WaitAsync(Timeout);
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var calls = new List<string>();
        var root = Path.GetTempPath();
        using var probe = GtkFileInitialSelectionProbe.CreateWithCancellation(
            root,
            "fallback",
            Guid.NewGuid(),
            root,
            "name",
            new()
            {
                ResolveDirectory = candidate =>
                {
                    calls.Add(DirectoryCall);
                    return stage == 0 ? BlockRead(started, release) : null;
                },
                ReadRemembered = (_, cancelled) =>
                {
                    calls.Add(HistoryCall);
                    return stage == 1 ? BlockRead(started, release) : null;
                },
                ResolveEntry = (_, _, cancelled) =>
                {
                    calls.Add("name");
                    return BlockRead(started, release);
                },
            });
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            await Assert.That(probe.TryTake(out _, out _)).IsFalse();
            probe.Dispose();
            var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _ = GtkFolderInitialDirectoryExecutor.Enqueue(() => completed.SetResult());
            release.Set();
            await completed.Task.WaitAsync(Timeout);
            string[] expected = stage switch
            {
                0 => [DirectoryCall],
                1 => [DirectoryCall, HistoryCall],
                _ => [DirectoryCall, HistoryCall, DirectoryCall, "name"],
            };
            await Assert.That(calls.SequenceEqual(expected)).IsTrue();
            await Assert.That(probe.TryTake(out _, out _)).IsFalse();
        }
        finally
        {
            release.Set();
        }
    }

    /// <summary>Cancelled queued work never runs and empty selection remains immediately available.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QueuedCancellationSharesTheBoundedFolderStartupExecutor()
    {
        using var first = new StartupLaneBlocker();
        using var second = new StartupLaneBlocker();
        await Task.WhenAll(first.Started, second.Started).WaitAsync(Timeout);
        var calls = 0;
        var root = Path.GetTempPath();
        using var queued = new GtkFileInitialSelectionProbe(
            root,
            root,
            Guid.NewGuid(),
            root,
            "name",
            new()
            {
                ResolveDirectory = candidate =>
                {
                    _ = Interlocked.Increment(ref calls);
                    return candidate;
                },
            });
        await Assert.That(queued.TryTake(out _, out _)).IsFalse();
        using var empty = new GtkFileInitialSelectionProbe(string.Empty, string.Empty, null, string.Empty, string.Empty);
        await Assert.That(empty.TryTake(out _, out _)).IsTrue();
        queued.Dispose();
        first.Dispose();
        var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _ = GtkFolderInitialDirectoryExecutor.Enqueue(() => completed.SetResult());
        await completed.Task.WaitAsync(Timeout);
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(queued.TryTake(out _, out _)).IsFalse();
    }

    /// <summary>Every injected operation runs on a background thread outside the shared thread pool.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InjectedReadersRunOnDedicatedBackgroundWorker()
    {
        const int ExpectedReads = 5;
        var owner = Environment.CurrentManagedThreadId;
        var threads = new List<int>();
        var background = true;
        var threadPool = false;
        void Observe()
        {
            threads.Add(Environment.CurrentManagedThreadId);
            background &= Thread.CurrentThread.IsBackground;
            threadPool |= Thread.CurrentThread.IsThreadPoolThread;
        }

        var root = Path.GetTempPath();
        using var probe = new GtkFileInitialSelectionProbe(
            string.Empty,
            string.Empty,
            Guid.NewGuid(),
            root,
            "name",
            new()
            {
                ResolveDirectory = candidate =>
                {
                    Observe();
                    return candidate;
                },
                ReadRemembered = (_, _) =>
                {
                    Observe();
                    return root;
                },
                ResolveEntry = (_, _, _) =>
                {
                    Observe();
                    return "resolved-name";
                },
                DirectoryExists = _ =>
                {
                    Observe();
                    return true;
                },
            });

        await Assert.That((await TakeAsync(probe)).Path).IsEqualTo("resolved-name");
        await Assert.That(threads.Count).IsEqualTo(ExpectedReads);
        foreach (var thread in threads)
        {
            await Assert.That(thread).IsNotEqualTo(owner);
            await Assert.That(thread).IsEqualTo(threads[0]);
        }

        await Assert.That(background).IsTrue();
        await Assert.That(threadPool).IsFalse();
    }

    /// <summary>Holds a read until cancellation has been requested.</summary>
    /// <param name="started">The signal that the reader has started.</param>
    /// <param name="release">The signal allowing the reader to return.</param>
    /// <returns>No usable path.</returns>
    private static string? BlockRead(ManualResetEventSlim started, ManualResetEventSlim release)
    {
        started.Set();
        _ = release.Wait(Timeout);
        return null;
    }
}
