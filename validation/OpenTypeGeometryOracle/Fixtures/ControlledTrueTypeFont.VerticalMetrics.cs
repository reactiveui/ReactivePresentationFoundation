// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.FontOracle;

/// <summary>Builds independent explicit vertical metric tables and glyph bounds.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Creates uniquely named checksum-correct vertical metric observations.</summary>
    /// <param name="variant">Zero for full metrics, one for a repeated advance, two for empty outlines, three for independent composite bounds, ten through seventeen for malformed tables.</param>
    /// <param name="units">The independently encoded design scale.</param>
    /// <returns>The standalone SFNT bytes.</returns>
    internal static byte[] CreateVerticalMetrics(int variant = 0, int units = UnitsPerEm)
    {
        var tables = CopyFixtureTables(Create(unitsPerEm: units, curve: new(Guid.NewGuid().ToString("N"), null, null)));
        AddVerticalTables(tables);
        var glyphs = CopyFixtureGlyphs(tables);
        int[] advances = [0, 0x4B0, 0xFFFF, 0x384, 0x3E8, 0x2BC, 0x44C];
        int[] tops = [-0x8000, 0x4B, 0x7FFF, -0x1E, 0x28, 0x5A, -0x64];
        var count = variant == 1 ? 1 : GlyphCount;
        var metrics = new byte[(count * 0x4) + ((GlyphCount - count) * 0x2)];
        for (var index = 0; index < GlyphCount; index++)
        {
            if (index < count)
            {
                U16(metrics, index * 0x4, advances[index]);
                U16(metrics, (index * 0x4) + 0x2, tops[index]);
            }
            else
            {
                U16(metrics, (count * 0x4) + ((index - count) * 0x2), tops[index]);
            }
        }

        U16(tables[0x76686561], 0x22, count);
        if (variant == 0x2)
        {
            glyphs[1] = Convert.FromHexString("00000032FF9C01C20258");
        }

        if (variant == 0x3)
        {
            U16(glyphs[0x6], 0x4, -0x12C);
            U16(glyphs[0x6], 0x8, 0x320);
        }

        if (variant == 0x17)
        {
            U16(glyphs[1], 0x4, short.MinValue);
            U16(glyphs[1], 0x8, short.MaxValue);
            U16(glyphs[0x6], 0x4, short.MaxValue);
            U16(glyphs[0x6], 0x8, short.MinValue);
        }

        var (glyf, loca) = GlyphTables(glyphs);
        tables[0x676C7966] = glyf;
        tables[0x6C6F6361] = loca;
        tables[0x766D7478] = metrics;
        MutateVerticalTables(variant, tables, metrics);
        if (variant >= 0x14)
        {
            MutateSynthesizedVerticalTables(variant, tables);
        }

        U32(tables[0x68656164], 0x8, 0);
        return Wrap(tables);
    }

    /// <summary>Applies independent vertical table length and count mutations.</summary>
    /// <param name="variant">The observation identifier.</param>
    /// <param name="tables">The owned table payloads.</param>
    /// <param name="metrics">The authored full metrics.</param>
    private static void MutateVerticalTables(int variant, Dictionary<uint, byte[]> tables, byte[] metrics)
    {
        if (variant == 0xA)
        {
            _ = tables.Remove(0x76686561);
        }

        if (variant == 0xB)
        {
            _ = tables.Remove(0x766D7478);
        }

        if (variant == 0xC)
        {
            tables[0x76686561] = tables[0x76686561][..0x23];
        }

        if (variant is >= 0xD and <= 0xF)
        {
            tables[0x766D7478] = metrics[..(variant switch { 0xD => 0, 0xE => 1, _ => 0x1B })];
        }

        if (variant is not (0x10 or 0x11))
        {
            return;
        }

        U16(tables[0x76686561], 0x22, variant == 0x10 ? 0 : GlyphCount + 1);
}

    /// <summary>Encodes independent OS/2 synthesis observations.</summary>
    /// <param name="variant">The synthesis observation.</param>
    /// <param name="tables">The owned table payloads.</param>
    private static void MutateSynthesizedVerticalTables(int variant, Dictionary<uint, byte[]> tables)
    {
        _ = tables.Remove(0x76686561);
        var os2 = tables[0x4F532F32];
        if (variant is 0x18 or 0x19)
        {
            MutateFallbackVerticalTables(variant, tables, os2);
            return;
        }

        U16(os2, 0x44, variant switch { 0x14 => 0, 0x15 or 0x1A or 0x1B => -1, _ => 0x320 });
        U16(os2, 0x46, variant == 0x14 ? 0 : -0x8000);
        U16(os2, 0x4A, variant is 0x1A or 0x1B ? 0x384 : 0xFFFF);
        U16(os2, 0x4C, variant == 0x1A ? 0xFFFF : 0x8000);
    }

    /// <summary>Encodes an hhea fallback with absent or truncated OS/2 data.</summary>
    /// <param name="variant">The fallback observation.</param>
    /// <param name="tables">The owned table payloads.</param>
    /// <param name="os2">The original OS/2 table.</param>
    private static void MutateFallbackVerticalTables(int variant, Dictionary<uint, byte[]> tables, byte[] os2)
    {
        U16(tables[0x68686561], 0x04, 0x320);
        U16(tables[0x68686561], 0x06, short.MinValue);
        if (variant == 0x18)
        {
            _ = tables.Remove(0x4F532F32);
        }
        else
        {
            tables[0x4F532F32] = os2[..0x4D];
        }
    }
}
