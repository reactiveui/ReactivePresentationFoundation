// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;
using System.Buffers.Binary;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia;

/// <summary>Decodes TIFF CCITT bilevel strips and tiles: modified Huffman (compression 2), T.4 one- and two-dimensional (3) and T.6 (4).</summary>
/// <remarks>A white run decodes to zero bits and a black run to one bits; the photometric interpretation gives their meaning.</remarks>
internal static class TiffCcittDecoder
{
    /// <summary>The modified Huffman (CCITT RLE) compression identifier.</summary>
    internal const uint ModifiedHuffman = 2;

    /// <summary>The T.4 (Group 3 fax) compression identifier.</summary>
    internal const uint Group3 = 3;

    /// <summary>The T.6 (Group 4 fax) compression identifier.</summary>
    internal const uint Group4 = 4;

    /// <summary>The T.4 option bit for two-dimensional coding.</summary>
    internal const uint TwoDimensional = 1;

    /// <summary>The T.4 and T.6 option bit for uncompressed mode, which is not supported.</summary>
    internal const uint UncompressedMode = 2;

    /// <summary>The bits looked up at once for a run code.</summary>
    private const int RunLookupBits = 13;

    /// <summary>The bits looked up at once for a mode code.</summary>
    private const int ModeLookupBits = 7;

    /// <summary>The shift of a code length in a run lookup entry.</summary>
    private const int LengthShift = 8;

    /// <summary>The mask of the code index in a run lookup entry.</summary>
    private const int IndexMask = 0xFF;

    /// <summary>The mode of a pass code in the mode lookup.</summary>
    private const int PassMode = 1;

    /// <summary>The mode of a horizontal code in the mode lookup.</summary>
    private const int HorizontalMode = 2;

    /// <summary>The first vertical mode in the mode lookup; the vertical offset is the mode minus <see cref="VerticalZero"/>.</summary>
    private const int VerticalFirst = 3;

    /// <summary>The mode of the vertical offset zero.</summary>
    private const int VerticalZero = 6;

    /// <summary>The bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The changing elements that bound one black run: its start and its end.</summary>
    private const int RunPair = 2;

    /// <summary>The room for changing elements beyond the row width: a final element at the row end and two sentinels.</summary>
    private const int ChangeSlack = 3;

    /// <summary>The malformed-data diagnostic.</summary>
    private const string InvalidData = "The CCITT data is malformed.";

    /// <summary>The run lookups of the white and black codes, indexed by the next 13 bits.</summary>
    private static readonly ushort[] WhiteLookup = BuildRunLookup(TiffCcittCodes.WhiteCodes, TiffCcittCodes.WhiteBits);

    /// <summary>The run lookup of the black codes.</summary>
    private static readonly ushort[] BlackLookup = BuildRunLookup(TiffCcittCodes.BlackCodes, TiffCcittCodes.BlackBits);

    /// <summary>The mode lookup, indexed by the next 7 bits: the mode in the low byte and the code length in the high byte.</summary>
    private static readonly ushort[] ModeLookup = BuildModeLookup();

    /// <summary>Decodes the rows of one strip or tile into packed rows, the most significant bit first.</summary>
    /// <param name="source">The encoded data, in high-order-first bit order.</param>
    /// <param name="destination">The packed rows; every bit is written.</param>
    /// <param name="width">The row width in pixels.</param>
    /// <param name="rows">The number of rows.</param>
    /// <param name="compression">The TIFF compression: 2, 3 or 4.</param>
    /// <param name="options">The T4Options or T6Options value.</param>
    internal static void Decode(ReadOnlySpan<byte> source, Span<byte> destination, int width, int rows, uint compression, uint options)
    {
        int rowBytes = (width + ByteBits - 1) / ByteBits;
        if (destination.Length < (long)rowBytes * rows)
        {
            throw new FormatException(InvalidData);
        }

        int span = checked(width + ChangeSlack);
        int[] changes = ArrayPool<int>.Shared.Rent(checked(span + span));
        try
        {
            Span<int> reference = changes.AsSpan(0, span);
            Span<int> current = changes.AsSpan(span, span);
            int referenceCount = 0;
            var reader = new BitReader(source);
            for (int row = 0; row < rows; row++)
            {
                bool twoDimensional = compression == Group4;
                if (compression == Group3)
                {
                    reader.SkipEndOfLine();
                    twoDimensional = (options & TwoDimensional) != 0 && reader.Read(1) == 0;
                }

                int count = twoDimensional
                    ? DecodeTwoDimensional(ref reader, reference, referenceCount, current, width)
                    : DecodeOneDimensional(ref reader, current, width);
                FillRow(destination.Slice(row * rowBytes, rowBytes), current[..count], width);
                if (compression == ModifiedHuffman)
                {
                    reader.AlignToByte();
                }

                Span<int> swap = reference;
                reference = current;
                current = swap;
                referenceCount = count;
            }
        }
        finally
        {
            ArrayPool<int>.Shared.Return(changes);
        }
    }

