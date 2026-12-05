// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;

namespace System.Windows.Media;

/// <summary>
/// Decodes the text of Macintosh name records and the codes of Macintosh character maps. The single-byte scripts use the built-in tables of
/// <see cref="OpenTypeMacintoshTables"/>, so the result does not depend on the code pages of the host; the double-byte scripts use the
/// matching code page of the host and are skipped when the host has none.
/// </summary>
internal static class OpenTypeMacintoshEncodings
{
    /// <summary>The language identifier that stands for a language-independent map.</summary>
    internal const int NoLanguage = -1;

    /// <summary>The Macintosh Roman script identifier.</summary>
    private const int RomanScript = 0;

    /// <summary>The Macintosh Japanese script identifier.</summary>
    private const int JapaneseScript = 1;

    /// <summary>The Macintosh Traditional Chinese script identifier.</summary>
    private const int TraditionalChineseScript = 2;

    /// <summary>The Macintosh Korean script identifier.</summary>
    private const int KoreanScript = 3;

    /// <summary>The Macintosh Arabic script identifier.</summary>
    private const int ArabicScript = 4;

    /// <summary>The Macintosh Hebrew script identifier.</summary>
    private const int HebrewScript = 5;

    /// <summary>The Macintosh Greek script identifier.</summary>
    private const int GreekScript = 6;

    /// <summary>The Macintosh Russian (Cyrillic) script identifier.</summary>
    private const int CyrillicScript = 7;

    /// <summary>The Macintosh Thai script identifier.</summary>
    private const int ThaiScript = 21;

    /// <summary>The Macintosh Simplified Chinese script identifier.</summary>
    private const int SimplifiedChineseScript = 25;

    /// <summary>The Macintosh Slavic (Central European) script identifier.</summary>
    private const int SlavicScript = 29;

    /// <summary>The Macintosh language identifier of Icelandic.</summary>
    private const int IcelandicLanguage = 15;

    /// <summary>The Macintosh language identifier of Turkish.</summary>
    private const int TurkishLanguage = 17;

    /// <summary>The Macintosh language identifier of Croatian.</summary>
    private const int CroatianLanguage = 18;

    /// <summary>The Macintosh language identifier of Romanian.</summary>
    private const int RomanianLanguage = 37;

    /// <summary>The code page of Macintosh Japanese.</summary>
    private const int JapaneseCodePage = 10_001;

    /// <summary>The code page of Macintosh Traditional Chinese.</summary>
    private const int TraditionalChineseCodePage = 10_002;

    /// <summary>The code page of Macintosh Korean.</summary>
    private const int KoreanCodePage = 10_003;

    /// <summary>The code page of Macintosh Simplified Chinese.</summary>
    private const int SimplifiedChineseCodePage = 10_008;

    /// <summary>The first byte of the upper half of a single-byte encoding.</summary>
    private const int FirstUpperByte = 0x80;

    /// <summary>The last lead byte of the Macintosh Japanese encoding in its first range.</summary>
    private const int JapaneseFirstRangeEnd = 0x9F;

    /// <summary>The first lead byte of the Macintosh Japanese encoding in its second range.</summary>
    private const int JapaneseSecondRangeStart = 0xE0;

    /// <summary>The last lead byte of the Macintosh Japanese encoding in its second range.</summary>
    private const int JapaneseSecondRangeEnd = 0xFC;

    /// <summary>The last lead byte of the other double-byte encodings.</summary>
    private const int DoubleByteLastLead = 0xFE;

    /// <summary>The character a table holds for a byte the encoding does not define.</summary>
    private const char UndefinedCharacter = '￿';

    /// <summary>The character decoded text holds for a byte the encoding does not define.</summary>
    private const char ReplacementCharacter = '�';

