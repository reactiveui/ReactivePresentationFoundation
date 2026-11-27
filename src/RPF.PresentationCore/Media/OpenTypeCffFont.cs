// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Globalization;

namespace System.Windows.Media;

/// <summary>Reads the bounded CFF1 data needed by the Type 2 interpreter.</summary>
internal sealed partial class OpenTypeCffFont
{
    /// <summary>The largest units per em in the CFF1 identity-scale outline profile.</summary>
    internal const int MaximumOutlineUnitsPerEm = 13_107;

    /// <summary>The OpenType font signature for PostScript outlines.</summary>
    private const uint OttoSignature = 0x4F54544F;

    /// <summary>The CFF version 1 table tag, including the trailing space.</summary>
    private const uint CffTag = 0x43464620;

    /// <summary>The CFF version 2 table tag.</summary>
    private const uint Cff2Tag = 0x43464632;

    /// <summary>The Type 2 argument stack limit, also used for CFF DICT operands.</summary>
    private const int MaximumOperands = 48;

    /// <summary>The number of bits in one encoded byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The CFF token for a signed 16-bit number.</summary>
    private const int ShortIntegerToken = 28;

    /// <summary>The first compact CFF integer token.</summary>
    private const int FirstCompactIntegerToken = 32;

    /// <summary>The last compact CFF integer token.</summary>
    private const int LastCompactIntegerToken = 254;

    /// <summary>The retained CFF table, sliced from the immutable font snapshot.</summary>
    private readonly ReadOnlyMemory<byte> _data;

    /// <summary>The CharStrings INDEX.</summary>
    private readonly Index _charStrings;

    /// <summary>The global subroutines INDEX.</summary>
    private readonly Index _globalSubroutines;

    /// <summary>The private settings for name-keyed glyphs.</summary>
    private readonly GlyphDictionary _glyphDictionary;

    /// <summary>The per-glyph Font DICT selection for CID-keyed fonts.</summary>
    private readonly CidDictionaries? _cidDictionaries;

    /// <summary>The Top DICT charset selector, zero for the predefined ISOAdobe charset.</summary>
    private readonly int _charsetOffset;

    /// <summary>The custom charset bytes, bounded by the next known CFF structure.</summary>
    private readonly ReadOnlyMemory<byte> _customCharset;

    /// <summary>The units per em from the OpenType head table.</summary>
    private readonly ushort _unitsPerEm;

    /// <summary>Whether the table is CFF2, whose charstrings have no widths and may blend.</summary>
    private readonly bool _isCff2;

    /// <summary>The number of active regions of each item variation data of a CFF2 variation store.</summary>
    private readonly int[] _regionCounts;

    /// <summary>The scalar of each active region of each item variation data of a CFF2 variation store at the instance, empty for the default instance.</summary>
    private readonly double[][] _blendScalars;

    /// <summary>Initializes a new instance of the <see cref="OpenTypeCffFont"/> class.</summary>
    /// <param name="data">The immutable CFF1 table.</param>
    /// <param name="indexes">The indexes of glyph charstrings and global subroutines.</param>
    /// <param name="charset">The Top DICT charset selector and its bounded custom bytes, if present.</param>
    /// <param name="unitsPerEm">The units per em from the OpenType head table.</param>
    /// <param name="glyphDictionary">The glyph settings for a name-keyed font.</param>
    /// <param name="cidDictionaries">The per-glyph selection and glyph settings for a CID-keyed font.</param>
    /// <param name="variation">The region counts and region scalars of a CFF2 font, or null for CFF1.</param>
    private OpenTypeCffFont(
        ReadOnlyMemory<byte> data,
        (Index CharStrings, Index GlobalSubroutines) indexes,
        (int Offset, ReadOnlyMemory<byte> CustomBytes) charset,
        ushort unitsPerEm,
        in GlyphDictionary glyphDictionary,
        CidDictionaries? cidDictionaries,
        Cff2Variation? variation = null)
    {
        _blendScalars = variation?.BlendScalars ?? [];
        _isCff2 = variation is not null;
        _regionCounts = variation?.RegionCounts ?? [];
        _data = data;
        _charStrings = indexes.CharStrings;
        _globalSubroutines = indexes.GlobalSubroutines;
        _glyphDictionary = glyphDictionary;
        _cidDictionaries = cidDictionaries;
        _charsetOffset = charset.Offset;
        _customCharset = charset.CustomBytes;
        _unitsPerEm = unitsPerEm;
    }

    /// <summary>The CFF DICT operators relevant to the supported profile.</summary>
    private enum DictOperator
    {
        /// <summary>The font weight string.</summary>
        Weight = 4,

        /// <summary>The font-wide control bounds.</summary>
        FontBoundingBox = 5,

        /// <summary>The primary blue-zone deltas.</summary>
        BlueValues = 6,

