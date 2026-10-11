// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/IO/Packaging/CompoundFile/RightsManagementEncryptedStream.cs.

using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Security.RightsManagement;
using MS.Internal.WindowsBase;

namespace MS.Internal.IO.Packaging.CompoundFile;

/// <summary>
/// A stream that exposes the clear text of a stream whose bytes are encrypted block by block by a <see cref="CryptoProvider"/>.
/// The base stream holds an 8 byte little-endian length of the clear text, followed by the encrypted blocks.
/// </summary>
internal sealed class RightsManagementEncryptedStream : Stream
{
    /// <summary>The size of the length prefix of the base stream.</summary>
    internal const int PrefixLength = sizeof(ulong);

    /// <summary>The preferred size of the clear text window, rounded up to a multiple of the block size.</summary>
    private const int PreferredWindowSize = 0x1000;

    /// <summary>The coder that encrypts and decrypts the blocks.</summary>
    private readonly ProviderAdapter _cryptoProvider;

    /// <summary>The size of the clear text window, a multiple of the block size.</summary>
    private readonly int _windowSize;

    /// <summary>The clear text of the window.</summary>
    private readonly byte[] _window;

    /// <summary>The stream that holds the prefix and the encrypted blocks, or <see langword="null"/> after disposal.</summary>
    private Stream? _baseStream;

    /// <summary>The length of the clear text, or a negative value until the prefix is read.</summary>
    private long _length;

    /// <summary>The length of the clear text that the prefix of the base stream records.</summary>
    private long _lengthOnDisk;

    /// <summary>The number of clear text bytes whose encrypted blocks are stored in the base stream; always a multiple of the block size.</summary>
    private long _storedLimit;

    /// <summary>The position of the stream.</summary>
    private long _position;

    /// <summary>The clear text offset of the window; always a multiple of the block size.</summary>
    private long _windowStart;

    /// <summary>The number of valid bytes in the window; always a multiple of the block size, and zero when the window is empty.</summary>
    private int _windowValid;

    /// <summary>Records whether the window holds changes that are not encrypted into the base stream yet.</summary>
    private bool _windowDirty;

    /// <summary>Initializes a new instance of the <see cref="RightsManagementEncryptedStream"/> class.</summary>
    /// <param name="baseStream">The stream that holds the encrypted data; it must be readable and seekable, and writable for a writable result.</param>
    /// <param name="cryptoProvider">The coder; it must decrypt and merge blocks.</param>
    /// <exception cref="ArgumentException">The provider cannot decrypt, or cannot merge blocks.</exception>
    /// <exception cref="FileFormatException">The length prefix of the base stream is incomplete.</exception>
    internal RightsManagementEncryptedStream(Stream baseStream, CryptoProvider cryptoProvider)
    {
        ArgumentNullException.ThrowIfNull(baseStream);
        ArgumentNullException.ThrowIfNull(cryptoProvider);

        if (!cryptoProvider.CanDecrypt)
        {
            throw new ArgumentException(SR.CryptoProviderCanNotDecrypt, nameof(cryptoProvider));
        }

        if (!cryptoProvider.CanMergeBlocks)
        {
            throw new ArgumentException(SR.CryptoProviderCanNotMergeBlocks, nameof(cryptoProvider));
        }

        _baseStream = baseStream;
        _cryptoProvider = new(cryptoProvider);
        var blockSize = cryptoProvider.BlockSize;
        _windowSize = Math.Max(PreferredWindowSize / blockSize, 1) * blockSize;
        _window = new byte[_windowSize];
        ReadLength();
    }

    /// <inheritdoc/>
    public override bool CanRead => _baseStream is { CanRead: true, CanSeek: true } && _cryptoProvider.CanDecrypt;

    /// <inheritdoc/>
    public override bool CanSeek => _baseStream is { CanSeek: true };

    /// <inheritdoc/>
    public override bool CanWrite => _baseStream is { CanWrite: true, CanRead: true, CanSeek: true } && _cryptoProvider.CanDecrypt && _cryptoProvider.CanEncrypt;

    /// <inheritdoc/>
    public override long Length
    {
        get
        {
            CheckDisposed();
            return _length;
        }
    }

    /// <inheritdoc/>
    public override long Position
    {
        get
        {
            CheckDisposed();
            return _position;
        }

        set => Seek(value, SeekOrigin.Begin);
    }

    /// <inheritdoc/>
    public override void Flush()
    {
        CheckDisposed();
        FlushAll();
        _baseStream!.Flush();
    }

    /// <inheritdoc/>
    public override long Seek(long offset, SeekOrigin origin)
    {
        CheckDisposed();
        var target = origin switch
        {
            SeekOrigin.Begin => offset,
            SeekOrigin.Current => checked(_position + offset),
            SeekOrigin.End => checked(_length + offset),
            _ => throw new ArgumentOutOfRangeException(nameof(origin), SR.SeekOriginInvalid),
        };
        ArgumentOutOfRangeException.ThrowIfNegative(target, nameof(offset));
        _position = target;
        return _position;
    }

