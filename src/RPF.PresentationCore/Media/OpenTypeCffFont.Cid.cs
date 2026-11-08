// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace System.Windows.Media;

/// <summary>Resolves the per-glyph dictionaries in the supported CID-keyed CFF1 profile.</summary>
internal sealed partial class OpenTypeCffFont
{
    /// <summary>Gets the highest SID in the standard strings and the String INDEX.</summary>
    /// <param name="stringCount">The number of custom strings.</param>
    /// <returns>The last permitted SID.</returns>
    private static int GetMaximumSid(int stringCount)
    {
        const int lastStandardSid = 390;
        const int lastPermittedSid = 64_999;
        return Math.Min(lastStandardSid + stringCount, lastPermittedSid);
    }

    /// <summary>Reads a CID font's Font DICT selection and private settings.</summary>
    /// <param name="data">The immutable CFF table.</param>
    /// <param name="dataStart">The first byte after the initial indexes.</param>
    /// <param name="cid">The validated CID Top DICT settings.</param>
    /// <param name="charStrings">The CharStrings INDEX range.</param>
    /// <param name="charsetOffset">The custom CID charset offset.</param>
    /// <param name="metrics">The validated SFNT metrics.</param>
    /// <param name="topDesignScale">The scale of an explicit Top DICT FontMatrix, when present.</param>
    /// <returns>The selected Font DICT settings for each glyph.</returns>
    private static CidDictionaries ReadCidDictionaries(
        ReadOnlySpan<byte> data,
        int dataStart,
        CidTopDictionary cid,
        (int Start, int End) charStrings,
        int charsetOffset,
        OpenTypeFontMetrics metrics,
        double? topDesignScale)
    {
        const int maximumDictionaries = byte.MaxValue + 1;
        var arrayEnd = cid.ArrayOffset;
        var fontDictionaries = Index.Read(data, ref arrayEnd);
        Require(fontDictionaries.Count is > 0 and <= maximumDictionaries, "Invalid CFF Font DICT count.");

        List<(int Start, int End)> ranges = [charStrings];
        AddCidRange(ranges, cid.ArrayOffset, arrayEnd - cid.ArrayOffset);
        var selection = ReadFdSelect(data[cid.SelectOffset..], metrics.GlyphCount, fontDictionaries.Count, out var selectLength);
        AddCidRange(ranges, cid.SelectOffset, selectLength);
        AddCidRange(ranges, charsetOffset, ReadCidCharsetLength(data[charsetOffset..], metrics.GlyphCount));

        var dictionaries = new GlyphDictionary[fontDictionaries.Count];
        Dictionary<(int Offset, int Length), (Index LocalSubroutines, PrivateDictionary Settings)> privateDictionaries = [];
        Dictionary<int, Index> localSubroutines = [];
        for (var i = 0; i < dictionaries.Length; i++)
        {
            var (range, designScale) = ReadFontDict(fontDictionaries.Get(data, i), dataStart, data.Length, cid.MaximumSid, metrics.UnitsPerEm, topDesignScale);
            ref var dictionary = ref CollectionsMarshal.GetValueRefOrAddDefault(privateDictionaries, range, out var exists);
            if (!exists)
            {
                dictionary = ReadCidPrivateDictionary(data, range, ranges, localSubroutines);
            }

            dictionaries[i] = new(dictionary.LocalSubroutines, dictionary.Settings, designScale);
        }

        return new(selection, dictionaries);
    }

