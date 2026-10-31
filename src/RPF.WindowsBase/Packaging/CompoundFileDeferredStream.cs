// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.IO.Packaging;

/// <summary>
/// A container stream that opens its file on first use. A commit binds the container to it when the committed file cannot be reopened at once,
/// so that the container can still read the file. Each access retries the open until it succeeds.
/// </summary>
internal sealed class CompoundFileDeferredStream : Stream
{
    /// <summary>The function that opens the file.</summary>
    private readonly Func<FileStream> _open;

    /// <summary>The opened file, or <see langword="null"/> until an access opens it.</summary>
    private FileStream? _file;

    /// <summary>Whether the stream has been disposed, after which it never opens the file again.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="CompoundFileDeferredStream"/> class.</summary>
    /// <param name="open">The function that opens the file.</param>
    internal CompoundFileDeferredStream(Func<FileStream> open)
    {
        _open = open;
    }

    /// <inheritdoc />
    public override bool CanRead => true;

    /// <inheritdoc />
    public override bool CanSeek => true;

    /// <inheritdoc />
    public override bool CanWrite => true;

    /// <inheritdoc />
    public override long Length => File.Length;

    /// <inheritdoc />
    public override long Position
    {
        get => File.Position;
        set => File.Position = value;
    }

    /// <summary>Gets the opened file, opening it when no access has done so yet.</summary>
    private FileStream File
    {
        get
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _file ??= _open();
        }
    }

    /// <inheritdoc />
    public override void Flush() => File.Flush();

    /// <inheritdoc />
    public override int Read(byte[] buffer, int offset, int count) => File.Read(buffer, offset, count);

    /// <inheritdoc />
    public override int Read(Span<byte> buffer) => File.Read(buffer);

    /// <inheritdoc />
    public override long Seek(long offset, SeekOrigin origin) => File.Seek(offset, origin);

    /// <inheritdoc />
    public override void SetLength(long value) => File.SetLength(value);

    /// <inheritdoc />
    public override void Write(byte[] buffer, int offset, int count) => File.Write(buffer, offset, count);

    /// <inheritdoc />
    public override void Write(ReadOnlySpan<byte> buffer) => File.Write(buffer);

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing && !_disposed)
            {
                _disposed = true;
                _file?.Dispose();
                _file = null;
            }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }
}
