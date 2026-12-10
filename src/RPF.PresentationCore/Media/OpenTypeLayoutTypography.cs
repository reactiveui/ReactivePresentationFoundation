// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/FontCache/FontFaceLayoutInfo.cs
// (ComputeTypographyAvailabilities) and MS/internal/Shaping/OpenTypeCommon.cs (LayoutEngine.GetComplexLanguageList).
using System.Buffers.Binary;
using System.Globalization;

namespace System.Windows.Media;

/// <summary>
/// Finds out which OpenType layout features of a font touch the characters that the simple text line shows with nominal glyphs.
/// A feature counts when one of its lookups has a subtable whose coverage includes a glyph of those characters, as the layout engine of WPF decides.
/// </summary>
internal static class OpenTypeLayoutTypography
{
    /// <summary>The tag of the glyph substitution table.</summary>
    private const uint GsubTag = 0x47535542;

    /// <summary>The tag of the glyph positioning table.</summary>
    private const uint GposTag = 0x47504F53;

    /// <summary>The script tag of CJK ideographs, <c>hani</c>.</summary>
    private const uint IdeographScript = 0x68616E69;

    /// <summary>The script tag of kana, <c>kana</c>, which WPF names Hiragana.</summary>
    private const uint KanaScript = 0x6B616E61;

    /// <summary>The script tag of Latin, <c>latn</c>.</summary>
    private const uint LatinScript = 0x6C61746E;

    /// <summary>The language system tag of the default language system, <c>dflt</c>.</summary>
    private const uint DefaultLanguage = 0x64666C74;

    /// <summary>The language system tag of English, <c>ENG </c>.</summary>
    private const uint EnglishLanguage = 0x454E4720;

    /// <summary>The language system tag of German, <c>DEU </c>.</summary>
    private const uint GermanLanguage = 0x44455520;

    /// <summary>The language system tag of Japanese, <c>JAN </c>.</summary>
    private const uint JapaneseLanguage = 0x4A414E20;

    /// <summary>The size of an unsigned 16-bit value.</summary>
    private const int WordSize = 2;

    /// <summary>The size of a table tag and of an unsigned 32-bit value.</summary>
    private const int TagSize = 4;

    /// <summary>The size of a record that holds a tag and a 16-bit offset.</summary>
    private const int TagRecordSize = TagSize + WordSize;

    /// <summary>The number of glyph bits in a word of the glyph set.</summary>
    private const int BitsPerWord = 32;

    /// <summary>The offset of the script list in the header of a layout table.</summary>
    private const int HeaderScriptList = 4;

    /// <summary>The offset of the feature list in the header of a layout table.</summary>
    private const int HeaderFeatureList = 6;

    /// <summary>The offset of the lookup list in the header of a layout table.</summary>
    private const int HeaderLookupList = 8;

    /// <summary>The offset of the number of language systems in a script table; the records follow the offset of the default language system.</summary>
    private const int ScriptLanguageCount = 2;

    /// <summary>The offset of the language system records in a script table.</summary>
    private const int ScriptLanguageRecords = 4;

    /// <summary>The offset of the number of features in a language system table.</summary>
    private const int LanguageFeatureCount = 4;

    /// <summary>The offset of the feature indices in a language system table.</summary>
    private const int LanguageFeatureIndices = 6;

    /// <summary>The offset of the number of lookups in a feature table.</summary>
    private const int FeatureLookupCount = 2;

    /// <summary>The offset of the lookup indices in a feature table.</summary>
    private const int FeatureLookupIndices = 4;

    /// <summary>The offset of the number of subtables in a lookup table.</summary>
    private const int LookupSubtableCount = 4;

    /// <summary>The offset of the subtable offsets in a lookup table.</summary>
    private const int LookupSubtables = 6;

    /// <summary>The offset of the coverage offset in a subtable.</summary>
    private const int SubtableCoverage = 2;

    /// <summary>The offset of the lookup type that an extension subtable holds.</summary>
    private const int ExtensionType = 2;

    /// <summary>The offset of the 32-bit offset that an extension subtable holds.</summary>
    private const int ExtensionOffset = 4;

    /// <summary>The offset of the number of ligature sets in a ligature substitution subtable.</summary>
    private const int LigatureSetCount = 4;

    /// <summary>The offset of the ligature set offsets in a ligature substitution subtable.</summary>
    private const int LigatureSets = 6;