        /// <summary>The primary family blue-zone deltas.</summary>
        FamilyBlues = 8,

        /// <summary>The secondary family blue-zone deltas.</summary>
        FamilyOtherBlues = 9,

        /// <summary>The standard horizontal stem width.</summary>
        StandardHorizontalWidth = 10,

        /// <summary>The standard vertical stem width.</summary>
        StandardVerticalWidth = 11,

        /// <summary>The font's unique identifier.</summary>
        UniqueId = 13,

        /// <summary>The extended identifier array.</summary>
        ExtendedUniqueId = 14,

        /// <summary>The glyph-name charset selector.</summary>
        Charset = 15,

        /// <summary>The glyph encoding selector.</summary>
        Encoding = 16,

        /// <summary>The CharStrings INDEX offset.</summary>
        CharStrings = 17,

        /// <summary>The Private DICT size and offset.</summary>
        Private = 18,

        /// <summary>The local subroutines INDEX offset.</summary>
        Subroutines = 19,

        /// <summary>The implicit advance width.</summary>
        DefaultWidth = 20,

        /// <summary>The base for explicit advance widths.</summary>
        NominalWidth = 21,

        /// <summary>The CFF2 variation selector.</summary>
        VariationIndex = 22,

        /// <summary>The CFF2 DICT blend operator.</summary>
        Blend = 23,

        /// <summary>The CFF2 variation store offset.</summary>
        VariationStore = 24,

        /// <summary>The font copyright string.</summary>
        Copyright = 0x0C00,

        /// <summary>The font paint type.</summary>
        PaintType = 0x0C05,

        /// <summary>The charstring format number.</summary>
        CharstringType = 0x0C06,

        /// <summary>The design-unit transform.</summary>
        FontMatrix = 0x0C07,

        /// <summary>The font's stroke width.</summary>
        StrokeWidth = 0x0C08,

        /// <summary>The blue-zone overshoot scale.</summary>
        BlueScale = 0x0C09,

        /// <summary>The blue-zone fuzz tolerance.</summary>
        BlueFuzz = 0x0C0B,

        /// <summary>The horizontal stem snaps.</summary>
        StemSnapHorizontal = 0x0C0C,

        /// <summary>The vertical stem snaps.</summary>
        StemSnapVertical = 0x0C0D,

        /// <summary>The ForceBold hint flag.</summary>
        ForceBold = 0x0C0E,

        /// <summary>The language hinting group.</summary>
        LanguageGroup = 0x0C11,

        /// <summary>The hinting expansion factor.</summary>
        ExpansionFactor = 0x0C12,

        /// <summary>The initial charstring random seed.</summary>
        InitialRandomSeed = 0x0C13,

        /// <summary>The embedded PostScript string.</summary>
        PostScript = 0x0C15,

        /// <summary>The original base font name.</summary>
        BaseFontName = 0x0C16,

        /// <summary>The CID registry, ordering, and supplement.</summary>
        RegistryOrderingSupplement = 0x0C1E,

        /// <summary>The first optional CID Top DICT metadata operator.</summary>
        CidFontVersion = 0x0C1F,

        /// <summary>The last optional CID Top DICT metadata operator.</summary>
        CidUniqueIdBase = 0x0C23,

        /// <summary>The CID Font DICT INDEX offset.</summary>
        FontDictionaryArray = 0x0C24,

        /// <summary>The CID glyph-to-Font DICT mapping offset.</summary>
        FontDictionarySelect = 0x0C25,

        /// <summary>The CID font name.</summary>
        FontName = 0x0C26,
    }

    /// <summary>Gets whether the native scaler falls back to table metrics and empty glyph outlines.</summary>
    internal bool UsesGlyphFallback => !_isCff2 && _unitsPerEm > MaximumOutlineUnitsPerEm
        && (_cidDictionaries is not null || _glyphDictionary.DesignScale >= 1);

    /// <summary>Gets the verified nonidentity scales from charstring coordinates to design units.</summary>
    private static ReadOnlySpan<double> SupportedCustomDesignScales
    {
        get
        {
            const double quarterScale = 0.25;
            const double halfScale = 0.5;
            const double threeQuarterScale = 0.75;
            const double oneAndHalfScale = 1.5;
            const double doubleScale = 2;
            const double quadrupleScale = 4;
            return [quarterScale, halfScale, threeQuarterScale, oneAndHalfScale, doubleScale, quadrupleScale];
        }
    }

