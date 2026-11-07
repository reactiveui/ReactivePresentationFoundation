// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks in-memory recovery after persisted folder history changes.</summary>
public sealed class FolderDialogHistoryCacheTests
{
    /// <summary>The second controlled storage read.</summary>
    private const int SecondRead = 2;

    /// <summary>The local test location.</summary>
    private const string LocalName = "local";

    /// <summary>The stale test location.</summary>
    private const string StaleName = "stale";

    /// <summary>The newer test location.</summary>
    private const string LatestName = "latest";

    /// <summary>The original test location.</summary>
    private const string OriginalName = "original";

    /// <summary>The maximum wait for a controlled storage read.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>A later storage outage retains the newest externally observed value.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ReadOutageRetainsNewestObservedDirectory()
    {
        var client = Guid.NewGuid();
        var local = Path.GetFullPath(LocalName);
        var external = Path.GetFullPath("external");
        string? disk = external;
        var history = new FolderDialogHistory(new DialogClientStateStore(null, null, _ => disk, static (_, _) => true));
        history.Remember(client, local);

        await Assert.That(Choose(history, client)).IsEqualTo(external);
        disk = null;
        await Assert.That(Choose(history, client)).IsEqualTo(external);
    }

    /// <summary>A failed write remains authoritative while the store reconciles its original disk value.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FailedWriteRetainsRecoveryFallback()
    {
        var client = Guid.NewGuid();
        var local = Path.GetFullPath(LocalName);
        string? disk = Path.GetFullPath("previous");
        var history = new FolderDialogHistory(new DialogClientStateStore(null, null, _ => disk, static (_, _) => false));
        history.Remember(client, local);

        await Assert.That(Choose(history, client)).IsEqualTo(local);
        disk = null;
        await Assert.That(Choose(history, client)).IsEqualTo(local);
    }

    /// <summary>An abandoned read cannot replace the fallback cache.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CancelledReadDoesNotUpdateCache()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var cancellation = new CancellationTokenSource();
        var client = Guid.NewGuid();
        var local = Path.GetFullPath(LocalName);
        var external = Path.GetFullPath("external");
        var block = true;
        var history = new FolderDialogHistory(new DialogClientStateStore(null, null, Read, static (_, _) => true));
        history.Remember(client, local);
        var pending = Task.Run(() => history.ChooseInitial(client, string.Empty, string.Empty, Resolve, () => cancellation.IsCancellationRequested));
        try
        {
            await Assert.That(entered.Wait(Timeout)).IsTrue();
            await cancellation.CancelAsync();
            release.Set();
            await Assert.That(await pending.WaitAsync(Timeout)).IsNull();
            block = false;
            await Assert.That(Choose(history, client)).IsEqualTo(local);
        }
        finally
        {
            release.Set();
            _ = await pending.WaitAsync(Timeout);
        }

        string? Read(Guid key)
        {
            _ = key;
            if (!block)
            {
                return null;
            }

            entered.Set();
            _ = release.Wait(Timeout);
            return external;
        }