    /// <summary>Decodes one row of alternating white and black runs.</summary>
    /// <param name="reader">The bit reader.</param>
    /// <param name="changes">Receives the changing elements.</param>
    /// <param name="width">The row width.</param>
    /// <returns>The number of changing elements.</returns>
    private static int DecodeOneDimensional(ref BitReader reader, Span<int> changes, int width)
    {
        int count = 0;
        int position = 0;
        bool white = true;
        while (position < width)
        {
            position += ReadRun(ref reader, white);
            if (position > width || count > width)
            {
                throw new FormatException(InvalidData);
            }

            changes[count] = position;
            count++;
            white = !white;
        }

        return position == 0 ? 0 : TrimFinal(changes, count, width);
    }

    /// <summary>Drops the changing element at the row end, which marks no colour change.</summary>
    /// <param name="changes">The changing elements.</param>
    /// <param name="count">The count.</param>
    /// <param name="width">The row width.</param>
    /// <returns>The count without trailing elements at the row end.</returns>
    private static int TrimFinal(ReadOnlySpan<int> changes, int count, int width)
    {
        while (count > 0 && changes[count - 1] >= width)
        {
            count--;
        }

        return count;
    }

    /// <summary>Decodes one row coded against the reference row.</summary>
    /// <param name="reader">The bit reader.</param>
    /// <param name="reference">The changing elements of the reference row, with room for two sentinels.</param>
    /// <param name="referenceCount">The number of changing elements of the reference row.</param>
    /// <param name="changes">Receives the changing elements of the row.</param>
    /// <param name="width">The row width.</param>
    /// <returns>The number of changing elements.</returns>
    private static int DecodeTwoDimensional(ref BitReader reader, Span<int> reference, int referenceCount, Span<int> changes, int width)
    {
        reference[referenceCount] = width;
        reference[referenceCount + 1] = width;
        int count = 0;
        int a0 = -1;
        bool white = true;
        int index = 0;
        while (a0 < width)
        {
            index = FindB1(reference, referenceCount, index, a0, white);
            int b1 = reference[index];
            int mode = ReadMode(ref reader);
            if (mode == PassMode)
            {
                a0 = reference[index + 1];
                continue;
            }

            if (mode == HorizontalMode)
            {
                int start = Math.Max(a0, 0);
                int a1 = start + ReadRun(ref reader, white);
                int a2 = a1 + ReadRun(ref reader, !white);
                if (a2 > width || count >= width)
                {
                    throw new FormatException(InvalidData);
                }

                changes[count] = a1;
                count++;
                changes[count] = a2;
                count++;
                a0 = a2;
                continue;
            }

            int next = b1 + mode - VerticalZero;
            if (next < 0 || next > width || next < a0 || count > width)
            {
                throw new FormatException(InvalidData);
            }

            changes[count] = next;
            count++;
            a0 = next;
            white = !white;
        }

        return TrimFinal(changes, count, width);
    }