    /// <summary>Opens the CFF1 or CFF2 outlines of a face on demand; a font with both tables uses its CFF1 table.</summary>
    /// <param name="data">The immutable SFNT bytes.</param>
    /// <param name="metrics">The retained SFNT metrics.</param>
    /// <param name="directoryOffset">The selected face's SFNT directory offset.</param>
    /// <param name="variation">The normalized variation coordinates the outlines of a CFF2 table are evaluated at, or null for its default instance.</param>
    /// <returns>The validated CFF table, or null for an SFNT without CFF outlines.</returns>
    internal static OpenTypeCffFont? TryCreate(ReadOnlyMemory<byte> data, OpenTypeFontMetrics metrics, int directoryOffset, double[]? variation = null)
    {
        if (BinaryPrimitives.ReadUInt32BigEndian(data.Span[directoryOffset..]) != OttoSignature)
        {
            return null;
        }

        var tables = OpenTypeFontMetrics.ReadDirectory(data.Span, directoryOffset);
        if (tables.TryGetValue(CffTag, out var range))
        {
            return Parse(data.Slice(range.Offset, range.Length), metrics);
        }

        return tables.TryGetValue(Cff2Tag, out var range2) ? ParseCff2(data.Slice(range2.Offset, range2.Length), metrics, variation) : null;
    }

    /// <summary>Parses the leading INDEX structures and the selected Top and Private DICTs.</summary>
    /// <param name="data">The immutable CFF1 table.</param>
    /// <param name="metrics">The validated SFNT metrics.</param>
    /// <returns>The validated CFF1 snapshot.</returns>
    private static OpenTypeCffFont Parse(ReadOnlyMemory<byte> data, OpenTypeFontMetrics metrics)
    {
        var bytes = data.Span;
        var offset = ReadHeader(bytes);
        var names = Index.Read(bytes, ref offset);
        var topDict = Index.Read(bytes, ref offset);
        var strings = Index.Read(bytes, ref offset);
        var globalSubroutines = Index.Read(bytes, ref offset);
        Require(names.Count == 1 && topDict.Count == 1 && !names.Get(bytes, 0).IsEmpty, "CFF requires exactly one named font.");

        var top = ReadTopDict(topDict.Get(bytes, 0), offset, bytes.Length, GetMaximumSid(strings.Count));
        var charStringsOffset = top.CharStringsOffset;
        var charStrings = Index.Read(bytes, ref charStringsOffset);
        Require(charStrings.Count == metrics.GlyphCount, "CFF CharStrings count differs from maxp.");
        if (top.Cid.ArrayOffset != 0)
        {
            var cidDictionaries = ReadCidDictionaries(
                bytes,
                offset,
                top.Cid,
                (top.CharStringsOffset, charStringsOffset),
                top.CharsetOffset,
                metrics,
                top.Matrix);
            return new(data, (charStrings, globalSubroutines), default, metrics.UnitsPerEm, default, cidDictionaries);
        }

        var privateDict = default(PrivateDictionary);
        if (top.PrivateOffset != 0)
        {
            Require(!Overlaps(top.PrivateOffset, top.PrivateLength, top.CharStringsOffset, charStringsOffset), "CFF Private DICT overlaps CharStrings.");
            privateDict = ReadPrivateDict(bytes.Slice(top.PrivateOffset, top.PrivateLength));
        }

        var localSubroutines = default(Index);
        var localOffset = 0;
        var localEnd = 0;
        if (privateDict.SubroutineOffset is int relativeOffset)
        {
            Require(relativeOffset >= top.PrivateLength && relativeOffset <= bytes.Length - top.PrivateOffset, "Invalid CFF local subroutine offset.");
            localOffset = top.PrivateOffset + relativeOffset;
            localEnd = localOffset;
            localSubroutines = Index.Read(bytes, ref localEnd);
            Require(!Overlaps(localOffset, localEnd - localOffset, top.CharStringsOffset, charStringsOffset), "CFF local subroutines overlap CharStrings.");
        }

        var design = ResolveDesign(top.Matrix, null, metrics.UnitsPerEm, omittedIsDesignUnits: true);
        var customCharset = SliceCustomCharset(
            data,
            top.CharsetOffset,
            [
                (top.CharStringsOffset, charStringsOffset),
                (top.PrivateOffset, top.PrivateOffset + top.PrivateLength),
                (localOffset, localEnd),
                (top.EncodingOffset, top.EncodingOffset + 1),
            ]);
        return new(data, (charStrings, globalSubroutines), (top.CharsetOffset, customCharset), metrics.UnitsPerEm, new(localSubroutines, privateDict, design.Scale, design.Matrix), null);
    }

    /// <summary>Checks the CFF version and returns the start of the Name INDEX.</summary>
    /// <param name="data">The CFF table.</param>
    /// <returns>The size of the CFF header.</returns>
    private static int ReadHeader(ReadOnlySpan<byte> data)
    {
        const int minimumHeaderSize = 4;
        const int headerSizeIndex = 2;
        const int offsetSizeIndex = 3;
        Require(data.Length >= minimumHeaderSize, "Truncated CFF header.");
        Require(data[0] == 1, "Only CFF major version 1 is read from a CFF table.");

        var headerSize = data[headerSizeIndex];
        Require(headerSize >= minimumHeaderSize && headerSize <= data.Length, "Invalid CFF header size.");
        ValidateOffsetSize(data[offsetSizeIndex]);
        return headerSize;
    }

