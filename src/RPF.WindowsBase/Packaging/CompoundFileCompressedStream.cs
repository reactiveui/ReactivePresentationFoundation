// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/IO/Packaging/CompressEmulationStream.cs.
using MS.Internal.WindowsBase;

namespace System.IO.Packaging;

/// <summary>
/// The decompressed bytes of a stream that is stored in the data space of the compression transform. The stored bytes are decompressed into
/// memory when the stream is opened and compressed again when the stream is flushed or disposed after a change, as WPF does. The version
/// record of the transform is checked before the first read and stored before the first change.
/// </summary>
internal sealed class CompoundFileCompressedStream : Stream
{
    /// <summary>The stream of the stored bytes.</summary>
    private readonly Stream _baseStream;

    /// <summary>The primary stream of the compression transform, which holds its version record.</summary>
    private readonly CompoundFileNode _primary;

    /// <summary>The decompressed bytes.</summary>
    private readonly MemoryStream _buffer = new();

    /// <summary>The access of this stream.</summary>
    private readonly FileAccess _access;

    /// <summary>Whether a change has not been compressed yet.</summary>
    private bool _dirty;

    /// <summary>Whether the version record was checked for reading.</summary>
    private bool _readChecked;

    /// <summary>Whether the version record was checked and stored for writing.</summary>
    private bool _writeChecked;

    /// <summary>Whether the stream was disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="CompoundFileCompressedStream"/> class and decompresses the stored bytes.</summary>
    /// <param name="baseStream">The stream of the stored bytes, which can be read, sought and, for a change, written.</param>
    /// <param name="primary">The primary stream of the compression transform.</param>
    /// <param name="access">The access of the stream.</param>
    /// <exception cref="FileFormatException">The stored bytes are not valid blocks.</exception>
    internal CompoundFileCompressedStream(Stream baseStream, CompoundFileNode primary, FileAccess access)
    {
        _baseStream = baseStream;
        _primary = primary;
        _access = access;
        _baseStream.Position = 0;
        CompoundFileDeflateTransform.Decompress(_baseStream, _buffer);
        _buffer.Position = 0;
    }

    /// <inheritdoc />
    public override bool CanRead => !_disposed && (_access & FileAccess.Read) != 0 && _baseStream.CanRead;

    /// <inheritdoc />
    public override bool CanSeek => !_disposed && _baseStream.CanSeek;

    /// <inheritdoc />
    public override bool CanWrite => !_disposed && (_access & FileAccess.Write) != 0 && _baseStream.CanWrite;

    /// <inheritdoc />
    public override long Length
    {
        get
        {
            CheckDisposed();
            return _buffer.Length;
        }
    }

    /// <inheritdoc />
    public override long Position
    {
        get
        {
            CheckDisposed();
            return _buffer.Position;
        }

        set
        {
            CheckDisposed();
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            _buffer.Position = value;
        }
    }

    /// <inheritdoc />
    public override int Read(byte[] buffer, int offset, int count)
    {
        CheckDisposed();
        CompoundFileHelpers.ValidateBufferArguments(buffer, offset, count, CanRead, CompoundFileMessages.ReadNotSupported, CompoundFileMessages.ReadBufferTooSmall);
        CheckReadable();
        return _buffer.Read(buffer, offset, count);
    }

    /// <inheritdoc />
    public override void Write(byte[] buffer, int offset, int count)
    {
        CheckDisposed();
        CompoundFileHelpers.ValidateBufferArguments(buffer, offset, count, CanWrite, CompoundFileMessages.WriteNotSupported, CompoundFileMessages.WriteBufferTooSmall);
        if (count == 0)
        {
            return;
        }

        PrepareWrite();
        _buffer.Write(buffer, offset, count);
        _dirty = true;
    }

    /// <inheritdoc />
    public override long Seek(long offset, SeekOrigin origin)
    {
        CheckDisposed();
        var target = origin switch
        {
            SeekOrigin.Begin => offset,
            SeekOrigin.Current => checked(_buffer.Position + offset),
            SeekOrigin.End => checked(_buffer.Length + offset),
            _ => throw new ArgumentOutOfRangeException(nameof(origin), SR.SeekOriginInvalid),
        };
        if (target < 0)
        {
            throw new ArgumentException(SR.SeekNegative);
        }

        _buffer.Position = target;
        return target;
    }