    /// <summary>Finds b1, the first changing element of the reference row right of a0 whose colour differs from the current colour.</summary>
    /// <param name="reference">The reference changing elements, followed by two sentinels at the row end.</param>
    /// <param name="count">The number of reference changing elements.</param>
    /// <param name="index">The index found for the previous coding position.</param>
    /// <param name="a0">The current coding position, or -1 at the row start.</param>
    /// <param name="white">Whether the current colour is white.</param>
    /// <returns>The index of b1; b2 follows it.</returns>
    private static int FindB1(ReadOnlySpan<int> reference, int count, int index, int a0, bool white)
    {
        while (index > 0 && reference[index - 1] > a0)
        {
            index--;
        }

        while (index < count && reference[index] <= a0)
        {
            index++;
        }

        // An even index changes to black, so it is b1 when the current colour is white.
        if (((index & 1) == 0) != white && index < count)
        {
            index++;
        }

        return Math.Min(index, count);
    }

    /// <summary>Reads one run: make-up codes followed by a terminating code.</summary>
    /// <param name="reader">The bit reader.</param>
    /// <param name="white">Whether the run is white.</param>
    /// <returns>The run length.</returns>
    private static int ReadRun(ref BitReader reader, bool white)
    {
        ushort[] lookup = white ? WhiteLookup : BlackLookup;
        int run = 0;
        while (true)
        {
            ushort entry = lookup[reader.Peek(RunLookupBits)];
            if (entry == 0)
            {
                throw new FormatException(InvalidData);
            }

            reader.Skip(entry >> LengthShift);
            int index = (entry & IndexMask) - 1;
            run += TiffCcittCodes.RunLength(index);
            if (index < TiffCcittCodes.TerminatingCount)
            {
                return run;
            }
        }
    }

    /// <summary>Reads one two-dimensional mode code.</summary>
    /// <param name="reader">The bit reader.</param>
    /// <returns>The mode.</returns>
    private static int ReadMode(ref BitReader reader)
    {
        ushort entry = ModeLookup[reader.Peek(ModeLookupBits)];
        if (entry == 0)
        {
            throw new FormatException(InvalidData);
        }

        reader.Skip(entry >> LengthShift);
        return entry & IndexMask;
    }

    /// <summary>Writes a row from its changing elements: white (zero) before the first, alternating after each.</summary>
    /// <param name="row">The packed row.</param>
    /// <param name="changes">The changing elements.</param>
    /// <param name="width">The row width.</param>
    private static void FillRow(Span<byte> row, ReadOnlySpan<int> changes, int width)
    {
        row.Clear();
        for (int index = 0; index < changes.Length; index += RunPair)
        {
            int end = index + 1 < changes.Length ? changes[index + 1] : width;
            SetBits(row, changes[index], end);
        }
    }

    /// <summary>Sets the bits of a half-open pixel range.</summary>
    /// <param name="row">The packed row.</param>
    /// <param name="start">The first pixel.</param>
    /// <param name="end">The pixel after the last.</param>
    private static void SetBits(Span<byte> row, int start, int end)
    {
        if (start >= end)
        {
            return;
        }

        int first = start / ByteBits;
        int last = (end - 1) / ByteBits;
        byte head = (byte)(byte.MaxValue >> (start % ByteBits));
        byte tail = (byte)(byte.MaxValue << (ByteBits - 1 - ((end - 1) % ByteBits)));
        if (first == last)
        {
            row[first] |= (byte)(head & tail);
            return;
        }

        row[first] |= head;
        row.Slice(first + 1, last - first - 1).Fill(byte.MaxValue);
        row[last] |= tail;
    }

    /// <summary>Builds the 13-bit lookup of a colour's run codes.</summary>
    /// <param name="codes">The codes.</param>
    /// <param name="lengths">The code lengths.</param>
    /// <returns>The lookup: the code index plus one in the low byte and the code length in the high byte; zero for no code.</returns>
    private static ushort[] BuildRunLookup(ReadOnlySpan<ushort> codes, ReadOnlySpan<byte> lengths)
    {
        var lookup = new ushort[1 << RunLookupBits];
        for (int index = 0; index < codes.Length; index++)
        {
            int shift = RunLookupBits - lengths[index];
            int first = codes[index] << shift;
            lookup.AsSpan(first, 1 << shift).Fill((ushort)((lengths[index] << LengthShift) | (index + 1)));
        }

        return lookup;
    }

