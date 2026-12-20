// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Expands TIFF's most-significant-bit-first, early-change LZW streams.</summary>
internal static class TiffLzwDecoder
{
    /// <summary>The dictionary reset code.</summary>
    private const int Clear = 256;

    /// <summary>The end-of-information code.</summary>
    private const int End = 257;

    /// <summary>The first dynamic dictionary entry.</summary>
    private const int FirstEntry = 258;

    /// <summary>The initial code width.</summary>
    private const int InitialBits = 9;

    /// <summary>The maximum code width.</summary>
    private const int MaximumBits = 12;

    /// <summary>The maximum dictionary size.</summary>
    private const int MaximumCodes = 4096;

    /// <summary>The number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The malformed strip diagnostic.</summary>
    private const string InvalidData = "The TIFF LZW strip is malformed.";

    /// <summary>Decodes a complete strip to an exact bounded output length.</summary>
    /// <param name="source">The encoded strip.</param>
    /// <param name="length">The expected expanded length.</param>
    /// <returns>The expanded bytes.</returns>
    internal static byte[] Decode(ReadOnlySpan<byte> source, int length)
    {
        var output = new byte[length];
        Decode(source, output);
        return output;
    }

    /// <summary>Decodes a complete strip that must end with the end code after exactly filling the destination.</summary>
    /// <param name="source">The encoded strip.</param>
    /// <param name="output">The destination, whose length is the expected expanded length.</param>
    internal static void Decode(ReadOnlySpan<byte> source, Span<byte> output)
    {
        Span<short> prefix = stackalloc short[MaximumCodes];
        Span<byte> suffix = stackalloc byte[MaximumCodes];
        Span<ushort> lengths = stackalloc ushort[MaximumCodes];
        lengths[..Clear].Fill(1);
        long totalBits = (long)source.Length * BitsPerByte;
        long bit = 0;
        int bits = InitialBits;
        int available = FirstEntry;
        int previous = -1;
        bool started = false;
        int written = 0;
        while (bit + bits <= totalBits)
        {
            int code = ReadCode(source, bit, bits);
            bit += bits;
            if (code == Clear)
            {
                bits = InitialBits;
                available = FirstEntry;
                previous = -1;
                started = true;
                continue;
            }

            if (code == End)
            {
                if (!started || written != output.Length)
                {
                    throw new FormatException(InvalidData);
                }

                return;
            }

            if (!started || code > available || (code == available && previous < 0))
            {
                throw new FormatException(InvalidData);
            }

            int count = Expand(code, previous, available, output[written..], prefix, suffix, lengths);
            AddEntry(previous, output[written], lengths, prefix, suffix, ref available, ref bits);
            written += count;
            previous = code;
        }

        throw new FormatException(InvalidData);
    }

    /// <summary>Writes the string of a code, including the code being defined, at the start of the target.</summary>
    /// <param name="code">The code.</param>
    /// <param name="previous">The previous code.</param>
    /// <param name="available">The next dictionary entry.</param>
    /// <param name="target">The remaining output.</param>
    /// <param name="prefix">The prefix codes.</param>
    /// <param name="suffix">The final bytes.</param>
    /// <param name="lengths">The string lengths.</param>
    /// <returns>The number of bytes written.</returns>
    private static int Expand(int code, int previous, int available, Span<byte> target, ReadOnlySpan<short> prefix, ReadOnlySpan<byte> suffix, ReadOnlySpan<ushort> lengths)
    {
        bool defined = code < available;
        int count = defined ? lengths[code] : lengths[previous] + 1;
        if (count > target.Length)
        {
            throw new FormatException(InvalidData);
        }

        if (defined)
        {
            WriteString(target[..count], code, prefix, suffix);
        }
        else
        {
            // The code being defined: the previous string followed by its own first byte.
            WriteString(target[..(count - 1)], previous, prefix, suffix);
            target[count - 1] = target[0];
        }

        return count;
    }

    /// <summary>Adds the previous string extended by the current first byte, and applies TIFF's early code-width change.</summary>
    /// <param name="previous">The previous code.</param>
    /// <param name="first">The first byte of the current string.</param>
    /// <param name="lengths">The string lengths.</param>
    /// <param name="prefix">The prefix codes.</param>
    /// <param name="suffix">The final bytes.</param>
    /// <param name="available">The next dictionary entry.</param>
    /// <param name="bits">The code width.</param>
    private static void AddEntry(int previous, byte first, Span<ushort> lengths, Span<short> prefix, Span<byte> suffix, ref int available, ref int bits)
    {
        if (previous < 0 || available >= MaximumCodes)
        {
            return;
        }

        prefix[available] = (short)previous;
        suffix[available] = first;
        lengths[available] = (ushort)(lengths[previous] + 1);
        available++;
        bits += bits < MaximumBits && available == (1 << bits) - 1 ? 1 : 0;
    }

    /// <summary>Writes the string of a dictionary entry, whose length is the target length.</summary>
    /// <param name="target">The destination of exactly the entry's length.</param>
    /// <param name="code">The entry.</param>
    /// <param name="prefix">The prefix codes.</param>
    /// <param name="suffix">The final bytes.</param>
    private static void WriteString(Span<byte> target, int code, ReadOnlySpan<short> prefix, ReadOnlySpan<byte> suffix)
    {
        int position = target.Length - 1;
        while (code >= FirstEntry)
        {
            target[position] = suffix[code];
            position--;
            code = prefix[code];
        }

        target[position] = (byte)code;
    }

    /// <summary>Reads one code of up to 12 bits, the most significant bit first; the caller checks that the bits exist.</summary>
    /// <param name="source">The encoded strip.</param>
    /// <param name="bit">The bit position.</param>
    /// <param name="bits">The code width.</param>
    /// <returns>The code.</returns>
    private static int ReadCode(ReadOnlySpan<byte> source, long bit, int bits)
    {
        const int WindowBits = 24;
        const int MiddleShift = 8;
        const int TopShift = 16;
        const int LastByte = 2;
        int index = (int)(bit / BitsPerByte);
        int window = source[index] << TopShift;
        if (index + 1 < source.Length)
        {
            window |= source[index + 1] << MiddleShift;
            if (index + LastByte < source.Length)
            {
                window |= source[index + LastByte];
            }
        }

        return (window >> (WindowBits - (int)(bit & (BitsPerByte - 1)) - bits)) & ((1 << bits) - 1);
    }
}
