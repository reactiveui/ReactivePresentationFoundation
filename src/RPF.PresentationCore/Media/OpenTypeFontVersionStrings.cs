// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace System.Windows.Media;

/// <summary>Reads localized OpenType names in DirectWrite locale order.</summary>
internal static class OpenTypeFontVersionStrings
{
    /// <summary>The SFNT name table tag.</summary>
    private const uint NameTag = 0x6E616D65;

    /// <summary>The common name table header size.</summary>
    private const int HeaderLength = 6;

    /// <summary>The name record byte length.</summary>
    private const int RecordLength = 12;

    /// <summary>The name record count field offset.</summary>
    private const int CountOffset = 2;

    /// <summary>The string-storage start field offset.</summary>
    private const int StorageOffset = 4;

    /// <summary>The encoding field offset within a name record.</summary>
    private const int EncodingOffset = 2;

    /// <summary>The language field offset within a name record.</summary>
    private const int LanguageOffset = 4;

    /// <summary>The name identifier field offset within a name record.</summary>
    private const int NameIdOffset = 6;

    /// <summary>The byte-length field offset within a name record.</summary>
    private const int StringLengthOffset = 8;

    /// <summary>The storage-relative string offset field within a name record.</summary>
    private const int StringOffsetOffset = 10;

    /// <summary>The Unicode platform identifier.</summary>
    private const int UnicodePlatform = 0;

    /// <summary>The Macintosh platform identifier.</summary>
    private const int MacintoshPlatform = 1;

    /// <summary>The Windows platform identifier.</summary>
    private const int WindowsPlatform = 3;

    /// <summary>The highest supported legacy Windows encoding identifier.</summary>
    private const int WindowsLastLegacyEncoding = 5;

    /// <summary>The Windows full-repertoire encoding identifier.</summary>
    private const int WindowsFullEncoding = 10;

    /// <summary>The Windows language identifier ignored by DirectWrite.</summary>
    private const int InvariantWindowsLanguage = 0x007F;

    /// <summary>The locale DirectWrite assigns to Macintosh English.</summary>
    private const string MacintoshEnglishLocale = "en-us";

    /// <summary>Reads the font's localized text for a single name identifier in ordinal locale order.</summary>
    /// <param name="data">The complete standalone SFNT font.</param>
    /// <param name="nameId">The OpenType name identifier to read.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <returns>The matching strings with their locale names, or an empty array when none are present.</returns>
    /// <exception cref="InvalidDataException">The SFNT directory or name record array is malformed.</exception>
    internal static (string LocaleName, string Text)[] Parse(ReadOnlySpan<byte> data, ushort nameId, int directoryOffset = 0)
    {
        var tables = OpenTypeFontMetrics.ReadDirectory(data, directoryOffset);
        return tables.ContainsKey(NameTag)
            ? ReadNames(OpenTypeFontMetrics.GetTable(data, tables, NameTag, HeaderLength), nameId)
            : [];
    }

    /// <summary>Reads matching name records in physical order and emits them in locale order.</summary>
    /// <param name="table">The complete name table.</param>
    /// <param name="nameId">The OpenType name identifier to read.</param>
    /// <returns>The matching localized strings.</returns>
    private static (string LocaleName, string Text)[] ReadNames(ReadOnlySpan<byte> table, ushort nameId)
    {
        var recordsEnd = HeaderLength + (RecordLength * ReadWord(table, CountOffset));
        if (recordsEnd > table.Length)
        {
            throw new InvalidDataException("The OpenType name record array is truncated.");
        }

        var storage = ReadWord(table, StorageOffset);
        var names = new SortedDictionary<string, string>(StringComparer.Ordinal);
        string? macintoshName = null;
        string? unicodeName = null;
        List<(string Locale, string Text)>? scripts = null;
        for (var offset = HeaderLength; offset < recordsEnd; offset += RecordLength)
        {
            var record = table.Slice(offset, RecordLength);
            if (ReadWord(record, NameIdOffset) != nameId || !TryReadName(table, record, storage, out var bytes))
            {
                continue;
            }

            CollectName(names, record, bytes, ref macintoshName, ref unicodeName, ref scripts);
        }

        // The first Macintosh English record, or else the first Unicode platform record, is a fallback for Windows English (United States).
        var fallbackName = macintoshName ?? unicodeName;
        if (fallbackName is not null)
        {
            _ = names.TryAdd(MacintoshEnglishLocale, fallbackName);
        }

        // A Macintosh record of another script or language is listed under the locale of its language unless a Windows record or an earlier record has it.
        if (scripts is not null)
        {
            foreach (var (locale, text) in scripts)
            {
                _ = names.TryAdd(locale, text);
            }
        }

        var result = new (string LocaleName, string Text)[names.Count];
        var index = 0;
        foreach (var (locale, name) in names)
        {
            result[index] = (locale, name);
            index++;
        }

        return result;
    }

    /// <summary>Collects a supported name and preserves the first Macintosh English and Unicode platform fallbacks.</summary>
    /// <param name="names">The names already collected in physical record order.</param>
    /// <param name="record">The complete name record.</param>
    /// <param name="bytes">The encoded name.</param>
    /// <param name="macintoshName">The first Macintosh English name found so far, updated when this record is the first.</param>
    /// <param name="unicodeName">The first Unicode platform name found so far, updated when this record is the first.</param>
    /// <param name="scripts">The names of Macintosh records of other scripts or languages, created on first use.</param>
    private static void CollectName(
        SortedDictionary<string, string> names,
        ReadOnlySpan<byte> record,
        ReadOnlySpan<byte> bytes,
        ref string? macintoshName,
        ref string? unicodeName,
        ref List<(string Locale, string Text)>? scripts)
    {
        var platform = ReadWord(record, 0);
        var encoding = ReadWord(record, EncodingOffset);
        var language = ReadWord(record, LanguageOffset);
        if (IsWindowsName(platform, encoding, language))
        {
            AddWindowsName(names, language, bytes);
        }
        else if (platform == MacintoshPlatform && encoding == 0 && language == 0)
        {
            macintoshName ??= DecodeMacintoshName(bytes, encoding, language);
        }
        else if (platform == MacintoshPlatform)
        {
            AddMacintoshScriptName(ref scripts, encoding, language, bytes);
        }
        else if (platform == UnicodePlatform)
        {
            unicodeName ??= DecodeWindowsName(bytes);
        }
    }

