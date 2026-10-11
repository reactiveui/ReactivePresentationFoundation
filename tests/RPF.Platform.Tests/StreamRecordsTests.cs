// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Tests;

/// <summary>Checks how the streams of a data object become the bytes that a drag or the clipboard carries.</summary>
public sealed class StreamRecordsTests
{
    /// <summary>The position that the stream is left at.</summary>
    private const int Position = 3;

    /// <summary>The bytes of the stream.</summary>
    private static readonly byte[] Content = [1, 2, 3, 4, 5, 6];

    /// <summary>As in WPF, a seekable stream is rendered from its start whatever its position, and the position is restored.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task SeekableStreamsAreReadFromTheStart()
    {
        await using MemoryStream stream = new(Content) { Position = Position };
        var bytes = StreamRecords.ReadAll(stream);
        await Assert.That(bytes.AsSpan().SequenceEqual(Content)).IsTrue();
        await Assert.That(stream.Position).IsEqualTo(Position);
    }

    /// <summary>A stream that cannot seek is read from where it is.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ForwardOnlyStreamsAreReadFromWhereTheyAre()
    {
        await using ForwardOnlyStream stream = new(Content);
        _ = stream.ReadByte();
        var bytes = StreamRecords.ReadAll(stream);
        await Assert.That(bytes.Length).IsEqualTo(Content.Length - 1);
    }

    /// <summary>A stream that cannot seek.</summary>
    /// <param name="content">The bytes.</param>
    private sealed class ForwardOnlyStream(byte[] content) : MemoryStream(content)
    {
        /// <inheritdoc/>
        public override bool CanSeek => false;
    }
}
