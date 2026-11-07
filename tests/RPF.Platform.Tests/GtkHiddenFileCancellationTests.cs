// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Text;

namespace RPF.Platform.Tests;

/// <summary>Checks cancellation while reading GTK hidden-name policies.</summary>
public sealed class GtkHiddenFileCancellationTests
{
    /// <summary>The first bounded read size.</summary>
    private const int FirstChunkSize = 6;

    /// <summary>The smaller bounded read size.</summary>
    private const int SmallChunkSize = 4;

    /// <summary>Maximum wait for a reader to enter or leave its gate.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>A cancelled read cannot publish the bytes already returned by the stream.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CancellationDuringReadThrowsWithoutReturningPartialPolicy()
    {
        await using var stream = new ChunkedStream("first\nsecond\n", FirstChunkSize, blockFirstRead: true);
        using var cancellation = new CancellationTokenSource();
        HashSet<string>? result = null;
        var read = Task.Run(() =>
        {
            try
            {
                result = GtkHiddenFile.ReadNames(stream, () => cancellation.IsCancellationRequested);
                return false;
            }
            catch (OperationCanceledException)
            {
                return true;
            }
        });

        try
        {
            await Assert.That(stream.Entered.Wait(Timeout)).IsTrue();
            await cancellation.CancelAsync();
            stream.Release.Set();
            await Assert.That(await read.WaitAsync(Timeout)).IsTrue();
            await Assert.That(result).IsNull();
            await Assert.That(stream.ReadCount).IsEqualTo(1);
        }
        finally
        {
            stream.Release.Set();
            _ = await read.WaitAsync(Timeout);
        }
    }

    /// <summary>Cancellation already requested prevents the first stream read.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CancellationBeforeReadingDoesNotTouchStream()
    {
        await using var stream = new ChunkedStream("first\nsecond\n", FirstChunkSize, blockFirstRead: false);
        await Assert.That(() => GtkHiddenFile.ReadNames(stream, static () => true)).Throws<OperationCanceledException>();
        await Assert.That(stream.ReadCount).IsEqualTo(0);
    }

    /// <summary>Chunk boundaries do not change the complete uncancelled policy.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UncancelledChunksPreserveAllNames()
    {
        await using var stream = new ChunkedStream("first\nsecond\nthird", SmallChunkSize, blockFirstRead: false);
        var result = GtkHiddenFile.ReadNames(stream, static () => false);
        await Assert.That(result.SetEquals(["first", "second", "third"])).IsTrue();
        await Assert.That(stream.ReadCount > 1).IsTrue();
    }

    /// <summary>Returns small chunks and can hold the first read until the test releases it.</summary>
    /// <param name="content">The policy contents.</param>
    /// <param name="chunkSize">The maximum bytes per read.</param>
    /// <param name="blockFirstRead">Whether the first read waits for release.</param>
    private sealed class ChunkedStream(string content, int chunkSize, bool blockFirstRead) : MemoryStream(Encoding.UTF8.GetBytes(content))
    {
        /// <summary>Maximum duration of the worker's fail-safe wait.</summary>
        private static readonly TimeSpan GateTimeout = TimeSpan.FromSeconds(30);

        /// <summary>Gets the signal set after the first read enters.</summary>
        internal ManualResetEventSlim Entered { get; } = new();

        /// <summary>Gets the signal that releases a blocked read.</summary>
        internal ManualResetEventSlim Release { get; } = new();

        /// <summary>Gets the number of read calls.</summary>
        internal int ReadCount { get; private set; }

        /// <inheritdoc />
        public override int Read(byte[] buffer, int offset, int count)
        {
            ReadCount++;
            if (ReadCount == 1 && blockFirstRead)
            {
                Entered.Set();
                _ = Release.Wait(GateTimeout);
            }

            return base.Read(buffer, offset, Math.Min(count, chunkSize));
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Entered.Dispose();
                Release.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
