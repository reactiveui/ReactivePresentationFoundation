// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/sys/adapthuff.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Selects one of the fixed Huffman tables of an alphabet from the statistics of the symbols decoded so far.</summary>
internal sealed partial class JpegXrAdaptiveHuffman
{
    /// <summary>The number 2.</summary>
    private const int Number2 = 2;

    /// <summary>The discriminant distance that switches to a neighbouring table.</summary>
    private const int Threshold = 8;

    /// <summary>The largest magnitude the discriminants keep.</summary>
    private const int Limit = 64;

    /// <summary>The upper bound used for the last table, which cannot switch up.</summary>
    private const int Unbounded = 1 << 30;

    /// <summary>The alphabet size of the four-symbol codes.</summary>
    private const int Four = 4;

    /// <summary>The alphabet size of the five-symbol codes.</summary>
    private const int Five = 5;

    /// <summary>The alphabet size of the six-symbol codes.</summary>
    private const int Six = 6;

    /// <summary>The alphabet size of the seven-symbol codes.</summary>
    private const int Seven = 7;

    /// <summary>The alphabet size of the eight-symbol codes.</summary>
    private const int Eight = 8;

    /// <summary>The alphabet size of the nine-symbol codes.</summary>
    private const int Nine = 9;

    /// <summary>The number of symbols of the alphabet.</summary>
    private readonly int _symbols;

    /// <summary>Whether the discriminants hold statistics since the last reset.</summary>
    private bool _initialized;

    /// <summary>The index of the selected table.</summary>
    private int _tableIndex;

    /// <summary>The lower discriminant bound that switches to the previous table.</summary>
    private int _lowerBound;

    /// <summary>The upper discriminant bound that switches to the next table.</summary>
    private int _upperBound;

    /// <summary>Initializes a new instance of the <see cref="JpegXrAdaptiveHuffman"/> class.</summary>
    /// <param name="symbols">The number of symbols of the alphabet.</param>
    internal JpegXrAdaptiveHuffman(int symbols)
    {
        _symbols = symbols;
        Table = Table4;
    }

    /// <summary>Gets the decode table of the selected code.</summary>
    internal short[] Table { get; private set; }

    /// <summary>Gets the encoder code table of the alphabet: the symbol count, then a code and length pair per symbol, per table.</summary>
    internal int[] EncodeTable { get; private set; } = Codes4;

    /// <summary>Gets the offset of the selected table in <see cref="EncodeTable"/>.</summary>
    internal int EncodeOffset { get; private set; }

    /// <summary>Gets or sets the first discriminant.</summary>
    internal int Discriminant { get; set; }

    /// <summary>Gets or sets the second discriminant.</summary>
    internal int Discriminant1 { get; set; }

    /// <summary>Gets the deltas the first discriminant moves by for each symbol.</summary>
    internal int[] Delta { get; private set; } = [];

    /// <summary>Gets the offset of the selected row in <see cref="Delta"/>.</summary>
    internal int DeltaOffset { get; private set; }

    /// <summary>Gets the deltas the second discriminant moves by for each symbol.</summary>
    internal int[] Delta1 { get; private set; } = [];

    /// <summary>Gets the offset of the selected row in <see cref="Delta1"/>.</summary>
    internal int Delta1Offset { get; private set; }

    /// <summary>Forgets the statistics, so the next adaptation starts from the default table.</summary>
    internal void Reset() => _initialized = false;

    /// <summary>Returns the code of a symbol in the selected encoder table.</summary>
    /// <param name="symbol">The symbol.</param>
    /// <returns>The code.</returns>
    internal int Code(int symbol) => EncodeTable[EncodeOffset + (symbol << 1) + 1];

    /// <summary>Returns the code length of a symbol in the selected encoder table.</summary>
    /// <param name="symbol">The symbol.</param>
    /// <returns>The code length in bits.</returns>
    internal int CodeLength(int symbol) => EncodeTable[EncodeOffset + (symbol << 1) + Number2];

    /// <summary>Adds the first discriminant delta of a decoded symbol.</summary>
    /// <param name="symbol">The symbol.</param>
    internal void Update(int symbol) => Discriminant += Delta[DeltaOffset + symbol];

