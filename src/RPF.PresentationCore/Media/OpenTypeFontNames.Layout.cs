// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Defines the validated naming-table record layouts.</summary>
internal sealed partial class OpenTypeFontNames
{
    /// <summary>The name table SFNT tag.</summary>
    private const uint NameTag = 0x6E616D65;

    /// <summary>The byte length of an SFNT word.</summary>
    private const int WordSize = 2;

    /// <summary>The common table header size.</summary>
    private const int HeaderLength = 6;

    /// <summary>The name record count field offset.</summary>
    private const int CountOffset = 2;

    /// <summary>The string-storage start field offset.</summary>
    private const int StorageOffset = 4;

    /// <summary>The name record byte length.</summary>
    private const int RecordLength = 12;

    /// <summary>The format-1 language-tag record byte length.</summary>
    private const int LanguageTagRecordLength = 4;

    /// <summary>The encoding field offset within a naming record.</summary>
    private const int EncodingOffset = 2;

    /// <summary>The language field offset within a naming record.</summary>
    private const int LanguageOffset = 4;

    /// <summary>The name identifier field offset within a naming record.</summary>
    private const int NameIdOffset = 6;

    /// <summary>The byte-length field offset within a naming record.</summary>
    private const int StringLengthOffset = 8;

    /// <summary>The storage-relative offset field within a naming record.</summary>
    private const int StringOffsetOffset = 10;

    /// <summary>The first identifier resolved through a format-1 language tag.</summary>
    private const int FirstLanguageTagId = 0x8000;

    /// <summary>The largest supported Unicode-platform encoding.</summary>
    private const int UnicodeFullEncoding = 4;

    /// <summary>The Windows platform identifier.</summary>
    private const int WindowsPlatform = 3;

    /// <summary>The Windows ShiftJIS identifier, whose name strings use UTF-16BE.</summary>
    private const int WindowsShiftJisEncoding = 2;

    /// <summary>The Windows Johab identifier, whose name strings use UTF-16BE.</summary>
    private const int WindowsJohabEncoding = 6;

    /// <summary>The Windows full-repertoire encoding identifier.</summary>
    private const int WindowsFullEncoding = 10;

    /// <summary>Stores a raw name record without selecting platform localization fallbacks.</summary>
    /// <param name="PlatformId">The platform identifier.</param>
    /// <param name="EncodingId">The platform-specific encoding.</param>
    /// <param name="LanguageId">The raw platform-specific language or tag identifier.</param>
    /// <param name="NameId">The raw naming identifier.</param>
    /// <param name="ByteLength">The encoded string byte length.</param>
    /// <param name="StorageOffset">The offset relative to string storage.</param>
    /// <param name="Text">The decoded Unicode text, or null for unsupported encodings or invalid tag references.</param>
    /// <param name="LanguageTag">The raw format-1 language tag, or null for a platform-specific language ID.</param>
    /// <param name="HasValidLanguageReference">Whether any required format-1 tag reference exists; false records must not be used as localized names.</param>
    internal readonly record struct NameRecord(
        ushort PlatformId,
        ushort EncodingId,
        ushort LanguageId,
        ushort NameId,
        ushort ByteLength,
        ushort StorageOffset,
        string? Text,
        string? LanguageTag,
        bool HasValidLanguageReference);
}
