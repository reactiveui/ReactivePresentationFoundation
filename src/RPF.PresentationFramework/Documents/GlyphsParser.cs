// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/Glyphs.cs.
using System.Globalization;
using System.Windows.Media;

#nullable disable annotations

namespace System.Windows.Documents;

/// <summary>Parses the <see cref="Glyphs.Indices"/> mini-language into glyph data.</summary>
internal sealed class GlyphsParser
{
    /// <summary>The index of the glyph index value.</summary>
    private const int GlyphIndexValue = 0;

    /// <summary>The index of the advance value.</summary>
    private const int AdvanceValue = 1;

    /// <summary>The index of the horizontal offset value.</summary>
    private const int OffsetXValue = 2;

    /// <summary>The index of the vertical offset value.</summary>
    private const int OffsetYValue = 3;

    /// <summary>The scale from em units to hundredths of an em.</summary>
    private const double EmMultiplier = 100.0;

    /// <summary>The estimated number of glyphs when nothing else is known.</summary>
    private const int DefaultGlyphEstimate = 8;

    /// <summary>The average length of one glyph specification, used to estimate the glyph count.</summary>
    private const int AverageSpecificationLength = 5;

    /// <summary>The number of bits in a caret stop digit.</summary>
    private const int NibbleBits = 4;

    /// <summary>The name of the caret stops property, reported by argument exceptions.</summary>
    private const string CaretStopsName = "CaretStops";

    /// <summary>The message of the exception for a UnicodeString that is too short.</summary>
    private const string UnicodeStringTooShort = "UnicodeString property does not contain enough characters to correspond to the contents of Indices property.";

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

    /// <summary>The glyph being parsed.</summary>
    private ParsedGlyph _current;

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
    internal List<ParsedGlyph> Glyphs => _glyphs;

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