    /// <summary>Builds the 7-bit lookup of the two-dimensional mode codes.</summary>
    /// <returns>The lookup: the mode in the low byte and the code length in the high byte; zero for no code.</returns>
    private static ushort[] BuildModeLookup()
    {
        var lookup = new ushort[1 << ModeLookupBits];
        Add(lookup, TiffCcittCodes.PassCode, TiffCcittCodes.PassBits, PassMode);
        Add(lookup, TiffCcittCodes.HorizontalCode, TiffCcittCodes.HorizontalBits, HorizontalMode);
        ReadOnlySpan<byte> codes = TiffCcittCodes.VerticalCodes;
        ReadOnlySpan<byte> lengths = TiffCcittCodes.VerticalBits;
        for (int index = 0; index < codes.Length; index++)
        {
            Add(lookup, codes[index], lengths[index], VerticalFirst + index);
        }

        return lookup;

        static void Add(ushort[] lookup, int code, int length, int mode)
        {
            int shift = ModeLookupBits - length;
            lookup.AsSpan(code << shift, 1 << shift).Fill((ushort)((length << LengthShift) | mode));
        }
    }

    /// <summary>Reads bits from the most significant end; reads past the data give zero bits.</summary>
    private ref struct BitReader
    {
        /// <summary>The number of zero bits before the one bit of an end-of-line code.</summary>
        private const int EndOfLineZeros = 11;

        /// <summary>The encoded data.</summary>
        private readonly ReadOnlySpan<byte> _data;

        /// <summary>The bit position.</summary>
        private long _position;

        /// <summary>Initializes a new instance of the <see cref="BitReader"/> struct.</summary>
        /// <param name="data">The encoded data.</param>
        internal BitReader(ReadOnlySpan<byte> data) => _data = data;

        /// <summary>Peeks at up to 25 bits.</summary>
        /// <param name="count">The number of bits.</param>
        /// <returns>The bits, the first in the most significant place.</returns>
        internal readonly int Peek(int count)
        {
            const int WindowBits = 32;
            int byteIndex = (int)(_position / ByteBits);
            if (byteIndex >= _data.Length)
            {
                // Codes are never all zero bits, so a read past the end fails in the lookup.
                return 0;
            }

            uint window = _data.Length - byteIndex >= sizeof(uint)
                ? BinaryPrimitives.ReadUInt32BigEndian(_data[byteIndex..])
                : ReadTail(_data[byteIndex..]);
            return (int)((window << (int)(_position & (ByteBits - 1))) >> (WindowBits - count));
        }

        /// <summary>Reads up to 25 bits.</summary>
        /// <param name="count">The number of bits.</param>
        /// <returns>The bits.</returns>
        internal int Read(int count)
        {
            int value = Peek(count);
            Skip(count);
            return value;
        }

        /// <summary>Advances the position.</summary>
        /// <param name="count">The number of bits.</param>
        internal void Skip(int count) => _position += count;

        /// <summary>Moves to the next byte boundary.</summary>
        internal void AlignToByte() => _position = (_position + ByteBits - 1) & ~(long)(ByteBits - 1);

        /// <summary>Skips an end-of-line code and the fill bits before it, when the data has one at the position.</summary>
        internal void SkipEndOfLine()
        {
            int zeros = 0;
            long limit = ((long)_data.Length * ByteBits) - _position;
            while (zeros < limit && Peek(1) == 0)
            {
                _position++;
                zeros++;
            }

            if (zeros >= EndOfLineZeros && zeros < limit)
            {
                _position++;
                return;
            }

            _position -= zeros;
        }

        /// <summary>Reads the last one to three bytes into the top of a window.</summary>
        /// <param name="tail">The bytes.</param>
        /// <returns>The window.</returns>
        private static uint ReadTail(ReadOnlySpan<byte> tail)
        {
            const int TopShift = 24;
            uint window = 0;
            for (int index = 0; index < tail.Length; index++)
            {
                window |= (uint)tail[index] << (TopShift - (index * ByteBits));
            }

            return window;
        }
    }
}
