// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from the .NET Foundation WPF XamlText helper at
// https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/System.Xaml/System/Xaml/Parser/XamlText.cs
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics;
using System.Text;

namespace System.Xaml;

/// <summary>Accumulates XAML text while applying the parser's whitespace rules.</summary>
internal sealed class XamlText
{
    /// <summary>The space character.</summary>
    private const char Space = ' ';

    /// <summary>The line-feed character.</summary>
    private const char Newline = '\n';

    /// <summary>The carriage-return character.</summary>
    private const char Return = '\r';

    /// <summary>The tab character.</summary>
    private const char Tab = '\t';

    /// <summary>The opening markup-extension delimiter.</summary>
    private const char OpenCurly = '{';

    /// <summary>The closing markup-extension delimiter.</summary>
    private const char CloseCurly = '}';

    /// <summary>The markup-extension escape prefix.</summary>
    private const string MarkupExtensionEscape = "{}";

    /// <summary>The carriage-return string removed in preserve mode.</summary>
    private const string ReturnString = "\r";

    /// <summary>The first Hangul Jamo code point.</summary>
    private const int HangulJamoMinimum = 0x1100;

    /// <summary>The last Hangul Jamo code point.</summary>
    private const int HangulJamoMaximum = 0x11FF;

    /// <summary>The first CJK radicals code point.</summary>
    private const int CjkRadicalsMinimum = 0x2E80;

    /// <summary>The last CJK radicals code point.</summary>
    private const int CjkRadicalsMaximum = 0x2FD5;

    /// <summary>The first ideographic description code point.</summary>
    private const int IdeographicDescriptionMinimum = 0x2FF0;

    /// <summary>The last ideographic description code point.</summary>
    private const int IdeographicDescriptionMaximum = 0x2FFB;

    /// <summary>The last code point in the Hiragana-through-Hangul compatibility range.</summary>
    private const int HiraganaThroughHangulCompatibilityMaximum = 0x319F;

    /// <summary>The first Hiragana code point.</summary>
    private const int HiraganaMinimum = 0x3040;

    /// <summary>The first Katakana phonetic extensions code point.</summary>
    private const int KatakanaPhoneticExtensionsMinimum = 0x31F0;

    /// <summary>The last Yi code point.</summary>
    private const int YiMaximum = 0xA4CF;

    /// <summary>The first Hangul syllable code point.</summary>
    private const int HangulSyllablesMinimum = 0xAC00;

    /// <summary>The last Hangul syllable code point.</summary>
    private const int HangulSyllablesMaximum = 0xD7A3;

    /// <summary>The first CJK compatibility code point.</summary>
    private const int CjkCompatibilityMinimum = 0xF900;

    /// <summary>The last CJK compatibility code point.</summary>
    private const int CjkCompatibilityMaximum = 0xFAFF;

    /// <summary>The first halfwidth and fullwidth forms code point.</summary>
    private const int HalfwidthFullwidthMinimum = 0xFF00;

    /// <summary>The last halfwidth and fullwidth forms code point.</summary>
    private const int HalfwidthFullwidthMaximum = 0xFFEF;

    /// <summary>The first CJK Extension B code point.</summary>
    private const int CjkExtensionBMinimum = 0x20000;

    /// <summary>The last CJK Extension B code point.</summary>
    private const int CjkExtensionBMaximum = 0x2A6D6;

    /// <summary>The first CJK compatibility supplement code point.</summary>
    private const int CjkCompatibilitySupplementMinimum = 0x2F800;

    /// <summary>The last CJK compatibility supplement code point.</summary>
    private const int CjkCompatibilitySupplementMaximum = 0x2FA1D;

    /// <summary>The bit mask for the payload of a UTF-16 surrogate.</summary>
    private const int SurrogateMask = 0x03FF;

    /// <summary>The number of bits to shift the high-surrogate payload.</summary>
    private const int SurrogateShift = 10;

    /// <summary>The source-compatible offset used when combining a surrogate pair.</summary>
    private const int CanonicalSurrogateOffset = 0x1000;

    /// <summary>The source-compatible whitespace run length eligible for newline suppression.</summary>
    private const int CanonicalNewlineRunLength = 2;

