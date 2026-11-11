// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Media;

#nullable disable annotations

namespace System.Windows.Documents;

/// <summary>Parses the <see cref="Glyphs.Indices"/> mini-language into glyph data.</summary>
internal sealed class GlyphsParser
{
    /// <summary>The number of values allowed in one glyph specification.</summary>
    private const int MaxValuesPerGlyph = 4;

    /// <summary>The number of caret stop flags carried by each hexadecimal digit.</summary>
    private const int StopsPerNibble = 4;

    /// <summary>The scale from em units to hundredths of an em.</summary>
    private const double EmMultiplier = 100.0;

    /// <summary>The font face used for lookups.</summary>
    private readonly GlyphTypeface _font;

    /// <summary>The Unicode string, or null.</summary>
    private readonly string _unicode;

    /// <summary>A value indicating whether glyphs are sideways.</summary>
    private readonly bool _sideways;

    /// <summary>The parsed glyphs.</summary>
    private readonly List<ParsedGlyph> _glyphs = [];

    /// <summary>The cluster map, or null when there is no Unicode string.</summary>
    private readonly ushort[] _clusterMap;

    /// <summary>The number of characters consumed.</summary>
    private int _characters;

    /// <summary>The character cluster size.</summary>
    private int _characterClusterSize = 1;

    /// <summary>The remaining glyph cluster size.</summary>
    private int _glyphClusterSize = 1;

    /// <summary>A value indicating whether parsing is inside a cluster.</summary>
    private bool _inCluster;

    /// <summary>Initializes a new instance of the <see cref="GlyphsParser"/> class.</summary>
    /// <param name="font">The font face.</param>
    /// <param name="unicode">The Unicode string.</param>
    /// <param name="sideways">Whether glyphs are sideways.</param>
    internal GlyphsParser(GlyphTypeface font, string unicode, bool sideways)
    {
        _font = font;
        _unicode = unicode;
        _sideways = sideways;
        _clusterMap = string.IsNullOrEmpty(unicode) ? null : new ushort[unicode.Length];
    }

    /// <summary>Gets the parsed glyphs.</summary>
    internal IReadOnlyList<ParsedGlyph> Glyphs => _glyphs;

    /// <summary>Gets the cluster map, or null.</summary>
    internal ushort[] ClusterMap => _clusterMap;

    /// <summary>Parses the caret stop string.</summary>
    /// <param name="text">The hexadecimal caret stop text.</param>
    /// <param name="count">The number of caret stops required.</param>
    /// <returns>The caret stops, or an empty array when there is no specification.</returns>
    internal static bool[] ParseCaretStops(string text, int count)
    {
        if (string.IsNullOrEmpty(text))
        {
            return [];
        }

        var stops = new bool[count];
        var index = 0;
        foreach (var c in text)
        {
            if (!char.IsWhiteSpace(c))
            {
                index = ApplyNibble(stops, index, c);
            }
        }

        for (; index < count; index++)
        {
            stops[index] = true;
        }

        return stops;
    }

    /// <summary>Parses the indices specification.</summary>
    /// <param name="indices">The indices text.</param>
    internal void Parse(string indices)
    {
        if (!string.IsNullOrEmpty(indices))
        {
            foreach (var spec in indices.Split(';'))
            {
                ParseGlyph(spec);
            }
        }

        FillRemaining();
    }

