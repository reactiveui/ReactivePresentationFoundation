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
        Span<short> prefix = stackalloc short[MaximumCodes];
        Span<byte> suffix = stackalloc byte[MaximumCodes];
        Span<byte> stack = stackalloc byte[MaximumCodes];
        var output = new byte[length];
        var state = new State();
        while (TryReadCode(source, ref state, out int code))
        {
            if (code == Clear)
            {
                state.Reset();
                continue;
            }

            if (code == End)
            {
                return state.Started && state.Written == length ? output : throw new FormatException(InvalidData);
            }

            int current = code;
            int count = ExpandCode(code, state, prefix, suffix, stack, out byte first);
            if (count > output.Length - state.Written)
            {
                throw new FormatException(InvalidData);
            }

            while (count > 0)
            {
                count--;
                output[state.Written] = stack[count];
                state.Written++;
            }

            AddEntry(prefix, suffix, ref state, first);
            state.Previous = current;
            state.First = first;
        }

        throw new FormatException(InvalidData);
    }

    /// <summary>Reads one most-significant-bit-first code.</summary>
    /// <param name="source">The encoded strip.</param>
    /// <param name="state">The decoder state.</param>
    /// <param name="code">The decoded code.</param>
    /// <returns>Whether a complete code was available.</returns>
    private static bool TryReadCode(ReadOnlySpan<byte> source, ref State state, out int code)
    {
        code = 0;
        if (state.Bit + state.Bits > (long)source.Length * BitsPerByte)
        {
            return false;
        }

        for (int index = 0; index < state.Bits; index++)
        {
            int position = state.Bit + index;
            code = (code << 1) | ((source[position / BitsPerByte] >> (BitsPerByte - 1 - (position % BitsPerByte))) & 1);
        }

        state.Bit += state.Bits;
        return true;
    }

    /// <summary>Expands a code into reversed bytes, including the next-code special case.</summary>
    /// <param name="code">The encoded code.</param>
    /// <param name="state">The current dictionary state.</param>
    /// <param name="prefix">The dictionary prefixes.</param>
    /// <param name="suffix">The dictionary suffixes.</param>
    /// <param name="stack">The reverse output buffer.</param>
    /// <param name="first">The first expanded byte.</param>
    /// <returns>The number of expanded bytes.</returns>
    private static int ExpandCode(int code, State state, ReadOnlySpan<short> prefix, ReadOnlySpan<byte> suffix, Span<byte> stack, out byte first)
    {
        if (!IsValidCode(code, state))
        {
            throw new FormatException(InvalidData);
        }

        int count = 0;
        if (code == state.Available)
        {
            stack[count] = state.First;
            count++;
            code = state.Previous;
        }

        while (code >= Clear)
        {
            if (code < FirstEntry || code >= state.Available || count >= stack.Length)
            {
                throw new FormatException(InvalidData);
            }

            stack[count] = suffix[code];
            count++;
            code = prefix[code];
        }

        if (count >= stack.Length)
        {
            throw new FormatException(InvalidData);
        }

        first = (byte)code;
        stack[count] = first;
        count++;
        return count;
    }

    /// <summary>Checks a code against the active dictionary.</summary>
    /// <param name="code">The encoded code.</param>
    /// <param name="state">The decoder state.</param>
    /// <returns>Whether the code can be expanded.</returns>
    private static bool IsValidCode(int code, State state) =>
        state.Started && code <= state.Available && (code != state.Available || state.Previous >= 0);

    /// <summary>Adds a dictionary entry and applies TIFF's early code-width change.</summary>
    /// <param name="prefix">The dictionary prefixes.</param>
    /// <param name="suffix">The dictionary suffixes.</param>
    /// <param name="state">The decoder state.</param>
    /// <param name="first">The first byte of the current code.</param>
    private static void AddEntry(Span<short> prefix, Span<byte> suffix, ref State state, byte first)
    {
        if (state.Previous < 0 || state.Available >= MaximumCodes)
        {
            return;
        }

        prefix[state.Available] = (short)state.Previous;
        suffix[state.Available] = first;
        state.Available++;
        state.Bits += state.Bits < MaximumBits && state.Available == (1 << state.Bits) - 1 ? 1 : 0;
    }

    /// <summary>Mutable strip-local LZW decoding state.</summary>
    private struct State
    {
        /// <summary>The initial code width.</summary>
        private const int InitialBits = 9;

        /// <summary>Initializes a new instance of the <see cref="State"/> struct.</summary>
        public State()
        {
        }

        /// <summary>Gets or sets the current bit offset.</summary>
        internal int Bit { get; set; }

        /// <summary>Gets or sets the current code width.</summary>
        internal int Bits { get; set; } = InitialBits;

        /// <summary>Gets or sets the next dictionary entry.</summary>
        internal int Available { get; set; } = FirstEntry;

        /// <summary>Gets or sets the previous code.</summary>
        internal int Previous { get; set; } = -1;

        /// <summary>Gets or sets the first byte of the previous code.</summary>
        internal byte First { get; set; }

        /// <summary>Gets or sets the number of expanded bytes.</summary>
        internal int Written { get; set; }

        /// <summary>Gets or sets whether a clear code has been read.</summary>
        internal bool Started { get; set; }

        /// <summary>Clears the dictionary while retaining the stream position and output.</summary>
        internal void Reset()
        {
            Bits = InitialBits;
            Available = FirstEntry;
            Previous = -1;
            Started = true;
        }
    }
}