    /// <summary>The offset of the number of components in a ligature table; the components follow it.</summary>
    private const int LigatureComponentCount = 2;

    /// <summary>The offset of the first component in a ligature table, which does not hold the first one.</summary>
    private const int LigatureComponents = 4;

    /// <summary>The offset of the glyph array or the range records in a coverage table.</summary>
    private const int CoverageEntries = 4;

    /// <summary>The format of a chaining subtable whose context is given by coverage tables.</summary>
    private const int ChainingByCoverage = 3;

    /// <summary>The number of glyph sequences of a chaining subtable that are checked: backtrack, input and lookahead.</summary>
    private const int ChainingSequences = 3;

    /// <summary>The lookup type of an extension subtable in GSUB.</summary>
    private const ushort GsubExtension = 7;

    /// <summary>The lookup type of an extension subtable in GPOS.</summary>
    private const ushort GposExtension = 9;

    /// <summary>The last lookup type of GSUB whose subtable is given by its coverage alone: single, multiple and alternate substitution.</summary>
    private const ushort LastCoverageSubstitution = 3;

    /// <summary>The last lookup type of GPOS whose subtable is given by its coverage alone: single and pair positioning.</summary>
    private const ushort LastCoveragePositioning = 2;

    /// <summary>The format of a coverage table that lists glyphs.</summary>
    private const int CoverageGlyphList = 1;

    /// <summary>The format of a coverage table that lists glyph ranges.</summary>
    private const int CoverageGlyphRanges = 2;

    /// <summary>The lookup type of a ligature substitution.</summary>
    private const ushort LigatureSubstitution = 4;

    /// <summary>The lookup type of a chaining substitution.</summary>
    private const ushort ChainingSubstitution = 6;

    /// <summary>The lookup type of a chaining positioning.</summary>
    private const ushort ChainingPositioning = 8;

    /// <summary>The lookup type of a mark to base positioning; mark to ligature and mark to mark follow it.</summary>
    private const ushort MarkToBasePositioning = 4;

    /// <summary>The lookup type of a mark to mark positioning.</summary>
    private const ushort MarkToMarkPositioning = 6;

    /// <summary>The features whose forms depend on the language: <c>locl</c>.</summary>
    private static readonly uint[] LocalizedFeatures = [0x6C6F636C];

    /// <summary>The features that the fast text characters need whatever the language: <c>ccmp rlig liga clig calt kern mark mkmk</c>.</summary>
    private static readonly uint[] RequiredTypographyFeatures = [0x63636D70, 0x726C6967, 0x6C696761, 0x636C6967, 0x63616C74, 0x6B65726E, 0x6D61726B, 0x6D6B6D6B];

    /// <summary>All the features that make a font need layout: the localized and the required ones.</summary>
    private static readonly uint[] RequiredFeatures = [0x6C6F636C, .. RequiredTypographyFeatures];

    /// <summary>The ranges of code points the fast path takes: Latin, Vietnamese precomposed letters, hiragana and kana.</summary>
    private static readonly (int First, int Last)[] FastTextRanges =
    [
        (0x20, 0x7E),
        (0xA1, 0xFF),
        (0x100, 0x17F),
        (0x180, 0x24F),
        (0x1E00, 0x1EFF),
        (0x3040, 0x3098),
        (0x309B, 0x309F),
        (0x30A0, 0x30FF),
    ];

    /// <summary>Determines the typography availabilities of a face.</summary>
    /// <param name="font">The font bytes.</param>
    /// <param name="directoryOffset">The offset of the table directory of the face.</param>
    /// <param name="metrics">The character map and glyph count of the face.</param>
    /// <returns>The availabilities; none when the layout tables are malformed, as WPF keeps no partial result.</returns>
    internal static TypographyAvailabilities Read(ReadOnlySpan<byte> font, int directoryOffset, OpenTypeFontMetrics metrics)
    {
        var gsub = FindTable(font, directoryOffset, GsubTag);
        var gpos = FindTable(font, directoryOffset, GposTag);
        if (gsub.IsEmpty && gpos.IsEmpty)
        {
            return TypographyAvailabilities.None;
        }

        var glyphs = CreateFastTextGlyphs(metrics);
        try
        {
            return Classify(gsub, gpos, glyphs);
        }
        catch (InvalidDataException)
        {
            return TypographyAvailabilities.None;
        }
    }