    /// <summary>Checks whether the record identifies a name that DirectWrite considers for Windows locales.</summary>
    /// <param name="platform">The record platform identifier.</param>
    /// <param name="encoding">The record encoding identifier.</param>
    /// <param name="language">The record language identifier.</param>
    /// <returns>Whether the record is a Windows name.</returns>
    private static bool IsWindowsName(ushort platform, ushort encoding, ushort language) =>
        platform == WindowsPlatform && encoding is <= WindowsLastLegacyEncoding or WindowsFullEncoding && language != InvariantWindowsLanguage;

    /// <summary>Adds the first supported Windows record for each of its locale names.</summary>
    /// <param name="names">The names already collected in physical record order.</param>
    /// <param name="language">The Windows language identifier.</param>
    /// <param name="bytes">The encoded name.</param>
    private static void AddWindowsName(SortedDictionary<string, string> names, ushort language, ReadOnlySpan<byte> bytes)
    {
        var locale = OpenTypeWindowsLocaleNames.GetName(language);
        var alias = OpenTypeWindowsLocaleAliases.GetAlias(language);
        if (alias is not null && names.ContainsKey(alias))
        {
            alias = null;
        }

        var addLocale = !names.ContainsKey(locale);
        if (!addLocale && alias is null)
        {
            return;
        }

        var text = DecodeWindowsName(bytes);
        if (addLocale)
        {
            names.Add(locale, text);
        }

        if (alias is null)
        {
            return;
        }

        _ = names.TryAdd(alias, text);
    }

    /// <summary>Reads a string whose declared byte range stays within the name table.</summary>
    /// <param name="table">The complete name table.</param>
    /// <param name="record">The complete name record.</param>
    /// <param name="storage">The start of string storage.</param>
    /// <param name="bytes">The string bytes when its range is valid.</param>
    /// <returns>Whether the string range is valid.</returns>
    private static bool TryReadName(ReadOnlySpan<byte> table, scoped ReadOnlySpan<byte> record, int storage, out ReadOnlySpan<byte> bytes)
    {
        var start = storage + ReadWord(record, StringOffsetOffset);
        var length = ReadWord(record, StringLengthOffset);
        if (start > table.Length || length > table.Length - start)
        {
            bytes = default;
            return false;
        }

        bytes = table.Slice(start, length);
        return true;
    }

    /// <summary>Decodes complete UTF-16 code units up to the first NUL.</summary>
    /// <param name="bytes">The encoded Windows name.</param>
    /// <returns>The visible text, preserving unpaired surrogates.</returns>
    private static string DecodeWindowsName(ReadOnlySpan<byte> bytes)
    {
        var codeUnits = MemoryMarshal.Cast<byte, ushort>(bytes);
        var terminator = codeUnits.IndexOf((ushort)0);
        var length = terminator < 0 ? codeUnits.Length : terminator;

        // DirectWrite preserves the UTF-16 code units, including any unpaired surrogates.
        return string.Create(length, bytes, static (text, source) =>
        {
            for (var index = 0; index < text.Length; index++)
            {
                text[index] = (char)ReadWord(source, index * sizeof(ushort));
            }
        });
    }

    /// <summary>Adds the name of a Macintosh record of a script and language other than English Roman.</summary>
    /// <param name="scripts">The names collected so far, created on first use.</param>
    /// <param name="encoding">The Macintosh script identifier.</param>
    /// <param name="language">The Macintosh language identifier.</param>
    /// <param name="bytes">The encoded name.</param>
    private static void AddMacintoshScriptName(ref List<(string Locale, string Text)>? scripts, ushort encoding, ushort language, ReadOnlySpan<byte> bytes)
    {
        if (OpenTypeMacintoshLanguages.GetLocale(language) is not { } locale || !OpenTypeMacintoshEncodings.CanDecode(encoding, language))
        {
            return;
        }

        if (DecodeMacintoshName(bytes, encoding, language) is not { } text)
        {
            return;
        }

        scripts ??= [];
        scripts.Add((locale, text));
    }

    /// <summary>Decodes a Macintosh name up to its first NUL.</summary>
    /// <param name="bytes">The encoded Macintosh name.</param>
    /// <param name="encoding">The Macintosh script identifier.</param>
    /// <param name="language">The Macintosh language identifier.</param>
    /// <returns>The visible text, or null when the text cannot be decoded.</returns>
    private static string? DecodeMacintoshName(ReadOnlySpan<byte> bytes, ushort encoding, ushort language)
    {
        var terminator = bytes.IndexOf((byte)0);
        return OpenTypeMacintoshEncodings.TryDecodeName(terminator < 0 ? bytes : bytes[..terminator], encoding, language, out var text) ? text : null;
    }

    /// <summary>Reads an unsigned word from validated name table metadata.</summary>
    /// <param name="data">The complete metadata structure.</param>
    /// <param name="offset">The byte offset of the word.</param>
    /// <returns>The decoded word.</returns>
    private static ushort ReadWord(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16BigEndian(data[offset..]);
}
