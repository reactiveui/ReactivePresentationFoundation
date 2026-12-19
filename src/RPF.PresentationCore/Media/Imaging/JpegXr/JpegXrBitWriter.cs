// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/sys/strcodec.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
using System.Buffers;

namespace System.Windows.Media.Imaging;

/// <summary>Writes the most-significant-first bits of a JPEG XR bitstream into a growable pooled buffer.</summary>
internal sealed class JpegXrBitWriter : IDisposable
{
    /// <summary>The number 2.</summary>
    private const int Number2 = 2;

    /// <summary>The number of bits in a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The number of bits the accumulator flushes at once.</summary>
    private const int FlushBits = 32;

    /// <summary>The initial buffer size.</summary>
    private const int InitialSize = 4096;

    /// <summary>The buffer that receives the bytes.</summary>
    private byte[] _buffer;

    /// <summary>The number of bytes written to the buffer.</summary>
    private int _length;

    /// <summary>The pending bits, aligned to the least significant end.</summary>
    private ulong _accumulator;

    /// <summary>The number of pending bits.</summary>
    private int _bits;

    /// <summary>Initializes a new instance of the <see cref="JpegXrBitWriter"/> class.</summary>
    internal JpegXrBitWriter() => _buffer = ArrayPool<byte>.Shared.Rent(InitialSize);

    /// <summary>Gets the number of whole bytes written, counting the pending bits once they are aligned.</summary>
    internal int ByteLength => _length + (_bits / ByteBits);

    /// <summary>Gets the written bytes; valid after <see cref="FillToByte"/>.</summary>
    internal ReadOnlySpan<byte> Written => _buffer.AsSpan(0, _length);

    /// <inheritdoc/>
    public void Dispose()
    {
        var buffer = _buffer;
        _buffer = [];
        if (buffer.Length != 0)
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    /// <summary>Forgets every written bit and keeps the buffer.</summary>
    internal void Clear()
    {
        _length = 0;
        _accumulator = 0;
        _bits = 0;
    }

    /// <summary>Writes the low bits of a value.</summary>
    /// <param name="value">The value; bits above <paramref name="count"/> are ignored.</param>
    /// <param name="count">The number of bits, at most 32.</param>
    internal void Write(uint value, int count)
    {
        if (count == 0)
        {
            return;
        }

        var masked = count == FlushBits ? value : value & ((1U << count) - 1);
        _accumulator = (_accumulator << count) | masked;
        _bits += count;
        if (_bits >= FlushBits)
        {
            Flush();
        }
    }

    /// <summary>Writes the low bits of a value.</summary>
    /// <param name="value">The value; bits above <paramref name="count"/> are ignored.</param>
    /// <param name="count">The number of bits, at most 32.</param>
    internal void Write(int value, int count) => Write((uint)value, count);

    /// <summary>Writes one bit.</summary>
    /// <param name="bit">The bit.</param>
    internal void WriteBit(bool bit) => Write(bit ? 1U : 0U, 1);

    /// <summary>Pads the stream with zero bits to the next byte boundary and moves every whole byte to the buffer.</summary>
    internal void FillToByte()
    {
        var pad = (ByteBits - (_bits % ByteBits)) % ByteBits;
        if (pad != 0)
        {
            Write(0U, pad);
        }

        while (_bits >= ByteBits)
        {
            _bits -= ByteBits;
            Append((byte)(_accumulator >> _bits));
        }

        _accumulator = 0;
    }

    /// <summary>Appends bytes; the stream must be byte aligned.</summary>
    /// <param name="bytes">The bytes.</param>
    internal void WriteBytes(ReadOnlySpan<byte> bytes)
    {
        Ensure(bytes.Length);
        bytes.CopyTo(_buffer.AsSpan(_length));
        _length += bytes.Length;
    }

    /// <summary>Moves four whole bytes from the accumulator to the buffer.</summary>
    private void Flush()
    {
        Ensure(sizeof(uint));
        _bits -= FlushBits;
        var word = (uint)(_accumulator >> _bits);
        Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(_buffer.AsSpan(_length), word);
        _length += sizeof(uint);
    }

    /// <summary>Appends one byte.</summary>
    /// <param name="value">The byte.</param>
    private void Append(byte value)
    {
        Ensure(1);
        _buffer[_length] = value;
        _length++;
    }

    /// <summary>Grows the buffer so it holds more bytes.</summary>
    /// <param name="count">The number of bytes to add.</param>
    private void Ensure(int count)
    {
        if (_length + count <= _buffer.Length)
        {
            return;
        }

        var larger = ArrayPool<byte>.Shared.Rent(Math.Max(_buffer.Length * Number2, _length + count));
        _buffer.AsSpan(0, _length).CopyTo(larger);
        ArrayPool<byte>.Shared.Return(_buffer);
        _buffer = larger;
    }
}
