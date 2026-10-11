// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Buffers;

namespace System.IO.Packaging;

/// <summary>
/// Holds the content of a stream that has been modified since the container was opened or last committed.
/// The content is kept in fixed-size chunks rented from <see cref="ArrayPool{T}.Shared"/>. A chunk is only rented when a write reaches it,
/// so a write far past the end leaves the gap unallocated, and the gap reads as zeros.
/// </summary>
internal sealed class CompoundFileStreamBuffer : IDisposable
{
    /// <summary>The rented chunks by chunk index. A chunk that is absent holds only zeros.</summary>
    private readonly Dictionary<int, byte[]> _chunks = [];

    /// <summary>The logical length of the content in bytes.</summary>
    private long _length;

    /// <summary>Whether the chunks have been returned to the pool.</summary>
    private bool _disposed;

    /// <summary>Gets the logical length of the content in bytes.</summary>
    internal long Length => _length;

    /// <summary>Gets the number of rented chunks, which is the number of chunks that writes have reached.</summary>
    internal int ChunkCount => _chunks.Count;

    /// <summary>Returns every rented chunk to the pool.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        foreach (var chunk in _chunks.Values)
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
            var target = destination.Slice((int)(from - position), count);
            if (_chunks.TryGetValue(index, out var chunk))
            {
                chunk.AsSpan((int)(from - chunkStart), count).CopyTo(target);
            }
            else
            {
                target.Clear();
            }
        }

        return total;
    }

    /// <summary>Writes content bytes at a logical position, growing the content when the write extends past its end.</summary>
    /// <param name="position">The position to write at, which is not negative.</param>
    /// <param name="source">The bytes to write.</param>
    /// <exception cref="IOException">The write would make the content longer than <see cref="CompoundFileConstants.MaxStreamLength"/>.</exception>
    internal void Write(long position, ReadOnlySpan<byte> source)
    {
        if (source.IsEmpty)
        {
            return;
        }

        var end = position + source.Length;
        if (end > CompoundFileConstants.MaxStreamLength)
        {
            throw new IOException(CompoundFileMessages.StreamTooLarge);
        }

        var last = CompoundFileHelpers.ChunkIndex(end - 1);
        for (var index = CompoundFileHelpers.ChunkIndex(position); index <= last; index++)
        {
            var chunkStart = (long)index * CompoundFileConstants.BufferChunkSize;
            var from = Math.Max(position, chunkStart);
            var count = (int)(Math.Min(end, chunkStart + CompoundFileConstants.BufferChunkSize) - from);
            source.Slice((int)(from - position), count).CopyTo(ChunkFor(index).AsSpan((int)(from - chunkStart), count));
        }

        _length = Math.Max(_length, end);
    }

    /// <summary>Sets the logical length. Growth reads zeros without allocating, and shrinking clears the bytes that are removed.</summary>
    /// <param name="newLength">The new length in bytes.</param>
    internal void SetLength(long newLength)
    {
        if (newLength < _length)
        {
            ClearRange(newLength, _length);
        }

        _length = newLength;
    }

    /// <summary>Returns the chunk with the given index, renting and zeroing it when it is not allocated yet.</summary>
    /// <param name="index">The chunk index.</param>
    /// <returns>The chunk.</returns>
    private byte[] ChunkFor(int index)
    {
        if (_chunks.TryGetValue(index, out var chunk))
        {
            return chunk;
        }

        chunk = ArrayPool<byte>.Shared.Rent(CompoundFileConstants.BufferChunkSize);
        chunk.AsSpan(0, CompoundFileConstants.BufferChunkSize).Clear();
        _chunks.Add(index, chunk);
        return chunk;
    }

    /// <summary>Clears a logical byte range, returning the chunks that it covers entirely to the pool.</summary>
    /// <param name="start">The first byte to clear.</param>
    /// <param name="end">The byte after the last byte to clear.</param>
    private void ClearRange(long start, long end)
    {
        var last = CompoundFileHelpers.ChunkIndex(end - 1);
        for (var index = CompoundFileHelpers.ChunkIndex(start); index <= last; index++)
        {
            if (!_chunks.TryGetValue(index, out var chunk))
            {
                continue;
            }

            var chunkStart = (long)index * CompoundFileConstants.BufferChunkSize;
            var from = Math.Max(start, chunkStart);
            var to = Math.Min(end, chunkStart + CompoundFileConstants.BufferChunkSize);
            if (from == chunkStart && to == chunkStart + CompoundFileConstants.BufferChunkSize)
            {
                _ = _chunks.Remove(index);
                ArrayPool<byte>.Shared.Return(chunk);
                continue;
            }

            chunk.AsSpan((int)(from - chunkStart), (int)(to - from)).Clear();
        }
    }
}