    /// <summary>The East Asian Unicode ranges used by the newline rule.</summary>
    private static readonly CodePointRange[] EastAsianCodePointRanges =
    [
        new(HangulJamoMinimum, HangulJamoMaximum),
        new(CjkRadicalsMinimum, CjkRadicalsMaximum),
        new(IdeographicDescriptionMinimum, IdeographicDescriptionMaximum),
        new(HiraganaMinimum, HiraganaThroughHangulCompatibilityMaximum),
        new(KatakanaPhoneticExtensionsMinimum, YiMaximum),
        new(HangulSyllablesMinimum, HangulSyllablesMaximum),
        new(CjkCompatibilityMinimum, CjkCompatibilityMaximum),
        new(HalfwidthFullwidthMinimum, HalfwidthFullwidthMaximum),
        new(CjkExtensionBMinimum, CjkExtensionBMaximum),
        new(CjkCompatibilitySupplementMinimum, CjkCompatibilitySupplementMaximum),
    ];

    /// <summary>Indicates whether whitespace is preserved.</summary>
    private readonly bool _isSpacePreserve;

    /// <summary>Accumulates the pasted text.</summary>
    private StringBuilder _text;

    /// <summary>Indicates whether all pasted content has been whitespace.</summary>
    private bool _isWhiteSpaceOnly;

    /// <summary>Initializes a new instance of the <see cref="XamlText"/> class.</summary>
    /// <param name="spacePreserve">True to retain text exactly, subject to carriage-return removal.</param>
    internal XamlText(bool spacePreserve)
    {
        _text = new();
        _isSpacePreserve = spacePreserve;
        _isWhiteSpaceOnly = true;
    }

    /// <summary>Gets a value indicating whether no text has been accumulated.</summary>
    public bool IsEmpty => _text.Length == 0;

    /// <summary>Gets the accumulated text.</summary>
    public string Text => _text.ToString();

    /// <summary>Gets the text with an initial markup-extension escape removed.</summary>
    public string AttributeText
    {
        get
        {
            string text = Text;
            return text.StartsWith(MarkupExtensionEscape, StringComparison.Ordinal)
                ? text[MarkupExtensionEscape.Length..]
                : text;
        }
    }

    /// <summary>Gets a value indicating whether whitespace preservation is enabled.</summary>
    public bool IsSpacePreserved => _isSpacePreserve;

    /// <summary>Gets a value indicating whether all pasted content has consisted of whitespace.</summary>
    public bool IsWhiteSpaceOnly => _isWhiteSpaceOnly;

    /// <summary>Gets a value indicating whether the accumulated text begins with a markup-extension opener.</summary>
    public bool LooksLikeAMarkupExtension =>
        _text.Length > 0 && _text[0] == OpenCurly && (_text.Length == 1 || _text[1] != CloseCurly);

    /// <summary>Removes leading spaces, tabs, and line feeds from a string.</summary>
    /// <param name="source">The string to trim.</param>
    /// <returns>The string without those leading characters.</returns>
    internal static string TrimLeadingWhitespace(string source) => source.TrimStart(Space, Tab, Newline);

    /// <summary>Removes trailing spaces, tabs, and line feeds from a string.</summary>
    /// <param name="source">The string to trim.</param>
    /// <returns>The string without those trailing characters.</returns>
    internal static string TrimTrailingWhitespace(string source) => source.TrimEnd(Space, Tab, Newline);

