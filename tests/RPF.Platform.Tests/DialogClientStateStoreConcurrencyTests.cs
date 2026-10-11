// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks reconciliation when storage reads overlap newer cache operations.</summary>
public sealed class DialogClientStateStoreConcurrencyTests
{
    /// <summary>Generic failed-write fallback name.</summary>
    private const string Fallback = "fallback";

    /// <summary>First client's fallback name.</summary>
    private const string FirstFallback = "first-fallback";

    /// <summary>Replacement fallback name.</summary>
    private const string NewFallback = "new-fallback";

    /// <summary>Baseline name observed after a failed write.</summary>
    private const string NewBaseline = "new-baseline";

    /// <summary>First client's externally written name.</summary>
    private const string FirstExternal = "first-external";

    /// <summary>Length of each distinct atomic-write value.</summary>
    private const int ValueLength = 512;

    /// <summary>Number of writes by each concurrent store.</summary>
    private const int IterationCount = 20;

    /// <summary>Time allowed for an incorrectly overlapping writer to enter.</summary>
    private const int OverlapProbeMilliseconds = 250;

    /// <summary>Independent native history fixtures can still construct the store with two null arguments.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TwoNullArgumentsSelectTheExistingConstructor()
    {
        var store = Activator.CreateInstance(typeof(DialogClientStateStore), BindingFlags.Instance | BindingFlags.NonPublic, null, [null, null], null);
        await Assert.That(store).IsNotNull();
    }

