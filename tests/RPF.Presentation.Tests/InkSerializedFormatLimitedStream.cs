// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>A stream over bytes that can refuse reading, writing or seeking, and hands out its bytes in small pieces.</summary>
internal sealed class InkSerializedFormatLimitedStream : Stream
{
    /// <summary>Stores the bytes that the stream holds.</summary>
    private readonly MemoryStream _inner;

    /// <summary>Stores whether the stream can be read.</summary>
    private readonly bool _canRead;

    /// <summary>Stores whether the stream can be written.</summary>
    private readonly bool _canWrite;

    /// <summary>Stores whether the stream can seek.</summary>
    private readonly bool _canSeek;

    /// <summary>Stores the most bytes that one read returns.</summary>
    private readonly int _chunk;

    /// <summary>Initializes a new instance of the <see cref="InkSerializedFormatLimitedStream"/> class.</summary>
    /// <param name="bytes">The bytes to hold.</param>
    /// <param name="canRead">Whether the stream can be read.</param>
    /// <param name="canWrite">Whether the stream can be written.</param>
    /// <param name="canSeek">Whether the stream can seek.</param>
    /// <param name="chunk">The most bytes that one read returns.</param>
    internal InkSerializedFormatLimitedStream(byte[] bytes, bool canRead, bool canWrite, bool canSeek, int chunk = int.MaxValue)
    {
        _inner = new();
        _inner.Write(bytes);
        _inner.Position = 0;
        _canRead = canRead;
        _canWrite = canWrite;
        _canSeek = canSeek;
        _chunk = chunk;
    }

    /// <summary>Gets a value indicating whether the stream can be read.</summary>
    public override bool CanRead => _canRead;

    /// <summary>Gets a value indicating whether the stream can seek.</summary>
    public override bool CanSeek => _canSeek;

    /// <summary>Gets a value indicating whether the stream can be written.</summary>
    public override bool CanWrite => _canWrite;

    /// <summary>Gets the length of the stream.</summary>
    public override long Length => _canSeek ? _inner.Length : throw new NotSupportedException();

    /// <summary>Gets or sets the position of the stream.</summary>
    public override long Position
    {
        get => _canSeek ? _inner.Position : throw new NotSupportedException();
        set
        {
            if (!_canSeek)
            {
                throw new NotSupportedException();
            }

            _inner.Position = value;
        }
    }

    /// <summary>Does nothing, because the stream holds its bytes in memory.</summary>
    public override void Flush()
    {
    }

    /// <summary>Reads at most one chunk of bytes.</summary>
    /// <param name="buffer">The buffer to read into.</param>
    /// <param name="offset">The index of the first byte to write.</param>
    /// <param name="count">The most bytes to read.</param>
    /// <returns>The number of bytes that were read.</returns>
    public override int Read(byte[] buffer, int offset, int count) => _inner.Read(buffer, offset, Math.Min(count, _chunk));

    /// <summary>Moves the position of the stream.</summary>
    /// <param name="offset">The distance to move.</param>
    /// <param name="origin">The point that the distance counts from.</param>
    /// <returns>The new position.</returns>
    public override long Seek(long offset, SeekOrigin origin) => _canSeek ? _inner.Seek(offset, origin) : throw new NotSupportedException();

    /// <summary>Changes the length of the stream, which is not supported.</summary>
    /// <param name="value">The new length.</param>
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <summary>Writes bytes to the stream.</summary>
    /// <param name="buffer">The bytes to write.</param>
    /// <param name="offset">The index of the first byte to write.</param>
    /// <param name="count">The number of bytes to write.</param>
    public override void Write(byte[] buffer, int offset, int count) => _inner.Write(buffer, offset, count);
}