        for (; index < stops.Length; index++)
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
            _glyphs.Capacity = Math.Max(_unicode?.Length ?? DefaultGlyphEstimate, indices.Length / AverageSpecificationLength);
            ParseSpecifications(indices);
        }

        FillRemaining();
    }

    /// <summary>Checks whether a span holds only white space.</summary>
    /// <param name="text">The span.</param>
    /// <returns>True when the span is empty or only white space.</returns>
    private static bool IsEmpty(ReadOnlySpan<char> text)
    {
        foreach (var c in text)
        {
            if (!char.IsWhiteSpace(c))
            {
                return false;
            }
        }

        return true;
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
            throw new ArgumentException("CaretStops string must contain only hexadecimal digits.", CaretStopsName);
        }

        var nibble = int.Parse(digit.ToString(), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        for (var bit = NibbleBits - 1; bit >= 0; bit--)
        {
            if ((nibble & (1 << bit)) != 0)
            {
                SetCaretStop(stops, index);
            }

            index++;
        }

        return index;
    }

    /// <summary>Sets one caret stop.</summary>
    /// <param name="stops">The stops being filled.</param>
    /// <param name="index">The index of the stop.</param>
    private static void SetCaretStop(bool[] stops, int index)
    {
        if (index >= stops.Length)
        {
            throw new ArgumentException(
                "The number of caret stops in CaretStops string must not exceed the number of UTF16 code points by more than 1.",
                CaretStopsName);
        }

        stops[index] = true;
    }

    /// <summary>Parses the characters of the specification, including the end of the text as a terminator.</summary>
    /// <param name="indices">The indices text.</param>
    private void ParseSpecifications(string indices)
    {
        var valueWithinGlyph = 0;
        var valueStart = 0;
        for (var i = 0; i <= indices.Length; i++)
        {
            var c = i < indices.Length ? indices[i] : '\0';
            if (c is ',' or ';' || i == indices.Length)
            {
                InterpretValue(indices.AsSpan(valueStart, i - valueStart), valueWithinGlyph);
                valueWithinGlyph++;
                valueStart = i + 1;
            }

            if (c == ';' || i == indices.Length)
            {
                FinishGlyph();
                valueWithinGlyph = 0;
                valueStart = i + 1;
            }
        }
    }

    /// <summary>Interprets one comma separated value of the current glyph.</summary>
    /// <param name="value">The value text.</param>
    /// <param name="position">The position of the value within the glyph.</param>
    private void InterpretValue(ReadOnlySpan<char> value, int position)
    {
        if (position == GlyphIndexValue)
        {
            ParseIndexValue(value);
        }
        else if (position == AdvanceValue)
        {
            ParseAdvance(value);
        }
        else if (position is OffsetXValue or OffsetYValue)
        {
            ParseOffset(value, position == OffsetXValue);
        }
        else
        {
            throw new ArgumentException("Too many commas in glyph index specification.");
        }
    }

    /// <summary>Parses an offset of the current glyph.</summary>
    /// <param name="value">The value text.</param>
    /// <param name="horizontal">Whether the offset is the horizontal one.</param>
    private void ParseOffset(ReadOnlySpan<char> value, bool horizontal)
    {
        if (IsEmpty(value))
        {
            return;
        }

        var offset = double.Parse(value, provider: CultureInfo.InvariantCulture);
        if (horizontal)
        {
            _current.OffsetX = offset;
        }
        else
        {
            _current.OffsetY = offset;
        }
    }

    /// <summary>Parses the advance width of the current glyph.</summary>
    /// <param name="value">The value text.</param>
    private void ParseAdvance(ReadOnlySpan<char> value)
    {
        if (IsEmpty(value))
        {
            return;
        }

        var advance = double.Parse(value, provider: CultureInfo.InvariantCulture);
        _current.Advance = advance < 0 ? throw new ArgumentException("Cannot have negative Glyph advance width.") : advance;
    }

    /// <summary>Completes the current glyph and moves the character counters.</summary>
    private void FinishGlyph()
    {
        _glyphs.Add(_current);
        _current = default;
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

    /// <summary>Gets the advance of a glyph in hundredths of an em.</summary>
    /// <param name="glyphIndex">The glyph index.</param>
    /// <returns>The advance.</returns>
    private double GetAdvance(ushort glyphIndex)
    {
        var advance = _sideways ? _font.ReadAdvanceHeight(glyphIndex) : _font.ReadAdvanceWidth(glyphIndex);
        return advance * EmMultiplier;
    }

    /// <summary>Gets the glyph for a character.</summary>
    /// <param name="character">The character.</param>
    /// <returns>The glyph index, or zero for a missing code point.</returns>
    private ushort GetGlyph(char character) => _font.CharacterToGlyphMap.TryGetValue(character, out var index) ? index : (ushort)0;

    /// <summary>Records a cluster map entry.</summary>
    /// <param name="index">The character index.</param>
    /// <param name="value">The glyph index.</param>
    private void SetCluster(int index, int value)
    {
        if (index < 0 || index >= _clusterMap.Length)
        {
            throw new ArgumentException(UnicodeStringTooShort);
        }

        _clusterMap[index] = (ushort)value;
    }

    /// <summary>Interprets the glyph index value including an optional cluster prefix.</summary>
    /// <param name="value">The value text.</param>
    private void ParseIndexValue(ReadOnlySpan<char> value)
    {
        var wasInCluster = _inCluster;
        if (!ReadGlyphIndex(value))
        {
            ReadGlyphFromUnicode();
        }

        if (!wasInCluster && _clusterMap is not null)
        {
            MapClusterStart();
        }

        _current.Advance = GetAdvance(_current.GlyphIndex);
    }

    /// <summary>Takes the glyph of the current character when the specification has no glyph index.</summary>
    private void ReadGlyphFromUnicode()
    {
        if (_unicode is not { Length: > 0 })
        {
            throw new ArgumentException("Must have Glyph indices if no Unicode string is specified.");
        }

        if (_unicode.Length <= _characters)
        {
            throw new ArgumentException(UnicodeStringTooShort);
        }

        _current.GlyphIndex = GetGlyph(_unicode[_characters]);
    }

    /// <summary>Fills the cluster map at the start of a cluster, or for a single character.</summary>
    private void MapClusterStart()
    {
        if (!_inCluster)
        {
            SetCluster(_characters, _glyphs.Count);
            return;
        }

        for (var ch = _characters; ch < _characters + _characterClusterSize; ch++)
        {
            SetCluster(ch, _glyphs.Count);
        }
    }

    /// <summary>Reads a glyph index with an optional <c>(chars[:glyphs])</c> prefix.</summary>
    /// <param name="spec">The value text.</param>
    /// <returns>True when a glyph index is present.</returns>
    private bool ReadGlyphIndex(ReadOnlySpan<char> spec)
    {
        var glyphIndexText = spec;
        var open = spec.IndexOf('(');
        if (open != -1)
        {
            glyphIndexText = ReadClusterPrefix(spec, open);
        }

        if (IsEmpty(glyphIndexText))
        {
            return false;
        }

        _current.GlyphIndex = ushort.Parse(glyphIndexText, provider: CultureInfo.InvariantCulture);
        return true;
    }

    /// <summary>Reads the cluster prefix of a glyph index specification.</summary>
    /// <param name="spec">The value text.</param>
    /// <param name="open">The position of the opening bracket.</param>
    /// <returns>The text after the closing bracket.</returns>
    private ReadOnlySpan<char> ReadClusterPrefix(ReadOnlySpan<char> spec, int open)
    {
        if (!IsEmpty(spec[..open]))
        {
            throw new ArgumentException("Must have only spaces before opening bracket in a Glyphs cluster specification.");
        }

        if (_inCluster)
        {
            throw new ArgumentException("Cannot nest Glyphs clusters.");
        }

        var close = spec.IndexOf(')');
        if (close == -1 || close <= open + 1)
        {
            throw new ArgumentException("Cannot find matching bracket in Glyphs cluster specification.");
        }

        var colon = spec.IndexOf(':');
        if (colon == -1)
        {
            _characterClusterSize = int.Parse(spec.Slice(open + 1, close - (open + 1)), provider: CultureInfo.InvariantCulture);
            _glyphClusterSize = 1;
        }
        else
        {
            if (colon <= open + 1 || colon >= close - 1)
            {
                throw new ArgumentException("Colon separator misplaced in Glyphs cluster specification.");
            }

            _characterClusterSize = int.Parse(spec.Slice(open + 1, colon - (open + 1)), provider: CultureInfo.InvariantCulture);
            _glyphClusterSize = int.Parse(spec.Slice(colon + 1, close - (colon + 1)), provider: CultureInfo.InvariantCulture);
        }

        _inCluster = true;
        return spec[(close + 1)..];
    }

    /// <summary>Fills the remaining characters with default one-to-one glyphs.</summary>
    private void FillRemaining()
    {
        if (_unicode is null)
        {
            return;
        }

        // Each remaining character takes one glyph, so the list grows once rather than doubling through copies.
        if (_characters < _unicode.Length)
        {
            _ = _glyphs.EnsureCapacity(_glyphs.Count + _unicode.Length - _characters);
        }

        while (_characters < _unicode.Length)
        {
            if (_inCluster)
            {
                throw new ArgumentException("Must have all glyph indices in a Glyphs cluster.");
            }

            var glyphIndex = GetGlyph(_unicode[_characters]);
            SetCluster(_characters, _glyphs.Count);
            _glyphs.Add(new() { GlyphIndex = glyphIndex, Advance = GetAdvance(glyphIndex) });
            _characters++;
        }
    }
}