    /// <summary>Gets the built-in table of a Macintosh script and language.</summary>
    /// <param name="encoding">The Macintosh script identifier.</param>
    /// <param name="language">The Macintosh language identifier, or <see cref="NoLanguage"/>.</param>
    /// <returns>The table identifier of <see cref="OpenTypeMacintoshTables"/>, or -1 when the script is not a supported single-byte script.</returns>
    internal static int GetTable(int encoding, int language) => encoding switch
    {
        RomanScript => GetRomanTable(language),
        ArabicScript => OpenTypeMacintoshTables.Arabic,
        HebrewScript => OpenTypeMacintoshTables.Hebrew,
        GreekScript => OpenTypeMacintoshTables.Greek,
        CyrillicScript => OpenTypeMacintoshTables.Cyrillic,
        ThaiScript => OpenTypeMacintoshTables.Thai,
        SlavicScript => OpenTypeMacintoshTables.CentralEuropean,
        _ => -1,
    };

    /// <summary>Gets the code page that decodes the codes of a Macintosh script and language.</summary>
    /// <param name="encoding">The Macintosh script identifier.</param>
    /// <param name="language">The Macintosh language identifier, or <see cref="NoLanguage"/>.</param>
    /// <returns>A negative value that identifies a built-in table (see <see cref="TryGetTable"/>), the .NET code page of a double-byte script, or zero when the script is not supported.</returns>
    internal static int GetCodePage(int encoding, int language)
    {
        var table = GetTable(encoding, language);
        return table >= 0 ? -1 - table : GetDoubleByteCodePage(encoding);
    }

    /// <summary>Gets the built-in table that a code page value of <see cref="GetCodePage"/> identifies.</summary>
    /// <param name="codePage">The value of <see cref="GetCodePage"/>.</param>
    /// <param name="table">The table identifier.</param>
    /// <returns>Whether the value identifies a built-in table.</returns>
    internal static bool TryGetTable(int codePage, out int table)
    {
        table = -1 - codePage;
        return codePage < 0;
    }

    /// <summary>Converts a byte of a single-byte encoding to a Unicode code unit.</summary>
    /// <param name="table">The table identifier.</param>
    /// <param name="code">The byte.</param>
    /// <param name="character">The character.</param>
    /// <returns>Whether the encoding defines the byte.</returns>
    internal static bool TryDecode(int table, int code, out char character)
    {
        character = (char)code;
        if (code < FirstUpperByte)
        {
            return true;
        }

        character = OpenTypeMacintoshTables.Get(table)[code - FirstUpperByte];
        return character != UndefinedCharacter;
    }

    /// <summary>Checks whether the text of a Macintosh name record of a script and language can be decoded.</summary>
    /// <param name="encoding">The Macintosh script identifier.</param>
    /// <param name="language">The Macintosh language identifier.</param>
    /// <returns>Whether the script has a built-in table, or a double-byte script has a code page on the host.</returns>
    internal static bool CanDecode(int encoding, int language) => GetTable(encoding, language) >= 0 || GetDoubleByteEncoding(encoding) is not null;

    /// <summary>Decodes the text of a Macintosh name record.</summary>
    /// <param name="bytes">The encoded text.</param>
    /// <param name="encoding">The Macintosh script identifier.</param>
    /// <param name="language">The Macintosh language identifier.</param>
    /// <param name="text">The text; a byte the encoding does not define becomes U+FFFD.</param>
    /// <returns>Whether the text could be decoded; a double-byte text that ends inside a character, or has no code page on the host, is skipped.</returns>
    internal static bool TryDecodeName(ReadOnlySpan<byte> bytes, int encoding, int language, out string text)
    {
        text = string.Empty;
        var table = GetTable(encoding, language);
        if (table >= 0)
        {
            text = string.Create(bytes.Length, new NameBytes(bytes, table), static (chars, state) =>
            {
                for (var index = 0; index < chars.Length; index++)
                {
                    chars[index] = TryDecode(state.Table, state.Bytes[index], out var character) ? character : ReplacementCharacter;
                }
            });
            return true;
        }

        var host = GetDoubleByteEncoding(encoding);
        if (host is null || EndsInsideCharacter(bytes, encoding))
        {
            return false;
        }

        text = host.GetString(bytes);
        return true;
    }

