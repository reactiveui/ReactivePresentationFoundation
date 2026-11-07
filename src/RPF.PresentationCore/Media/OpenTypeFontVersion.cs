// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace System.Windows.Media;

/// <summary>Reads the version name for fonts whose version text does not depend on locale selection.</summary>
internal static class OpenTypeFontVersion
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

    /// <summary>The version string name identifier.</summary>
    private const int VersionNameId = 5;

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

    /// <summary>The Windows language identifier corresponding to Macintosh English.</summary>
    private const int EnglishUnitedStates = 0x0409;

    /// <summary>The Macintosh Roman code page.</summary>
    private const int MacintoshRomanCodePage = 10_000;

    /// <summary>Reads the invariant floating-point suffix of the selected version name.</summary>
    /// <param name="data">The complete standalone SFNT font.</param>
    /// <returns>The parsed version, or zero when the name is absent or cannot be parsed.</returns>
    /// <exception cref="InvalidDataException">The SFNT directory or name record array is malformed.</exception>
    /// <exception cref="NotSupportedException">The font container is unsupported or the version text depends on locale selection.</exception>
    internal static double Parse(ReadOnlySpan<byte> data)
    {
        var tables = OpenTypeFontMetrics.ReadDirectory(data);
        if (!tables.ContainsKey(NameTag))
        {
            return 0;
        }

        var table = OpenTypeFontMetrics.GetTable(data, tables, NameTag, HeaderLength);
        return ParseVersion(DecodeName(SelectNames(table)));
    }

    /// <summary>Finds the end of the fixed-length name record array.</summary>
    /// <param name="table">The complete name table.</param>
    /// <returns>The first byte offset after the record array.</returns>
    /// <exception cref="InvalidDataException">The record array is truncated.</exception>
    private static int GetRecordsEnd(ReadOnlySpan<byte> table)
    {
        var count = ReadWord(table, CountOffset);
        var recordsEnd = HeaderLength + (RecordLength * count);
        if (recordsEnd > table.Length)
        {
            throw new InvalidDataException("The OpenType name record array is truncated.");
        }

        return recordsEnd;
    }

    /// <summary>Selects the first supported version name per locale.</summary>
    /// <param name="table">The complete name table.</param>
    /// <returns>The supported name records and their locale information.</returns>
    private static SelectedNames SelectNames(ReadOnlySpan<byte> table)
    {
        var recordsEnd = GetRecordsEnd(table);
        var storage = ReadWord(table, StorageOffset);
        var windowsLanguages = new HashSet<ushort>();
        ReadOnlySpan<byte> windowsName = default;
        ReadOnlySpan<byte> macintoshName = default;
        var hasMacintoshName = false;
        for (var offset = HeaderLength; offset < recordsEnd; offset += RecordLength)
        {
            var record = table.Slice(offset, RecordLength);
            if (ReadWord(record, NameIdOffset) != VersionNameId || !TryReadName(table, record, storage, out var bytes))
            {
                continue;
            }

            var platform = ReadWord(record, 0);
            var encoding = ReadWord(record, EncodingOffset);
            var language = ReadWord(record, LanguageOffset);
            if (IsWindowsName(platform, encoding, language) && windowsLanguages.Add(language))
            {
                windowsName = SelectWindowsName(windowsName, bytes, windowsLanguages.Count);
            }
            else if (platform == MacintoshPlatform && encoding == 0 && language == 0 && !hasMacintoshName)
            {
                macintoshName = bytes;
                hasMacintoshName = true;
            }
        }

        return new(windowsName, macintoshName, windowsLanguages, hasMacintoshName);
    }

    /// <summary>Checks whether the record identifies a supported Windows name.</summary>
    /// <param name="platform">The record's platform identifier.</param>
    /// <param name="encoding">The record's encoding identifier.</param>
    /// <param name="language">The record's language identifier.</param>
    /// <returns>Whether DirectWrite considers the Windows name.</returns>
    private static bool IsWindowsName(ushort platform, ushort encoding, ushort language) =>
        platform == WindowsPlatform &&
        encoding is <= WindowsLastLegacyEncoding or WindowsFullEncoding &&
        language != InvariantWindowsLanguage;

    /// <summary>Retains the first Windows name and rejects differing names for other locales.</summary>
    /// <param name="selected">The first Windows name's visible bytes.</param>
    /// <param name="candidate">The current Windows name's bytes.</param>
    /// <param name="languageCount">The number of distinct Windows locales seen so far.</param>
    /// <returns>The selected version text in big-endian UTF-16.</returns>
    /// <exception cref="NotSupportedException">The candidate differs from the first Windows name.</exception>
    private static ReadOnlySpan<byte> SelectWindowsName(ReadOnlySpan<byte> selected, ReadOnlySpan<byte> candidate, int languageCount)
    {
        var visible = TruncateWindowsName(candidate);
        if (languageCount == 1)
        {
            return visible;
        }

        if (!selected.SequenceEqual(visible))
        {
            throw ConflictingVersionNames();
        }

        return selected;
    }

    /// <summary>Decodes the selected Windows or Macintosh Roman version name.</summary>
    /// <param name="names">The supported name records and their locale information.</param>
    /// <returns>The decoded text for the selected name.</returns>
    /// <exception cref="NotSupportedException">The selected names differ across locales.</exception>
    private static string DecodeName(SelectedNames names)
    {
        var windowsText = Encoding.BigEndianUnicode.GetString(names.WindowsName);
        if (!names.HasMacintoshName || names.WindowsLanguages.Contains(EnglishUnitedStates))
        {
            return windowsText;
        }

        var macintoshName = names.MacintoshName;
        var terminator = macintoshName.IndexOf((byte)0);
        var macintoshText = CodePagesEncodingProvider.Instance.GetEncoding(MacintoshRomanCodePage)!
            .GetString(terminator < 0 ? macintoshName : macintoshName[..terminator]);
        if (names.WindowsLanguages.Count > 0 && !windowsText.AsSpan().SequenceEqual(macintoshText.AsSpan()))
        {
            throw ConflictingVersionNames();
        }

        return macintoshText;
    }

    /// <summary>Reads a string whose declared byte range stays within the name table.</summary>
    /// <param name="table">The complete name table.</param>
    /// <param name="record">The complete name record.</param>
    /// <param name="storage">The start of string storage.</param>
    /// <param name="bytes">The string bytes when its range is valid.</param>
    /// <returns>Whether the string range is valid.</returns>
    private static bool TryReadName(ReadOnlySpan<byte> table, ReadOnlySpan<byte> record, int storage, out ReadOnlySpan<byte> bytes)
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

    /// <summary>Keeps complete UTF-16 code units before the first NUL.</summary>
    /// <param name="bytes">The encoded Windows string bytes.</param>
    /// <returns>The visible portion of the string.</returns>
    private static ReadOnlySpan<byte> TruncateWindowsName(ReadOnlySpan<byte> bytes)
    {
        var codeUnits = MemoryMarshal.Cast<byte, ushort>(bytes);
        var terminator = codeUnits.IndexOf((ushort)0);
        return bytes[..((terminator < 0 ? codeUnits.Length : terminator) * sizeof(ushort))];
    }

    /// <summary>Parses the final ASCII-space-delimited token of a version name.</summary>
    /// <param name="text">The visible version name text.</param>
    /// <returns>The parsed version, or zero if the name is too short or the token is invalid.</returns>
    private static double ParseVersion(string text)
    {
        if (text.Length <= 1)
        {
            return 0;
        }

        var suffix = text.AsSpan(text.LastIndexOf(' ') + 1);
        return double.TryParse(suffix, NumberStyles.Float, CultureInfo.InvariantCulture, out var version) ? version : 0;
    }

    /// <summary>Reads an unsigned word from validated name table metadata.</summary>
    /// <param name="data">The complete metadata structure.</param>
    /// <param name="offset">The byte offset of the word.</param>
    /// <returns>The decoded word.</returns>
    private static ushort ReadWord(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16BigEndian(data[offset..]);

    /// <summary>Creates the error for differing version text across unresolved locales.</summary>
    /// <returns>The unsupported locale-selection error.</returns>
    private static NotSupportedException ConflictingVersionNames() =>
        new("The OpenType font has different version names for multiple locales. Locale-dependent font version selection is not supported.");

    /// <summary>Holds the selected version name bytes and their locale information.</summary>
    /// <param name="windowsName">The first Windows name's visible bytes.</param>
    /// <param name="macintoshName">The first Macintosh Roman name's bytes.</param>
    /// <param name="windowsLanguages">The distinct Windows locales seen.</param>
    /// <param name="hasMacintoshName">Whether a Macintosh name is present, including an empty name.</param>
    private readonly ref struct SelectedNames(ReadOnlySpan<byte> windowsName, ReadOnlySpan<byte> macintoshName, HashSet<ushort> windowsLanguages, bool hasMacintoshName)
    {
        /// <summary>Gets the first Windows name's visible bytes.</summary>
        public ReadOnlySpan<byte> WindowsName { get; } = windowsName;

        /// <summary>Gets the first Macintosh Roman name's bytes.</summary>
        public ReadOnlySpan<byte> MacintoshName { get; } = macintoshName;

        /// <summary>Gets the distinct Windows locales seen.</summary>
        public HashSet<ushort> WindowsLanguages { get; } = windowsLanguages;

        /// <summary>Gets a value indicating whether a Macintosh name is present.</summary>
        public bool HasMacintoshName { get; } = hasMacintoshName;
    }
}
