// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Maps JPEG symbols to canonical Huffman codes.</summary>
internal sealed class JpegHuffmanTable
{
    /// <summary>The number of distinct symbols.</summary>
    private const int SymbolCount = 256;

    /// <summary>The code values by symbol.</summary>
    private readonly int[] _codes = new int[SymbolCount];

    /// <summary>The code lengths by symbol.</summary>
    private readonly int[] _lengths = new int[SymbolCount];

    /// <summary>Initializes a new instance of the <see cref="JpegHuffmanTable"/> class.</summary>
    /// <param name="counts">The number of codes of each length from one to sixteen.</param>
    /// <param name="symbols">The symbols in code order.</param>
    internal JpegHuffmanTable(byte[] counts, byte[] symbols)
    {
        Counts = counts;
        Symbols = symbols;
        var code = 0;
        var index = 0;
        for (var length = 1; length <= counts.Length; length++)
        {
            for (var i = 0; i < counts[length - 1]; i++)
            {
                _codes[symbols[index]] = code++;
                _lengths[symbols[index]] = length;
                index++;
            }

            code <<= 1;
        }
    }

    /// <summary>Gets the code length counts.</summary>
    internal byte[] Counts { get; }

    /// <summary>Gets the symbols in code order.</summary>
    internal byte[] Symbols { get; }

    /// <summary>Writes the code for a symbol.</summary>
    /// <param name="writer">The destination.</param>
    /// <param name="symbol">The symbol.</param>
    internal void Write(JpegBitWriter writer, int symbol)
    {
        var length = _lengths[symbol];
        if (length == 0)
        {
            throw new InvalidOperationException("The JPEG Huffman table does not contain the symbol.");
        }

        writer.WriteBits(_codes[symbol], length);
    }
}
