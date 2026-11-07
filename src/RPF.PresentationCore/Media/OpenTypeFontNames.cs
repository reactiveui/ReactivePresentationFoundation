// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;

namespace System.Windows.Media;

/// <summary>Reads bounded raw Unicode naming records without platform localization policy.</summary>
/// <remarks>
/// Supports name formats 0 and 1. Unsupported encodings retain their identifiers and
/// byte ranges with null text. Invalid format-1 language references also retain their
/// metadata with null text and an explicit invalid-reference flag. Language tags are
/// preserved verbatim, without culture lookup, BCP 47 syntax or registry validation,
/// preferred-name selection or WPF fallback policy.
/// </remarks>
internal sealed partial class OpenTypeFontNames
{
    /// <summary>Macintosh Roman characters encoded at bytes 0x80 through 0x9f.</summary>
    private const string MacRomanAccents = "ÄÅÇÉÑÖÜáàâäãåçéèêëíìîïñóòôöõúùûü";

    /// <summary>Strict big-endian UTF-16 decoding, independent of installed code pages.</summary>
    private static readonly UnicodeEncoding Utf16 = new(bigEndian: true, byteOrderMark: false, throwOnInvalidBytes: true);

    /// <summary>Initializes a new instance of the <see cref="OpenTypeFontNames"/> class.</summary>
    /// <param name="format">The format, or null when no name table exists.</param>
    /// <param name="records">The immutable record contents in source order.</param>
    /// <param name="languageTags">The immutable language-tag strings in source order.</param>
    private OpenTypeFontNames(ushort? format, NameRecord[] records, string[] languageTags)
    {
        Format = format;
        Records = Array.AsReadOnly(records);
        LanguageTags = Array.AsReadOnly(languageTags);
    }

    /// <summary>Gets the declared format, or null when the name table is absent.</summary>
    internal ushort? Format { get; }

    /// <summary>Gets the records in source order, including unsupported encodings.</summary>
    internal IReadOnlyList<NameRecord> Records { get; }

    /// <summary>Gets format-1 language tags verbatim, without culture canonicalization.</summary>
    internal IReadOnlyList<string> LanguageTags { get; }

    /// <summary>Reads all naming records within a caller-specified decoded-text budget.</summary>
    /// <param name="data">The complete standalone SFNT font.</param>
    /// <param name="maximumDecodedCharacters">The positive maximum total UTF-16 code units decoded, including language tags and repeated records.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <param name="decodeMacRoman">Whether to decode the supported subset of Macintosh Roman names.</param>
    /// <returns>The immutable naming snapshot; absence is distinguished from an empty table.</returns>
    /// <exception cref="InvalidDataException">Consumed data is malformed or the decoded-text budget is exceeded.</exception>
    /// <exception cref="NotSupportedException">The container or name format is unsupported.</exception>
    internal static OpenTypeFontNames Parse(ReadOnlySpan<byte> data, int maximumDecodedCharacters, int directoryOffset = 0, bool decodeMacRoman = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumDecodedCharacters);
        var tables = OpenTypeFontMetrics.ReadDirectory(data, directoryOffset);
        if (!tables.TryGetValue(NameTag, out var range))
        {
            return new(null, [], []);
        }

        var table = data.Slice(range.Offset, range.Length);
        Require(table.Length >= HeaderLength);
        var format = U16(table, 0);
        if (format > 1)
        {
            throw new NotSupportedException("The OpenType name table format is unsupported.");
        }

