// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// XPS font deobfuscation follows dotnet/wpf v10.0.13 DeobfuscatingStream.cs,
// licensed to the .NET Foundation under the MIT license.
using System.IO.Packaging;

namespace System.Windows.Media;

/// <summary>Serializes stream operations with other users of the same package.</summary>
/// <param name="package">The caller-owned package used for synchronization.</param>
/// <param name="stream">The owned, seekable part stream.</param>
/// <param name="key">The canonical GUID bytes for an obfuscated part, if any.</param>
internal sealed class OpenTypeFontPackageStream(Package package, Stream stream, byte[]? key) : Stream
{
    /// <summary>The number of leading bytes obfuscated by XPS.</summary>
    private const int ObfuscatedLength = 32;

    /// <summary>The stream this wrapper owns until it is disposed.</summary>
    private Stream? _stream = stream;

    /// <inheritdoc />
    public override bool CanRead
    {
        get
        {
            lock (package)
            {
                return _stream?.CanRead == true;
            }
        }
    }

    /// <inheritdoc />
    public override bool CanSeek
    {
        get
        {
            lock (package)
            {
                return _stream?.CanSeek == true;
            }
        }
    }

    /// <inheritdoc />
    public override bool CanWrite
    {
        get
        {
            lock (package)
            {
                return key is null && _stream?.CanWrite == true;
            }
        }
    }

    /// <inheritdoc />
    public override long Length
    {
        get
        {
            lock (package)
            {
                return GetStream().Length;
            }
        }
    }

    /// <inheritdoc />
    public override long Position
    {
        get
        {
            lock (package)
            {
                return GetStream().Position;
            }
        }

        set
        {
            lock (package)
            {
                GetStream().Position = value;
            }
        }
    }

    /// <inheritdoc />
    public override void Flush()
    {
        lock (package)
        {
            GetStream().Flush();
        }
    }

    /// <inheritdoc />
    public override int Read(byte[] buffer, int offset, int count)
    {
        lock (package)
        {
            var source = GetStream();
            if (key is null)
            {
                return source.Read(buffer, offset, count);
            }

            var position = source.Position;
            var bytesRead = source.Read(buffer, offset, count);
            Deobfuscate(buffer.AsSpan(offset, bytesRead), key, position);
            return bytesRead;
        }
    }

    /// <inheritdoc />
    public override int Read(Span<byte> buffer)
    {
        lock (package)
        {
            var source = GetStream();
            if (key is null)
            {
                return source.Read(buffer);
            }

            var position = source.Position;
            var count = source.Read(buffer);
            Deobfuscate(buffer[..count], key, position);
            return count;
        }
    }

    /// <inheritdoc />
    public override int ReadByte()
    {
        if (key is not null)
        {
            return base.ReadByte();
        }

        lock (package)
        {
            return GetStream().ReadByte();
        }
    }

    /// <inheritdoc />
    public override long Seek(long offset, SeekOrigin origin)
    {
        lock (package)
        {
            return GetStream().Seek(offset, origin);
        }
    }

    /// <inheritdoc />
    public override void SetLength(long value)
    {
        lock (package)
        {
            GetWritableStream().SetLength(value);
        }
    }

    /// <inheritdoc />
    public override void Write(byte[] buffer, int offset, int count)
    {
        lock (package)
        {
            GetWritableStream().Write(buffer, offset, count);
        }
    }

    /// <inheritdoc />
    public override void Write(ReadOnlySpan<byte> buffer)
    {
        lock (package)
        {
            GetWritableStream().Write(buffer);
        }
    }

    /// <inheritdoc />
    public override void WriteByte(byte value)
    {
        lock (package)
        {
            GetWritableStream().WriteByte(value);
        }
    }

    /// <summary>Decodes the portion of the supplied bytes within the first 32 font bytes.</summary>
    /// <param name="bytes">The bytes to decode in place.</param>
    /// <param name="key">The canonical GUID bytes.</param>
    /// <param name="position">The position of the first byte in the font.</param>
    internal static void Deobfuscate(Span<byte> bytes, byte[] key, long position)
    {
        if (position >= ObfuscatedLength)
        {
            return;
        }

        var start = (int)position;
        var count = Math.Min(bytes.Length, ObfuscatedLength - start);
        for (var index = 0; index < count; index++)
        {
            bytes[index] ^= key[key.Length - 1 - ((start + index) % key.Length)];
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing)
            {
                lock (package)
                {
                    var ownedStream = _stream;
                    _stream = null;
                    ownedStream?.Dispose();
                }
            }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }

    /// <summary>Gets the owned stream while the package lock is held.</summary>
    /// <returns>The stream for this part.</returns>
    private Stream GetStream() => _stream ?? throw new ObjectDisposedException(nameof(OpenTypeFontPackageStream));

    /// <summary>Gets the owned stream for a write operation while the package lock is held.</summary>
    /// <returns>The stream for this part.</returns>
    private Stream GetWritableStream()
    {
        var source = GetStream();
        if (key is not null)
        {
            throw new NotSupportedException("An obfuscated font stream is read-only.");
        }

        return source;
    }
}
