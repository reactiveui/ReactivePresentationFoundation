// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks history cancellation through the Cocoa startup operation.</summary>
[NotInParallel]
public sealed class FolderDialogPreflightHistoryCancellationTests
{
    /// <summary>The maximum wait for background work.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Abandoning preflight during a history read leaves recovery state untouched.</summary>
    /// <param name="ownerClosed">Whether the owner closes instead of the preflight being disposed.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AbandonedPreflightDoesNotReconcileItsHistorySample(bool ownerClosed)
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var cancellation = new CancellationTokenSource();
        var client = Guid.NewGuid();
        var fallback = Path.GetFullPath("preflight-fallback");
        var first = Path.GetFullPath("preflight-first");
        var second = Path.GetFullPath("preflight-second");
        var disk = first;
        var block = true;
        var store = new DialogClientStateStore(null, null, Read, static (_, _) => false);
        store.Write(client, fallback);
        var snapshot = FolderDialogPreflightSnapshot.Capture(client, string.Empty, string.Empty, null);
        using var preflight = new FolderDialogPreflight(snapshot, new FolderDialogHistory(store), ownerClosed: cancellation.Token);
        try
        {
            await Assert.That(entered.Wait(Timeout)).IsTrue();
            if (ownerClosed)
            {
                await cancellation.CancelAsync();
            }
            else
            {
                preflight.Dispose();
            }

            release.Set();
            await Assert.That(SpinWait.SpinUntil(() => IsIdle(store), Timeout)).IsTrue();
            await Assert.That(preflight.TryTake(out _)).IsFalse();
            block = false;
            disk = second;
            await Assert.That(store.Read(client)).IsEqualTo(fallback);
        }
        finally
        {
            preflight.Dispose();
            release.Set();
            _ = SpinWait.SpinUntil(() => IsIdle(store), Timeout);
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
    }

    /// <summary>Waits until the store has released its in-flight operation bookkeeping.</summary>
    /// <param name="store">The isolated test store.</param>
    /// <returns>Whether no operation remains active.</returns>
    private static bool IsIdle(DialogClientStateStore store)
    {
        var gate = (Lock)typeof(DialogClientStateStore).GetField("_gate", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(store)!;
        var operations = (IDictionary)typeof(DialogClientStateStore).GetField("_activeOperations", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(store)!;
        lock (gate)
        {
            return operations.Count == 0;
        }
    }
}
