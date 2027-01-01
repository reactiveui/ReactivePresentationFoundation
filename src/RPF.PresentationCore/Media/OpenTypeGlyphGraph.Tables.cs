// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Reads the tables that every glyph graph of a face needs once, so that a graph reads only the bytes of its own glyphs.</summary>
internal sealed partial class OpenTypeGlyphGraph
{
    /// <summary>Validates the glyph tables of a TrueType face: the header, the maximum profile and the complete location index.</summary>
    /// <param name="data">The complete standalone TrueType SFNT.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <returns>The immutable validated tables, which hold no reference to <paramref name="data"/>.</returns>
    /// <exception cref="InvalidDataException">A required table is absent or malformed.</exception>
    internal static GlyphTables ReadTables(ReadOnlySpan<byte> data, int directoryOffset = 0) =>
        ReadOutlineTables(data, directoryOffset) ?? throw new InvalidDataException("Missing TrueType outline tables.");

    /// <summary>Reads the outline tables when the face supplies a TrueType outline source.</summary>
    /// <param name="data">The complete font snapshot.</param>
    /// <param name="directoryOffset">The selected face directory.</param>
    /// <returns>The validated tables, or null if the face lacks glyph data or locations.</returns>
    internal static GlyphTables? ReadOutlineTables(ReadOnlySpan<byte> data, int directoryOffset)
    {
        var tables = OpenTypeFontMetrics.ReadDirectory(data, directoryOffset);
        Require(U32(data, directoryOffset) is TrueTypeVersion or AppleTrueTypeVersion);

        if (!tables.TryGetValue(GlyfTag, out var glyf) || !tables.ContainsKey(LocaTag))
        {
            return null;
        }

        var head = OpenTypeFontMetrics.GetTable(data, tables, HeadTag, HeadLength);
        var maxp = OpenTypeFontMetrics.GetTable(data, tables, MaxpTag, MaxpLength);
        Require(U32(head, 0) == TrueTypeVersion && U32(head, HeadMagicOffset) == HeadMagic);
        Require(U32(maxp, 0) == TrueTypeVersion);
        var glyphCount = U16(maxp, GlyphCountOffset);
        Require(glyphCount != 0);
        var offsets = ReadLocations(data, tables, head, glyphCount, glyf.Length);
        OpenTypeFontMetrics.TableRange? instance = tables.TryGetValue(OpenTypeInstanceData.Tag, out var exact) ? exact : null;
        var profile = new MaximumProfile(
            U16(maxp, MaxPointsOffset),
            U16(maxp, MaxContoursOffset),
            U16(maxp, MaxCompositePointsOffset),
            U16(maxp, MaxCompositeContoursOffset),
            U16(maxp, MaxComponentElementsOffset),
            U16(maxp, MaxComponentDepthOffset));
        return new(offsets, glyf, instance, profile);
    }

    /// <summary>Holds the validated glyph tables of one face; the font bytes stay with their owner and are passed to each read.</summary>
    internal sealed class GlyphTables
    {
        /// <summary>Initializes a new instance of the <see cref="GlyphTables"/> class.</summary>
        /// <param name="offsets">The exclusively owned, monotonic glyph-data offsets, one more than the glyphs.</param>
        /// <param name="glyphData">The range of the glyph-data table in the font bytes.</param>
        /// <param name="instance">The range of the private table of an instance of a variable font, or null.</param>
        /// <param name="profile">The declared maximum-profile limits.</param>
        internal GlyphTables(int[] offsets, OpenTypeFontMetrics.TableRange glyphData, OpenTypeFontMetrics.TableRange? instance, MaximumProfile profile)
        {
            Offsets = offsets;
            GlyphData = glyphData;
            Instance = instance;
            Profile = profile;
        }

        /// <summary>Gets the number of glyphs of the face.</summary>
        internal int GlyphCount => Offsets.Length - 1;

        /// <summary>Gets the validated glyph-data offsets; never written after construction.</summary>
        internal int[] Offsets { get; }

        /// <summary>Gets the range of the glyph-data table in the font bytes.</summary>
        internal OpenTypeFontMetrics.TableRange GlyphData { get; }

        /// <summary>Gets the range of the private table of the exact values of an instance of a variable font, or null.</summary>
        internal OpenTypeFontMetrics.TableRange? Instance { get; }

        /// <summary>Gets the declared maximum-profile limits.</summary>
        internal MaximumProfile Profile { get; }
    }
}
