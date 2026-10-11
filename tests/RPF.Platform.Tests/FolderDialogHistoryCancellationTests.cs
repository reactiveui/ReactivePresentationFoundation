// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks recovery state when folder startup abandons a history read.</summary>
[NotInParallel]
public sealed class FolderDialogHistoryCancellationTests
{
    /// <summary>The maximum wait for a blocked history read.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>An already-cancelled request never enters the storage reader.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AlreadyCancelledReadSkipsStorage()
    {
        var reads = 0;
        var store = new DialogClientStateStore(
            null,
            null,
            _ =>
            {
                reads++;
                return null;
            },
            static (_, _) => false);
        await Assert.That(store.Read(Guid.NewGuid(), static () => true)).IsNull();
        await Assert.That(reads).IsEqualTo(0);
    }

    /// <summary>A cancelled history read cannot establish or clear a failed-write recovery baseline.</summary>
    /// <param name="establishBaseline">Whether the baseline was established before the cancelled read.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CancelledStartupDoesNotReconcileHistory(bool establishBaseline)
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var cancellation = new CancellationTokenSource();
        var client = Guid.NewGuid();
        var fallback = Path.GetFullPath("fallback");
        var first = Path.GetFullPath("first");
        var second = Path.GetFullPath("second");
        var latest = Path.GetFullPath("latest");
        var disk = first;
        var block = false;
        var store = new DialogClientStateStore(null, null, Read, static (_, _) => false);
        store.Write(client, fallback);
        if (establishBaseline)
        {
            await Assert.That(store.Read(client)).IsEqualTo(fallback);
            disk = second;
        }

        block = true;
        var history = new FolderDialogHistory(store);
        var pending = Task.Run(() => history.ChooseInitial(client, string.Empty, string.Empty, Resolve, () => cancellation.IsCancellationRequested));
        try
        {
            await Assert.That(entered.Wait(Timeout)).IsTrue();
            await cancellation.CancelAsync();
            release.Set();
            await Assert.That(await pending.WaitAsync(Timeout)).IsNull();
            block = false;
            disk = establishBaseline ? first : second;
            await Assert.That(store.Read(client)).IsEqualTo(fallback);
            disk = latest;
            await Assert.That(store.Read(client)).IsEqualTo(latest);
        }
        finally
        {
            release.Set();
            _ = await pending.WaitAsync(Timeout);
        }

        string? Read(Guid key)
        {
            _ = key;
            var captured = disk;
            if (block)
            {
                entered.Set();
                _ = release.Wait(Timeout);
            }

            return captured;
        }

        static string? Resolve(string? path) => string.IsNullOrEmpty(path) ? null : path;
    }
}
