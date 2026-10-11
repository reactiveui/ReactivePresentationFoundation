// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/sys/strcodec.c and image/decode/segdec.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Reads the most-significant-first bits of a JPEG XR bitstream packet.</summary>
/// <remarks>Like the reference decoder, the reader moves through the data two bytes at a time and reads zeros past the end.</remarks>
internal sealed class JpegXrBitReader
{
    /// <summary>The number of bits in the accumulator.</summary>
    private const int AccumulatorBits = 32;

    /// <summary>The number of bits consumed before the reader moves to the next byte pair.</summary>
    private const int WordBits = 16;

    /// <summary>The number of bits in a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The number of bits the Huffman root table indexes.</summary>
    private const int RootBits = 5;

    /// <summary>The number of low bits of a root entry that hold the code length.</summary>
    private const int LengthBits = 3;

    /// <summary>The offset added to a negative table entry to reach its tree node.</summary>
    private const int TreeOffset = 32_768;

    /// <summary>The bitstream.</summary>
    private byte[] _data = [];

    /// <summary>The end of the readable data.</summary>
    private int _end;

    /// <summary>The position of the byte pair the accumulator starts at.</summary>
    private int _position;

    /// <summary>The number of bits consumed from the byte pair at the position.</summary>
    private int _used;

    /// <summary>The next 32 bits of the stream, shifted left by the consumed bits.</summary>
    private uint _accumulator;

    /// <summary>Gets the byte position of the next unread bit, rounded down.</summary>
    internal int BytePosition => _position + (_used >> LengthBits);

    /// <summary>Starts reading at a byte offset.</summary>
    /// <param name="data">The bitstream.</param>
    /// <param name="start">The first byte to read.</param>
    /// <param name="end">The end of the readable data.</param>
    internal void Attach(byte[] data, int start, int end)
    {
        _data = data;
        _end = end;
        _position = start;
        _used = 0;
        Load();
    }

    /// <summary>Returns the next bits without consuming them.</summary>
    /// <param name="count">The number of bits, between zero and seventeen.</param>
    /// <returns>The bits.</returns>
    internal uint Peek(int count) => count == 0 ? 0U : _accumulator >> (AccumulatorBits - count);

    /// <summary>Consumes bits.</summary>
    /// <param name="count">The number of bits, at most sixteen.</param>
    internal void Flush(int count)
    {
        _used += count;
        _position += (_used >> 4) << 1;
        _used &= WordBits - 1;
        Load();
    }

    /// <summary>Reads up to sixteen bits.</summary>
    /// <param name="count">The number of bits.</param>
    /// <returns>The bits.</returns>
    internal int Read(int count)
    {
        var value = Peek(count);
        Flush(count);
        return (int)value;
    }

    /// <summary>Reads up to thirty-two bits.</summary>
    /// <param name="count">The number of bits.</param>
    /// <returns>The bits.</returns>
    internal uint ReadLong(int count)
    {
        if (count <= WordBits)
        {
            return (uint)Read(count);
        }

        var high = (uint)Read(WordBits) << (count - WordBits);
        return high | (uint)Read(count - WordBits);
    }

    /// <summary>Reads one bit.</summary>
    /// <returns><see langword="true"/> when the bit is set.</returns>
    internal bool ReadBit() => Read(1) != 0;

    /// <summary>Reads a sign bit as zero or minus one.</summary>
    /// <returns>Minus one when the bit is set; otherwise zero.</returns>
    internal int ReadSign() => -Read(1);

    /// <summary>Reads a magnitude followed by a sign bit that is present only for nonzero magnitudes.</summary>
    /// <param name="count">The number of magnitude bits.</param>
    /// <returns>The signed value.</returns>
    internal int ReadSigned(int count)
    {
        var raw = (int)Peek(count + 1);
        var value = ((raw >> 1) ^ -(raw & 1)) + (raw & 1);
        Flush(count + (value != 0 ? 1 : 0));
        return value;
    }

    /// <summary>Skips to the next byte boundary.</summary>
    internal void FlushToByte() => Flush((WordBits - _used) & (ByteBits - 1));

    /// <summary>Decodes a symbol with a table that may need more than the root bits.</summary>
    /// <param name="table">The decode table.</param>
    /// <returns>The symbol.</returns>
    internal int ReadHuffman(short[] table)
    {
        int symbol = table[Peek(RootBits)];
        Flush(symbol < 0 ? RootBits : symbol & ((1 << LengthBits) - 1));
        var result = symbol >> LengthBits;
        if (result >= 0)
        {
            return result;
        }

        result = symbol;
        do
        {
            result = table[result + TreeOffset + Read(1)];
        }
        while (result < 0);
        return result;
    }

    /// <summary>Decodes a symbol with a table whose codes all fit the root bits.</summary>
    /// <param name="table">The decode table.</param>
    /// <returns>The symbol.</returns>
    internal int ReadHuffmanShort(short[] table)
    {
        int symbol = table[Peek(RootBits)];
        Flush(symbol & ((1 << LengthBits) - 1));
        return symbol >> LengthBits;
    }

    /// <summary>Loads the accumulator from the current byte pair.</summary>
    private void Load()
    {
        uint value = 0;
        var data = _data;
        for (var i = 0; i < sizeof(uint); i++)
        {
            var index = _position + i;
            value = (value << ByteBits) | ((uint)index < (uint)_end ? data[index] : 0U);
        }

        _accumulator = value << _used;
    }
}