    /// <summary>Reads the geometry-relevant entries from one Font DICT.</summary>
    /// <param name="data">The Font DICT bytes.</param>
    /// <param name="dataStart">The first byte after the initial indexes.</param>
    /// <param name="dataLength">The length of the CFF table.</param>
    /// <param name="maximumSid">The highest valid string identifier.</param>
    /// <param name="unitsPerEm">The units per em from the OpenType head table.</param>
    /// <param name="topDesignScale">The scale of an explicit Top DICT FontMatrix, when present.</param>
    /// <returns>The validated Private DICT range and the effective glyph scale.</returns>
    private static ((int Offset, int Length) PrivateRange, double DesignScale) ReadFontDict(
        ReadOnlySpan<byte> data,
        int dataStart,
        int dataLength,
        int maximumSid,
        ushort unitsPerEm,
        double? topDesignScale)
    {
        const int maximumFontMatrixUnitsPerEm = 6_553;
        Span<double> operands = stackalloc double[MaximumOperands];
        var reader = new DictReader(data);
        (int Offset, int Length) range = default;
        var designScale = topDesignScale ?? 1;
        while (reader.TryRead(operands, out var operation, out var count))
        {
            if (operation == DictOperator.Private)
            {
                range = ReadPrivateRange(operands[..count], dataStart, dataLength);
                continue;
            }

            if (operation == DictOperator.FontName)
            {
                Require(count == 1, "Invalid CFF FontName entry.");
                _ = ReadOffset(operands[0], 0, maximumSid);
                continue;
            }

            if (operation == DictOperator.FontMatrix)
            {
                if (topDesignScale.HasValue || unitsPerEm > maximumFontMatrixUnitsPerEm)
                {
                    throw new NotSupportedException("CFF Font DICT matrices require an omitted Top DICT matrix and at most 6553 units per em.");
                }

                designScale = ReadFontMatrixScale(operands[..count], unitsPerEm);
                continue;
            }

            throw new NotSupportedException("Unsupported CFF Font DICT operator.");
        }

        Require(range.Offset != 0, "Missing CFF Font DICT Private entry.");
        return (range, designScale);
    }

    /// <summary>Reads a CID Private DICT and its optional local subroutine INDEX.</summary>
    /// <param name="data">The CFF table.</param>
    /// <param name="range">The Private DICT range.</param>
    /// <param name="ranges">The already validated CID structures.</param>
    /// <param name="localSubroutines">Previously validated local indexes shared by Font DICTs.</param>
    /// <returns>The local subroutines and private settings shared by Font DICTs with this range.</returns>
    private static (Index LocalSubroutines, PrivateDictionary Settings) ReadCidPrivateDictionary(
        ReadOnlySpan<byte> data,
        (int Offset, int Length) range,
        List<(int Start, int End)> ranges,
        Dictionary<int, Index> localSubroutines)
    {
        AddCidRange(ranges, range.Offset, range.Length);
        var settings = ReadPrivateDict(data.Slice(range.Offset, range.Length));
        var index = default(Index);
        if (settings.SubroutineOffset is int relative)
        {
            Require(relative >= range.Length && relative <= data.Length - range.Offset, "Invalid CFF local subroutine offset.");
            var start = range.Offset + relative;
            ref var subroutines = ref CollectionsMarshal.GetValueRefOrAddDefault(localSubroutines, start, out var exists);
            if (!exists)
            {
                var end = start;
                subroutines = Index.Read(data, ref end);
                AddCidRange(ranges, start, end - start);
            }

            index = subroutines;
        }

        return (index, settings);
    }

    /// <summary>Records a nonempty CID structure after checking it for overlap.</summary>
    /// <param name="ranges">The already validated structures.</param>
    /// <param name="start">The start of the structure.</param>
    /// <param name="length">The validated length.</param>
    private static void AddCidRange(List<(int Start, int End)> ranges, int start, int length)
    {
        if (length == 0)
        {
            return;
        }

        foreach (var range in ranges)
        {
            Require(!Overlaps(start, length, range.Start, range.End), "Overlapping CFF CID structures.");
        }

        ranges.Add((start, start + length));
    }

    /// <summary>Validates the byte extent of a CID charset without interpreting CIDs as glyph names.</summary>
    /// <param name="data">The CFF bytes starting at the charset.</param>
    /// <param name="glyphCount">The number of glyphs, including .notdef.</param>
    /// <returns>The charset length.</returns>
    private static int ReadCidCharsetLength(ReadOnlySpan<byte> data, int glyphCount)
    {
        var originalLength = data.Length;
        var rangeBytes = ReadByte(ref data);
        Require(rangeBytes <= sizeof(ushort), "Invalid CFF CID charset format.");
        var entrySize = sizeof(ushort) + rangeBytes;
        for (var remaining = glyphCount - 1; remaining > 0;)
        {
            Require(data.Length >= entrySize, "Truncated CFF CID charset.");
            var firstCid = BinaryPrimitives.ReadUInt16BigEndian(data);
            var additionalGlyphs = rangeBytes switch
            {
                0 => 0,
                1 => data[sizeof(ushort)],
                _ => BinaryPrimitives.ReadUInt16BigEndian(data[sizeof(ushort)..]),
            };
            Require(firstCid != 0 && firstCid + additionalGlyphs <= ushort.MaxValue && additionalGlyphs < remaining, "Invalid CFF CID charset range.");
            remaining -= additionalGlyphs + 1;
            data = data[entrySize..];
        }

        return originalLength - data.Length;
    }