        static string? Resolve(string? path) => string.IsNullOrEmpty(path) ? null : path;
    }

    /// <summary>A cancelled stale read cannot displace a local write completed while it was blocked.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CancelledReadOverlappingWriteKeepsLocalFallback()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var cancellation = new CancellationTokenSource();
        var client = Guid.NewGuid();
        var latest = Path.GetFullPath(LatestName);
        var stale = Path.GetFullPath(StaleName);
        var block = true;
        var history = new FolderDialogHistory(new DialogClientStateStore(null, null, Read, static (_, _) => true));
        var pending = Task.Run(() => history.ChooseInitial(client, string.Empty, string.Empty, Resolve, () => cancellation.IsCancellationRequested));
        try
        {
            await Assert.That(entered.Wait(Timeout)).IsTrue();
            history.Remember(client, latest);
            await cancellation.CancelAsync();
            release.Set();
            await Assert.That(await pending.WaitAsync(Timeout)).IsNull();
            block = false;
            await Assert.That(Choose(history, client)).IsEqualTo(latest);
        }
        finally
        {
            release.Set();
            _ = await pending.WaitAsync(Timeout);
        }

        string? Read(Guid key)
        {
            _ = key;
            if (!block)
            {
                return null;
            }

            entered.Set();
            _ = release.Wait(Timeout);
            return stale;
        }

        static string? Resolve(string? path) => string.IsNullOrEmpty(path) ? null : path;
    }

    /// <summary>A completed stale read cannot replace a newer local selection in the fallback cache.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DelayedReadDoesNotReplaceNewerLocalSelection()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var client = Guid.NewGuid();
        var original = Path.GetFullPath(OriginalName);
        var stale = Path.GetFullPath(StaleName);
        var latest = Path.GetFullPath(LatestName);
        var block = true;
        var history = new FolderDialogHistory(new DialogClientStateStore(null, null, Read, static (_, _) => true));
        history.Remember(client, original);
        var pending = Task.Run(() => Choose(history, client));
        try
        {
            await Assert.That(entered.Wait(Timeout)).IsTrue();
            history.Remember(client, latest);
            release.Set();
            _ = await pending.WaitAsync(Timeout);
            block = false;
            await Assert.That(Choose(history, client)).IsEqualTo(latest);
        }
        finally
        {
            release.Set();
            _ = await pending.WaitAsync(Timeout);
        }

        string? Read(Guid key)
        {
            _ = key;
            if (!block)
            {
                return null;
            }

            entered.Set();
            _ = release.Wait(Timeout);
            return stale;
        }
    }

    /// <summary>A read while a local write is blocked cannot cache the previous disk value.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ReadDuringWriteDoesNotReplaceLocalSelection()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var client = Guid.NewGuid();
        var latest = Path.GetFullPath(LatestName);
        string? disk = Path.GetFullPath(StaleName);
        var history = new FolderDialogHistory(new DialogClientStateStore(null, null, _ => disk, Write));
        var pending = Task.Run(() => history.Remember(client, latest));
        try
        {
            await Assert.That(entered.Wait(Timeout)).IsTrue();
            _ = Choose(history, client);
            release.Set();
            await pending.WaitAsync(Timeout);
            disk = null;
            await Assert.That(Choose(history, client)).IsEqualTo(latest);
        }
        finally
        {
            release.Set();
            await pending.WaitAsync(Timeout);
        }

        bool Write(Guid key, string directory)
        {
            _ = key;
            _ = directory;
            entered.Set();
            _ = release.Wait(Timeout);
            return true;
        }
    }

    /// <summary>Overlapping reads preserve the established fallback when the later read completes first.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OverlappingReadsKeepFallbackWhenLaterCompletesFirst()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var client = Guid.NewGuid();
        var original = Path.GetFullPath(OriginalName);
        var stale = Path.GetFullPath(StaleName);
        var latest = Path.GetFullPath(LatestName);
        var calls = 0;
        var history = new FolderDialogHistory(new DialogClientStateStore(null, null, Read, static (_, _) => true));
        history.Remember(client, original);
        var pending = Task.Run(() => Choose(history, client));
        try
        {
            await Assert.That(entered.Wait(Timeout)).IsTrue();
            await Assert.That(Choose(history, client)).IsEqualTo(latest);
            release.Set();
            _ = await pending.WaitAsync(Timeout);
            await Assert.That(Choose(history, client)).IsEqualTo(original);
        }
        finally
        {
            release.Set();
            _ = await pending.WaitAsync(Timeout);
        }

        string? Read(Guid key)
        {
            _ = key;
            var call = Interlocked.Increment(ref calls);
            if (call == 1)
            {
                entered.Set();
                _ = release.Wait(Timeout);
                return stale;
            }

            return call == SecondRead ? latest : null;
        }
    }

    /// <summary>Overlapping reads preserve the established fallback when the earlier read completes first.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OverlappingReadsKeepFallbackWhenEarlierCompletesFirst()
    {
        using var firstEntered = new ManualResetEventSlim();
        using var secondEntered = new ManualResetEventSlim();
        using var releaseFirst = new ManualResetEventSlim();
        using var releaseSecond = new ManualResetEventSlim();
        var client = Guid.NewGuid();
        var first = Path.GetFullPath("first");
        var second = Path.GetFullPath("second");
        var original = Path.GetFullPath(OriginalName);
        var calls = 0;
        var history = new FolderDialogHistory(new DialogClientStateStore(null, null, Read, static (_, _) => true));
        history.Remember(client, original);
        var earlier = Task.Run(() => Choose(history, client));
        Task<string?>? later = null;
        try
        {
            await Assert.That(firstEntered.Wait(Timeout)).IsTrue();
            later = Task.Run(() => Choose(history, client));
            await Assert.That(secondEntered.Wait(Timeout)).IsTrue();
            releaseFirst.Set();
            await Assert.That(await earlier.WaitAsync(Timeout)).IsEqualTo(first);
            releaseSecond.Set();
            await Assert.That(await later.WaitAsync(Timeout)).IsEqualTo(second);
            await Assert.That(Choose(history, client)).IsEqualTo(original);
        }
        finally
        {
            releaseFirst.Set();
            releaseSecond.Set();
            _ = await earlier.WaitAsync(Timeout);
            if (later is not null)
            {
                _ = await later.WaitAsync(Timeout);
            }
        }

        string? Read(Guid key)
        {
            _ = key;
            var call = Interlocked.Increment(ref calls);
            if (call == 1)
            {
                firstEntered.Set();
                _ = releaseFirst.Wait(Timeout);
                return first;
            }

            if (call != SecondRead)
            {
                return null;
            }

            secondEntered.Set();
            _ = releaseSecond.Wait(Timeout);
            return second;
        }
    }

    /// <summary>Reads history without requiring the test paths to exist.</summary>
    /// <param name="history">The history under test.</param>
    /// <param name="client">The client identifier.</param>
    /// <returns>The selected cached or persisted value.</returns>
    private static string? Choose(FolderDialogHistory history, Guid client) =>
        history.ChooseInitial(client, string.Empty, string.Empty, static path => string.IsNullOrEmpty(path) ? null : path);
}