    /// <summary>Determines whether a culture is one of the major languages the fast path is built for.</summary>
    /// <param name="culture">The culture, which may be null.</param>
    /// <returns>True for the invariant culture and for English, German and Japanese, the neutral cultures or their specific ones.</returns>
    internal static bool IsMajorCulture(CultureInfo? culture)
    {
        if (culture is null)
        {
            return false;
        }

        return culture.Name.Length == 0 || IsMajorName(culture.Name) || IsMajorName(culture.Parent.Name);
    }

    /// <summary>Determines whether a script and language system belong to a major language.</summary>
    /// <param name="system">The script tag and the language system tag.</param>
    /// <returns>Whether the pair is one of Latin English and German, and ideographic and kana Japanese; the default language system is accepted for each script.</returns>
    private static bool IsMajorLanguage((uint Script, uint Language) system) =>
        system.Script is LatinScript or IdeographScript or KanaScript
        && (system.Language == DefaultLanguage
            || (system.Script == LatinScript && system.Language is EnglishLanguage or GermanLanguage)
            || (system.Script is IdeographScript or KanaScript && system.Language == JapaneseLanguage));

    /// <summary>Determines whether a culture name is that of a major language.</summary>
    /// <param name="name">The name.</param>
    /// <returns>Whether it is the neutral English, German or Japanese culture.</returns>
    private static bool IsMajorName(string name) =>
        string.Equals(name, "en", StringComparison.OrdinalIgnoreCase)
        || string.Equals(name, "de", StringComparison.OrdinalIgnoreCase)
        || string.Equals(name, "ja", StringComparison.OrdinalIgnoreCase);

    /// <summary>Collects the glyphs of the fast text characters.</summary>
    /// <param name="metrics">The character map and glyph count of the face.</param>
    /// <returns>The glyph set.</returns>
    private static GlyphSet CreateFastTextGlyphs(OpenTypeFontMetrics metrics)
    {
        var bits = new uint[(metrics.GlyphCount + BitsPerWord - 1) / BitsPerWord];
        ushort minGlyph = ushort.MaxValue;
        ushort maxGlyph = 0;
        for (var range = 0; range < FastTextRanges.Length; range++)
        {
            for (var scalar = FastTextRanges[range].First; scalar <= FastTextRanges[range].Last; scalar++)
            {
                var glyph = metrics.MapCharacter(scalar);
                if (glyph == 0)
                {
                    continue;
                }

                bits[glyph / BitsPerWord] |= 1U << (glyph % BitsPerWord);
                minGlyph = Math.Min(minGlyph, glyph);
                maxGlyph = Math.Max(maxGlyph, glyph);
            }
        }

        return new(bits, minGlyph, maxGlyph);
    }

    /// <summary>Runs the three checks of WPF over the layout tables.</summary>
    /// <param name="gsub">The substitution table, or empty.</param>
    /// <param name="gpos">The positioning table, or empty.</param>
    /// <param name="glyphs">The glyphs of the fast text characters.</param>
    /// <returns>The availabilities.</returns>
    private static TypographyAvailabilities Classify(ReadOnlySpan<byte> gsub, ReadOnlySpan<byte> gpos, GlyphSet glyphs)
    {
        const TypographyAvailabilities both = TypographyAvailabilities.FastTextMajorLanguageLocalizedFormAvailable
            | TypographyAvailabilities.FastTextExtraLanguageLocalizedFormAvailable;
        var typography = TypographyAvailabilities.None;
        List<(uint Script, uint Language)> systems = [];

        // Step 1: forms that depend on the language.
        Collect(gsub, gpos, LocalizedFeatures, glyphs, systems);
        for (var i = 0; i < systems.Count && typography != both; i++)
        {
            typography |= IsMajorLanguage(systems[i])
                ? TypographyAvailabilities.FastTextMajorLanguageLocalizedFormAvailable
                : TypographyAvailabilities.FastTextExtraLanguageLocalizedFormAvailable;
        }

        // Step 2: the features that do not depend on the language.
        systems.Clear();
        Collect(gsub, gpos, RequiredTypographyFeatures, glyphs, systems);
        if (systems.Count > 0)
        {
            typography |= TypographyAvailabilities.FastTextTypographyAvailable;
        }

        // Step 3: every glyph is tested, which tells whether ideographs have any of the features.
        systems.Clear();
        Array.Fill(glyphs.Bits, uint.MaxValue);
        Collect(gsub, gpos, RequiredFeatures, glyphs, systems);
        for (var i = 0; i < systems.Count; i++)
        {
            typography |= systems[i].Script == IdeographScript
                ? TypographyAvailabilities.IdeoTypographyAvailable
                : TypographyAvailabilities.Available;
        }

        return typography == TypographyAvailabilities.None ? typography : typography | TypographyAvailabilities.Available;
    }