    /// <inheritdoc/>
    public override void SetLength(long value)
    {
        CheckDisposed();
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        if (!CanWrite)
        {
            throw new NotSupportedException();
        }

        var oldLength = _length;
        if (value < oldLength)
        {
            FlushWindow();
            _windowValid = 0;
            _length = value;
        }
        else if (value > oldLength)
        {
            var savedPosition = _position;
            _position = oldLength;
            ZeroFill(value - oldLength);
            _position = savedPosition;
        }

        FlushLength();
        if (_position > _length)
        {
            _position = _length;
        }
    }

    /// <inheritdoc/>
    public override int Read(byte[] buffer, int offset, int count)
    {
        ValidateBuffer(buffer, offset, count);
        return Read(buffer.AsSpan(offset, count));
    }

    /// <inheritdoc/>
    public override int Read(Span<byte> buffer)
    {
        CheckDisposed();
        if (!CanRead)
        {
            throw new NotSupportedException();
        }

        var total = 0;
        while (total < buffer.Length && _position < _length)
        {
            LoadWindowFor(_position);
            var inWindow = (int)(_position - _windowStart);
            var available = (int)Math.Min(Math.Min(_windowValid - inWindow, _length - _position), buffer.Length - total);
            _window.AsSpan(inWindow, available).CopyTo(buffer[total..]);
            total += available;
            _position += available;
        }

        return total;
    }

    /// <inheritdoc/>
    public override void Write(byte[] buffer, int offset, int count)
    {
        ValidateBuffer(buffer, offset, count);
        Write(buffer.AsSpan(offset, count));
    }

