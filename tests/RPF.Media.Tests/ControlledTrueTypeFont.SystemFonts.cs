// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.FontOracle;

/// <summary>Builds faces of installed-font fixtures with controlled names and traits.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>The OpenType name identifier of the legacy family name.</summary>
    private const int LegacyFamilyId = 1;

    /// <summary>The OpenType name identifier of the legacy face name.</summary>
    private const int LegacyFaceId = 2;

    /// <summary>The lightest weight class of a bold face.</summary>
    private const int BoldWeight = 700;

    /// <summary>The OS/2 selection flag of an italic face.</summary>
    private const int ItalicSelection = 0x0001;

    /// <summary>The OS/2 selection flag of a regular face.</summary>
    private const int RegularSelection = 0x0040;

    /// <summary>The OS/2 selection flag of a bold face.</summary>
    private const int BoldSelection = 0x0020;

    /// <summary>The OS/2 selection flag that selects typographic line metrics.</summary>
    private const int TypographicSelection = 0x0080;

    /// <summary>Creates a face with controlled legacy family and face names, weight, width and style.</summary>
    /// <param name="family">The legacy family name.</param>
    /// <param name="face">The legacy face name.</param>
    /// <param name="weight">The OS/2 weight class.</param>
    /// <param name="italic">Whether the face is italic.</param>
    /// <param name="width">The OS/2 width class.</param>
    /// <param name="extraNames">Additional name records, such as typographic or localized names.</param>
    /// <returns>The complete standalone font.</returns>
    internal static byte[] CreateSystemFace(string family, string face, int weight, bool italic, int width = 5, params FamilyName[] extraNames)
    {
        var tables = CopyFixtureTables(Create(curve: new(Guid.NewGuid().ToString("N"), null, null)));
        tables[0x6E616D65] = BuildFamilyNamesTable([new(LegacyFamilyId, family), new(LegacyFaceId, face), .. extraNames]);
        var os2 = Os2();
        U16(os2, 0x04, weight);
        U16(os2, 0x06, width);
        U16(os2, 0x3E, (italic ? ItalicSelection : RegularSelection) | (weight >= BoldWeight ? BoldSelection : 0));
        tables[0x4F532F32] = os2;
        U32(tables[0x68656164], 0x08, 0);
        return Wrap(tables);
    }

    /// <summary>Creates a face whose Windows ascent already includes some of the horizontal gap.</summary>
    /// <param name="family">The family name.</param>
    /// <param name="included">The part already counted in the Windows ascent.</param>
    /// <returns>The complete font.</returns>
    internal static byte[] CreateWindowsGapFace(string family, int included)
    {
        const int gap = 100;
        var tables = CopyFixtureTables(CreateSystemFace(family, "Regular", 0x190, italic: false));
        U16(tables[0x68686561], 0x08, gap);
        U16(tables[0x4F532F32], 0x4A, Ascent + included);
        U32(tables[0x68656164], 0x08, 0);
        return Wrap(tables);
    }

    /// <summary>Creates a face that selects typographic line metrics with a line gap.</summary>
    /// <param name="family">The legacy family name.</param>
    /// <param name="ascent">The typographic ascent.</param>
    /// <param name="descent">The typographic descent, which is negative.</param>
    /// <param name="lineGap">The typographic line gap.</param>
    /// <returns>The complete standalone font.</returns>
    internal static byte[] CreateTypographicMetricsFace(string family, int ascent, int descent, int lineGap)
    {
        var tables = CopyFixtureTables(Create(curve: new(Guid.NewGuid().ToString("N"), null, null)));
        tables[0x6E616D65] = BuildFamilyNamesTable([new(LegacyFamilyId, family), new(LegacyFaceId, "Regular")]);
        var os2 = Os2();
        U16(os2, 0x3E, RegularSelection | TypographicSelection);
        U16(os2, 0x44, ascent);
        U16(os2, 0x46, descent);
        U16(os2, 0x48, lineGap);
        tables[0x4F532F32] = os2;
        U32(tables[0x68656164], 0x08, 0);
        return Wrap(tables);
    }

    /// <summary>Creates a collection of faces built by a callback.</summary>
    /// <param name="createFace">Builds the standalone font of a face index.</param>
    /// <returns>The font collection.</returns>
    internal static byte[] CreateSystemCollection(Func<int, byte[]> createFace) =>
        CreateCollection(false, Guid.NewGuid().ToString("N"), (index, _) => createFace(index));
}