    /// <inheritdoc />
    public override void SetLength(long value)
    {
        CheckDisposed();
        if (!CanWrite)
        {
            throw new NotSupportedException(CompoundFileMessages.SetLengthNotSupported);
        }

        ArgumentOutOfRangeException.ThrowIfNegative(value);
        PrepareWrite();
        _buffer.SetLength(value);
        _dirty = true;
    }

    /// <inheritdoc />
    public override void Flush()
    {
        CheckDisposed();
        if (!_dirty)
        {
            return;
        }

        // The position of the caller stays where it is while the stored bytes are replaced.
        var position = _buffer.Position;
        _buffer.Position = 0;
        _baseStream.Position = 0;
        CompoundFileDeflateTransform.Compress(_buffer, _baseStream);
        _buffer.Position = position;
        _baseStream.Flush();
        _dirty = false;
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing && !_disposed)
            {
                Flush();
                _disposed = true;
                _buffer.Dispose();
                _baseStream.Dispose();
            }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }

    /// <summary>Throws when the stream was disposed.</summary>
    private void CheckDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    /// <summary>Checks the version record of the transform before the first read of stored bytes.</summary>
    /// <exception cref="FileFormatException">The version record is missing, is of another feature or cannot be read by this code.</exception>
    private void CheckReadable()
    {
        if (_readChecked)
        {
            return;
        }

        var version = ReadVersion();
        if (version is null && _buffer.Length > 0)
        {
            throw new FileFormatException(SR.VersionStreamMissing);
        }

        if (version is { } found && found.Reader > CompoundFileDataSpaces.CompressionVersion.Reader)
        {
            throw new FileFormatException(SR.Format(SR.ReaderVersionError, found.Reader, CompoundFileDataSpaces.CompressionVersion.Reader));
        }

        _readChecked = true;
    }

    /// <summary>Checks the version record of the transform before the first change, and stores it when the transform has none.</summary>
    /// <exception cref="FileFormatException">The version record is of another feature or cannot be updated by this code.</exception>
    private void PrepareWrite()
    {
        if (_writeChecked)
        {
            return;
        }

        var code = CompoundFileDataSpaces.CompressionVersion;
        if (ReadVersion() is not { } found)
        {
            Store(code);
        }
        else if (found.Updater > code.Updater)
        {
            throw new FileFormatException(SR.Format(SR.UpdaterVersionError, found.Updater, code.Updater));
        }
        else if (found.Updater != code.Updater)
        {
            Store(found with { Updater = code.Updater });
        }

        _writeChecked = true;
    }

    /// <summary>Reads the version record that the transform stores.</summary>
    /// <returns>The record, or <see langword="null"/> when the transform has not stored one yet.</returns>
    /// <exception cref="FileFormatException">The record names another feature.</exception>
    private CompoundFileFormatVersion? ReadVersion()
    {
        var instance = CompoundFileDataSpaces.ReadInstanceData(_primary, out _);
        if (!CompoundFileFormatVersion.TryRead(instance, out var version, out _))
        {
            return null;
        }

        if (!string.Equals(version.FeatureIdentifier, CompoundFileDataSpaces.CompressionFeatureName, StringComparison.OrdinalIgnoreCase))
        {
            throw new FileFormatException(SR.Format(SR.InvalidTransformFeatureName, version.FeatureIdentifier, CompoundFileDataSpaces.CompressionFeatureName));
        }

        return version;
    }

    /// <summary>Stores a version record as the instance data of the transform.</summary>
    /// <param name="version">The record.</param>
    private void Store(CompoundFileFormatVersion version)
    {
        _ = CompoundFileDataSpaces.ReadInstanceData(_primary, out var headerLength);
        CompoundFileDataSpaces.WriteInstanceData(_primary, headerLength, version.ToBytes());
    }
}
