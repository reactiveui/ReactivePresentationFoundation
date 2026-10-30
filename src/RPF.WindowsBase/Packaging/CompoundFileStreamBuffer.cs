// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Buffers;

namespace System.IO.Packaging;

/// <summary>
/// Holds the content of a stream that has been modified since the container was opened or last committed.
/// The content is kept in fixed-size chunks rented from <see cref="ArrayPool{T}.Shared"/>, so growing a stream never copies the whole content.
/// </summary>
internal sealed class CompoundFileStreamBuffer : IDisposable
{
    /// <summary>The rented chunks, each holding <see cref="CompoundFileConstants.BufferChunkSize"/> bytes.</summary>
    private readonly List<byte[]> _chunks = [];

    /// <summary>The logical length of the content in bytes.</summary>
    private long _length;

    /// <summary>Whether the chunks have been returned to the pool.</summary>
    private bool _disposed;

    /// <summary>Gets the logical length of the content in bytes.</summary>
    internal long Length => _length;

    /// <summary>Returns every rented chunk to the pool.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        foreach (var chunk in _chunks)
        {
            ArrayPool<byte>.Shared.Return(chunk);
        }

        _chunks.Clear();
        _length = 0;
    }

    /// <summary>Reads content bytes from a logical position.</summary>
    /// <param name="position">The position to read from.</param>
    /// <param name="destination">The destination span.</param>
    /// <returns>The number of bytes read, which is less than the span length only at the end of the content.</returns>
    internal int Read(long position, Span<byte> destination)
    {
        if (position < 0 || position >= _length || destination.IsEmpty)
        {
            return 0;
        }

        var total = (int)Math.Min(destination.Length, _length - position);
        var end = position + total;
        var last = CompoundFileHelpers.ChunkIndex(end - 1);
        for (var index = CompoundFileHelpers.ChunkIndex(position); index <= last; index++)
        {
            var chunkStart = (long)index * CompoundFileConstants.BufferChunkSize;
            var from = Math.Max(position, chunkStart);
            var count = (int)(Math.Min(end, chunkStart + CompoundFileConstants.BufferChunkSize) - from);
            _chunks[index].AsSpan((int)(from - chunkStart), count).CopyTo(destination.Slice((int)(from - position), count));
        }

        return total;
    }

    /// <summary>Writes content bytes at a logical position, growing the content when the write extends past its end.</summary>
    /// <param name="position">The position to write at.</param>
    /// <param name="source">The bytes to write.</param>
    internal void Write(long position, ReadOnlySpan<byte> source)
    {
        var end = position + source.Length;
        EnsureChunks(end);
        if (source.IsEmpty)
        {
            return;
        }

        var last = CompoundFileHelpers.ChunkIndex(end - 1);
        for (var index = CompoundFileHelpers.ChunkIndex(position); index <= last; index++)
        {
            var chunkStart = (long)index * CompoundFileConstants.BufferChunkSize;
            var from = Math.Max(position, chunkStart);
            var count = (int)(Math.Min(end, chunkStart + CompoundFileConstants.BufferChunkSize) - from);
            source.Slice((int)(from - position), count).CopyTo(_chunks[index].AsSpan((int)(from - chunkStart), count));
        }

        _length = Math.Max(_length, end);
    }

    /// <summary>Sets the logical length, zero-filling any growth and clearing any bytes removed by shrinking.</summary>
    /// <param name="newLength">The new length in bytes.</param>
    internal void SetLength(long newLength)
    {
        if (newLength < _length)
        {
            ClearRange(newLength, _length);
        }
        else
        {
            EnsureChunks(newLength);
        }

        _length = newLength;
    }

    /// <summary>Rents chunks until the buffer can hold the given number of bytes.</summary>
    /// <param name="required">The required capacity in bytes.</param>
    private void EnsureChunks(long required)
    {
        var needed = (required + CompoundFileConstants.BufferChunkSize - 1) / CompoundFileConstants.BufferChunkSize;
        while (_chunks.Count < needed)
        {
            var chunk = ArrayPool<byte>.Shared.Rent(CompoundFileConstants.BufferChunkSize);
            chunk.AsSpan(0, CompoundFileConstants.BufferChunkSize).Clear();
            _chunks.Add(chunk);
        }
    }

    /// <summary>Clears a logical byte range so that a later growth reads zeros.</summary>
    /// <param name="start">The first byte to clear.</param>
    /// <param name="end">The byte after the last byte to clear.</param>
    private void ClearRange(long start, long end)
    {
        var last = CompoundFileHelpers.ChunkIndex(end - 1);
        for (var index = CompoundFileHelpers.ChunkIndex(start); index <= last; index++)
        {
            var chunkStart = (long)index * CompoundFileConstants.BufferChunkSize;
            var from = Math.Max(start, chunkStart);
            var count = (int)(Math.Min(end, chunkStart + CompoundFileConstants.BufferChunkSize) - from);
            _chunks[index].AsSpan((int)(from - chunkStart), count).Clear();
        }
    }
}