    /// <summary>Reads geometry-relevant Top DICT entries and checks the supported profile.</summary>
    /// <param name="data">The Top DICT bytes.</param>
    /// <param name="dataStart">The first byte following the required initial INDEX structures.</param>
    /// <param name="dataLength">The CFF table length.</param>
    /// <param name="maximumSid">The highest valid string identifier in this CFF table.</param>
    /// <returns>Offsets, lengths and the explicit Top DICT FontMatrix, when present.</returns>
    private static (int CharStringsOffset, int PrivateOffset, int PrivateLength, EmMatrix? Matrix, int CharsetOffset, int EncodingOffset, CidTopDictionary Cid) ReadTopDict(
        ReadOnlySpan<byte> data,
        int dataStart,
        int dataLength,
        int maximumSid)
    {
        Span<double> operands = stackalloc double[MaximumOperands];
        var reader = new DictReader(data);
        var charStringsOffset = 0;
        var privateOffset = 0;
        var privateLength = 0;
        EmMatrix? matrix = null;
        var charsetOffset = 0;
        int? encodingOffset = null;
        var cid = new CidTopDictionary(maximumSid);
        while (reader.TryRead(operands, out var operation, out var count))
        {
            var values = operands[..count];
            if (operation == DictOperator.CharStrings)
            {
                Require(count == 1, "Invalid CFF CharStrings entry.");
                charStringsOffset = ReadOffset(values[0], dataStart, dataLength - 1);
                continue;
            }

            if (operation == DictOperator.Private)
            {
                (privateOffset, privateLength) = ReadPrivateRange(values, dataStart, dataLength);
                continue;
            }

            if (operation == DictOperator.FontMatrix)
            {
                matrix = ReadEmMatrix(values);
                continue;
            }

            if (operation == DictOperator.Charset)
            {
                charsetOffset = ReadMappingOffset(operation, values, dataStart, dataLength);
                continue;
            }

            if (operation == DictOperator.Encoding)
            {
                encodingOffset = ReadMappingOffset(operation, values, dataStart, dataLength);
                continue;
            }

            if (operation is >= DictOperator.RegistryOrderingSupplement and <= DictOperator.FontName)
            {
                cid.Read(operation, values, dataStart, dataLength);
                continue;
            }

            ValidateTopEntry(operation, values);
        }

        Require(charStringsOffset != 0, "Missing CFF CharStrings offset.");
        cid.Validate(charsetOffset, privateOffset);
        return (charStringsOffset, privateOffset, privateLength, matrix, charsetOffset, encodingOffset ?? 0, cid);
    }

    /// <summary>Reads and bounds a Private DICT range.</summary>
    /// <param name="values">The decoded size and offset operands.</param>
    /// <param name="dataStart">The first byte after the initial indexes.</param>
    /// <param name="dataLength">The length of the CFF table.</param>
    /// <returns>The checked offset and length.</returns>
    private static (int Offset, int Length) ReadPrivateRange(ReadOnlySpan<double> values, int dataStart, int dataLength)
    {
        const int privateOperands = 2;
        Require(values.Length == privateOperands, "Invalid CFF Private entry.");
        var length = ReadOffset(values[0], 0, dataLength - dataStart);
        return (ReadOffset(values[1], dataStart, dataLength - length), length);
    }

    /// <summary>Validates the remaining geometry profile and metadata entries.</summary>
    /// <param name="operation">The Top DICT operator.</param>
    /// <param name="values">The decoded operands.</param>
    private static void ValidateTopEntry(DictOperator operation, ReadOnlySpan<double> values)
    {
        if (operation == DictOperator.CharstringType)
        {
            const double type2 = 2;
            Require(values.Length == 1, "Invalid CFF CharstringType entry.");
            Require(values.SequenceEqual([type2]), "OpenType CFF fonts use Type 2 charstrings.");
            return;
        }

        if (operation is DictOperator.PaintType or DictOperator.StrokeWidth)
        {
            // WPF renders filled outlines regardless of either value.
            Require(values.Length == 1, "Invalid CFF PaintType or StrokeWidth entry.");
            return;
        }

        ValidateTopMetadata(operation, values.Length);
    }

    /// <summary>Checks optional mapping offsets, which do not affect OpenType glyph IDs.</summary>
    /// <param name="operation">The charset or encoding operator.</param>
    /// <param name="values">The decoded operands.</param>
    /// <param name="dataStart">The start of data after the required initial indexes.</param>
    /// <param name="dataLength">The CFF table length.</param>
    /// <returns>The predefined selector or custom mapping offset.</returns>
    private static int ReadMappingOffset(DictOperator operation, ReadOnlySpan<double> values, int dataStart, int dataLength)
    {
        Require(values.Length == 1, "Invalid CFF charset or encoding entry.");
        var offset = ReadOffset(values[0], 0, dataLength - 1);
        Require(offset <= (operation == DictOperator.Charset ? LastPredefinedCharset : 1) || offset >= dataStart, "Invalid CFF charset or encoding offset.");
        return offset;
    }

