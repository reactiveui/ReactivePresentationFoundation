// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Writes codes most significant bit first through a small buffer to a stream.</summary>
internal ref struct TiffBitWriter
{
    /// <summary>The bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The destination.</summary>
    private readonly Stream _output;

    /// <summary>The buffer of completed bytes.</summary>
    private readonly Span<byte> _buffer;

    /// <summary>The number of bytes in the buffer.</summary>
    private int _used;

    /// <summary>The pending bits, right aligned.</summary>
    private uint _bits;

    /// <summary>The number of pending bits, always below eight between calls.</summary>
    private int _count;

    /// <summary>Initializes a new instance of the <see cref="TiffBitWriter"/> struct.</summary>
    /// <param name="output">The destination.</param>
    /// <param name="buffer">The scratch buffer of completed bytes.</param>
    internal TiffBitWriter(Stream output, Span<byte> buffer)
    {
        _output = output;
        _buffer = buffer;
    }

    /// <summary>Writes a code of up to twenty-four bits.</summary>
    /// <param name="code">The code, right aligned.</param>
    /// <param name="length">The number of bits.</param>
    internal void Write(int code, int length)
    {
        _bits = (_bits << length) | ((uint)code & ((1U << length) - 1));
        _count += length;
        while (_count >= BitsPerByte)
        {
            _count -= BitsPerByte;
            Put((byte)(_bits >> _count));
        }
    }

    /// <summary>Pads the pending bits with zeros to the next byte boundary.</summary>
    internal void AlignToByte()
    {
        if (_count > 0)
        {
            Write(0, BitsPerByte - _count);
        }
    }

    /// <summary>Pads to a byte boundary and writes the buffered bytes to the stream.</summary>
    internal void Flush()
    {
        AlignToByte();
        _output.Write(_buffer[.._used]);
        _used = 0;
    }

    /// <summary>Adds one completed byte.</summary>
    /// <param name="value">The byte.</param>
    private void Put(byte value)
    {
        if (_used == _buffer.Length)
        {
            _output.Write(_buffer);
            _used = 0;
        }

        _buffer[_used] = value;
        _used++;
    }
}
