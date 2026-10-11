// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Buffers;

namespace System.IO.Packaging;

/// <summary>
/// The bytes of one compound file stream. Unmodified content is read through the committed sector chain.
/// The first write copies the content into a <see cref="CompoundFileStreamBuffer"/>, which then serves all reads until the next commit.
/// </summary>
internal sealed class CompoundFileStreamContent : IDisposable
{
    /// <summary>The committed chain that reads unmodified content, or <see langword="null"/> for empty content.</summary>
    private CompoundFileSectorChain? _source;

    /// <summary>The modified content, or <see langword="null"/> while the content is unmodified.</summary>
    private CompoundFileStreamBuffer? _buffer;

    /// <summary>Initializes a new instance of the <see cref="CompoundFileStreamContent"/> class that holds no bytes.</summary>
    internal CompoundFileStreamContent()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CompoundFileStreamContent"/> class that reads a committed chain.</summary>
    /// <param name="source">The committed chain, or <see langword="null"/> for empty content.</param>
    internal CompoundFileStreamContent(CompoundFileSectorChain? source)
    {
        _source = source;
    }

    /// <summary>Gets the logical length in bytes.</summary>
    internal long Length => _buffer?.Length ?? _source?.Length ?? 0;

    /// <summary>Gets a value indicating whether the content has been modified since it was last bound to a committed layout.</summary>
    internal bool IsModified => _buffer is not null;

    /// <summary>Gets the number of chunks that the modified buffer holds, or zero while the content is unmodified.</summary>
    internal int BufferChunkCount => _buffer?.ChunkCount ?? 0;

    /// <summary>Gets a value indicating whether the content has been released. Stream objects over released content are invalid.</summary>
    internal bool IsReleased { get; private set; }

    /// <summary>Releases the modified buffer, if any, and marks the content as released.</summary>
    public void Dispose()
    {
        _buffer?.Dispose();
        _buffer = null;
        _source = null;
        IsReleased = true;
    }

    /// <summary>Reads content bytes.</summary>
    /// <param name="position">The position to read from.</param>
    /// <param name="destination">The destination span.</param>
    /// <returns>The number of bytes read.</returns>
    internal int Read(long position, Span<byte> destination)
    {
        return _buffer is not null ? _buffer.Read(position, destination) : _source?.Read(position, destination) ?? 0;
    }

    /// <summary>Writes content bytes, copying the committed content into a buffer first when needed.</summary>
    /// <param name="position">The position to write at.</param>
    /// <param name="source">The bytes to write.</param>
    internal void Write(long position, ReadOnlySpan<byte> source)
    {
        if (source.IsEmpty)
        {
            return;
        }

        EnsureBuffer().Write(position, source);
    }

    /// <summary>Sets the logical length of the content. Setting the length it already has leaves the content unmodified.</summary>
    /// <param name="newLength">The new length in bytes.</param>
    internal void SetLength(long newLength)
    {
        if (_buffer is null && newLength == Length)
        {
            return;
        }

        EnsureBuffer().SetLength(newLength);
    }

    /// <summary>Copies the whole content to a stream in bounded chunks.</summary>
    /// <param name="destination">The destination stream.</param>
    internal void CopyTo(Stream destination)
    {
        var length = Length;
        var scratch = ArrayPool<byte>.Shared.Rent(CompoundFileConstants.CopyBufferSize);
        try
        {
            var blocks = (length + scratch.Length - 1) / scratch.Length;
            for (long block = 0; block < blocks; block++)
            {
                var position = block * scratch.Length;
                var count = (int)Math.Min(scratch.Length, length - position);
                var read = Read(position, scratch.AsSpan(0, count));
                if (read != count)
                {
                    throw new IOException(CompoundFileMessages.CorruptContainer);
                }

                destination.Write(scratch, 0, read);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(scratch);
        }
    }

    /// <summary>Binds the content to a newly committed chain and releases the modified buffer.</summary>
    /// <param name="source">The chain that reads the committed bytes, or <see langword="null"/> for empty content.</param>
    internal void Rebind(CompoundFileSectorChain? source)
    {
        _buffer?.Dispose();
        _buffer = null;
        _source = source;
    }

    /// <summary>Returns the modified buffer, copying the committed content into it on first use.</summary>
    /// <returns>The buffer.</returns>
    private CompoundFileStreamBuffer EnsureBuffer()
    {
        if (_buffer is null)
        {
            var buffer = new CompoundFileStreamBuffer();
            try
            {
                CopyCommittedContent(buffer);
            }
            catch
            {
                buffer.Dispose();
                throw;
            }

            _buffer = buffer;
            _source = null;
        }

        return _buffer;
    }

    /// <summary>Copies the committed bytes of this content into a buffer in bounded chunks.</summary>
    /// <param name="buffer">The destination buffer.</param>
    private void CopyCommittedContent(CompoundFileStreamBuffer buffer)
    {
        if (_source is null)
        {
            return;
        }

        var length = _source.Length;
        var scratch = ArrayPool<byte>.Shared.Rent(CompoundFileConstants.CopyBufferSize);
        try
        {
            var blocks = (length + scratch.Length - 1) / scratch.Length;
            for (long block = 0; block < blocks; block++)
            {
                var position = block * scratch.Length;
                var count = (int)Math.Min(scratch.Length, length - position);
                var read = _source.Read(position, scratch.AsSpan(0, count));
                if (read != count)
                {
                    throw new IOException(CompoundFileMessages.CorruptContainer);
                }

                buffer.Write(position, scratch.AsSpan(0, read));
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(scratch);
        }
    }
}