    /// <summary>Decodes the text of a Macintosh Roman name record of the English language.</summary>
    /// <param name="bytes">The encoded text.</param>
    /// <returns>The text.</returns>
    internal static string DecodeRoman(ReadOnlySpan<byte> bytes)
    {
        _ = TryDecodeName(bytes, RomanScript, 0, out var text);
        return text;
    }

    /// <summary>Gets the Roman table of a language.</summary>
    /// <param name="language">The Macintosh language identifier.</param>
    /// <returns>The table of the Roman variant of the language.</returns>
    private static int GetRomanTable(int language) => language switch
    {
        IcelandicLanguage => OpenTypeMacintoshTables.Icelandic,
        TurkishLanguage => OpenTypeMacintoshTables.Turkish,
        CroatianLanguage => OpenTypeMacintoshTables.Croatian,
        RomanianLanguage => OpenTypeMacintoshTables.Romanian,
        _ => OpenTypeMacintoshTables.Roman,
    };

    /// <summary>Gets the code page of a double-byte Macintosh script.</summary>
    /// <param name="encoding">The Macintosh script identifier.</param>
    /// <returns>The .NET code page, or zero.</returns>
    private static int GetDoubleByteCodePage(int encoding) => encoding switch
    {
        JapaneseScript => JapaneseCodePage,
        TraditionalChineseScript => TraditionalChineseCodePage,
        KoreanScript => KoreanCodePage,
        SimplifiedChineseScript => SimplifiedChineseCodePage,
        _ => 0,
    };

    /// <summary>Gets the host encoding of a double-byte Macintosh script.</summary>
    /// <param name="encoding">The Macintosh script identifier.</param>
    /// <returns>The encoding, or null when the script is not a double-byte script or the host has no code page for it.</returns>
    private static Encoding? GetDoubleByteEncoding(int encoding)
    {
        var codePage = GetDoubleByteCodePage(encoding);
        return codePage == 0 ? null : CodePagesEncodingProvider.Instance.GetEncoding(codePage);
    }

    /// <summary>Checks whether the last character of a double-byte text lacks its trail byte.</summary>
    /// <param name="bytes">The encoded text.</param>
    /// <param name="encoding">The Macintosh script identifier.</param>
    /// <returns>Whether the text ends with a lead byte that starts a two-byte character.</returns>
    private static bool EndsInsideCharacter(ReadOnlySpan<byte> bytes, int encoding)
    {
        var index = 0;
        while (index < bytes.Length)
        {
            if (IsLeadByte(encoding, bytes[index]))
            {
                if (index == bytes.Length - 1)
                {
                    return true;
                }

                index++;
            }

            index++;
        }

        return false;
    }

    /// <summary>Checks whether a byte starts a two-byte character of a double-byte script.</summary>
    /// <param name="encoding">The Macintosh script identifier.</param>
    /// <param name="value">The byte.</param>
    /// <returns>Whether the byte lies in a lead-byte range of the script.</returns>
    private static bool IsLeadByte(int encoding, byte value) => encoding == JapaneseScript
        ? value is >= FirstUpperByte and <= JapaneseFirstRangeEnd or >= JapaneseSecondRangeStart and <= JapaneseSecondRangeEnd
        : value is >= FirstUpperByte and <= DoubleByteLastLead;

    /// <summary>The bytes of a name and the table that decodes them.</summary>
    /// <param name="bytes">The encoded text.</param>
    /// <param name="table">The table identifier.</param>
    private readonly ref struct NameBytes(ReadOnlySpan<byte> bytes, int table)
    {
        /// <summary>Gets the encoded text.</summary>
        public ReadOnlySpan<byte> Bytes { get; } = bytes;

        /// <summary>Gets the table identifier.</summary>
        public int Table { get; } = table;
    }
}
