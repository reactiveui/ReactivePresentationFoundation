// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.FontOracle;

/// <summary>Builds independent checksum-correct glyph-header and location-table bearing fixtures.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Creates the independently numbered native right-bearing observation fixture.</summary>
    /// <param name="variant">The selected header, metric or location-table mutation.</param>
    /// <returns>The checksum-adjusted SFNT bytes.</returns>
    internal static byte[] CreateRightBearing(int variant)
    {
        var tables = CopyFixtureTables(Create(curve: new(Guid.NewGuid().ToString("N"), null, null)));
        var glyphs = CopyFixtureGlyphs(tables);
        MutateRightBearingGlyphs(variant, tables, glyphs);
        var (glyf, loca) = GlyphTables(glyphs);
        tables[0x676C7966] = glyf;
        tables[0x6C6F6361] = loca;
        MutateRightBearingLocations(variant, tables, loca);
        U32(tables[0x68656164], 0x8, 0x0);
        return Wrap(tables);
    }

    /// <summary>Applies independently authored glyph-header changes.</summary>
    /// <param name="variant">The observation identifier.</param>
    /// <param name="tables">The owned tables.</param>
    /// <param name="glyphs">The owned glyphs.</param>
    private static void MutateRightBearingGlyphs(int variant, Dictionary<uint, byte[]> tables, byte[][] glyphs)
    {
        if (variant is 0x1)
        {
            U16(glyphs[0x1], 0x2, 0x0);
            U16(glyphs[0x1], 0x6, 0x64);
        }

        if (variant is 0x2)
        {
            U16(glyphs[0x1], 0x2, -0x12C);
            U16(glyphs[0x1], 0x6, 0x320);
        }

        if (variant is 0x3)
        {
            glyphs[0x1] = Convert.FromHexString("00000032000001C20258");
        }

        if (variant is 0x4)
        {
            glyphs[0x1] = [];
        }

        if (variant is 0x5)
        {
            glyphs[0x5] = Convert.FromHexString("00000032000001C20258");
        }

        if (variant is 0x6 or 0x7)
        {
            U16(glyphs[0x6], 0x2, -0x12C);
            U16(glyphs[0x6], 0x6, 0x320);
            if (variant == 0x7)
            {
                U16(glyphs[0x6], 0xA, 0x0003);
            }
        }

        MutateRightBearingAdditionalGlyphs(variant, tables, glyphs);
    }

    /// <summary>Applies metric and additional header observations.</summary>
    /// <param name="variant">The observation identifier.</param>
    /// <param name="tables">The owned tables.</param>
    /// <param name="glyphs">The owned glyphs.</param>
    private static void MutateRightBearingAdditionalGlyphs(int variant, Dictionary<uint, byte[]> tables, byte[][] glyphs)
    {
        if (variant is 0x8)
        {
            U16(tables[0x686D7478], 0x18, 0x384);
            U16(tables[0x686D7478], 0x1A, -0x32);
        }

        if (variant is 0x9)
        {
            U16(glyphs[0x3], 0x2, -0x12C);
            U16(glyphs[0x3], 0x6, 0x320);
        }

        if (variant is 0xB)
        {
            U16(glyphs[0x1], 0x2, 0x1F4);
            U16(glyphs[0x1], 0x6, 0x64);
        }

        if (variant is 0xC)
        {
            glyphs[0x1] = new byte[0xA];
        }

        if (variant is < 0x1B or > 0x1F)
        {
            return;
        }

        Array.Resize(ref glyphs[0x1], (variant - 0x1A) * 0x2);
    }

    /// <summary>Applies independent malformed location-table changes.</summary>
    /// <param name="variant">The observation identifier.</param>
    /// <param name="tables">The owned tables.</param>
    /// <param name="loca">The owned location table.</param>
    private static void MutateRightBearingLocations(int variant, Dictionary<uint, byte[]> tables, byte[] loca)
    {
        if (variant is 0xA)
        {
            _ = tables.Remove(0x6C6F6361);
        }

        if (variant is 0x14)
        {
            _ = tables.Remove(0x676C7966);
        }

        if (variant is 0x15)
        {
            Array.Resize(ref loca, 0x4);
            tables[0x6C6F6361] = loca;
        }

        if (variant is 0x16)
        {
            U32(loca, 0x4, 0x64);
            U32(loca, 0x8, 0x0);
        }

        if (variant is 0x17)
        {
            U32(loca, 0x4, 0x100000);
            U32(loca, 0x8, 0x100010);
        }

        MutateRightBearingAdditionalLocations(variant, tables, loca);
    }

    /// <summary>Applies invalid formats and trailing intervals.</summary>
    /// <param name="variant">The observation identifier.</param>
    /// <param name="tables">The owned tables.</param>
    /// <param name="loca">The owned location table.</param>
    private static void MutateRightBearingAdditionalLocations(int variant, Dictionary<uint, byte[]> tables, byte[] loca)
    {
        if (variant is 0x18 or 0x19)
        {
            U16(tables[0x68656164], 0x32, variant == 0x18 ? 0x2 : -0x1);
        }

        if (variant is 0x1A)
        {
            U16(tables[0x68656164], 0x34, 0x1);
        }

        if (variant is 0x20)
        {
            Array.Resize(ref loca, loca.Length - 0x4);
            tables[0x6C6F6361] = loca;
        }

        if (variant is 0x21)
        {
            U32(loca, 0x8, 0x100000);
        }

        if (variant is not 0x22)
        {
            return;
        }

        U32(loca, 0x4, 0xFFFFFFF0);
        U32(loca, 0x8, 0xFFFFFFFE);
    }
}