    /// <summary>Adds both discriminant deltas of a decoded symbol.</summary>
    /// <param name="symbol">The symbol.</param>
    internal void UpdateBoth(int symbol)
    {
        Discriminant += Delta[DeltaOffset + symbol];
        Discriminant1 += Delta1[Delta1Offset + symbol];
    }

    /// <summary>Selects the table for the statistics gathered since the last adaptation.</summary>
    internal void Adapt()
    {
        var symbols = _symbols;
        var second = SecondDiscriminant[symbols];
        if (!_initialized)
        {
            _initialized = true;
            Discriminant = 0;
            Discriminant1 = 0;
            _tableIndex = second ? 1 : 0;
        }

        var low = Discriminant;
        var high = second ? Discriminant1 : Discriminant;
        if (low < _lowerBound || high > _upperBound)
        {
            _tableIndex += low < _lowerBound ? -1 : 1;
            Discriminant = 0;
            Discriminant1 = 0;
        }

        Discriminant = Math.Clamp(Discriminant, -Limit, Limit);
        Discriminant1 = Math.Clamp(Discriminant1, -Limit, Limit);
        var t = _tableIndex;
        var count = TableCounts[symbols];
        _lowerBound = t == 0 ? int.MinValue : -Threshold;
        _upperBound = t == count - 1 ? Unbounded : Threshold;
        SelectTable(t, count);
    }

    /// <summary>Returns the decode table of an alphabet.</summary>
    /// <param name="symbols">The number of symbols of the alphabet.</param>
    /// <param name="t">The table index.</param>
    /// <returns>The decode table.</returns>
    private static short[] DecodeTable(int symbols, int t) => symbols switch
    {
        Four => Table4,
        Five => Table5[t],
        Six => Table6[t],
        Seven => Table7[t],
        Eight => Table8,
        Nine => Table9[t],
        _ => Table12[t],
    };

    /// <summary>Returns the encoder code tables of an alphabet.</summary>
    /// <param name="symbols">The number of symbols of the alphabet.</param>
    /// <returns>The code tables.</returns>
    private static int[] CodeTable(int symbols) => symbols switch
    {
        Four => Codes4,
        Five => Codes5,
        Six => Codes6,
        Seven => Codes7,
        Eight => Codes8,
        Nine => Codes9,
        _ => Codes12,
    };

    /// <summary>Returns the discriminant deltas of an alphabet.</summary>
    /// <param name="symbols">The number of symbols of the alphabet.</param>
    /// <returns>The delta table, or <see langword="null"/> for an alphabet with a single table.</returns>
    private static int[]? DeltaTable(int symbols) => symbols switch
    {
        Four or Eight => null,
        Five => Delta5,
        Six => Delta6,
        Seven => Delta7,
        Nine => Delta9,
        _ => Delta12,
    };

    /// <summary>Selects the decode table and deltas of a table index.</summary>
    /// <param name="t">The table index.</param>
    /// <param name="count">The number of tables of the alphabet.</param>
    private void SelectTable(int t, int count)
    {
        var symbols = _symbols;
        Table = DecodeTable(symbols, t);
        EncodeTable = CodeTable(symbols);
        EncodeOffset = symbols is Four or Eight ? 0 : ((symbols * Number2) + 1) * t;
        var delta = DeltaTable(symbols);
        if (delta is null)
        {
            return;
        }

        if (symbols is Five or Seven or Nine)
        {
            SetDelta(delta, 0);
            return;
        }

        SetDelta(delta, (t - 1 + (t == 0 ? 1 : 0)) * symbols);
        SetDelta1(delta, symbols * (t - (t + 1 == count ? 1 : 0)));
    }

    /// <summary>Selects the first discriminant deltas.</summary>
    /// <param name="delta">The delta table.</param>
    /// <param name="offset">The offset of the selected row.</param>
    private void SetDelta(int[] delta, int offset)
    {
        Delta = delta;
        DeltaOffset = offset;
    }

    /// <summary>Selects the second discriminant deltas.</summary>
    /// <param name="delta">The delta table.</param>
    /// <param name="offset">The offset of the selected row.</param>
    private void SetDelta1(int[] delta, int offset)
    {
        Delta1 = delta;
        Delta1Offset = offset;
    }
}