    /// <summary>Applies one hexadecimal digit to the caret stops.</summary>
    /// <param name="stops">The stops being filled.</param>
    /// <param name="index">The index of the first stop to set.</param>
    /// <param name="digit">The hexadecimal digit.</param>
    /// <returns>The next stop index.</returns>
    private static int ApplyNibble(bool[] stops, int index, char digit)
    {
        if (!char.IsAsciiHexDigit(digit))
        {
            throw new ArgumentException("CaretStops must contain only hexadecimal digits.", "CaretStops");
        }

        var nibble = int.Parse(digit.ToString(), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        for (var bit = StopsPerNibble - 1; bit >= 0; bit--)
        {
            if ((nibble & (1 << bit)) != 0)
            {
                if (index >= stops.Length)
                {
                    throw new ArgumentException("CaretStops length must correspond to UnicodeString.", "CaretStops");
                }

                stops[index] = true;
            }

            index++;
        }

        return index;
    }

    /// <summary>Gets the advance of a glyph in hundredths of an em.</summary>
    /// <param name="glyphIndex">The glyph index.</param>
    /// <returns>The advance.</returns>
    private double GetAdvance(ushort glyphIndex)
    {
        var advance = _sideways ? _font.AdvanceHeights[glyphIndex] : _font.AdvanceWidths[glyphIndex];
        return advance * EmMultiplier;
    }

    /// <summary>Gets the glyph for a character.</summary>
    /// <param name="character">The character.</param>
    /// <returns>The glyph index, or zero.</returns>
    private ushort GetGlyph(char character) => _font.CharacterToGlyphMap.TryGetValue(character, out var index) ? index : (ushort)0;

    /// <summary>Records a cluster map entry.</summary>
    /// <param name="index">The character index.</param>
    /// <param name="value">The glyph index.</param>
    private void SetCluster(int index, int value)
    {
        if (_clusterMap is null || index < 0 || index >= _clusterMap.Length)
        {
            throw new ArgumentException("The UnicodeString is too short for the cluster specification.");
        }

        _clusterMap[index] = (ushort)value;
    }

    /// <summary>Parses one glyph specification.</summary>
    /// <param name="spec">The comma separated specification.</param>
    private void ParseGlyph(string spec)
    {
        var values = spec.Split(',');
        if (values.Length > MaxValuesPerGlyph)
        {
            throw new ArgumentException("Too many commas in a glyph specification.");
        }

        var glyph = new ParsedGlyph();
        ParseIndexValue(values[0], glyph);
        if (values.Length > 1 && !string.IsNullOrWhiteSpace(values[1]))
        {
            glyph.Advance = double.Parse(values[1], CultureInfo.InvariantCulture);
            if (glyph.Advance < 0)
            {
                throw new ArgumentException("Advance width cannot be negative.");
            }
        }

        if (values.Length > 2 && !string.IsNullOrWhiteSpace(values[2]))
        {
            glyph.OffsetX = double.Parse(values[2], CultureInfo.InvariantCulture);
        }

        if (values.Length > MaxValuesPerGlyph - 1 && !string.IsNullOrWhiteSpace(values[3]))
        {
            glyph.OffsetY = double.Parse(values[3], CultureInfo.InvariantCulture);
        }

        _glyphs.Add(glyph);
        AdvanceCounters();
    }

    /// <summary>Moves the cluster and character counters after a glyph.</summary>
    private void AdvanceCounters()
    {
        if (!_inCluster)
        {
            _characters++;
            return;
        }

        _glyphClusterSize--;
        if (_glyphClusterSize != 0)
        {
            return;
        }

        _characters += _characterClusterSize;
        _inCluster = false;
    }

    /// <summary>Gets the default glyph of the current character.</summary>
    /// <returns>The glyph index.</returns>
    private ushort GlyphFromUnicode()
    {
        ArgumentException.ThrowIfNullOrEmpty(_unicode);

        if (_unicode.Length <= _characters)
        {
            throw new ArgumentException("The UnicodeString is too short.");
        }

        return GetGlyph(_unicode[_characters]);
    }

    /// <summary>Interprets the glyph index value including an optional cluster prefix.</summary>
    /// <param name="value">The value text.</param>
    /// <param name="glyph">The glyph being filled.</param>
    private void ParseIndexValue(string value, ParsedGlyph glyph)
    {
        var wasInCluster = _inCluster;
        var text = ReadClusterPrefix(value);
        glyph.GlyphIndex = string.IsNullOrWhiteSpace(text) ? GlyphFromUnicode() : ushort.Parse(text, CultureInfo.InvariantCulture);

        if (!wasInCluster && _clusterMap is not null)
        {
            var count = _inCluster ? _characterClusterSize : 1;
            for (var ch = _characters; ch < _characters + count; ch++)
            {
                SetCluster(ch, _glyphs.Count);
            }
        }

        glyph.Advance = GetAdvance(glyph.GlyphIndex);
    }

    /// <summary>Reads an optional <c>(chars[:glyphs])</c> prefix.</summary>
    /// <param name="value">The value text.</param>
    /// <returns>The remaining glyph index text.</returns>
    private string ReadClusterPrefix(string value)
    {
        var open = value.IndexOf('(', StringComparison.Ordinal);
        if (open < 0)
        {
            return value;
        }

        if (!string.IsNullOrWhiteSpace(value[..open]))
        {
            throw new ArgumentException("Unexpected characters before the cluster bracket.");
        }

        if (_inCluster)
        {
            throw new ArgumentException("Clusters cannot be nested.");
        }

        var close = value.IndexOf(')', StringComparison.Ordinal);
        if (close <= open + 1)
        {
            throw new ArgumentException("The cluster has no matching bracket.");
        }

        var colon = value.IndexOf(':', StringComparison.Ordinal);
        if (colon < 0)
        {
            _characterClusterSize = int.Parse(value.AsSpan(open + 1, close - open - 1), provider: CultureInfo.InvariantCulture);
            _glyphClusterSize = 1;
        }
        else
        {
            if (colon <= open + 1 || colon >= close - 1)
            {
                throw new ArgumentException("The cluster separator is misplaced.");
            }

            _characterClusterSize = int.Parse(value.AsSpan(open + 1, colon - open - 1), provider: CultureInfo.InvariantCulture);
            _glyphClusterSize = int.Parse(value.AsSpan(colon + 1, close - colon - 1), provider: CultureInfo.InvariantCulture);
        }

        _inCluster = true;
        return value[(close + 1)..];
    }

    /// <summary>Fills the remaining characters with default one-to-one glyphs.</summary>
    private void FillRemaining()
    {
        if (_unicode is null)
        {
            return;
        }

        while (_characters < _unicode.Length)
        {
            if (_inCluster)
            {
                throw new ArgumentException("A glyph index is required within a cluster.");
            }

            var glyphIndex = GetGlyph(_unicode[_characters]);
            SetCluster(_characters, _glyphs.Count);
            _glyphs.Add(new ParsedGlyph { GlyphIndex = glyphIndex, Advance = GetAdvance(glyphIndex) });
            _characters++;
        }
    }
}
