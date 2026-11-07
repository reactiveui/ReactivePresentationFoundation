// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace System.Windows.Media;

/// <summary>Reads the first localized version name of an OpenType font.</summary>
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

    /// <summary>Reads the invariant floating-point suffix of the selected version name.</summary>
    /// <param name="data">The complete standalone SFNT font.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <returns>The parsed version, or zero when the name is absent or cannot be parsed.</returns>
    /// <exception cref="InvalidDataException">The SFNT directory or name record array is malformed.</exception>
    /// <exception cref="NotSupportedException">The font container is unsupported or a host-dependent locale can change the version text.</exception>
    internal static double Parse(ReadOnlySpan<byte> data, int directoryOffset = 0)
    {
        var tables = OpenTypeFontMetrics.ReadDirectory(data, directoryOffset);
        if (!tables.ContainsKey(NameTag))
        {
            return 0;
        }

        var table = OpenTypeFontMetrics.GetTable(data, tables, NameTag, HeaderLength);
        return ParseVersion(SelectName(table));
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

    /// <summary>Selects the first supported version name in ordinal locale order.</summary>
    /// <param name="table">The complete name table.</param>
    /// <returns>The selected version text, or an empty string when no name is present.</returns>
    private static string SelectName(ReadOnlySpan<byte> table)
    {
        var recordsEnd = GetRecordsEnd(table);
        var storage = ReadWord(table, StorageOffset);
        VersionNames names = default;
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
            if (IsWindowsName(platform, encoding, language))
            {
                names.ConsiderWindowsName(language, bytes);
            }
            else if (platform == MacintoshPlatform && encoding == 0 && language == 0)
            {
                names.ConsiderMacintoshName(bytes);
            }
        }

        return names.GetText();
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

    /// <summary>Tracks the first fixed locale and whether unresolved locales can change its text.</summary>
    private ref struct VersionNames
    {
        /// <summary>The locale DirectWrite assigns to Macintosh English.</summary>
        private const string MacintoshEnglishLocale = "en-us";

        /// <summary>The Macintosh Roman code page.</summary>
        private const int MacintoshRomanCodePage = 10_000;

        /// <summary>The first known locale in ordinal order.</summary>
        private string? _fixedLocale;

        /// <summary>The encoded name of the first known locale.</summary>
        private ReadOnlySpan<byte> _fixedName;

        /// <summary>Whether the selected name uses Macintosh Roman encoding.</summary>
        private bool _isMacintosh;

        /// <summary>The raw host-dependent language identifiers already considered.</summary>
        private HashSet<ushort>? _unresolvedLanguages;

        /// <summary>The common text of the unresolved language records seen so far.</summary>
        private string? _unresolvedText;

        /// <summary>Considers a supported Windows record in physical order.</summary>
        /// <param name="language">The Windows language identifier.</param>
        /// <param name="bytes">The encoded name.</param>
        public void ConsiderWindowsName(ushort language, ReadOnlySpan<byte> bytes)
        {
            if (!OpenTypeWindowsLocaleNames.TryGetName(language, out var locale))
            {
                ConsiderUnresolvedName(language, bytes);
                return;
            }

            var comparison = string.CompareOrdinal(locale, _fixedLocale);
            if (_fixedLocale is not null && (comparison > 0 || (comparison == 0 && !_isMacintosh)))
            {
                return;
            }

            _fixedLocale = locale;
            _fixedName = bytes;
            _isMacintosh = false;
        }

        /// <summary>Considers a Macintosh English record in physical order.</summary>
        /// <param name="bytes">The encoded name.</param>
        public void ConsiderMacintoshName(ReadOnlySpan<byte> bytes)
        {
            if (_fixedLocale is not null && string.CompareOrdinal(MacintoshEnglishLocale, _fixedLocale) >= 0)
            {
                return;
            }

            _fixedLocale = MacintoshEnglishLocale;
            _fixedName = bytes;
            _isMacintosh = true;
        }

        /// <summary>Decodes the selected name and checks whether an unresolved locale can change the text.</summary>
        /// <returns>The selected text, or an empty string if no name is present.</returns>
        public readonly string GetText()
        {
            if (_fixedLocale is null)
            {
                return _unresolvedText ?? string.Empty;
            }

            var text = _isMacintosh ? DecodeMacintoshName(_fixedName) : Encoding.BigEndianUnicode.GetString(TruncateWindowsName(_fixedName));
            if (_unresolvedText is not null && !string.Equals(text, _unresolvedText, StringComparison.Ordinal))
            {
                throw ConflictingVersionNames();
            }

            return text;
        }

        /// <summary>Creates the error for differing version text across unresolved locales.</summary>
        /// <returns>The unsupported locale-selection error.</returns>
        private static NotSupportedException ConflictingVersionNames() =>
            new("The OpenType font has different version names for multiple locales. Locale-dependent font version selection is not supported.");

        /// <summary>Decodes a Macintosh Roman name up to its first NUL.</summary>
        /// <param name="bytes">The encoded name.</param>
        /// <returns>The visible text of the name.</returns>
        private static string DecodeMacintoshName(ReadOnlySpan<byte> bytes)
        {
            var terminator = bytes.IndexOf((byte)0);
            return CodePagesEncodingProvider.Instance.GetEncoding(MacintoshRomanCodePage)!
                .GetString(terminator < 0 ? bytes : bytes[..terminator]);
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

        /// <summary>Checks that each unresolved language has the same visible text.</summary>
        /// <param name="language">The raw host-dependent language identifier.</param>
        /// <param name="bytes">The encoded name.</param>
        private void ConsiderUnresolvedName(ushort language, scoped ReadOnlySpan<byte> bytes)
        {
            _unresolvedLanguages ??= [];
            if (!_unresolvedLanguages.Add(language))
            {
                return;
            }

            var text = Encoding.BigEndianUnicode.GetString(TruncateWindowsName(bytes));
            _unresolvedText ??= text;
            if (string.Equals(_unresolvedText, text, StringComparison.Ordinal))
            {
                return;
            }

            throw ConflictingVersionNames();
        }
    }
}