    /// <summary>Validates recognized Top DICT metadata and rejects other font profiles.</summary>
    /// <param name="operation">The CFF DICT opcode.</param>
    /// <param name="count">The number of encoded operands.</param>
    private static void ValidateTopMetadata(DictOperator operation, int count)
    {
        const int boundingBoxOperands = 4;
        if (operation == DictOperator.FontBoundingBox)
        {
            Require(count == boundingBoxOperands, "Invalid CFF FontBBox entry.");
            return;
        }

        if (operation == DictOperator.ExtendedUniqueId)
        {
            Require(count > 0, "Invalid CFF XUID entry.");
            return;
        }

        ValidateScalarTopMetadata(operation, count);
    }

    /// <summary>Validates scalar Top DICT metadata.</summary>
    /// <param name="operation">The CFF DICT opcode.</param>
    /// <param name="count">The number of encoded operands.</param>
    private static void ValidateScalarTopMetadata(DictOperator operation, int count)
    {
        // Operators this reader has no use for are ignored, as the CFF specification asks of a reader.
        if (operation is not (<= DictOperator.Weight or DictOperator.UniqueId
            or >= DictOperator.Copyright and <= DictOperator.PaintType
            or DictOperator.PostScript or DictOperator.BaseFontName))
        {
            return;
        }

        Require(count == 1, "Invalid CFF Top DICT metadata.");
    }

    /// <summary>Reads width defaults, the local subroutine offset, and the initial random state.</summary>
    /// <param name="data">The Private DICT bytes.</param>
    /// <returns>Width defaults, the optional relative offset, and the initial random state.</returns>
    private static PrivateDictionary ReadPrivateDict(ReadOnlySpan<byte> data)
    {
        Span<double> operands = stackalloc double[MaximumOperands];
        var reader = new DictReader(data);
        var defaultWidth = 0D;
        var nominalWidth = 0D;
        int? subroutineOffset = null;
        var initialRandomSeed = 0U;
        while (reader.TryRead(operands, out var operation, out var count))
        {
            if (operation == DictOperator.InitialRandomSeed)
            {
                Require(count == 1, "Invalid CFF Private DICT initial random seed entry.");
                initialRandomSeed = unchecked((uint)ReadFixedDictOperand(operands[0], reader.LastOperandIsReal));
                continue;
            }

            if (operation is < DictOperator.Subroutines or > DictOperator.NominalWidth)
            {
                ValidatePrivateHints(operation, count);
                continue;
            }

            Require(count == 1, "Invalid CFF Private DICT width or subroutine entry.");
            if (operation == DictOperator.Subroutines)
            {
                subroutineOffset = ReadOffset(operands[0], 0, int.MaxValue);
            }
            else if (operation == DictOperator.DefaultWidth)
            {
                defaultWidth = ReadFixedDictOperand(operands[0], reader.LastOperandIsReal) / (double)FractionScale;
            }
            else
            {
                nominalWidth = ReadFixedDictOperand(operands[0], reader.LastOperandIsReal) / (double)FractionScale;
            }
        }

        return new(defaultWidth, nominalWidth, subroutineOffset, initialRandomSeed);
    }

    /// <summary>Converts a DICT operand to the native scaler's signed 16.16 format.</summary>
    /// <param name="value">The decoded DICT operand.</param>
    /// <param name="isReal">Whether the DICT encoded the operand as a real.</param>
    /// <returns>The raw fixed-point value.</returns>
    private static int ReadFixedDictOperand(double value, bool isReal)
    {
        if (!isReal)
        {
            // Shifting retains the low 16 bits of the encoded integer.
            return (int)value << FractionBits;
        }

        // The native scaler rounds a single-precision real to 16.16 and uses the signed minimum on overflow.
        var fixedValue = Math.Round((float)value * (double)FractionScale, MidpointRounding.AwayFromZero);
        return fixedValue is >= int.MinValue and <= int.MaxValue ? (int)fixedValue : int.MinValue;
    }

    /// <summary>Checks the operand shape of unhinted Private DICT metadata.</summary>
    /// <param name="operation">The CFF Private DICT opcode.</param>
    /// <param name="count">The number of encoded operands.</param>
    private static void ValidatePrivateHints(DictOperator operation, int count)
    {
        const int maximumBlueValues = 14;
        const int maximumOtherBlueValues = 10;
        const int maximumStemSnapValues = 12;
        if (operation is >= DictOperator.BlueValues and <= DictOperator.FamilyOtherBlues)
        {
            var maximum = operation is DictOperator.BlueValues or DictOperator.FamilyBlues ? maximumBlueValues : maximumOtherBlueValues;
            Require((count & 1) == 0 && count <= maximum, "Invalid CFF blue-zone array.");
            return;
        }

        if (operation is DictOperator.StemSnapHorizontal or DictOperator.StemSnapVertical)
        {
            Require(count <= maximumStemSnapValues, "Invalid CFF stem-snap array.");
            return;
        }

        ValidateScalarPrivateHint(operation, count);
    }

