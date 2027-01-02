// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

namespace RPF.FontOracle;

/// <summary>Builds controlled CID-keyed CFF1 fonts with independent Font DICTs.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Builds a CID-keyed face with different widths, seeds, and local subroutines per Font DICT.</summary>
    /// <param name="useRanges">Whether to encode FDSelect as format 3 instead of format 0.</param>
    /// <param name="composite">Whether to replace glyph three with a four-operand endchar.</param>
    /// <param name="tableOverrides">Replacement CFF structures placed at the end of the table.</param>
    /// <param name="fontDictionaryCount">The number of entries in FDArray.</param>
    /// <param name="offsetOverrides">Alternate offsets for the second Private DICT or Local Subrs INDEX, or a structure collision.</param>
    /// <param name="options">Optional Font DICT metadata, design scale, and control glyph settings.</param>
    /// <param name="localPadding">Extra tokens to execute inside the second local subroutine.</param>
    /// <returns>The checksum-adjusted OpenType face.</returns>
    internal static byte[] CreateCffCid(
        bool useRanges,
        bool composite = false,
        (byte[]? Select, byte[]? Charset, byte[]? FontArray) tableOverrides = default,
        int fontDictionaryCount = 2,
        (int? Private, int? Subrs, bool PrivateOverlapsSelect, bool PrivateOverlapsLocal) offsetOverrides = default,
        CidFontOptions? options = null,
        byte[]? localPadding = null)
    {
        options ??= new();
        var identity = Guid.NewGuid().ToString("N");
        byte[] header = [1, 0, 4, 4];
        var names = CffIndex([Encoding.ASCII.GetBytes($"CidProbe{identity}")]);
        var strings = CffIndex([
            "Adobe"u8.ToArray(),
            "Identity"u8.ToArray(),
            Encoding.ASCII.GetBytes($"CidFirst{identity}"),
            Encoding.ASCII.GetBytes($"CidSecond{identity}")]);
        var globals = CffIndex([Convert.FromHexString("200A0B")]); // Call local subroutine zero, then return.

        byte[] defaultCharset = [1, 0, 34, 5]; // GIDs 1–6 have CIDs 34–39, deliberately distinct from their GIDs.
        var charset = tableOverrides.Charset is null ? defaultCharset : [];

        // GIDs 0 and 2 use FD 1, while GID 1 uses FD 0. GIDs 4 and 5 share a format-3 range.
        byte[] rangeSelect = [3, 0, 6, 0, 0, 1, 0, 1, 0, 0, 2, 1, 0, 3, 0, 0, 4, 1, 0, 6, 0, 0, 7];
        byte[] arraySelect = [0, 1, 0, 1, 0, 1, 1, 0];
        var defaultSelect = useRanges ? rangeSelect : arraySelect;
        var select = tableOverrides.Select is null ? defaultSelect : [];
        var (charStrings, firstPrivate, secondPrivate, firstSubrs, secondSubrs) = CreateCffCidGlyphData(composite, options, offsetOverrides.Subrs, localPadding);
        var useSharedPrivate = options.SharePrivate && !options.SeparatePrivate;

        var charsetOffset = header.Length + names.Length + TopDictionary(0, 0, 0, 0).Length + strings.Length + globals.Length;
        var selectOffset = charsetOffset + charset.Length;
        var charStringsOffset = selectOffset + select.Length;
        var fontArrayOffset = charStringsOffset + charStrings.Length;
        var firstPrivateOffset = fontArrayOffset + (tableOverrides.FontArray is null ? FontDictionaries(0, 0).Length : 0);
        var secondPrivateOffset = firstPrivateOffset + firstPrivate.Length + firstSubrs.Length;
        var trailingOffset = secondPrivateOffset + secondPrivate.Length + secondSubrs.Length;
        var secondLocation = CffCidSecondPrivateLocation(offsetOverrides, (selectOffset, firstPrivateOffset + firstPrivate.Length, secondPrivateOffset));
        var array = tableOverrides.FontArray is null ? FontDictionaries(firstPrivateOffset, secondLocation) : [];
        byte[] cff = [
            .. header, .. names, .. TopDictionary(
                StructureOffset(charsetOffset, tableOverrides.Charset),
                StructureOffset(selectOffset, tableOverrides.Select),
                charStringsOffset,
                StructureOffset(fontArrayOffset, tableOverrides.FontArray)), .. strings, .. globals,
            .. charset, .. select, .. charStrings, .. array, .. firstPrivate, .. firstSubrs, .. secondPrivate, .. secondSubrs,
            .. TrailingOverride()];
        return WrapCffCid(identity, cff, options.DesignUnits ?? UnitsPerEm);

        int StructureOffset(int standard, byte[]? replacement) => replacement is null ? standard : trailingOffset;

        byte[] TrailingOverride() => tableOverrides.Select ?? tableOverrides.Charset ?? tableOverrides.FontArray ?? [];

        byte[] TopDictionary(int charsetStart, int selectStart, int charStringsStart, int fontDictionariesStart) =>
            CffCidTopDictionary(charsetStart, selectStart, charStringsStart, fontDictionariesStart, options.Matrices.Top ?? [], options.IncludeEncoding);

        byte[] FontDictionaries(int firstStart, int secondStart) =>
            CffCidFontDictionaries(
                fontDictionaryCount,
                (firstPrivate.Length, firstStart),
                (useSharedPrivate ? firstPrivate.Length : secondPrivate.Length, useSharedPrivate ? firstStart : secondStart),
                (options.Matrices.First ?? [], options.Matrices.Second ?? []));
    }

    /// <summary>Packages a CID CFF table with the fixture's shared SFNT tables.</summary>
    /// <param name="identity">The face's unique identity.</param>
    /// <param name="cff">The complete CFF table.</param>
    /// <param name="designUnits">The head table's units per em.</param>
    /// <returns>The checksum-adjusted OpenType face.</returns>
    private static byte[] WrapCffCid(string identity, byte[] cff, int designUnits)
    {
        const uint headTag = 0x68656164;
        const int unitsPerEmOffset = 18;
        var tables = CreateCffFaceTables(identity);
        U16(tables[headTag], unitsPerEmOffset, designUnits);
        AddVerticalTables(tables);
        tables[CffFixtureTableTag] = cff;
        return WrapCff(tables);
    }

    /// <summary>Builds either the basic CID programs or fractional programs for matrix testing.</summary>
    /// <param name="composite">Whether to replace glyph three with a four-operand endchar in the basic fixture.</param>
    /// <param name="options">The fixture settings.</param>
    /// <param name="subrsOffsetOverride">An invalid local offset for the second Private DICT.</param>
    /// <param name="localPadding">Extra Type 2 tokens in the second local subroutine.</param>
    /// <returns>The glyph programs, Private DICTs and local subroutines.</returns>
    private static (byte[] CharStrings, byte[] First, byte[] Second, byte[] FirstSubrs, byte[] SecondSubrs) CreateCffCidGlyphData(
        bool composite,
        CidFontOptions options,
        int? subrsOffsetOverride,
        byte[]? localPadding)
    {
        var (first, second, firstSubrs, secondSubrs) = options.CoordinateFactors is { } factors
            ? CffCidMatrixPrivateData(factors, options.SharePrivate)
            : CffCidPrivateData(subrsOffsetOverride, options.ShareLocal, localPadding);
        var charStrings = options.CoordinateFactors is { } glyphFactors
            ? CffCidMatrixCharStrings(glyphFactors)
            : CffCidCharStrings(composite);
        return (charStrings, first, second, firstSubrs, secondSubrs);
    }

    /// <summary>Resolves the second Private DICT offset, optionally pointing into another CID structure.</summary>
    /// <param name="options">The fixture's explicit offsets and collision switches.</param>
    /// <param name="locations">The offsets of FDSelect, the first Local Subrs INDEX and the second Private DICT.</param>
    /// <returns>The absolute CFF offset.</returns>
    private static int CffCidSecondPrivateLocation(
        (int? Private, int? Subrs, bool PrivateOverlapsSelect, bool PrivateOverlapsLocal) options,
        (int Select, int FirstSubrs, int SecondPrivate) locations)
    {
        if (options.PrivateOverlapsSelect)
        {
            return locations.Select;
        }

        return options.PrivateOverlapsLocal ? locations.FirstSubrs : options.Private ?? locations.SecondPrivate;
    }

    /// <summary>Encodes the fixture's visible and width-only glyph programs.</summary>
    /// <param name="composite">Whether glyph three ends with a composite instruction.</param>
    /// <returns>The CharStrings INDEX bytes.</returns>
    private static byte[] CffCidCharStrings(bool composite)
    {
        var defaultWidth = Convert.FromHexString("9FA915201D0E"); // Move to (20, 30) and call global subroutine zero.
        var nominalWidth = Convert.FromHexString("B39FA915201D0E"); // Add 40 to the selected nominal width.
        var randomWidth = Convert.FromHexString("0C17F8880C180E"); // Use random * 500 as the width delta.
        var compositeProgram = Convert.FromHexString("8B8BCCCD0E"); // A and B would resolve to CIDs 34 and 35 as SIDs.
        return CffIndex([defaultWidth, defaultWidth, defaultWidth, composite ? compositeProgram : nominalWidth, nominalWidth, randomWidth, randomWidth]);
    }

    /// <summary>Builds the Private DICTs and their independently placed or shared Local Subrs indexes.</summary>
    /// <param name="subrsOffsetOverride">An invalid local offset for the second Private DICT.</param>
    /// <param name="shareLocal">Whether both Private DICTs point to the second Local Subrs INDEX.</param>
    /// <param name="localPadding">Extra Type 2 tokens in the second local subroutine.</param>
    /// <returns>Two Private DICTs and their immediately following local bytes.</returns>
    private static (byte[] First, byte[] Second, byte[] FirstSubrs, byte[] SecondSubrs) CffCidPrivateData(
        int? subrsOffsetOverride,
        bool shareLocal,
        byte[]? localPadding)
    {
        const byte returnOperator = 11;
        const int firstDefaultWidth = 500;
        const int firstNominalWidth = 400;
        const int firstSeed = 1;
        const int secondDefaultWidth = 700;
        const int secondNominalWidth = 600;
        const int secondSeed = 2;
        var first = CffCidPrivate(firstDefaultWidth, firstNominalWidth, firstSeed);
        var second = CffCidPrivate(secondDefaultWidth, secondNominalWidth, secondSeed, subrsOffsetOverride);
        var firstSubrs = CffIndex([Convert.FromHexString("BD8B8BC7050B")]); // Lines with deltas (50, 0) and (0, 60).
        var secondSubrs = CffIndex([[.. (localPadding ?? []), .. Convert.FromHexString("EF8B8BF70205"), returnOperator]]);
        return shareLocal
            ? (CffCidPrivate(firstDefaultWidth, firstNominalWidth, firstSeed, first.Length + second.Length), second, [], secondSubrs)
            : (first, second, firstSubrs, secondSubrs);
    }

    /// <summary>Encodes a CID-keyed Top DICT INDEX.</summary>
    /// <param name="charsetStart">The charset offset.</param>
    /// <param name="selectStart">The FDSelect offset.</param>
    /// <param name="charStringsStart">The CharStrings offset.</param>
    /// <param name="fontDictionariesStart">The FDArray offset.</param>
    /// <param name="matrix">Optional Top DICT FontMatrix bytes.</param>
    /// <param name="includeEncoding">Whether to emit an explicit Encoding selector.</param>
    /// <returns>The Top DICT INDEX bytes.</returns>
    private static byte[] CffCidTopDictionary(int charsetStart, int selectStart, int charStringsStart, int fontDictionariesStart, byte[] matrix, bool includeEncoding)
    {
        const int registrySid = 391;
        const int orderingSid = 392;
        byte[] encoding = [139, 16]; // StandardEncoding selector.
        byte[] dict = [
            .. CffDictInteger(registrySid), .. CffDictInteger(orderingSid), 139, 12, 30, // ROS.
            .. Convert.FromHexString("8B8BF888F8EC058D0C06"), .. matrix, // FontBBox, CharstringType and FontMatrix.
            .. CffDictInteger(charsetStart), 15, .. CffDictInteger(charStringsStart), 17,
            .. CffDictInteger(fontDictionariesStart), 12, 36, .. CffDictInteger(selectStart), 12, 37,
            .. (includeEncoding ? encoding : [])];
        return CffIndex([dict]);
    }

    /// <summary>Encodes the CID-keyed FDArray INDEX.</summary>
    /// <param name="count">The number of Font DICTs.</param>
    /// <param name="firstPrivate">The first Private DICT's location.</param>
    /// <param name="secondPrivate">The second Private DICT's location.</param>
    /// <param name="matrices">The optional matrices for the two Font DICTs.</param>
    /// <returns>The FDArray INDEX bytes.</returns>
    private static byte[] CffCidFontDictionaries(
        int count,
        (int Length, int Start) firstPrivate,
        (int Length, int Start) secondPrivate,
        (byte[] First, byte[] Second) matrices)
    {
        const int firstFontNameSid = 393;
        const int secondFontNameSid = 394;
        var first = FontDictionary(firstFontNameSid, firstPrivate, matrices.First);
        var second = FontDictionary(secondFontNameSid, secondPrivate, matrices.Second);
        var dictionaries = new byte[count][];
        for (var index = 0; index < dictionaries.Length; index++)
        {
            dictionaries[index] = index == 0 ? first : second;
        }

        return CffIndex(dictionaries);

        static byte[] FontDictionary(int sid, (int Length, int Start) location, byte[] fontMatrix)
        {
            const byte escape = 12;
            const byte fontName = 38;
            const byte privateOperator = 18;
            return [.. CffDictInteger(sid), escape, fontName, .. fontMatrix, .. CffDictInteger(location.Length), .. CffDictInteger(location.Start), privateOperator];
        }
    }

    /// <summary>Encodes Private DICT widths, the random seed, and the relative offset to Local Subrs.</summary>
    /// <param name="width">The default advance.</param>
    /// <param name="nominal">The nominal advance.</param>
    /// <param name="seed">The initial Type 2 random seed.</param>
    /// <param name="subrsOffsetOverride">An alternate offset for invalid fixtures.</param>
    /// <returns>The Private DICT immediately preceding its subroutine INDEX.</returns>
    private static byte[] CffCidPrivate(int width, int nominal, int seed, int? subrsOffsetOverride = null)
    {
        const int subrsEntryLength = 6;
        const byte subrs = 19;
        byte[] entries = [.. CffDictInteger(width), 20, .. CffDictInteger(nominal), 21, .. CffDictInteger(seed), 12, 19];
        return [.. entries, .. CffDictInteger(subrsOffsetOverride ?? (entries.Length + subrsEntryLength)), subrs];
    }

    /// <summary>Optional settings for a controlled CID-keyed face.</summary>
    /// <param name="Matrices">Optional FontMatrix bytes for the Top DICT and each Font DICT.</param>
    /// <param name="IncludeEncoding">Whether to include an Encoding entry.</param>
    /// <param name="SharePrivate">Whether the Font DICTs use the same untransformed Private data.</param>
    /// <param name="SeparatePrivate">Whether to place the Private DICTs separately so they can be pretransformed independently.</param>
    /// <param name="ShareLocal">Whether the Font DICTs reference the second Local Subrs INDEX.</param>
    /// <param name="DesignUnits">The head table's design units, if different from the default.</param>
    /// <param name="CoordinateFactors">Whether to use fractional glyph programs and how to pretransform their data.</param>
    internal sealed record CidFontOptions(
        (byte[]? Top, byte[]? First, byte[]? Second) Matrices = default,
        bool IncludeEncoding = false,
        bool SharePrivate = false,
        bool SeparatePrivate = false,
        bool ShareLocal = false,
        int? DesignUnits = null,
        (double First, double Second)? CoordinateFactors = null);
}