    /// <summary>Reads one FD index per glyph from FDSelect format 0 or 3.</summary>
    /// <param name="data">The CFF bytes starting at FDSelect.</param>
    /// <param name="glyphCount">The validated glyph count.</param>
    /// <param name="dictionaryCount">The number of Font DICTs.</param>
    /// <param name="length">The validated byte length of FDSelect.</param>
    /// <returns>The Font DICT index for each glyph.</returns>
    private static byte[] ReadFdSelect(ReadOnlySpan<byte> data, int glyphCount, int dictionaryCount, out int length)
    {
        const int rangeFormat = 3;
        var format = ReadByte(ref data);
        if (format == rangeFormat)
        {
            return ReadFdSelectRanges(data, glyphCount, dictionaryCount, out length);
        }

        if (format != 0)
        {
            throw new NotSupportedException("Only CFF FDSelect formats 0 and 3 are supported.");
        }

        Require(data.Length >= glyphCount, "Truncated CFF FDSelect.");
        var glyphs = data[..glyphCount];
        foreach (var dictionary in glyphs)
        {
            Require(dictionary < dictionaryCount, "Invalid CFF FDSelect dictionary index.");
        }

        length = sizeof(byte) + glyphCount;
        return glyphs.ToArray();
    }

    /// <summary>Expands contiguous format 3 ranges into a bounded lookup by glyph ID.</summary>
    /// <param name="data">The bytes following the format byte.</param>
    /// <param name="glyphCount">The validated glyph count.</param>
    /// <param name="dictionaryCount">The number of Font DICTs.</param>
    /// <param name="length">The total length of FDSelect, including its format byte.</param>
    /// <returns>The Font DICT index for each glyph.</returns>
    private static byte[] ReadFdSelectRanges(ReadOnlySpan<byte> data, int glyphCount, int dictionaryCount, out int length)
    {
        const int rangeSize = sizeof(ushort) + sizeof(byte);
        Require(data.Length >= sizeof(ushort), "Truncated CFF FDSelect range count.");
        var rangeCount = BinaryPrimitives.ReadUInt16BigEndian(data);
        Require(rangeCount != 0 && rangeCount <= glyphCount, "Invalid CFF FDSelect range count.");
        var sentinelOffset = sizeof(ushort) + (rangeCount * rangeSize);
        Require(data.Length >= sentinelOffset + sizeof(ushort), "Truncated CFF FDSelect ranges.");
        Require(BinaryPrimitives.ReadUInt16BigEndian(data[sentinelOffset..]) == glyphCount, "Invalid CFF FDSelect sentinel.");

        var range = data[sizeof(ushort)..];
        Require(BinaryPrimitives.ReadUInt16BigEndian(range) == 0, "CFF FDSelect ranges must start at glyph 0.");
        var selection = new byte[glyphCount];
        var firstGlyph = 0;
        for (var i = 0; i < rangeCount; i++)
        {
            var dictionary = range[sizeof(ushort)];
            range = range[rangeSize..];
            var endGlyph = BinaryPrimitives.ReadUInt16BigEndian(range);
            Require(endGlyph > firstGlyph && endGlyph <= glyphCount, "Invalid CFF FDSelect glyph range.");
            Require(dictionary < dictionaryCount, "Invalid CFF FDSelect dictionary index.");
            selection.AsSpan(firstGlyph, endGlyph - firstGlyph).Fill(dictionary);
            firstGlyph = endGlyph;
        }

        length = sizeof(byte) + sentinelOffset + sizeof(ushort);
        return selection;
    }

    /// <summary>Gets the glyph settings by glyph ID.</summary>
    /// <param name="glyphId">The validated glyph ID.</param>
    /// <returns>The glyph's dictionary settings.</returns>
    private GlyphDictionary GetGlyphDictionary(int glyphId) =>
        _cidDictionaries is { } cid ? cid.Dictionaries[cid.GlyphSelection[glyphId]] : _glyphDictionary;

    /// <summary>The CID metadata gathered while reading a Top DICT.</summary>
    /// <param name="maximumSid">The highest valid string identifier.</param>
    private struct CidTopDictionary(int maximumSid)
    {
        /// <summary>Whether the Top DICT contains ROS.</summary>
        private bool _hasRos;

        /// <summary>Whether the Top DICT contains optional CID metadata.</summary>
        private bool _hasMetadata;

