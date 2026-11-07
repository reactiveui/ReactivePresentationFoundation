// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Classifies a font using the fields used by WPF's symbol-font detection.</summary>
internal static class OpenTypeFontSymbolClassification
{
    /// <summary>The OS/2 table tag.</summary>
    private const uint Os2Tag = 0x4F532F32;

    /// <summary>The character-map table tag.</summary>
    private const uint CmapTag = 0x636D6170;

    /// <summary>The minimum OS/2 table length used for classification.</summary>
    private const int Os2MinimumLength = 78;

    /// <summary>The offset of the PANOSE family type in OS/2.</summary>
    private const int PanoseFamilyOffset = 32;

    /// <summary>The PANOSE family type for pictorial fonts.</summary>
    private const byte PictorialFamily = 5;

    /// <summary>The size of the cmap header.</summary>
    private const int CmapHeaderSize = 4;

    /// <summary>The size of a cmap encoding record.</summary>
    private const int EncodingRecordSize = 8;

    /// <summary>The size of an unsigned word.</summary>
    private const int WordSize = 2;

    /// <summary>The Unicode platform identifier.</summary>
    private const ushort UnicodePlatform = 0;

    /// <summary>The Windows platform identifier.</summary>
    private const ushort WindowsPlatform = 3;

    /// <summary>The Windows symbol encoding identifier.</summary>
    private const ushort WindowsSymbolEncoding = 0;

    /// <summary>The Unicode full-repertoire encoding identifier.</summary>
    private const ushort UnicodeFullEncoding = 4;

    /// <summary>The Unicode full-repertoire encoding for format 13.</summary>
    private const ushort UnicodeFullFormat13Encoding = 6;

    /// <summary>The first Windows text encoding identifier.</summary>
    private const ushort WindowsFirstTextEncoding = 1;

    /// <summary>The last contiguous Windows text encoding identifier.</summary>
    private const ushort WindowsLastTextEncoding = 5;

    /// <summary>The Windows full-repertoire encoding identifier.</summary>
    private const ushort WindowsFullEncoding = 10;

    /// <summary>Determines whether the validated font is classified as symbolic.</summary>
    /// <param name="data">The complete standalone SFNT font.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <returns>Whether WPF classifies the font as symbolic.</returns>
    /// <exception cref="InvalidDataException">The table directory or cmap record array is malformed.</exception>
    /// <exception cref="NotSupportedException">The font container is unsupported.</exception>
    internal static bool IsSymbol(ReadOnlySpan<byte> data, int directoryOffset = 0)
    {
        var tables = OpenTypeFontMetrics.ReadDirectory(data, directoryOffset);
        if (tables.TryGetValue(Os2Tag, out var os2) && os2.Length >= Os2MinimumLength && data[os2.Offset + PanoseFamilyOffset] == PictorialFamily)
        {
            return true;
        }

        return HasSymbolMap(OpenTypeFontMetrics.GetTable(data, tables, CmapTag, CmapHeaderSize));
    }

    /// <summary>Examines encoding record identifiers without inspecting subtable contents.</summary>
    /// <param name="cmap">The complete character-map table.</param>
    /// <returns>Whether the records identify a symbol font.</returns>
    private static bool HasSymbolMap(ReadOnlySpan<byte> cmap)
    {
        var version = BinaryPrimitives.ReadUInt16BigEndian(cmap);
        var count = BinaryPrimitives.ReadUInt16BigEndian(cmap[WordSize..]);
        if (version != 0 || count > (cmap.Length - CmapHeaderSize) / EncodingRecordSize)
        {
            throw new InvalidDataException("The SFNT font contains missing, truncated or inconsistent table data.");
        }

        var hasSymbol = false;
        for (var i = 0; i < count; i++)
        {
            var record = cmap[(CmapHeaderSize + (EncodingRecordSize * i))..];
            var platform = BinaryPrimitives.ReadUInt16BigEndian(record);
            var encoding = BinaryPrimitives.ReadUInt16BigEndian(record[WordSize..]);
            if (IsTextEncoding(platform, encoding))
            {
                return false;
            }

            hasSymbol |= platform == WindowsPlatform && encoding == WindowsSymbolEncoding;
        }

        return hasSymbol;
    }

    /// <summary>Identifies encodings that exclude symbol classification.</summary>
    /// <param name="platform">The cmap platform identifier.</param>
    /// <param name="encoding">The platform-specific encoding identifier.</param>
    /// <returns>Whether the encoding excludes symbol classification.</returns>
    private static bool IsTextEncoding(ushort platform, ushort encoding) =>
        (platform == UnicodePlatform && encoding is UnicodeFullEncoding or UnicodeFullFormat13Encoding) ||
        (platform == WindowsPlatform && encoding is >= WindowsFirstTextEncoding and <= WindowsLastTextEncoding or WindowsFullEncoding);
}
