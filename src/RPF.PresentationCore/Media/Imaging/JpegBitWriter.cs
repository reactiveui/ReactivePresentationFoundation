// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Writes variable-length JPEG entropy codes with marker byte stuffing.</summary>
/// <param name="output">The destination stream.</param>
internal sealed class JpegBitWriter(Stream output)
{
    /// <summary>The number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The marker prefix byte that must be followed by a stuffed zero.</summary>
    private const byte MarkerPrefix = 0xFF;

    /// <summary>The bits waiting to be written.</summary>
    private uint _buffer;

    /// <summary>The number of valid bits in the buffer.</summary>
    private int _count;

    /// <summary>Appends the low bits of a value.</summary>
    /// <param name="value">The value whose low bits are written.</param>
    /// <param name="length">The number of bits.</param>
    internal void WriteBits(int value, int length)
    {
        _buffer = (_buffer << length) | ((uint)value & ((1U << length) - 1));
        _count += length;
        while (_count >= BitsPerByte)
        {
            _count -= BitsPerByte;
            var next = (byte)(_buffer >> _count);
            output.WriteByte(next);
            WriteStuffing(next);
        }

        _buffer &= (1U << _count) - 1;
    }

    /// <summary>Pads the final byte with one bits.</summary>
    internal void Flush()
    {
        if (_count == 0)
        {
            return;
        }

        WriteBits((1 << (BitsPerByte - _count)) - 1, BitsPerByte - _count);
    }

    /// <summary>Writes the zero that must follow a marker prefix byte inside entropy data.</summary>
    /// <param name="next">The byte just written.</param>
    private void WriteStuffing(byte next)
    {
        if (next != MarkerPrefix)
        {
            return;
        }

        output.WriteByte(0);
    }
}