    /// <inheritdoc/>
    public override void Write(ReadOnlySpan<byte> buffer)
    {
        CheckDisposed();
        if (!CanWrite)
        {
            throw new NotSupportedException();
        }

        var written = 0;
        while (written < buffer.Length)
        {
            LoadWindowFor(_position);
            var inWindow = (int)(_position - _windowStart);
            var chunk = Math.Min(_windowSize - inWindow, buffer.Length - written);
            if (_position + chunk <= _length
                && inWindow + chunk <= _windowValid
                && buffer.Slice(written, chunk).SequenceEqual(_window.AsSpan(inWindow, chunk)))
            {
                // Rewriting identical clear text must not dirty the envelope.
                written += chunk;
                _position += chunk;
                continue;
            }

            ExtendWindow(inWindow + chunk);
            buffer.Slice(written, chunk).CopyTo(_window.AsSpan(inWindow));
            _windowDirty = true;
            written += chunk;
            _position += chunk;
            if (_position > _length)
            {
                _length = _position;
            }
        }
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing && _baseStream is not null)
            {
                FlushAll();
                _baseStream.Dispose();
            }
        }
        finally
        {
            _baseStream = null;
            base.Dispose(disposing);
        }
    }

    /// <summary>Checks the arguments of an array based read or write.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="offset">The offset into the buffer.</param>
    /// <param name="count">The number of bytes.</param>
    private static void ValidateBuffer(byte[] buffer, int offset, int count)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        if (offset > buffer.Length - count)
        {
            throw new ArgumentException(null, nameof(count));
        }
    }

    /// <summary>Rounds a length up to a whole number of cipher blocks.</summary>
    /// <param name="length">The length.</param>
    /// <returns>The rounded length.</returns>
    private long RoundUpToBlock(long length)
    {
        var blockSize = _cryptoProvider.BlockSize;
        return (length + blockSize - 1) / blockSize * blockSize;
    }

    /// <summary>Throws when the stream has been disposed.</summary>
    /// <exception cref="ObjectDisposedException">The stream has been disposed.</exception>
    private void CheckDisposed()
    {
        if (_baseStream is null)
        {
            throw new ObjectDisposedException(null, SR.StreamObjectDisposed);
        }
    }

    /// <summary>Reads the length prefix of the base stream.</summary>
    private void ReadLength()
    {
        Span<byte> prefix = stackalloc byte[PrefixLength];
        _ = _baseStream!.Seek(0, SeekOrigin.Begin);
        var read = _baseStream.ReadAtLeast(prefix, PrefixLength, throwOnEndOfStream: false);
        if (read == 0)
        {
            _lengthOnDisk = 0;
        }
        else if (read < PrefixLength)
        {
            throw new FileFormatException(SR.EncryptedDataStreamCorrupt);
        }
        else
        {
            _lengthOnDisk = checked((long)BinaryPrimitives.ReadUInt64LittleEndian(prefix));
        }

        _storedLimit = RoundUpToBlock(_lengthOnDisk);
        _length = _lengthOnDisk;
    }

    /// <summary>Makes the window cover the block of a position, reading and decrypting it when it is not covered yet.</summary>
    /// <param name="position">The position in the clear text.</param>
    private void LoadWindowFor(long position)
    {
        if (_windowValid > 0 && position >= _windowStart && position < _windowStart + _windowSize)
        {
            return;
        }

        FlushWindow();
        _windowStart = position / _windowSize * _windowSize;
        _windowValid = 0;
        var blockSize = _cryptoProvider.BlockSize;
        if (_windowStart >= _storedLimit)
        {
            return;
        }

        var wanted = (int)Math.Min(_windowSize, _storedLimit - _windowStart);
        var cipher = new byte[wanted];
        _ = _baseStream!.Seek(PrefixLength + _windowStart, SeekOrigin.Begin);
        var read = _baseStream.ReadAtLeast(cipher, wanted, throwOnEndOfStream: false);
        read -= read % blockSize;
        if (read == 0)
        {
            throw new FileFormatException(SR.EncryptedDataStreamCorrupt);
        }

        var clear = _cryptoProvider.Decrypt(read == wanted ? cipher : cipher.AsSpan(0, read).ToArray());
        clear.AsSpan(0, read).CopyTo(_window);
        _windowValid = read;
    }

    /// <summary>Extends the valid part of the window to cover a number of bytes, filling the new blocks with random bytes.</summary>
    /// <param name="bytes">The number of bytes from the start of the window that must be valid.</param>
    private void ExtendWindow(int bytes)
    {
        var blockSize = _cryptoProvider.BlockSize;
        var needed = (bytes + blockSize - 1) / blockSize * blockSize;
        if (needed > _windowValid)
        {
            RandomNumberGenerator.Fill(_window.AsSpan(_windowValid, needed - _windowValid));
            _windowValid = needed;
        }
    }

    /// <summary>Appends zero bytes at the current position.</summary>
    /// <param name="count">The number of zero bytes.</param>
    private void ZeroFill(long count)
    {
        Span<byte> zeros = stackalloc byte[PreferredWindowSize];
        zeros.Clear();
        while (count > 0)
        {
            var chunk = (int)Math.Min(count, zeros.Length);
            Write(zeros[..chunk]);
            count -= chunk;
        }
    }

    /// <summary>Encrypts the window into the base stream when it holds changes.</summary>
    private void FlushWindow()
    {
        if (!_windowDirty)
        {
            return;
        }

        var clear = _windowValid == _windowSize ? _window : _window.AsSpan(0, _windowValid).ToArray();
        var cipher = _cryptoProvider.Encrypt(clear);
        _ = _baseStream!.Seek(PrefixLength + _windowStart, SeekOrigin.Begin);
        _baseStream.Write(cipher, 0, _windowValid);
        _storedLimit = Math.Max(_storedLimit, _windowStart + _windowValid);
        _windowDirty = false;
    }

    /// <summary>Writes the pending window and the length to the base stream.</summary>
    private void FlushAll()
    {
        FlushWindow();
        FlushLength();
    }

    /// <summary>Writes the length prefix and trims the base stream to the encrypted blocks when the length changed.</summary>
    private void FlushLength()
    {
        if (_length == _lengthOnDisk || !CanWrite)
        {
            return;
        }

        Span<byte> prefix = stackalloc byte[PrefixLength];
        BinaryPrimitives.WriteUInt64LittleEndian(prefix, (ulong)_length);
        _ = _baseStream!.Seek(0, SeekOrigin.Begin);
        _baseStream.Write(prefix);
        _storedLimit = RoundUpToBlock(_length);
        _baseStream.SetLength(PrefixLength + _storedLimit);
        _lengthOnDisk = _length;
    }

    /// <summary>Gives the stream the members of a crypto provider that it needs, without taking ownership of the provider.</summary>
    /// <param name="provider">The crypto provider.</param>
    private sealed class ProviderAdapter(CryptoProvider provider)
    {
        /// <summary>Gets a value that indicates whether the provider can encrypt.</summary>
        internal bool CanEncrypt => provider.CanEncrypt;

        /// <summary>Gets a value that indicates whether the provider can decrypt.</summary>
        internal bool CanDecrypt => provider.CanDecrypt;

        /// <summary>Gets the block size of the cipher.</summary>
        internal int BlockSize => provider.BlockSize;

        /// <summary>Encrypts whole blocks.</summary>
        /// <param name="clearText">The clear text.</param>
        /// <returns>The cipher text.</returns>
        internal byte[] Encrypt(byte[] clearText) => provider.Encrypt(clearText);

        /// <summary>Decrypts whole blocks.</summary>
        /// <param name="cryptoText">The cipher text.</param>
        /// <returns>The clear text.</returns>
        internal byte[] Decrypt(byte[] cryptoText) => provider.Decrypt(cryptoText);
    }
}
