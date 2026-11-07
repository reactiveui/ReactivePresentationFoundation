// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Defines the binary layouts consumed by the SFNT metric reader.</summary>
internal sealed partial class OpenTypeFontMetrics
{
    /// <summary>The size of an SFNT unsigned word.</summary>
    private const int WordSize = 2;

    /// <summary>The size of an SFNT unsigned double word or horizontal metric.</summary>
    private const int DWordSize = 4;

    /// <summary>The byte size of three words preceding a segment array.</summary>
    private const int ThreeWordSize = 6;

    /// <summary>The byte size of two double words.</summary>
    private const int TwoDWordSize = 8;

    /// <summary>The standalone SFNT header length.</summary>
    private const int SfntHeaderSize = 12;

    /// <summary>The standalone SFNT signature for TrueType outlines.</summary>
    private const uint TrueTypeSignature = 0x00010000;

    /// <summary>The table directory entry length.</summary>
    private const int DirectoryEntrySize = 16;

    /// <summary>The largest table count allowed by SFNT search parameters.</summary>
    private const int MaximumTableCount = 4095;

    /// <summary>The offset field position in a table directory entry.</summary>
    private const int TableOffsetPosition = 8;

    /// <summary>The length field position in a table directory entry.</summary>
    private const int TableLengthPosition = 12;

    /// <summary>The mask of bits forbidden by four-byte table alignment.</summary>
    private const int AlignmentMask = 3;

    /// <summary>The minimum head table length.</summary>
    private const int HeadTableSize = 54;

    /// <summary>The head magic-number field offset.</summary>
    private const int HeadMagicOffset = 12;

    /// <summary>The head units-per-em field offset.</summary>
    private const int UnitsPerEmOffset = 18;

    /// <summary>The smallest OpenType design scale.</summary>
    private const int MinimumUnitsPerEm = 16;

    /// <summary>The largest OpenType design scale.</summary>
    private const int MaximumUnitsPerEm = 16_384;

    /// <summary>The maxp version and glyph-count prefix length.</summary>
    private const int MaximumProfileHeaderSize = 6;

    /// <summary>The complete TrueType maxp table length.</summary>
    private const int TrueTypeMaximumProfileSize = 32;

    /// <summary>The hhea table length.</summary>
    private const int HorizontalHeaderSize = 36;

    /// <summary>The hhea metric-format field offset.</summary>
    private const int MetricFormatOffset = 32;

    /// <summary>The hhea metric-count field offset.</summary>
    private const int MetricCountOffset = 34;

    /// <summary>The cmap header length.</summary>
    private const int CmapHeaderSize = 4;

    /// <summary>The cmap encoding-record length.</summary>
    private const int EncodingRecordSize = 8;

    /// <summary>The BMP Unicode mapping format.</summary>
    private const int BmpMapFormat = 4;

    /// <summary>The full-repertoire Unicode mapping format.</summary>
    private const int FullMapFormat = 12;

    /// <summary>The full-repertoire Unicode format that maps each group to one glyph.</summary>
    private const int ConstantMapFormat = 13;

    /// <summary>The Unicode encoding platform identifier.</summary>
    private const int UnicodePlatform = 0;

    /// <summary>The Unicode platform's BMP encoding identifier.</summary>
    private const int UnicodeBmpEncoding = 3;

    /// <summary>The Unicode platform's full-repertoire encoding identifier.</summary>
    private const int UnicodeFullEncoding = 4;

    /// <summary>The Unicode platform's many-to-one full-repertoire encoding identifier.</summary>
    private const int UnicodeConstantEncoding = 6;

    /// <summary>The Windows encoding platform identifier.</summary>
    private const int WindowsPlatform = 3;

    /// <summary>The Windows symbol encoding identifier.</summary>
    private const int WindowsSymbolEncoding = 0;

    /// <summary>The Windows BMP encoding identifier.</summary>
    private const int WindowsBmpEncoding = 1;

    /// <summary>The start of the private-use range paired with byte values in a symbol map.</summary>
    private const int SymbolAliasStart = 0xF000;

    /// <summary>The Windows full-repertoire encoding identifier.</summary>
    private const int WindowsFullEncoding = 10;

    /// <summary>The number of Unicode code units addressable by format 4.</summary>
    private const int BmpMapLength = 65_536;

    /// <summary>The format-4 segment-count field offset.</summary>
    private const int SegmentCountOffset = 6;

    /// <summary>The fixed bytes including reservedPad in a format-4 subtable.</summary>
    private const int SegmentHeaderSize = 16;

    /// <summary>The combined size of the four per-segment word arrays.</summary>
    private const int SegmentArrayBytes = 8;

    /// <summary>The start of the format-4 endCode array.</summary>
    private const int EndCodesOffset = 14;

    /// <summary>The format-12 and format-13 group-count field offset.</summary>
    private const int GroupCountOffset = 12;

    /// <summary>The start of the format-12 and format-13 groups.</summary>
    private const int GroupArrayOffset = 16;