    /// <summary>Collects the script and language system pairs of both tables that have a feature with a lookup that covers the glyph set.</summary>
    /// <param name="gsub">The substitution table, or empty.</param>
    /// <param name="gpos">The positioning table, or empty.</param>
    /// <param name="features">The feature tags.</param>
    /// <param name="glyphs">The glyph set.</param>
    /// <param name="systems">Receives the pairs without repeating one of the substitution table in the positioning table.</param>
    private static void Collect(ReadOnlySpan<byte> gsub, ReadOnlySpan<byte> gpos, uint[] features, GlyphSet glyphs, List<(uint Script, uint Language)> systems)
    {
        var first = systems.Count;
        if (!gsub.IsEmpty)
        {
            CollectTable(gsub, true, features, glyphs, systems);
        }

        var added = systems.Count;
        if (gpos.IsEmpty)
        {
            return;
        }

        CollectTable(gpos, false, features, glyphs, systems);
        for (var i = systems.Count - 1; i >= added; i--)
        {
            for (var j = first; j < added; j++)
            {
                if (systems[j] == systems[i])
                {
                    systems.RemoveAt(i);
                    break;
                }
            }
        }
    }

    /// <summary>Collects the pairs of one layout table.</summary>
    /// <param name="table">The table.</param>
    /// <param name="isSubstitution">Whether it is the substitution table.</param>
    /// <param name="features">The feature tags.</param>
    /// <param name="glyphs">The glyph set.</param>
    /// <param name="systems">Receives the pairs.</param>
    private static void CollectTable(ReadOnlySpan<byte> table, bool isSubstitution, uint[] features, GlyphSet glyphs, List<(uint Script, uint Language)> systems)
    {
        var scriptList = Offset(table, HeaderScriptList);
        var featureList = Offset(table, HeaderFeatureList);
        var lookupList = Offset(table, HeaderLookupList);
        var lookupBits = MarkLookups(table, featureList, lookupList, features);

        // Keep the marked lookups that cover the glyph set.
        var anyLookup = false;
        for (var lookup = 0; lookup < lookupBits.Length; lookup++)
        {
            if (lookupBits[lookup])
            {
                var offset = lookupList + U16(table, lookupList + WordSize + (lookup * WordSize));
                lookupBits[lookup] = IsLookupCovered(table, offset, isSubstitution, glyphs);
                anyLookup |= lookupBits[lookup];
            }
        }

        if (!anyLookup)
        {
            return;
        }

        var scriptCount = U16(table, scriptList);
        for (var script = 0; script < scriptCount; script++)
        {
            var scriptTag = U32(table, scriptList + WordSize + (script * TagRecordSize));
            var scriptTable = scriptList + U16(table, scriptList + WordSize + (script * TagRecordSize) + TagSize);
            var defaultLanguage = U16(table, scriptTable);
            if (defaultLanguage != 0)
            {
                AppendLanguage(table, featureList, features, lookupBits, (scriptTag, DefaultLanguage), scriptTable + defaultLanguage, systems);
            }

            var languageCount = U16(table, scriptTable + ScriptLanguageCount);
            for (var language = 0; language < languageCount; language++)
            {
                var record = scriptTable + ScriptLanguageRecords + (language * TagRecordSize);
                var languageTable = scriptTable + U16(table, record + TagSize);
                AppendLanguage(table, featureList, features, lookupBits, (scriptTag, U32(table, record)), languageTable, systems);
            }
        }
    }

