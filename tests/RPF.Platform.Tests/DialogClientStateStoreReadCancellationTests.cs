// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks cancellation between reads of a dialog history stream.</summary>
public sealed class DialogClientStateStoreReadCancellationTests
{
    /// <summary>Seconds allowed for each worker synchronization step.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Time allowed for each worker synchronization step.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(TimeoutSeconds);

    /// <summary>Closure during one partial read prevents another read from starting.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CancellationDuringPartialReadStopsBeforeNextRead()
    {
        using var owner = new CancellationTokenSource();
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        await using var stream = new ChunkedStream(Path.GetFullPath("folder"), () =>
        {
            entered.Set();
            if (release.Wait(Timeout))
            {
                return;
            }

            throw new TimeoutException("The partial history read was not released.");
        });
        var store = new DialogClientStateStore(Path.GetTempPath(), "stream-test", null, null, _ => stream);
        var pending = Task.Run(() => store.Read(Guid.NewGuid(), () => owner.IsCancellationRequested));
        try
        {
            await Assert.That(entered.Wait(Timeout)).IsTrue();
            await owner.CancelAsync();
        }
        finally
        {
            release.Set();
        }

        var result = await pending.WaitAsync(Timeout);
        await Assert.That(result).IsNull();
        await Assert.That(stream.ReadCount).IsEqualTo(1);
    }

    /// <summary>Uncancelled short reads are combined before the path is decoded.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PartialReadsRetainTheEntirePath()
    {
        var path = Path.GetFullPath("folder-æ");
        await using var stream = new ChunkedStream(path, static () => { });
        var store = new DialogClientStateStore(Path.GetTempPath(), "stream-test", null, null, _ => stream);
        var result = store.Read(Guid.NewGuid(), static () => false);
        await Assert.That(result).IsEqualTo(path);
        await Assert.That(stream.ReadCount).IsGreaterThan(1);
    }

    /// <summary>A stream that produces one byte per read and can close its owner inside a read.</summary>
    /// <param name="value">The UTF-8 path to return.</param>
    /// <param name="firstRead">The callback invoked before the first read returns.</param>
    private sealed class ChunkedStream(string value, Action firstRead) : MemoryStream(Encoding.UTF8.GetBytes(value))
    {
        /// <summary>Gets the number of attempted reads.</summary>
        internal int ReadCount { get; private set; }

        /// <inheritdoc />
        public override int Read(byte[] buffer, int offset, int count)
        {
            ReadCount++;
            var read = base.Read(buffer, offset, Math.Min(count, 1));
            if (ReadCount == 1)
            {
                firstRead();
            }

            return read;
        }
    }
}