    /// <summary>Determines whether a string contains only XAML whitespace characters.</summary>
    /// <param name="text">The string to inspect.</param>
    /// <returns>True when every character is a space, tab, line feed, or carriage return.</returns>
    internal static bool IsWhitespace(string text)
    {
        for (int index = 0; index < text.Length; index++)
        {
            if (!IsWhitespaceChar(text[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether a character is one of the four XAML whitespace characters.</summary>
    /// <param name="character">The character to inspect.</param>
    /// <returns>True for space, tab, line feed, or carriage return.</returns>
    internal static bool IsWhitespaceChar(char character) =>
        character is Space or Tab or Newline or Return;

    /// <summary>Pastes a text segment using the XAML whitespace rules.</summary>
    /// <param name="text">The segment to append.</param>
    /// <param name="trimLeadingWhitespace">True to omit leading whitespace from this segment.</param>
    /// <param name="convertCRLFtoLF">True to remove carriage returns before appending preserved text.</param>
    internal void Paste(string text, bool trimLeadingWhitespace, bool convertCRLFtoLF = true)
    {
        bool newTextIsWhitespace = IsWhitespace(text);
        if (_isSpacePreserve)
        {
            PastePreservedText(text, convertCRLFtoLF);
        }
        else if (newTextIsWhitespace)
        {
            PasteWhitespaceOnlyText(trimLeadingWhitespace);
        }
        else
        {
            PasteCollapsedText(text, trimLeadingWhitespace);
        }

        _isWhiteSpaceOnly &= newTextIsWhitespace;
    }

    /// <summary>Collapses whitespace runs and removes whitespace at the ends of a text segment.</summary>
    /// <param name="text">The string to normalize.</param>
    /// <returns>The normalized text.</returns>
    private static string CollapseWhitespace(string text)
    {
        StringBuilder result = new(text.Length);
        int firstIndex = 0;
        while (firstIndex < text.Length)
        {
            if (!IsWhitespaceChar(text[firstIndex]))
            {
                _ = result.Append(text[firstIndex]);
                firstIndex++;
                continue;
            }

            int afterRun = FindWhitespaceRunEnd(text, firstIndex);
            if (IsInteriorWhitespaceRun(firstIndex, afterRun, text.Length) && !ShouldSuppressAsianNewline(text, firstIndex, afterRun))
            {
                _ = result.Append(Space);
            }

            firstIndex = afterRun;
        }

        return result.ToString();
    }

    /// <summary>Finds the first character after a contiguous whitespace run.</summary>
    /// <param name="text">The text being scanned.</param>
    /// <param name="startIndex">The first character in the run.</param>
    /// <returns>The index after the run, possibly the string length.</returns>
    private static int FindWhitespaceRunEnd(string text, int startIndex)
    {
        int afterRun = startIndex + 1;
        while (afterRun < text.Length && IsWhitespaceChar(text[afterRun]))
        {
            afterRun++;
        }

        return afterRun;
    }

    /// <summary>Determines whether a whitespace run has non-whitespace text on both sides.</summary>
    /// <param name="startIndex">The first index in the run.</param>
    /// <param name="afterRun">The index following the run.</param>
    /// <param name="textLength">The length of the source text.</param>
    /// <returns>True when the run is internal.</returns>
    private static bool IsInteriorWhitespaceRun(int startIndex, int afterRun, int textLength) =>
        startIndex != 0 && afterRun != textLength;

    /// <summary>Determines whether a single line-feed run should be omitted between East Asian characters.</summary>
    /// <param name="text">The source text.</param>
    /// <param name="startIndex">The first whitespace index.</param>
    /// <param name="afterRun">The index after the whitespace run.</param>
    /// <returns>True when the canonical XAML East Asian newline rule suppresses the space.</returns>
    private static bool ShouldSuppressAsianNewline(string text, int startIndex, int afterRun)
    {
        return text[startIndex] == Newline
            && afterRun - startIndex == CanonicalNewlineRunLength
            && text[startIndex - 1] >= HangulJamoMinimum
            && HasSurroundingEastAsianChars(startIndex, afterRun, text);
    }

    /// <summary>Checks whether East Asian scalar values surround a newline run.</summary>
    /// <param name="start">The first whitespace index.</param>
    /// <param name="end">The index after the whitespace run.</param>
    /// <param name="text">The source text.</param>
    /// <returns>True when both surrounding values belong to a configured range.</returns>
    private static bool HasSurroundingEastAsianChars(int start, int end, string text)
    {
        Debug.Assert(start > 0, "The whitespace run must have preceding text.");
        Debug.Assert(end < text.Length, "The whitespace run must have following text.");

        int beforeValue = GetPreviousScalarValue(start, text);
        return IsEastAsianCodePoint(beforeValue) && IsEastAsianCodePoint(GetNextScalarValue(end, text));
    }

    /// <summary>Reads the scalar immediately before an index, including a surrogate pair.</summary>
    /// <param name="index">The index after the scalar.</param>
    /// <param name="text">The source text.</param>
    /// <returns>The Unicode scalar value.</returns>
    private static int GetPreviousScalarValue(int index, string text)
    {
        int finalCharacterIndex = index - 1;
        return finalCharacterIndex > 0 && char.IsLowSurrogate(text[finalCharacterIndex]) && char.IsHighSurrogate(text[finalCharacterIndex - 1])
            ? ComputeUnicodeScalarValue(text[finalCharacterIndex - 1], text[finalCharacterIndex])
            : text[finalCharacterIndex];
    }

    /// <summary>Reads the scalar at an index, including a surrogate pair.</summary>
    /// <param name="index">The index of the scalar.</param>
    /// <param name="text">The source text.</param>
    /// <returns>The Unicode scalar value.</returns>
    private static int GetNextScalarValue(int index, string text)
    {
        return index + 1 < text.Length && char.IsHighSurrogate(text[index]) && char.IsLowSurrogate(text[index + 1])
            ? ComputeUnicodeScalarValue(text[index], text[index + 1])
            : text[index];
    }

    /// <summary>Computes WPF's historical value for a valid UTF-16 surrogate pair.</summary>
    /// <param name="highSurrogate">The high surrogate.</param>
    /// <param name="lowSurrogate">The low surrogate.</param>
    /// <returns>The source-compatible value used for East Asian range checks.</returns>
    private static int ComputeUnicodeScalarValue(char highSurrogate, char lowSurrogate) =>
        (((highSurrogate & SurrogateMask) << SurrogateShift) | (lowSurrogate & SurrogateMask)) + CanonicalSurrogateOffset;

    /// <summary>Determines whether a scalar belongs to one of the East Asian ranges.</summary>
    /// <param name="unicodeScalarValue">The scalar to inspect.</param>
    /// <returns>True when the scalar belongs to a configured range.</returns>
    private static bool IsEastAsianCodePoint(int unicodeScalarValue)
    {
        foreach (CodePointRange range in EastAsianCodePointRanges)
        {
            if (unicodeScalarValue >= range.Minimum && unicodeScalarValue <= range.Maximum)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Appends text in preserve mode, optionally removing carriage returns.</summary>
    /// <param name="text">The segment to append.</param>
    /// <param name="convertCRLFtoLF">True to remove carriage returns.</param>
    private void PastePreservedText(string text, bool convertCRLFtoLF)
    {
        _ = _text.Append(convertCRLFtoLF ? text.Replace(ReturnString, string.Empty) : text);
    }

    /// <summary>Handles whitespace-only segments in collapse mode.</summary>
    /// <param name="trimLeadingWhitespace">True to omit a leading whitespace segment.</param>
    private void PasteWhitespaceOnlyText(bool trimLeadingWhitespace)
    {
        if (!IsEmpty || trimLeadingWhitespace)
        {
            return;
        }

        _ = _text.Append(Space);
    }

    /// <summary>Normalizes and appends a non-whitespace segment in collapse mode.</summary>
    /// <param name="text">The segment to append.</param>
    /// <param name="trimLeadingWhitespace">True to omit leading whitespace from the segment.</param>
    private void PasteCollapsedText(string text, bool trimLeadingWhitespace)
    {
        bool hasLeadingWhitespace = IsWhitespaceChar(text[0]);
        bool hasTrailingWhitespace = IsWhitespaceChar(text[^1]);
        bool existingTextHasTrailingWhitespace = RemoveWhitespaceOnlyPrefixOrCheckTrailingWhitespace();

        if (hasLeadingWhitespace && !trimLeadingWhitespace && !existingTextHasTrailingWhitespace)
        {
            _ = _text.Append(Space);
        }

        _ = _text.Append(CollapseWhitespace(text));
        if (!hasTrailingWhitespace)
        {
            return;
        }

        _ = _text.Append(Space);
    }

    /// <summary>Clears an accumulated whitespace-only prefix or reports a trailing space.</summary>
    /// <returns>True when existing non-whitespace text ends in a whitespace character.</returns>
    private bool RemoveWhitespaceOnlyPrefixOrCheckTrailingWhitespace()
    {
        if (_text.Length == 0)
        {
            return false;
        }

        if (_isWhiteSpaceOnly)
        {
            _text = new();
            return false;
        }

        return IsWhitespaceChar(_text[^1]);
    }

    /// <summary>Stores the inclusive bounds of an East Asian Unicode range.</summary>
    private readonly struct CodePointRange
    {
        /// <summary>Initializes a new instance of the <see cref="CodePointRange"/> struct.</summary>
        /// <param name="minimum">The first scalar in the range.</param>
        /// <param name="maximum">The last scalar in the range.</param>
        public CodePointRange(int minimum, int maximum)
        {
            Minimum = minimum;
            Maximum = maximum;
        }

        /// <summary>Gets the first scalar in the range.</summary>
        public int Minimum { get; }

        /// <summary>Gets the last scalar in the range.</summary>
        public int Maximum { get; }
    }
}
