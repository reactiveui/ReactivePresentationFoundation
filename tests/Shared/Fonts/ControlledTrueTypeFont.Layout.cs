// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

namespace RPF.FontOracle;

/// <summary>Builds fonts with a layout table of one feature, for the contracts of the nominal glyph check.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>The tag of the glyph substitution table.</summary>
    private const uint SubstitutionTag = 0x47535542;

    /// <summary>The tag of the glyph positioning table.</summary>
    private const uint PositioningTag = 0x47504F53;

    /// <summary>The tag of the head table.</summary>
    private const uint HeadTag = 0x68656164;

    /// <summary>The offset of the checksum adjustment in the head table.</summary>
    private const int ChecksumAdjustmentOffset = 8;

    /// <summary>The version 1.0 of a layout table.</summary>
    private const uint LayoutVersion = 0x00010000;

    /// <summary>The size of a 16 bit field.</summary>
    private const int Word = 2;

    /// <summary>The size of a tag.</summary>
    private const int TagSize = 4;

    /// <summary>The size of a record of a tag and an offset.</summary>
    private const int RecordSize = TagSize + Word;

    /// <summary>The size of the header of a layout table: the version and the offsets of the three lists.</summary>
    private const int HeaderSize = TagSize + (3 * Word);

    /// <summary>The offset of the script list in the header.</summary>
    private const int ScriptListField = TagSize;

    /// <summary>The offset of the feature list in the header.</summary>
    private const int FeatureListField = ScriptListField + Word;

    /// <summary>The offset of the lookup list in the header.</summary>
    private const int LookupListField = FeatureListField + Word;

    /// <summary>The size of a language system with one feature: lookup order, required feature, count and index.</summary>
    private const int LanguageSystemSize = 4 * Word;

    /// <summary>The offset of the feature count in a language system.</summary>
    private const int FeatureCountField = 2 * Word;

    /// <summary>The offset of the subtable count in a lookup table.</summary>
    private const int SubtableCountField = 2 * Word;

    /// <summary>The offset of the first subtable offset in a lookup table.</summary>
    private const int SubtableOffsetField = 3 * Word;

    /// <summary>The size of a script table with a default language system and no others.</summary>
    private const int ScriptTableSize = (2 * Word) + LanguageSystemSize;

    /// <summary>The size of a script list with one script.</summary>
    private const int ScriptListSize = Word + RecordSize + ScriptTableSize;

    /// <summary>The size of a feature table with one lookup: parameters, count and index.</summary>
    private const int FeatureTableSize = 3 * Word;

    /// <summary>The size of a feature list with one feature.</summary>
    private const int FeatureListSize = Word + RecordSize + FeatureTableSize;

    /// <summary>The size of a lookup table with one subtable: type, flag, count and offset.</summary>
    private const int LookupTableSize = 4 * Word;

    /// <summary>The size of a lookup list with one lookup.</summary>
    private const int LookupListSize = Word + Word + LookupTableSize;

    /// <summary>The size of a subtable of format 1: the format, the offset of the coverage and one more word.</summary>
    private const int SubtableSize = 3 * Word;

    /// <summary>The value that says a language system has no required feature.</summary>
    private const ushort NoRequiredFeature = 0xFFFF;

    /// <summary>The count and the format that a one-element structure uses.</summary>
    private const ushort One = 1;

    /// <summary>Creates a uniquely named font that has one layout table.</summary>
    /// <param name="isSubstitution">Whether the table is GSUB; otherwise it is GPOS.</param>
    /// <param name="layout">The bytes of the layout table, from <see cref="CreateLayoutTable"/>, or <see cref="CreateLayoutTable"/> cut short for a malformed one.</param>
    /// <returns>The font.</returns>
    internal static byte[] CreateWithLayout(bool isSubstitution, byte[] layout)
    {
        var tables = CopyFixtureTables(Create(unitsPerEm: 1000, curve: new(Guid.NewGuid().ToString("N"), null, null)));
        tables[isSubstitution ? SubstitutionTag : PositioningTag] = layout;
        U32(tables[HeadTag], ChecksumAdjustmentOffset, 0);
        return Wrap(tables);
    }

    /// <summary>Creates a layout table with one script that has a default language system with one feature, which has one lookup with one subtable.</summary>
    /// <param name="script">The script tag.</param>
    /// <param name="feature">The feature tag.</param>
    /// <param name="lookupType">The type of the lookup; 1 is a single substitution or single positioning lookup, 4 in GPOS a mark to base lookup.</param>
    /// <param name="coveredGlyphs">The glyphs of the coverage table of the subtable.</param>
    /// <returns>The table bytes.</returns>
    internal static byte[] CreateLayoutTable(uint script, uint feature, ushort lookupType, ushort[] coveredGlyphs)
    {
        const int scriptList = HeaderSize;
        const int featureList = scriptList + ScriptListSize;
        const int lookupList = featureList + FeatureListSize;
        var bytes = new byte[lookupList + LookupListSize + SubtableSize + TagSize + (coveredGlyphs.Length * Word)];
        var span = bytes.AsSpan();
        BinaryPrimitives.WriteUInt32BigEndian(span, LayoutVersion);
        BinaryPrimitives.WriteUInt16BigEndian(span[ScriptListField..], scriptList);
        BinaryPrimitives.WriteUInt16BigEndian(span[FeatureListField..], featureList);
        BinaryPrimitives.WriteUInt16BigEndian(span[LookupListField..], lookupList);

        // Script list: one script, whose default language system has the feature 0.
        const int scriptTable = scriptList + Word + RecordSize;
        const int languageSystem = scriptTable + (2 * Word);
        BinaryPrimitives.WriteUInt16BigEndian(span[scriptList..], One);
        BinaryPrimitives.WriteUInt32BigEndian(span[(scriptList + Word)..], script);
        BinaryPrimitives.WriteUInt16BigEndian(span[(scriptList + Word + TagSize)..], scriptTable - scriptList);
        BinaryPrimitives.WriteUInt16BigEndian(span[scriptTable..], languageSystem - scriptTable);
        BinaryPrimitives.WriteUInt16BigEndian(span[(languageSystem + Word)..], NoRequiredFeature);
        BinaryPrimitives.WriteUInt16BigEndian(span[(languageSystem + FeatureCountField)..], One);

        // Feature list: one feature with the lookup 0.
        const int featureTable = featureList + Word + RecordSize;
        BinaryPrimitives.WriteUInt16BigEndian(span[featureList..], One);
        BinaryPrimitives.WriteUInt32BigEndian(span[(featureList + Word)..], feature);
        BinaryPrimitives.WriteUInt16BigEndian(span[(featureList + Word + TagSize)..], featureTable - featureList);
        BinaryPrimitives.WriteUInt16BigEndian(span[(featureTable + Word)..], One);

        // Lookup list: one lookup with one subtable that follows the lookup.
        const int lookup = lookupList + Word + Word;
        const int subtable = lookup + LookupTableSize;
        BinaryPrimitives.WriteUInt16BigEndian(span[lookupList..], One);
        BinaryPrimitives.WriteUInt16BigEndian(span[(lookupList + Word)..], lookup - lookupList);
        BinaryPrimitives.WriteUInt16BigEndian(span[lookup..], lookupType);
        BinaryPrimitives.WriteUInt16BigEndian(span[(lookup + SubtableCountField)..], One);
        BinaryPrimitives.WriteUInt16BigEndian(span[(lookup + SubtableOffsetField)..], subtable - lookup);

        // Subtable of format 1 whose coverage follows it; the third word is a glyph delta or a value format of zero.
        const int coverage = subtable + SubtableSize;
        BinaryPrimitives.WriteUInt16BigEndian(span[subtable..], One);
        BinaryPrimitives.WriteUInt16BigEndian(span[(subtable + Word)..], SubtableSize);
        BinaryPrimitives.WriteUInt16BigEndian(span[coverage..], One);
        BinaryPrimitives.WriteUInt16BigEndian(span[(coverage + Word)..], (ushort)coveredGlyphs.Length);
        for (var i = 0; i < coveredGlyphs.Length; i++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(span[(coverage + TagSize + (i * Word))..], coveredGlyphs[i]);
        }

        return bytes;
    }
}