    /// <summary>Concurrent store instances publish complete values and observe a subsequent ordered write.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConcurrentInstancesPublishCompleteValues()
    {
        var root = Directory.CreateTempSubdirectory("rpf-concurrent-state-").FullName;
        try
        {
            var first = new DialogClientStateStore(root, "concurrent-application");
            var second = new DialogClientStateStore(root, "concurrent-application");
            var client = Guid.NewGuid();
            var firstValue = Value(new('a', ValueLength));
            var secondValue = Value(new('b', ValueLength));
            first.Write(client, firstValue);
            var observed = new ConcurrentBag<string?>();
            await Task.WhenAll(
                Task.Run(() => Exercise(first, firstValue)),
                Task.Run(() => Exercise(second, secondValue))).WaitAsync(ControlledStorage.Timeout);
            foreach (var value in observed)
            {
                await Assert.That(value == firstValue || value == secondValue).IsTrue();
            }

            var finalValue = Value("final");
            first.Write(client, finalValue);
            await Assert.That(second.Read(client)).IsEqualTo(finalValue);

            void Exercise(DialogClientStateStore store, string value)
            {
                for (var index = 0; index < IterationCount; index++)
                {
                    store.Write(client, value);
                    observed.Add(store.Read(client));
                }
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>A stalled read must not delay a valid write or revive its cleared fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BlockedReadDoesNotBlockSuccessfulWrite()
    {
        using var storage = new ControlledStorage();
        var client = Guid.NewGuid();
        storage.Store.Write(client, Value(Fallback));
        storage.Disk[client] = Value("old");
        var delayedValue = await storage.WithBlockedRead(client, async () =>
        {
            storage.WritesSucceed = true;
            await Task.Run(() => storage.Store.Write(client, Value("written"))).WaitAsync(ControlledStorage.Timeout);
        });

        await Assert.That(delayedValue).IsEqualTo(Value(Fallback));
        _ = storage.Disk.TryRemove(client, out _);
        await Assert.That(storage.Store.Read(client)).IsNull();
    }

    /// <summary>A stalled write for one client must not hold up another client's write or read.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BlockedWriteDoesNotBlockAnotherClient()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var disk = new ConcurrentDictionary<Guid, string>();
        bool Write(Guid client, string value)
        {
            if (client == first)
            {
                entered.Set();
                _ = release.Wait(ControlledStorage.Timeout);
            }

            disk[client] = value;
            return true;
        }

        var store = new DialogClientStateStore(null, null, client => disk.GetValueOrDefault(client), Write);
        var blocked = Task.Run(() => store.Write(first, Value(nameof(first))));
        try
        {
            await Assert.That(entered.Wait(ControlledStorage.Timeout)).IsTrue();
            await Task.Run(() => store.Write(second, Value(nameof(second)))).WaitAsync(ControlledStorage.Timeout);
            await Assert.That(store.Read(second)).IsEqualTo(Value(nameof(second)));
        }
        finally
        {
            release.Set();
            await blocked.WaitAsync(ControlledStorage.Timeout);
        }
    }

    /// <summary>A read sampled during a write cannot establish its failed-write recovery baseline.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadDuringFailedWriteCannotEstablishItsBaseline()
    {
        using var writing = new ManualResetEventSlim();
        using var finishWrite = new ManualResetEventSlim();
        using var reading = new ManualResetEventSlim();
        using var finishRead = new ManualResetEventSlim();
        var client = Guid.NewGuid();
        var disk = Value("old");
        string? Read(Guid ignored)
        {
            _ = ignored;
            var sample = disk;
            reading.Set();
            _ = finishRead.Wait(ControlledStorage.Timeout);
            return sample;
        }

        bool Write(Guid ignored, string directory)
        {
            _ = ignored;
            _ = directory;
            writing.Set();
            _ = finishWrite.Wait(ControlledStorage.Timeout);
            return false;
        }

        var store = new DialogClientStateStore(null, null, Read, Write);
        var write = Task.Run(() => store.Write(client, Value(Fallback)));
        Task<string?>? read = null;
        try
        {
            await Assert.That(writing.Wait(ControlledStorage.Timeout)).IsTrue();
            read = Task.Run(() => store.Read(client));
            await Assert.That(reading.Wait(ControlledStorage.Timeout)).IsTrue();
            finishWrite.Set();
            await write.WaitAsync(ControlledStorage.Timeout);
            finishRead.Set();
            await Assert.That(await read.WaitAsync(ControlledStorage.Timeout)).IsEqualTo(Value(Fallback));
            disk = Value(NewBaseline);
            await Assert.That(store.Read(client)).IsEqualTo(Value(Fallback));
            disk = Value(FirstExternal);
            await Assert.That(store.Read(client)).IsEqualTo(Value(FirstExternal));
        }
        finally
        {
            finishWrite.Set();
            finishRead.Set();
            await write.WaitAsync(ControlledStorage.Timeout);
            if (read is not null)
            {
                _ = await read.WaitAsync(ControlledStorage.Timeout);
            }
        }
    }

    /// <summary>Queued writes for one client do not overlap and the last completed write is retained.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WritesForOneClientAreSerialized()
    {
        using var firstEntered = new ManualResetEventSlim();
        using var secondStarted = new ManualResetEventSlim();
        using var secondEntered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var client = Guid.NewGuid();
        var disk = string.Empty;
        bool Write(Guid ignored, string directory)
        {
            _ = ignored;
            if (directory == Value(FirstFallback))
            {
                firstEntered.Set();
                _ = release.Wait(ControlledStorage.Timeout);
            }
            else
            {
                secondEntered.Set();
            }

            disk = directory;
            return true;
        }

        var store = new DialogClientStateStore(null, null, _ => disk, Write);
        var first = Task.Run(() => store.Write(client, Value(FirstFallback)));
        Task? second = null;
        try
        {
            await Assert.That(firstEntered.Wait(ControlledStorage.Timeout)).IsTrue();
            second = Task.Run(() =>
            {
                secondStarted.Set();
                store.Write(client, Value(NewFallback));
            });
            await Assert.That(secondStarted.Wait(ControlledStorage.Timeout)).IsTrue();
            await Assert.That(secondEntered.Wait(TimeSpan.FromMilliseconds(OverlapProbeMilliseconds))).IsFalse();
        }
        finally
        {
            release.Set();
            await first.WaitAsync(ControlledStorage.Timeout);
            if (second is not null)
            {
                await second.WaitAsync(ControlledStorage.Timeout);
            }
        }

        await Assert.That(secondEntered.IsSet).IsTrue();
        await Assert.That(store.Read(client)).IsEqualTo(Value(NewFallback));
    }

    /// <summary>A writer exception releases the client gate and invalidates an overlapping sample.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingWriteReleasesGateAndInvalidatesRead()
    {
        using var reading = new ManualResetEventSlim();
        using var releaseRead = new ManualResetEventSlim();
        var client = Guid.NewGuid();
        var disk = Value(FirstExternal);
        var writes = 0;
        string? Read(Guid ignored)
        {
            _ = ignored;
            var sample = disk;
            reading.Set();
            _ = releaseRead.Wait(ControlledStorage.Timeout);
            return sample;
        }

        bool Write(Guid ignored, string directory)
        {
            _ = ignored;
            if (Interlocked.Increment(ref writes) == 1)
            {
                throw new IOException("controlled write failure");
            }

            disk = directory;
            return false;
        }

        var store = new DialogClientStateStore(null, null, Read, Write);
        var read = Task.Run(() => store.Read(client));
        try
        {
            await Assert.That(reading.Wait(ControlledStorage.Timeout)).IsTrue();
            await Assert.That(() => store.Write(client, Value(FirstFallback))).Throws<IOException>();
            await Task.Run(() => store.Write(client, Value(NewFallback))).WaitAsync(ControlledStorage.Timeout);
        }
        finally
        {
            releaseRead.Set();
        }

        await Assert.That(await read.WaitAsync(ControlledStorage.Timeout)).IsEqualTo(Value(NewFallback));
    }

    /// <summary>A read can finish while a same-client write is blocked, before its fallback is published.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadCanFinishBeforeFailedWrite()
    {
        using var writing = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var client = Guid.NewGuid();
        bool Write(Guid ignored, string directory)
        {
            _ = ignored;
            _ = directory;
            writing.Set();
            _ = release.Wait(ControlledStorage.Timeout);
            return false;
        }

        var store = new DialogClientStateStore(null, null, static _ => Value(FirstExternal), Write);
        var write = Task.Run(() => store.Write(client, Value(NewFallback)));
        try
        {
            await Assert.That(writing.Wait(ControlledStorage.Timeout)).IsTrue();
            var read = Task.Run(() => store.Read(client));
            await Assert.That(await read.WaitAsync(ControlledStorage.Timeout)).IsEqualTo(Value(FirstExternal));
        }
        finally
        {
            release.Set();
            await write.WaitAsync(ControlledStorage.Timeout);
        }

        await Assert.That(store.Read(client)).IsEqualTo(Value(NewFallback));
    }

    /// <summary>A delayed read cannot establish or remove the baseline of a newer failed write.</summary>
    /// <param name="establishBaseline">Whether the earlier fallback already has a baseline.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DelayedReadCannotReconcileNewerFailedWrite(bool establishBaseline)
    {
        using var storage = new ControlledStorage();
        var client = Guid.NewGuid();
        storage.Store.Write(client, Value(FirstFallback));
        storage.Disk[client] = Value("original-baseline");
        if (establishBaseline)
        {
            await Assert.That(storage.Store.Read(client)).IsEqualTo(Value(FirstFallback));
        }

        storage.Disk[client] = Value("delayed");
        var delayedValue = await storage.WithBlockedRead(client, async () =>
            await Task.Run(() => storage.Store.Write(client, Value(NewFallback))).WaitAsync(ControlledStorage.Timeout));

        await Assert.That(delayedValue).IsEqualTo(Value(NewFallback));
        storage.Disk[client] = Value(NewBaseline);
        await Assert.That(storage.Store.Read(client)).IsEqualTo(Value(NewFallback));
        storage.Disk[client] = Value("new-external");
        await Assert.That(storage.Store.Read(client)).IsEqualTo(Value("new-external"));
    }

    /// <summary>A late read cannot overwrite or reconcile a baseline established by a newer read.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OverlappingReadsCannotReplaceNewerBaseline()
    {
        using var storage = new ControlledStorage();
        var client = Guid.NewGuid();
        storage.Store.Write(client, Value(Fallback));
        storage.Disk[client] = Value("delayed");
        var delayedValue = await storage.WithBlockedRead(client, async () =>
        {
            storage.Disk[client] = Value("baseline");
            await Assert.That(storage.Store.Read(client)).IsEqualTo(Value(Fallback));
        });

        await Assert.That(delayedValue).IsEqualTo(Value(Fallback));
        await Assert.That(storage.Store.Read(client)).IsEqualTo(Value(Fallback));
        storage.Disk[client] = Value("changed");
        await Assert.That(storage.Store.Read(client)).IsEqualTo(Value("changed"));
    }

    /// <summary>A completed overlapping read must not unregister another active read.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompletedReadRetainsVersionForAnotherActiveRead()
    {
        using var storage = new ControlledStorage();
        var client = Guid.NewGuid();
        storage.Store.Write(client, Value(Fallback));
        storage.Disk[client] = Value("old-sample");
        var delayedValue = await storage.WithBlockedRead(client, async () =>
        {
            _ = storage.Disk.TryRemove(client, out _);
            await Assert.That(storage.Store.Read(client)).IsEqualTo(Value(Fallback));
            storage.Store.Write(client, Value(NewFallback));
        });

        await Assert.That(delayedValue).IsEqualTo(Value(NewFallback));
        storage.Disk[client] = Value(NewBaseline);
        await Assert.That(storage.Store.Read(client)).IsEqualTo(Value(NewFallback));
    }

    /// <summary>A throwing read must not unregister another in-flight read of the same client.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingReadRetainsVersionForAnotherActiveRead()
    {
        const int ThrowingCall = 2;
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var expected = new IOException("controlled read failure");
        var calls = 0;
        var client = Guid.NewGuid();
        var disk = Value("old-sample");
        string? Read(Guid ignored)
        {
            _ = ignored;
            var call = Interlocked.Increment(ref calls);
            if (call == 1)
            {
                var captured = disk;
                entered.Set();
                _ = release.Wait(ControlledStorage.Timeout);
                return captured;
            }

            return call == ThrowingCall ? throw expected : disk;
        }

        var store = new DialogClientStateStore(null, null, read: Read, write: static (_, _) => false);
        store.Write(client, Value(Fallback));
        var delayed = Task.Run(() => store.Read(client));
        string? delayedValue = null;
        try
        {
            await Assert.That(entered.Wait(ControlledStorage.Timeout)).IsTrue();
            await Assert.That(() => store.Read(client)).Throws<IOException>();
            store.Write(client, Value(NewFallback));
        }
        finally
        {
            release.Set();
            delayedValue = await delayed.WaitAsync(ControlledStorage.Timeout);
        }

        await Assert.That(delayedValue).IsEqualTo(Value(NewFallback));
        disk = Value(NewBaseline);
        await Assert.That(store.Read(client)).IsEqualTo(Value(NewFallback));
    }

    /// <summary>A late read cannot resurrect recovery state removed by a newer read.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DelayedReadCannotRestoreClearedFallback()
    {
        using var storage = new ControlledStorage();
        var client = Guid.NewGuid();
        storage.Store.Write(client, Value(Fallback));
        storage.Disk[client] = Value("baseline");
        await Assert.That(storage.Store.Read(client)).IsEqualTo(Value(Fallback));
        var delayedValue = await storage.WithBlockedRead(client, async () =>
        {
            storage.Disk[client] = Value("external");
            await Assert.That(storage.Store.Read(client)).IsEqualTo(Value("external"));
        });

        await Assert.That(delayedValue).IsEqualTo(Value(Fallback));
        _ = storage.Disk.TryRemove(client, out _);
        await Assert.That(storage.Store.Read(client)).IsNull();
    }

    /// <summary>Writes for another client cannot clear or replace an existing fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DistinctClientWritePreservesOtherFallback()
    {
        using var storage = new ControlledStorage();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        storage.Store.Write(first, Value(FirstFallback));
        storage.Store.Write(second, Value("second-fallback"));
        storage.Disk[first] = Value("first-baseline");
        await Assert.That(storage.Store.Read(first)).IsEqualTo(Value(FirstFallback));
        var delayedValue = await storage.WithBlockedRead(first, async () =>
        {
            storage.WritesSucceed = true;
            await Task.Run(() => storage.Store.Write(second, Value("second-written"))).WaitAsync(ControlledStorage.Timeout);
        });

        await Assert.That(delayedValue).IsEqualTo(Value(FirstFallback));
        await Assert.That(storage.Store.Read(first)).IsEqualTo(Value(FirstFallback));
        await Assert.That(storage.Store.Read(second)).IsEqualTo(Value("second-written"));
        storage.Disk[first] = Value(FirstExternal);
        await Assert.That(storage.Store.Read(first)).IsEqualTo(Value(FirstExternal));
    }

    /// <summary>A write for another client does not prevent a delayed read establishing its baseline.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DistinctClientWriteDoesNotDeferBaseline()
    {
        using var storage = new ControlledStorage();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        storage.Store.Write(first, Value(FirstFallback));
        storage.Disk[first] = Value("first-baseline");
        var delayedValue = await storage.WithBlockedRead(first, async () =>
            await Task.Run(() => storage.Store.Write(second, Value("second-fallback"))).WaitAsync(ControlledStorage.Timeout));

        await Assert.That(delayedValue).IsEqualTo(Value(FirstFallback));
        storage.Disk[first] = Value(FirstExternal);
        await Assert.That(storage.Store.Read(first)).IsEqualTo(Value(FirstExternal));
    }

    /// <summary>Creates a portable absolute value without touching the file system.</summary>
    /// <param name="name">Value suffix.</param>
    /// <returns>The absolute directory.</returns>
    private static string Value(string name) => Path.Combine(Path.GetTempPath(), "rpf-concurrent-state", name);

    /// <summary>Provides deterministic storage barriers with bounded waits.</summary>
    private sealed class ControlledStorage : IDisposable
    {
        /// <summary>Maximum time allowed for a barrier or operation.</summary>
        internal static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

        /// <summary>Signals that the selected read captured its disk value.</summary>
        private readonly TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Releases the selected read.</summary>
        private readonly ManualResetEventSlim _release = new();

        /// <summary>Whether the next read must pause.</summary>
        private int _blockNextRead;

        /// <summary>Initializes a new instance of the <see cref="ControlledStorage"/> class.</summary>
        internal ControlledStorage() => Store = new(null, null, read: Read, write: Write);

        /// <summary>Gets the simulated persisted values.</summary>
        internal ConcurrentDictionary<Guid, string> Disk { get; } = new();

        /// <summary>Gets the store under test.</summary>
        internal DialogClientStateStore Store { get; }

        /// <summary>Gets or sets a value indicating whether writes persist.</summary>
        internal bool WritesSucceed { get; set; }

        /// <inheritdoc />
        public void Dispose() => _release.Dispose();

        /// <summary>Runs an operation while one captured disk read is paused.</summary>
        /// <param name="client">Client to read.</param>
        /// <param name="operation">Operation to complete before releasing the read.</param>
        /// <returns>The delayed read value.</returns>
        internal async Task<string?> WithBlockedRead(Guid client, Func<Task> operation)
        {
            _ = Interlocked.Exchange(ref _blockNextRead, 1);
            var read = Task.Run(() => Store.Read(client));
            string? result;
            try
            {
                await _entered.Task.WaitAsync(Timeout);
                await operation();
            }
            finally
            {
                _release.Set();
                result = await read.WaitAsync(Timeout);
            }

            return result;
        }

        /// <summary>Captures a value and optionally delays its return.</summary>
        /// <param name="client">Client identifier.</param>
        /// <returns>The captured disk value.</returns>
        private string? Read(Guid client)
        {
            _ = Disk.TryGetValue(client, out var value);
            if (Interlocked.Exchange(ref _blockNextRead, 0) != 0)
            {
                _entered.SetResult();
                if (!_release.Wait(Timeout))
                {
                    throw new TimeoutException("The paused storage read was not released.");
                }
            }

            return value;
        }

        /// <summary>Attempts to persist a value.</summary>
        /// <param name="client">Client identifier.</param>
        /// <param name="directory">Directory value.</param>
        /// <returns>Whether the write succeeded.</returns>
        private bool Write(Guid client, string directory)
        {
            if (!WritesSucceed)
            {
                return false;
            }

            Disk[client] = directory;
            return true;
        }
    }
}