    /// <summary>The size of a format-12 or format-13 group.</summary>
    private const int GroupRecordSize = 12;

    /// <summary>The maximum number of disjoint groups in the Unicode code space.</summary>
    private const int MaximumCharacterGroups = 0x110000;

    /// <summary>Ranks encoding records in a verified TrueType symbol directory.</summary>
    private enum MixedMapRank
    {
        /// <summary>A record outside the verified directory combinations.</summary>
        Unknown,

        /// <summary>A Unicode platform BMP record.</summary>
        UnicodeBmp,

        /// <summary>A Windows symbol record.</summary>
        Symbol,

        /// <summary>A Windows BMP record.</summary>
        WindowsBmp,

        /// <summary>A full-repertoire Unicode record.</summary>
        FullRepertoire,
    }

    /// <summary>Validates the two supported maximum-profile versions.</summary>
    /// <param name="maxp">The table bytes.</param>
    /// <param name="version">The table version.</param>
    private static void ValidateMaximumProfile(ReadOnlySpan<byte> maxp, uint version) =>
        Require(version == 0x00005000 || (version == 0x00010000 && maxp.Length >= TrueTypeMaximumProfileSize));

    /// <summary>Ranks supported Unicode encoding records consistently.</summary>
    /// <param name="platform">The platform identifier.</param>
    /// <param name="encoding">The platform-specific encoding.</param>
    /// <param name="format">The subtable format.</param>
    /// <returns>Zero for unsupported records; larger values are preferred.</returns>
    private static int GetMapRank(ushort platform, ushort encoding, ushort format)
    {
        var unicode = (platform == 0 && encoding <= DWordSize) || (platform == WindowsPlatform && encoding is WindowsBmpEncoding or WindowsFullEncoding);
        return unicode ? format switch { FullMapFormat => WordSize, BmpMapFormat => 1, _ => 0 } : 0;
    }

    /// <summary>Identifies the Unicode encoding records with verified precedence alongside format 13.</summary>
    /// <param name="platform">The platform identifier.</param>
    /// <param name="encoding">The platform-specific encoding.</param>
    /// <param name="format">The subtable format.</param>
    /// <returns>Whether the record participates in format-13 selection.</returns>
    private static bool HasKnownConstantMapPrecedence(ushort platform, ushort encoding, ushort format) =>
        (platform, encoding, format) is
            (UnicodePlatform, UnicodeBmpEncoding, BmpMapFormat) or (WindowsPlatform, WindowsBmpEncoding, BmpMapFormat) or
            (UnicodePlatform, UnicodeFullEncoding, FullMapFormat) or (WindowsPlatform, WindowsFullEncoding, FullMapFormat) or
            (UnicodePlatform, UnicodeConstantEncoding, ConstantMapFormat);

    /// <summary>Ranks the encoding records with verified precedence alongside Windows symbol maps.</summary>
    /// <param name="platform">The platform identifier.</param>
    /// <param name="encoding">The platform-specific encoding.</param>
    /// <param name="format">The subtable format.</param>
    /// <returns>The relative rank of the record in a mixed directory.</returns>
    private static MixedMapRank GetMixedMapRank(ushort platform, ushort encoding, ushort format) => (platform, encoding, format) switch
    {
        (UnicodePlatform, UnicodeFullEncoding, FullMapFormat) or (WindowsPlatform, WindowsFullEncoding, FullMapFormat) or
            (UnicodePlatform, UnicodeConstantEncoding, ConstantMapFormat) => MixedMapRank.FullRepertoire,
        (WindowsPlatform, WindowsBmpEncoding, BmpMapFormat) => MixedMapRank.WindowsBmp,
        (WindowsPlatform, WindowsSymbolEncoding, BmpMapFormat or FullMapFormat) => MixedMapRank.Symbol,
        (UnicodePlatform, <= UnicodeBmpEncoding, BmpMapFormat) => MixedMapRank.UnicodeBmp,
        _ => MixedMapRank.Unknown,
    };

    /// <summary>Reads one format-4 mapping, preserving zero and applying modulo deltas.</summary>
    /// <param name="cmap">The selected subtable.</param>
    /// <param name="scalar">The BMP code unit.</param>
    /// <param name="start">The segment start.</param>
    /// <param name="delta">The modulo delta.</param>
    /// <param name="position">The offset-word position.</param>
    /// <param name="offset">The checked relative offset.</param>
    /// <returns>The mapped glyph.</returns>
    private static ushort ReadBmpGlyph(ReadOnlySpan<byte> cmap, int scalar, ushort start, ushort delta, int position, ushort offset)
    {
        if (offset == 0)
        {
            return (ushort)((scalar + delta) & ushort.MaxValue);
        }

        var glyph = U16(cmap, position + offset + (WordSize * (scalar - start)));
        return glyph == 0 ? (ushort)0 : (ushort)((glyph + delta) & ushort.MaxValue);
    }
}