    /// <summary>Marks the lookups of the features in question.</summary>
    /// <param name="table">The table.</param>
    /// <param name="featureList">The offset of the feature list.</param>
    /// <param name="lookupList">The offset of the lookup list.</param>
    /// <param name="features">The feature tags.</param>
    /// <returns>A flag for each lookup of the table.</returns>
    private static bool[] MarkLookups(ReadOnlySpan<byte> table, int featureList, int lookupList, uint[] features)
    {
        var lookupBits = new bool[U16(table, lookupList)];
        var featureCount = U16(table, featureList);
        for (var feature = 0; feature < featureCount; feature++)
        {
            var record = featureList + WordSize + (feature * TagRecordSize);
            if (!Contains(features, U32(table, record)))
            {
                continue;
            }

            var featureTable = featureList + U16(table, record + TagSize);
            var count = U16(table, featureTable + FeatureLookupCount);
            for (var i = 0; i < count; i++)
            {
                var lookup = U16(table, featureTable + FeatureLookupIndices + (i * WordSize));
                Require(lookup < lookupBits.Length);
                lookupBits[lookup] = true;
            }
        }

        return lookupBits;
    }

    /// <summary>Adds a language system when one of its features in question has a lookup that covers the glyph set.</summary>
    /// <param name="table">The table.</param>
    /// <param name="featureList">The offset of the feature list.</param>
    /// <param name="features">The feature tags.</param>
    /// <param name="lookupBits">Which lookups cover the glyph set.</param>
    /// <param name="system">The script tag and the language system tag.</param>
    /// <param name="languageTable">The offset of the language system table.</param>
    /// <param name="systems">Receives the pair.</param>
    private static void AppendLanguage(
        ReadOnlySpan<byte> table,
        int featureList,
        uint[] features,
        bool[] lookupBits,
        (uint Script, uint Language) system,
        int languageTable,
        List<(uint Script, uint Language)> systems)
    {
        var count = U16(table, languageTable + LanguageFeatureCount);
        for (var i = 0; i < count; i++)
        {
            var feature = U16(table, languageTable + LanguageFeatureIndices + (i * WordSize));
            var record = featureList + WordSize + (feature * TagRecordSize);
            if (!Contains(features, U32(table, record)))
            {
                continue;
            }

            var featureTable = featureList + U16(table, record + TagSize);
            var lookupCount = U16(table, featureTable + FeatureLookupCount);
            for (var j = 0; j < lookupCount; j++)
            {
                if (lookupBits[U16(table, featureTable + FeatureLookupIndices + (j * WordSize))])
                {
                    systems.Add(system);
                    return;
                }
            }
        }
    }