    /// <summary>Checks one scalar Private DICT hint entry.</summary>
    /// <param name="operation">The CFF Private DICT opcode.</param>
    /// <param name="count">The number of encoded operands.</param>
    private static void ValidateScalarPrivateHint(DictOperator operation, int count)
    {
        // Operators this reader has no use for are ignored, as the CFF specification asks of a reader.
        if (operation is not (DictOperator.StandardHorizontalWidth or DictOperator.StandardVerticalWidth
            or >= DictOperator.BlueScale and <= DictOperator.BlueFuzz
            or DictOperator.ForceBold
            or >= DictOperator.LanguageGroup and <= DictOperator.ExpansionFactor))
        {
            return;
        }

        Require(count == 1, "Invalid CFF Private DICT hint entry.");
    }

    /// <summary>Validates a nonnegative integer offset against its permitted range.</summary>
    /// <param name="value">The decoded DICT value.</param>
    /// <param name="minimum">The first allowed offset.</param>
    /// <param name="maximum">The last allowed offset.</param>
    /// <returns>The checked offset.</returns>
    private static int ReadOffset(double value, int minimum, int maximum)
    {
        Require(value >= minimum && value <= maximum && double.IsInteger(value), "Invalid CFF offset.");
        return (int)value;
    }

    /// <summary>Tests whether a nonempty range overlaps another half-open range.</summary>
    /// <param name="offset">The first range's offset.</param>
    /// <param name="length">The first range's length.</param>
    /// <param name="start">The second range's start.</param>
    /// <param name="end">The second range's exclusive end.</param>
    /// <returns>Whether the ranges overlap.</returns>
    private static bool Overlaps(int offset, int length, int start, int end) => length != 0 && offset < end && start < offset + length;

