// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;

namespace System.Windows.Media.Imaging;

/// <summary>Encodes bytes with the TIFF variant of LZW: codes written most significant bit first, widths that grow one code early, and a clear code before the table fills.</summary>
internal static class TiffLzwEncoder
{
    /// <summary>The clear code.</summary>
    private const int ClearCode = 256;

    /// <summary>The end-of-information code.</summary>
    private const int EndCode = 257;

    /// <summary>The first code the table assigns.</summary>
    private const int FirstCode = 258;

    /// <summary>The code count at which the encoder clears the table.</summary>
    private const int TableLimit = 4094;

    /// <summary>The narrowest code width.</summary>
    private const int MinimumBits = 9;

    /// <summary>The bits that hold a byte in a table key.</summary>
    private const int ByteBits = 8;

    /// <summary>The bits of the hash table index.</summary>
    private const int HashBits = 13;

    /// <summary>The number of hash table slots.</summary>
    private const int HashSize = 1 << HashBits;

    /// <summary>The Fibonacci hashing multiplier.</summary>
    private const uint HashMultiplier = 2_654_435_769;

    /// <summary>The bits of a 32-bit hash.</summary>
    private const int HashWordBits = 32;

    /// <summary>The size of the output buffer.</summary>
    private const int BufferSize = 1024;

    /// <summary>Encodes bytes as one strip.</summary>
    /// <param name="source">The bytes.</param>
    /// <param name="output">The destination.</param>
    internal static void Encode(ReadOnlySpan<byte> source, Stream output)
    {
        Span<byte> buffer = stackalloc byte[BufferSize];
        TiffBitWriter writer = new(output, buffer);
        var keys = ArrayPool<int>.Shared.Rent(HashSize);
        var codes = ArrayPool<ushort>.Shared.Rent(HashSize);
        try
        {
            var table = keys.AsSpan(0, HashSize);
            table.Fill(-1);
            writer.Write(ClearCode, MinimumBits);
            var bits = source.IsEmpty ? MinimumBits : EncodeCodes(source, ref writer, table, codes.AsSpan(0, HashSize));
            writer.Write(EndCode, bits);
            writer.Flush();
        }
        finally
        {
            ArrayPool<int>.Shared.Return(keys);
            ArrayPool<ushort>.Shared.Return(codes);
        }
    }

    /// <summary>Writes the codes of a non-empty input after the initial clear code.</summary>
    /// <param name="source">The bytes.</param>
    /// <param name="writer">The bit writer.</param>
    /// <param name="table">The hashed string keys, all empty.</param>
    /// <param name="codes">The codes of the hashed strings.</param>
    /// <returns>The code width of the end code.</returns>
    private static int EncodeCodes(ReadOnlySpan<byte> source, ref TiffBitWriter writer, Span<int> table, Span<ushort> codes)
    {
        var bits = MinimumBits;
        var next = FirstCode;
        int current = source[0];
        for (var i = 1; i < source.Length; i++)
        {
            var value = source[i];
            var key = (current << ByteBits) | value;
            var slot = (int)(((uint)key * HashMultiplier) >> (HashWordBits - HashBits));
            while (table[slot] >= 0 && table[slot] != key)
            {
                slot = (slot + 1) & (HashSize - 1);
            }

            if (table[slot] == key)
            {
                current = codes[slot];
                continue;
            }

            writer.Write(current, bits);
            current = value;
            table[slot] = key;
            codes[slot] = (ushort)next;
            next++;
            bits = NextWidth(ref writer, table, ref next, bits);
        }

        writer.Write(current, bits);
        next++;
        return NextWidth(ref writer, default, ref next, bits);
    }

    /// <summary>Applies the early code-width change, or writes a clear code and empties the table when it is full.</summary>
    /// <param name="writer">The bit writer.</param>
    /// <param name="table">The hashed string keys.</param>
    /// <param name="next">The next free code.</param>
    /// <param name="bits">The current code width.</param>
    /// <returns>The code width of the next code.</returns>
    private static int NextWidth(ref TiffBitWriter writer, Span<int> table, ref int next, int bits)
    {
        if (next == TableLimit)
        {
            writer.Write(ClearCode, bits);
            table.Fill(-1);
            next = FirstCode;
            return MinimumBits;
        }

        return next > (1 << bits) - 1 ? bits + 1 : bits;
    }
}