        /// <summary>Gets the highest valid string identifier.</summary>
        internal readonly int MaximumSid { get; } = maximumSid;

        /// <summary>Gets the Font DICT INDEX offset.</summary>
        internal int ArrayOffset { get; private set; }

        /// <summary>Gets the FDSelect offset.</summary>
        internal int SelectOffset { get; private set; }

        /// <summary>Reads one CID-related entry from the Top DICT.</summary>
        /// <param name="operation">The Top DICT operator.</param>
        /// <param name="values">The operands.</param>
        /// <param name="dataStart">The first byte after the initial indexes.</param>
        /// <param name="dataLength">The length of the CFF table.</param>
        internal void Read(DictOperator operation, ReadOnlySpan<double> values, int dataStart, int dataLength)
        {
            const int rosOperands = 3;
            if (operation == DictOperator.RegistryOrderingSupplement)
            {
                Require(values.Length == rosOperands, "Invalid CFF ROS entry.");
                _ = ReadOffset(values[0], 0, MaximumSid);
                _ = ReadOffset(values[1], 0, MaximumSid);
                _ = ReadOffset(values[2], 0, int.MaxValue);
                _hasRos = true;
                return;
            }

            Require(values.Length == 1, "Invalid CFF CID Top DICT entry.");
            if (operation == DictOperator.FontDictionaryArray)
            {
                ArrayOffset = ReadOffset(values[0], dataStart, dataLength - 1);
            }
            else if (operation == DictOperator.FontDictionarySelect)
            {
                SelectOffset = ReadOffset(values[0], dataStart, dataLength - 1);
            }
            else if (operation is >= DictOperator.CidFontVersion and <= DictOperator.CidUniqueIdBase)
            {
                _hasMetadata = true;
            }
            else
            {
                throw new NotSupportedException("Unsupported CFF CID Top DICT operator.");
            }
        }

        /// <summary>Checks the required CID entries after reading the Top DICT.</summary>
        /// <param name="charsetOffset">The charset selector.</param>
        /// <param name="privateOffset">The Top DICT Private offset.</param>
        /// <param name="hasEncoding">Whether the Top DICT supplies an Encoding entry.</param>
        /// <param name="unitsPerEm">The units per em from the OpenType head table.</param>
        /// <param name="designScale">The scale of an explicit Top DICT FontMatrix, when present.</param>
        internal readonly void Validate(int charsetOffset, int privateOffset, bool hasEncoding, ushort unitsPerEm, double? designScale)
        {
            var hasFontDictionaries = ArrayOffset != 0 || SelectOffset != 0;
            if (!hasFontDictionaries && !_hasRos && !_hasMetadata)
            {
                return;
            }

            if (!hasFontDictionaries)
            {
                throw new NotSupportedException("CID-keyed CFF requires FDArray and FDSelect.");
            }

            Require(_hasRos && ArrayOffset != 0 && SelectOffset != 0, "Missing CFF ROS, FDArray, or FDSelect.");
            Require(charsetOffset > LastPredefinedCharset && privateOffset == 0, "Invalid CFF CID charset or Top DICT Private entry.");
            ValidateProfile(hasEncoding, unitsPerEm, designScale);
        }

        /// <summary>Checks the supported CID Top DICT encoding and matrix profiles.</summary>
        /// <param name="hasEncoding">Whether the Top DICT supplies an Encoding entry.</param>
        /// <param name="unitsPerEm">The units per em from the OpenType head table.</param>
        /// <param name="designScale">The scale of an explicit Top DICT FontMatrix, when present.</param>
        private static void ValidateProfile(bool hasEncoding, ushort unitsPerEm, double? designScale)
        {
            if (hasEncoding)
            {
                throw new NotSupportedException("CFF CID fonts with an explicit Encoding are unsupported.");
            }

            if (designScale is null or 1 || unitsPerEm <= MaximumOutlineUnitsPerEm)
            {
                return;
            }

            throw new NotSupportedException("High units per em with a nonidentity CFF Top DICT matrix require a name-keyed font.");
        }
    }

    /// <summary>The Font DICT selection and its validated glyph settings.</summary>
    /// <param name="GlyphSelection">The Font DICT index for each glyph ID.</param>
    /// <param name="Dictionaries">The glyph settings for each Font DICT.</param>
    private sealed record CidDictionaries(byte[] GlyphSelection, GlyphDictionary[] Dictionaries);
}