    /// <summary>Reports malformed CFF data.</summary>
    /// <param name="condition">Whether the required invariant holds.</param>
    /// <param name="message">The diagnostic for a failed invariant.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidDataException(message);
    }

    /// <summary>Reads a signed short or compact CFF number.</summary>
    /// <param name="token">The leading encoding byte.</param>
    /// <param name="remaining">The remaining bytes of the program.</param>
    /// <returns>The decoded number.</returns>
    private static int ReadNumber(int token, ref ReadOnlySpan<byte> remaining)
    {
        const int singleByteUpper = 246;
        const int twoBytePositiveLower = 247;
        const int twoBytePositiveUpper = 250;
        const int twoByteNegativeLower = 251;
        const int singleByteBias = 139;
        const int twoByteBias = 108;
        const int byteRange = 1 << BitsPerByte;
        if (token == ShortIntegerToken)
        {
            Require(remaining.Length >= sizeof(short), "Truncated CFF short integer.");
            var value = BinaryPrimitives.ReadInt16BigEndian(remaining);
            remaining = remaining[sizeof(short)..];
            return value;
        }

        return token switch
        {
            <= singleByteUpper => token - singleByteBias,
            <= twoBytePositiveUpper => ((token - twoBytePositiveLower) * byteRange) + ReadByte(ref remaining) + twoByteBias,
            _ => -((token - twoByteNegativeLower) * byteRange) - ReadByte(ref remaining) - twoByteBias,
        };
    }

    /// <summary>Reads the next byte or rejects a truncated token.</summary>
    /// <param name="remaining">The remaining program bytes.</param>
    /// <returns>The next byte.</returns>
    private static byte ReadByte(ref ReadOnlySpan<byte> remaining)
    {
        Require(!remaining.IsEmpty, "Truncated CFF byte sequence.");
        var value = remaining[0];
        remaining = remaining[1..];
        return value;
    }

    /// <summary>Reads a signed big-endian 32-bit value.</summary>
    /// <param name="remaining">The remaining program bytes.</param>
    /// <returns>The next value.</returns>
    private static int ReadInt32(ref ReadOnlySpan<byte> remaining)
    {
        Require(remaining.Length >= sizeof(int), "Truncated CFF 32-bit value.");
        var value = BinaryPrimitives.ReadInt32BigEndian(remaining);
        remaining = remaining[sizeof(int)..];
        return value;
    }

    /// <summary>Reads a nibble-encoded DICT real using invariant culture.</summary>
    /// <param name="remaining">The remaining DICT bytes.</param>
    /// <returns>The finite real value.</returns>
    private static double ReadReal(ref ReadOnlySpan<byte> remaining)
    {
        const int bitsPerNibble = 4;
        const int longestNibble = 2;
        Span<char> characters = stackalloc char[64];
        var length = 0;
        while (!remaining.IsEmpty)
        {
            var pair = ReadByte(ref remaining);
            for (var shift = bitsPerNibble; shift >= 0; shift -= bitsPerNibble)
            {
                var nibble = (pair >> shift) & 0xF;
                if (nibble == 0xF)
                {
                    Require(shift == 0 || (pair & 0xF) == 0xF, "Invalid CFF DICT real padding.");
                    var parsed = double.TryParse(characters[..length], NumberStyles.Float, CultureInfo.InvariantCulture, out var value);
                    Require(parsed && double.IsFinite(value), "Invalid CFF DICT real.");
                    return value;
                }

                Require(length <= characters.Length - longestNibble && nibble != 0xD, "Invalid CFF DICT real.");
                characters[length] = "0123456789.EE -"[nibble];
                length++;
                if (nibble == 0xC)
                {
                    characters[length] = '-';
                    length++;
                }
            }
        }

        throw new InvalidDataException("Unterminated CFF DICT real.");
    }

    /// <summary>Checks the encoded byte width of CFF offsets.</summary>
    /// <param name="size">The encoded offset byte width.</param>
    private static void ValidateOffsetSize(int size)
    {
        const int maximumOffsetSize = 4;
        Require(size is >= 1 and <= maximumOffsetSize, "Invalid CFF offset size.");
    }

    /// <summary>Retains a validated CFF INDEX without copying its offset array.</summary>
    /// <param name="Count">The number of indexed objects.</param>
    /// <param name="OffsetSize">The number of bytes per offset.</param>
    /// <param name="Offsets">The offset-array position within the CFF table.</param>
    /// <param name="DataStart">The object-data position within the CFF table.</param>
    private readonly record struct Index(int Count, int OffsetSize, int Offsets, int DataStart)
    {
        /// <summary>Reads one INDEX and advances past its last object.</summary>
        /// <param name="data">The entire CFF table.</param>
        /// <param name="offset">The current table position.</param>
        /// <param name="wideCount">Whether the object count is a 32-bit value, as in CFF2.</param>
        /// <returns>The validated INDEX.</returns>
        internal static Index Read(ReadOnlySpan<byte> data, ref int offset, bool wideCount = false)
        {
            var countSize = wideCount ? sizeof(uint) : sizeof(ushort);
            Require(data.Length - offset >= countSize, "Truncated CFF INDEX count.");
            var wideValue = wideCount ? BinaryPrimitives.ReadUInt32BigEndian(data[offset..]) : BinaryPrimitives.ReadUInt16BigEndian(data[offset..]);
            Require(wideValue < data.Length, "Invalid CFF INDEX count.");
            var count = (int)wideValue;
            offset += countSize;
            if (count == 0)
            {
                return default;
            }

            Require(offset < data.Length, "Truncated CFF INDEX offset size.");
            var size = data[offset];
            offset++;
            ValidateOffsetSize(size);
            var offsetBytes = (long)(count + 1) * size;
            Require(offsetBytes <= data.Length - offset, "Truncated CFF INDEX offset array.");
            var dataStart = offset + (int)offsetBytes;
            var maximumOffset = (uint)(data.Length - dataStart) + 1U;
            var previous = ReadIndexOffset(data.Slice(offset, size));
            Require(previous == 1, "A CFF INDEX must start at offset 1.");
            for (var i = 1; i <= count; i++)
            {
                var current = ReadIndexOffset(data.Slice(offset + (i * size), size));
                Require(current >= previous && current <= maximumOffset, "Invalid CFF INDEX object offset.");
                previous = current;
            }

            var index = new Index(count, size, offset, dataStart);
            offset = dataStart + (int)(previous - 1);
            return index;
        }

        /// <summary>Gets the indexed object's byte span.</summary>
        /// <param name="data">The entire CFF table.</param>
        /// <param name="index">The object index.</param>
        /// <returns>The selected object.</returns>
        internal ReadOnlySpan<byte> Get(ReadOnlySpan<byte> data, int index)
        {
            Require((uint)index < (uint)Count, "Invalid CFF object index.");
            var offset = Offsets + (index * OffsetSize);
            var start = (int)(ReadIndexOffset(data.Slice(offset, OffsetSize)) - 1);
            var end = (int)(ReadIndexOffset(data.Slice(offset + OffsetSize, OffsetSize)) - 1);
            return data.Slice(DataStart + start, end - start);
        }

        /// <summary>Reads a one-based variable-width unsigned offset.</summary>
        /// <param name="data">The exact bytes of one offset.</param>
        /// <returns>The encoded offset.</returns>
        private static uint ReadIndexOffset(ReadOnlySpan<byte> data)
        {
            var value = 0U;
            foreach (var item in data)
            {
                value = (value << 8) | item;
            }

            return value;
        }
    }

    /// <summary>The Private DICT settings used to decode glyphs.</summary>
    /// <param name="DefaultWidth">The default glyph width.</param>
    /// <param name="NominalWidth">The base for explicit widths.</param>
    /// <param name="SubroutineOffset">The optional relative offset to the local subroutines.</param>
    /// <param name="InitialRandomSeed">The starting 16.16 random state.</param>
    /// <param name="VariationIndex">The CFF2 item variation data selected for the glyphs of the dictionary.</param>
    private readonly record struct PrivateDictionary(double DefaultWidth, double NominalWidth, int? SubroutineOffset, uint InitialRandomSeed, int VariationIndex = 0);

    /// <summary>The variation data of a CFF2 font.</summary>
    /// <param name="RegionCounts">The number of active regions of each item variation data of the variation store.</param>
    /// <param name="BlendScalars">The scalar of each active region of each item variation data at the instance, empty for the default instance.</param>
    private readonly record struct Cff2Variation(int[] RegionCounts, double[][] BlendScalars);

    /// <summary>The settings shared by a glyph and all of its subroutines.</summary>
    /// <param name="LocalSubroutines">The local subroutines INDEX.</param>
    /// <param name="Private">The Private DICT settings.</param>
    /// <param name="DesignScale">The uniform scale from charstring coordinates to design units.</param>
    /// <param name="Matrix">The transform to design units when it is not a uniform scale, otherwise null.</param>
    private readonly record struct GlyphDictionary(Index LocalSubroutines, PrivateDictionary Private, double DesignScale, DesignMatrix? Matrix = null);

    /// <summary>Reads operand groups from a bounded DICT byte span.</summary>
    /// <param name="data">The complete DICT.</param>
    private ref struct DictReader(ReadOnlySpan<byte> data)
    {
        /// <summary>The operator bit set for this DICT.</summary>
        private UInt128 _seen;

        /// <summary>The remaining DICT bytes.</summary>
        private ReadOnlySpan<byte> _remaining = data;

        /// <summary>Gets whether the last operand in the current group was encoded as a real.</summary>
        internal bool LastOperandIsReal { get; private set; }

        /// <summary>Reads the next operator and its operands.</summary>
        /// <param name="operands">The caller's fixed-size operand buffer.</param>
        /// <param name="operation">The byte or escaped opcode.</param>
        /// <param name="count">The number of associated operands.</param>
        /// <returns>Whether the DICT contains another operator.</returns>
        internal bool TryRead(scoped Span<double> operands, out DictOperator operation, out int count)
        {
            const int integerToken = 29;
            const int realToken = 30;
            count = 0;
            LastOperandIsReal = false;
            while (!_remaining.IsEmpty)
            {
                var token = ReadByte(ref _remaining);
                if (token is ShortIntegerToken or integerToken or realToken or >= FirstCompactIntegerToken and <= LastCompactIntegerToken)
                {
                    Require(count < operands.Length, "CFF DICT operand stack overflow.");
                    operands[count] = token switch
                    {
                        integerToken => ReadInt32(ref _remaining),
                        realToken => ReadReal(ref _remaining),
                        _ => ReadNumber(token, ref _remaining),
                    };
                    LastOperandIsReal = token == realToken;
                    count++;
                    continue;
                }

                operation = ReadOperator(token);
                return true;
            }

            Require(count == 0, "CFF DICT ends with unused operands.");
            operation = 0;
            return false;
        }

        /// <summary>Reads and checks a possibly escaped operator.</summary>
        /// <param name="token">The operator's first byte.</param>
        /// <returns>The complete DICT operator.</returns>
        private DictOperator ReadOperator(int token)
        {
            const int escape = 12;
            const int maximumOneByteOperator = 27;
            const int maximumEscapedOperator = 38;
            Require(token <= maximumOneByteOperator, "Invalid CFF DICT token.");
            var bit = token;
            var operation = token;
            if (token == escape)
            {
                var escaped = ReadByte(ref _remaining);
                Require(escaped <= maximumEscapedOperator, "Invalid escaped CFF DICT operator.");
                operation = (escape << BitsPerByte) | escaped;
                bit = maximumOneByteOperator + 1 + escaped;
            }

            var dictOperator = (DictOperator)operation;
            if (dictOperator is DictOperator.PaintType or DictOperator.StrokeWidth or DictOperator.InitialRandomSeed or DictOperator.Blend)
            {
                // WPF ignores repeated paint settings and uses the last initial random seed; a CFF2 DICT may blend several operands.
                return dictOperator;
            }

            var mask = UInt128.One << bit;
            Require((_seen & mask) == UInt128.Zero, "Duplicate CFF DICT operator.");
            _seen |= mask;
            return dictOperator;
        }
    }
}
