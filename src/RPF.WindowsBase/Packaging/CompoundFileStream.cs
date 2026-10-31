// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace System.IO.Packaging;

/// <summary>
/// The byte stream of one compound file stream. Each stream object has its own position, and every stream object for the same element
/// shares the element content, so writes are visible to the other objects immediately.
/// </summary>
internal sealed class CompoundFileStream : Stream
{
    /// <summary>The stream handle that owns this stream, which determines disposal.</summary>
    private readonly StreamInfo _owner;

    /// <summary>The access granted to this stream object.</summary>
    private readonly FileAccess _access;

    /// <summary>The element content, or <see langword="null"/> once this stream object is disposed.</summary>
    private CompoundFileStreamContent? _content;

    /// <summary>The current position of this stream object.</summary>
    private long _position;

    /// <summary>Initializes a new instance of the <see cref="CompoundFileStream"/> class.</summary>
    /// <param name="owner">The stream handle that owns this stream, which determines disposal.</param>
    /// <param name="content">The element content.</param>
    /// <param name="access">The access granted to this stream object.</param>
    internal CompoundFileStream(StreamInfo owner, CompoundFileStreamContent content, FileAccess access)
    {
        _owner = owner;
        _content = content;
        _access = access;
    }

    /// <inheritdoc />
    public override bool CanRead => !HandleClosed && (_access & FileAccess.Read) != 0;

    /// <inheritdoc />
    public override bool CanSeek => !HandleClosed;

    /// <inheritdoc />
    public override bool CanWrite => !HandleClosed && (_access & FileAccess.Write) != 0;

    /// <inheritdoc />
    public override long Length
    {
        get
        {
            CheckDisposedStatus();
            return _content!.Length;
        }
    }

    /// <inheritdoc />
    public override long Position
    {
        get
        {
            CheckDisposedStatus();
            return _position;
        }

        set
        {
            CheckDisposedStatus();

            // WPF's CFStream setter has no explicit check. The BufferedStream that WPF wraps around the stream rejects a negative value
            // with ArgumentOutOfRangeException, and this check keeps that exception.
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, CompoundFileConstants.MaxStreamLength);
            _position = value;
        }
    }

    /// <summary>
    /// Gets a value indicating whether this stream object is no longer usable: its handle or element was deleted or closed, or its
    /// element was replaced by a create, which releases the content this object reads.
    /// </summary>
    private bool StreamDisposed => (_content?.IsReleased ?? true) || _owner.StreamInfoDisposed;

    /// <summary>
    /// Gets a value indicating whether this stream object is closed, or its handle was deleted or closed. As in WPF, the capability properties
    /// keep their values when only the element content was replaced, so an invalidated stream still reports its access and fails when used.
    /// </summary>
    private bool HandleClosed => _content is null || _owner.StreamInfoDisposed;

    /// <inheritdoc />
    public override void Flush()
    {
        CheckDisposedStatus();
    }

    /// <inheritdoc />
    public override long Seek(long offset, SeekOrigin origin)
    {
        CheckDisposedStatus();
        var target = ResolveSeekTarget(offset, origin);
        if (target < 0)
        {
            throw new IOException(CompoundFileMessages.SeekFailed);
        }

        ArgumentOutOfRangeException.ThrowIfGreaterThan(target, CompoundFileConstants.MaxStreamLength, nameof(offset));
        _position = target;
        return target;
    }

    /// <inheritdoc />
    public override void SetLength(long value)
    {
        CheckDisposedStatus();
        if (!CanWrite)
        {
            throw new NotSupportedException(CompoundFileMessages.SetLengthNotSupported);
        }

        ArgumentOutOfRangeException.ThrowIfNegative(value);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, CompoundFileConstants.MaxStreamLength);
        _content!.SetLength(value);
        _position = Math.Min(_position, value);
    }

    /// <inheritdoc />
    public override int Read(byte[] buffer, int offset, int count)
    {
        CheckDisposedStatus();
        CompoundFileHelpers.ValidateBufferArguments(buffer, offset, count, CanRead, CompoundFileMessages.ReadNotSupported, CompoundFileMessages.ReadBufferTooSmall);
        return ReadCore(buffer.AsSpan(offset, count));
    }

    /// <inheritdoc />
    public override int Read(Span<byte> buffer)
    {
        CheckDisposedStatus();
        if (!CanRead)
        {
            throw new NotSupportedException(CompoundFileMessages.ReadNotSupported);
        }

        return ReadCore(buffer);
    }

    /// <inheritdoc />
    public override void Write(byte[] buffer, int offset, int count)
    {
        CheckDisposedStatus();
        CompoundFileHelpers.ValidateBufferArguments(buffer, offset, count, CanWrite, CompoundFileMessages.WriteNotSupported, CompoundFileMessages.WriteBufferTooSmall);
        WriteCore(buffer.AsSpan(offset, count));
    }

    /// <inheritdoc />
    public override void Write(ReadOnlySpan<byte> buffer)
    {
        CheckDisposedStatus();
        if (!CanWrite)
        {
            throw new NotSupportedException(CompoundFileMessages.WriteNotSupported);
        }

        WriteCore(buffer);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing)
            {
                _content = null;
            }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }

    /// <summary>Throws when this stream object is no longer usable.</summary>
    private void CheckDisposedStatus()
    {
        if (!StreamDisposed)
        {
            return;
        }

        throw new ObjectDisposedException(null, CompoundFileMessages.StreamObjectDisposed);
    }

    /// <summary>Computes the position that a seek moves to.</summary>
    /// <param name="offset">The offset relative to the origin.</param>
    /// <param name="origin">The origin of the seek.</param>
    /// <returns>The target position, which may be negative for a relative seek before the start.</returns>
    private long ResolveSeekTarget(long offset, SeekOrigin origin)
    {
        if (origin == SeekOrigin.Begin)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(offset, nameof(offset));
            return offset;
        }

        // Each relative target is compared before the addition, so a sum past the largest long is reported as out of range, not as an overflow.
        // WPF passes the offset to IStream::Seek unchecked, where the sum wraps or is accepted, so this is a known difference.
        if (origin == SeekOrigin.Current)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(offset, long.MaxValue - _position, nameof(offset));
            return _position + offset;
        }

        if (origin == SeekOrigin.End)
        {
            var length = _content!.Length;
            ArgumentOutOfRangeException.ThrowIfGreaterThan(offset, long.MaxValue - length, nameof(offset));
            return length + offset;
        }

        throw new InvalidEnumArgumentException(nameof(origin), (int)origin, typeof(SeekOrigin));
    }

    /// <summary>Reads from the current position and advances it.</summary>
    /// <param name="buffer">The destination span.</param>
    /// <returns>The number of bytes read.</returns>
    private int ReadCore(Span<byte> buffer)
    {
        var read = _content!.Read(_position, buffer);
        _position += read;
        return read;
    }

    /// <summary>Writes at the current position and advances it.</summary>
    /// <param name="buffer">The bytes to write.</param>
    private void WriteCore(ReadOnlySpan<byte> buffer)
    {
        _content!.Write(_position, buffer);
        _position += buffer.Length;
    }
}