        var count = U16(table, CountOffset);
        var recordsEnd = HeaderLength + (RecordLength * count);
        Require(recordsEnd <= table.Length);
        var storage = U16(table, StorageOffset);
        var remaining = maximumDecodedCharacters;
        var tags = ReadLanguageTags(table, format, recordsEnd, storage, ref remaining);
        var records = ReadRecords(table, format, count, storage, tags, decodeMacRoman, ref remaining);
        return new(format, records, tags);
    }

    /// <summary>Reads format-1 language tags after validating all metadata boundaries.</summary>
    /// <param name="table">The complete naming table.</param>
    /// <param name="format">The supported format.</param>
    /// <param name="recordsEnd">The end of the naming records.</param>
    /// <param name="storage">The start of string storage.</param>
    /// <param name="remaining">The remaining total UTF-16 code-unit budget.</param>
    /// <returns>The decoded language tags.</returns>
    private static string[] ReadLanguageTags(ReadOnlySpan<byte> table, ushort format, int recordsEnd, int storage, ref int remaining)
    {
        if (format == 0)
        {
            Require(storage >= recordsEnd && storage <= table.Length);
            return [];
        }

        Require(recordsEnd <= table.Length - WordSize);
        var count = U16(table, recordsEnd);
        var tagsStart = recordsEnd + WordSize;
        var tagsEnd = tagsStart + (LanguageTagRecordLength * count);
        Require(tagsEnd <= storage && storage <= table.Length);
        var tags = new string[count];
        for (var i = 0; i < tags.Length; i++)
        {
            var record = tagsStart + (LanguageTagRecordLength * i);
            tags[i] = Decode(ReadStringData(table, storage, record, record + WordSize), ref remaining);
        }

        return tags;
    }

    /// <summary>Reads naming record identities, supported text and language-tag references.</summary>
    /// <param name="table">The complete naming table.</param>
    /// <param name="format">The supported format.</param>
    /// <param name="count">The naming record count.</param>
    /// <param name="storage">The start of string storage.</param>
    /// <param name="tags">The validated language tags.</param>
    /// <param name="decodeMacRoman">Whether to decode supported Macintosh Roman records.</param>
    /// <param name="remaining">The remaining decoded-text budget.</param>
    /// <returns>The naming records in source order.</returns>
    private static NameRecord[] ReadRecords(ReadOnlySpan<byte> table, ushort format, int count, int storage, string[] tags, bool decodeMacRoman, ref int remaining)
    {
        var records = new NameRecord[count];
        for (var i = 0; i < records.Length; i++)
        {
            var record = HeaderLength + (RecordLength * i);
            var platform = U16(table, record);
            var encoding = U16(table, record + EncodingOffset);
            var language = U16(table, record + LanguageOffset);
            var bytes = ReadStringData(table, storage, record + StringLengthOffset, record + StringOffsetOffset);
            var reference = GetLanguageTag(format, language, tags);
            var text = reference.IsValid ? DecodeRecord(bytes, platform, encoding, decodeMacRoman, ref remaining) : null;
            records[i] = new(
                platform,
                encoding,
                language,
                U16(table, record + NameIdOffset),
                U16(table, record + StringLengthOffset),
                U16(table, record + StringOffsetOffset),
                text,
                reference.Tag,
                reference.IsValid);
        }

        return records;
    }

    /// <summary>Decodes supported Unicode and Macintosh Roman records.</summary>
    /// <param name="bytes">The raw record bytes.</param>
    /// <param name="platform">The platform identifier.</param>
    /// <param name="encoding">The platform encoding identifier.</param>
    /// <param name="decodeMacRoman">Whether to decode supported Macintosh Roman records.</param>
    /// <param name="remaining">The remaining decoded-text budget.</param>
    /// <returns>The decoded value, or null if unsupported.</returns>
    private static string? DecodeRecord(ReadOnlySpan<byte> bytes, ushort platform, ushort encoding, bool decodeMacRoman, ref int remaining)
    {
        if (IsUnicodeEncoding(platform, encoding))
        {
            return Decode(bytes, ref remaining);
        }

        if (!decodeMacRoman || platform != 1 || encoding != 0)
        {
            return null;
        }

        foreach (var value in bytes)
        {
            if (value >= 0xa0)
            {
                return null;
            }
        }

        Require(bytes.Length <= remaining);
        remaining -= bytes.Length;
        var characters = new char[bytes.Length];
        for (var i = 0; i < bytes.Length; i++)
        {
            var value = bytes[i];
            characters[i] = value < 0x80 ? (char)value : MacRomanAccents[value - 0x80];
        }

        return new(characters);
    }

    /// <summary>Resolves only format-1 tag references, leaving platform-specific language IDs raw.</summary>
    /// <param name="format">The naming table format.</param>
    /// <param name="language">The language identifier.</param>
    /// <param name="tags">The validated tags.</param>
    /// <returns>The raw tag and whether the record has a valid tag reference or needs none.</returns>
    private static (bool IsValid, string? Tag) GetLanguageTag(ushort format, ushort language, string[] tags)
    {
        if (format == 0 || language < FirstLanguageTagId)
        {
            return (true, null);
        }

        var index = language - FirstLanguageTagId;
        return index < tags.Length ? (true, tags[index]) : (false, null);
    }

    /// <summary>Checks the explicitly supported Unicode encodings without guessing legacy code pages.</summary>
    /// <param name="platform">The platform identifier.</param>
    /// <param name="encoding">The platform-specific encoding.</param>
    /// <returns>Whether text is UTF-16BE in this reader's supported subset.</returns>
    private static bool IsUnicodeEncoding(ushort platform, ushort encoding) =>
        (platform == 0 && encoding <= UnicodeFullEncoding) ||
        (platform == WindowsPlatform && encoding is 0 or 1 or WindowsShiftJisEncoding or WindowsJohabEncoding or WindowsFullEncoding);

    /// <summary>Bounds-checks one string range against the declared storage area.</summary>
    /// <param name="table">The complete table.</param>
    /// <param name="storage">The validated start of string storage.</param>
    /// <param name="lengthPosition">The metadata position holding the byte length.</param>
    /// <param name="offsetPosition">The metadata position holding the relative offset.</param>
    /// <returns>The validated string bytes.</returns>
    private static ReadOnlySpan<byte> ReadStringData(ReadOnlySpan<byte> table, int storage, int lengthPosition, int offsetPosition)
    {
        var length = U16(table, lengthPosition);
        var offset = U16(table, offsetPosition);
        var available = table.Length - storage;
        Require(offset <= available && length <= available - offset);
        return table.Slice(storage + offset, length);
    }

    /// <summary>Strictly decodes one UTF-16BE value after charging its complete allocation budget.</summary>
    /// <param name="bytes">The validated value bytes.</param>
    /// <param name="remaining">The remaining decoded UTF-16 code units.</param>
    /// <returns>The verbatim decoded string, including any BOM or NUL characters.</returns>
    private static string Decode(ReadOnlySpan<byte> bytes, ref int remaining)
    {
        Require((bytes.Length & 1) == 0);
        var count = bytes.Length / WordSize;
        Require(count <= remaining);
        remaining -= count;
        try
        {
            return Utf16.GetString(bytes);
        }
        catch (DecoderFallbackException exception)
        {
            throw new InvalidDataException("The OpenType name table contains malformed UTF-16BE text.", exception);
        }
    }

    /// <summary>Reads a word at a metadata offset already validated by its record layout.</summary>
    /// <param name="data">The complete table.</param>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The unsigned word.</returns>
    private static ushort U16(ReadOnlySpan<byte> data, int offset) => System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(data[offset..]);

    /// <summary>Rejects malformed storage and decoding-budget violations.</summary>
    /// <param name="condition">Whether the invariant holds.</param>
    private static void Require(bool condition)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidDataException("The OpenType name table contains malformed ranges, references or excessive decoded text.");
    }
}