    /// <summary>Determines whether a lookup has a subtable that covers the glyph set.</summary>
    /// <param name="table">The table.</param>
    /// <param name="lookup">The offset of the lookup.</param>
    /// <param name="isSubstitution">Whether the table is the substitution table.</param>
    /// <param name="glyphs">The glyph set.</param>
    /// <returns>Whether any subtable covers it.</returns>
    private static bool IsLookupCovered(ReadOnlySpan<byte> table, int lookup, bool isSubstitution, GlyphSet glyphs)
    {
        var lookupType = U16(table, lookup);
        var subtableCount = U16(table, lookup + LookupSubtableCount);
        for (var i = 0; i < subtableCount; i++)
        {
            var type = lookupType;
            var subtable = lookup + U16(table, lookup + LookupSubtables + (i * WordSize));
            if (type == (isSubstitution ? GsubExtension : GposExtension))
            {
                type = U16(table, subtable + ExtensionType);
                subtable += (int)U32(table, subtable + ExtensionOffset);
            }

            if (isSubstitution ? IsSubstitutionCovered(table, type, subtable, glyphs) : IsPositioningCovered(table, type, subtable, glyphs))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Determines whether a substitution subtable covers the glyph set.</summary>
    /// <param name="table">The table.</param>
    /// <param name="type">The lookup type.</param>
    /// <param name="subtable">The offset of the subtable.</param>
    /// <param name="glyphs">The glyph set.</param>
    /// <returns>Whether it covers it; contextual and reverse subtables are taken to, as WPF takes them, except the chaining subtables of format 3.</returns>
    private static bool IsSubstitutionCovered(ReadOnlySpan<byte> table, ushort type, int subtable, GlyphSet glyphs) => type switch
    {
        LigatureSubstitution => IsLigatureCovered(table, subtable, glyphs),
        ChainingSubstitution => IsChainingCovered(table, subtable, glyphs),
        >= 1 and <= LastCoverageSubstitution => IsAnyGlyphCovered(table, subtable + U16(table, subtable + SubtableCoverage), glyphs),
        _ => true,
    };

    /// <summary>Determines whether a positioning subtable covers the glyph set.</summary>
    /// <param name="table">The table.</param>
    /// <param name="type">The lookup type.</param>
    /// <param name="subtable">The offset of the subtable.</param>
    /// <param name="glyphs">The glyph set.</param>
    /// <returns>Whether it covers it; mark attachments never do, and cursive and contextual positioning always do.</returns>
    private static bool IsPositioningCovered(ReadOnlySpan<byte> table, ushort type, int subtable, GlyphSet glyphs) => type switch
    {
        ChainingPositioning => IsChainingCovered(table, subtable, glyphs),
        >= 1 and <= LastCoveragePositioning => IsAnyGlyphCovered(table, subtable + U16(table, subtable + SubtableCoverage), glyphs),
        >= MarkToBasePositioning and <= MarkToMarkPositioning => false,
        _ => true,
    };

    /// <summary>Determines whether a ligature subtable has a ligature whose components are all in the glyph set after a covered first glyph.</summary>
    /// <param name="table">The table.</param>
    /// <param name="subtable">The offset of the subtable.</param>
    /// <param name="glyphs">The glyph set.</param>
    /// <returns>Whether such a ligature exists.</returns>
    private static bool IsLigatureCovered(ReadOnlySpan<byte> table, int subtable, GlyphSet glyphs)
    {
        if (!IsAnyGlyphCovered(table, subtable + U16(table, subtable + SubtableCoverage), glyphs))
        {
            return false;
        }

        var setCount = U16(table, subtable + LigatureSetCount);
        for (var set = 0; set < setCount; set++)
        {
            var ligatureSet = subtable + U16(table, subtable + LigatureSets + (set * WordSize));
            var ligatureCount = U16(table, ligatureSet);
            for (var ligature = 0; ligature < ligatureCount; ligature++)
            {
                var ligatureTable = ligatureSet + U16(table, ligatureSet + WordSize + (ligature * WordSize));
                if (AreComponentsInSet(table, ligatureTable, glyphs))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Determines whether every component of a ligature after the first one is in the glyph set.</summary>
    /// <param name="table">The table.</param>
    /// <param name="ligature">The offset of the ligature table.</param>
    /// <param name="glyphs">The glyph set.</param>
    /// <returns>Whether all are.</returns>
    private static bool AreComponentsInSet(ReadOnlySpan<byte> table, int ligature, GlyphSet glyphs)
    {
        var componentCount = U16(table, ligature + LigatureComponentCount);
        for (var component = 1; component < componentCount; component++)
        {
            if (!glyphs.Contains(U16(table, ligature + LigatureComponents + ((component - 1) * WordSize))))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether a chaining subtable covers the glyph set: only format 3, which needs every coverage of its context to include a glyph of the set.</summary>
    /// <param name="table">The table.</param>
    /// <param name="subtable">The offset of the subtable.</param>
    /// <param name="glyphs">The glyph set.</param>
    /// <returns>Whether it covers it.</returns>
    private static bool IsChainingCovered(ReadOnlySpan<byte> table, int subtable, GlyphSet glyphs)
    {
        if (U16(table, subtable) != ChainingByCoverage)
        {
            return true;
        }

        // Each sequence is a count and as many coverage offsets, and the next sequence follows it.
        var position = subtable + WordSize;
        for (var sequence = 0; sequence < ChainingSequences; sequence++)
        {
            var count = U16(table, position);
            for (var i = 0; i < count; i++)
            {
                if (!IsAnyGlyphCovered(table, subtable + U16(table, position + WordSize + (i * WordSize)), glyphs))
                {
                    return false;
                }
            }

            position += WordSize + (count * WordSize);
        }

        return true;
    }

    /// <summary>Determines whether a coverage table includes a glyph of the set.</summary>
    /// <param name="table">The table.</param>
    /// <param name="coverage">The offset of the coverage table.</param>
    /// <param name="glyphs">The glyph set.</param>
    /// <returns>Whether any glyph is covered; true for a format that is not known.</returns>
    private static bool IsAnyGlyphCovered(ReadOnlySpan<byte> table, int coverage, GlyphSet glyphs) => U16(table, coverage) switch
    {
        CoverageGlyphList => IsAnyListedGlyphCovered(table, coverage, glyphs),
        CoverageGlyphRanges => IsAnyRangedGlyphCovered(table, coverage, glyphs),
        _ => true,
    };

    /// <summary>Determines whether a coverage table of the format that lists glyphs includes a glyph of the set.</summary>
    /// <param name="table">The table.</param>
    /// <param name="coverage">The offset of the coverage table.</param>
    /// <param name="glyphs">The glyph set.</param>
    /// <returns>Whether any listed glyph is in the set.</returns>
    private static bool IsAnyListedGlyphCovered(ReadOnlySpan<byte> table, int coverage, GlyphSet glyphs)
    {
        var count = U16(table, coverage + WordSize);
        for (var i = 0; i < count; i++)
        {
            if (glyphs.Contains(U16(table, coverage + CoverageEntries + (i * WordSize))))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Determines whether a coverage table of the format that lists ranges includes a glyph of the set.</summary>
    /// <param name="table">The table.</param>
    /// <param name="coverage">The offset of the coverage table.</param>
    /// <param name="glyphs">The glyph set.</param>
    /// <returns>Whether any glyph of any range is in the set.</returns>
    private static bool IsAnyRangedGlyphCovered(ReadOnlySpan<byte> table, int coverage, GlyphSet glyphs)
    {
        var count = U16(table, coverage + WordSize);
        for (var i = 0; i < count; i++)
        {
            var record = coverage + CoverageEntries + (i * TagRecordSize);
            var end = Math.Min(U16(table, record + WordSize), (int)glyphs.Max);
            for (var glyph = Math.Max(U16(table, record), (int)glyphs.Min); glyph <= end; glyph++)
            {
                if (glyphs.Contains((ushort)glyph))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Determines whether a tag list contains a tag.</summary>
    /// <param name="tags">The tags.</param>
    /// <param name="tag">The tag.</param>
    /// <returns>Whether the tag is in the list.</returns>
    private static bool Contains(uint[] tags, uint tag)
    {
        for (var i = 0; i < tags.Length; i++)
        {
            if (tags[i] == tag)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds a table of the face.</summary>
    /// <param name="font">The font bytes.</param>
    /// <param name="directoryOffset">The offset of the table directory.</param>
    /// <param name="tag">The table tag.</param>
    /// <returns>The table, or empty when the face has none.</returns>
    private static ReadOnlySpan<byte> FindTable(ReadOnlySpan<byte> font, int directoryOffset, uint tag) =>
        OpenTypeFontMetrics.FindTableRange(font, directoryOffset, tag) is { } range ? font.Slice(range.Offset, range.Length) : default;

    /// <summary>Reads an unsigned 16-bit value.</summary>
    /// <param name="table">The table.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>The value.</returns>
    private static ushort U16(ReadOnlySpan<byte> table, int offset)
    {
        Require(offset >= 0 && offset <= table.Length - WordSize);
        return BinaryPrimitives.ReadUInt16BigEndian(table[offset..]);
    }

    /// <summary>Reads an unsigned 32-bit value.</summary>
    /// <param name="table">The table.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>The value.</returns>
    private static uint U32(ReadOnlySpan<byte> table, int offset)
    {
        Require(offset >= 0 && offset <= table.Length - TagSize);
        return BinaryPrimitives.ReadUInt32BigEndian(table[offset..]);
    }

    /// <summary>Reads a 16-bit offset in the header of a layout table, which must lie in the table.</summary>
    /// <param name="table">The table.</param>
    /// <param name="offset">The offset of the field.</param>
    /// <returns>The offset it holds.</returns>
    private static int Offset(ReadOnlySpan<byte> table, int offset)
    {
        var value = U16(table, offset);
        Require(value < table.Length);
        return value;
    }

    /// <summary>Rejects a table that is malformed.</summary>
    /// <param name="condition">The condition that must hold.</param>
    private static void Require(bool condition)
    {
        if (!condition)
        {
            throw new InvalidDataException("The OpenType layout table is malformed.");
        }
    }

    /// <summary>The glyphs of the characters that the fast path takes.</summary>
    /// <param name="Bits">One bit for each glyph of the face.</param>
    /// <param name="Min">The smallest glyph of the set.</param>
    /// <param name="Max">The largest glyph of the set.</param>
    private readonly record struct GlyphSet(uint[] Bits, ushort Min, ushort Max)
    {
        /// <summary>Determines whether a glyph is in the set.</summary>
        /// <param name="glyph">The glyph.</param>
        /// <returns>Whether the glyph is in the set.</returns>
        internal bool Contains(ushort glyph) => glyph <= Max && glyph >= Min && (Bits[glyph / BitsPerWord] & (1U << (glyph % BitsPerWord))) != 0;
    }
}
