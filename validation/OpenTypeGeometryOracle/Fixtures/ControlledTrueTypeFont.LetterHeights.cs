// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.FontOracle;

/// <summary>Builds independent raw and glyph-header letter-height inputs.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Creates a checksum-correct font with independent letter-height sources.</summary>
    /// <param name="units">The design scale.</param>
    /// <param name="x">The raw OS/2 x height.</param>
    /// <param name="cap">The raw OS/2 cap height.</param>
    /// <param name="version">The OS/2 version.</param>
    /// <param name="length">The OS/2 length, -1 for full or -0x02 for absent.</param>
    /// <param name="variant">The independent cmap, glyph-header and loca case described by the contract tests.</param>
    /// <param name="maxima">The custom H and x header maxima.</param>
    /// <returns>The independent font bytes.</returns>
    internal static byte[] CreateLetterHeights(int units = 0x3E8, int x = 0x19D, int cap = 0x2CF, int version = 0x04, int length = -1, int variant = 0, (int H, int X)? maxima = null)
    {
        var tables = CopyFixtureTables(Create(unitsPerEm: units, curve: new(Guid.NewGuid().ToString("N"), null, null)));
        var os2 = tables[0x4F532F32];
        U16(os2, 0x56, x);
        U16(os2, 0x58, cap);
        U16(os2, 0, version);
        if (length == -0x02)
        {
            _ = tables.Remove(0x4F532F32);
        }
        else if (length >= 0)
        {
            Array.Resize(ref os2, length);
            tables[0x4F532F32] = os2;
        }

        if (variant > 0)
        {
            tables[0x636D6170] = LetterHeightMap(variant == 0x08);
            var glyphs = CopyFixtureGlyphs(tables);
            SetLetterHeightGlyphs(glyphs, variant, maxima);

            var (glyf, loca) = GlyphTables(glyphs);
            tables[0x676C7966] = glyf;
            if (variant == 0x09)
            {
                Array.Resize(ref loca, 0x04);
            }
            else if (variant == 0x0A)
            {
                U32(loca, 0x04, 0xFFFFFFF0);
                U32(loca, 0x08, 0xFFFFFFFE);
            }

            tables[0x6C6F6361] = loca;
        }

        U32(tables[0x68656164], 0x08, 0);
        return Wrap(tables);
    }

    /// <summary>Changes independent glyph headers without changing their contours.</summary>
    /// <param name="glyphs">The independent glyph bodies.</param>
    /// <param name="variant">The independent cmap, glyph-header and loca case described by the contract tests.</param>
    /// <param name="maxima">The optional independent maxima.</param>
    private static void SetLetterHeightGlyphs(byte[][] glyphs, int variant, (int H, int X)? maxima)
    {
        var heights = maxima ?? (H: 0x258, X: 0x1F5);
        if (variant == 0x08)
        {
            glyphs[0] = Simple([new(0, 0, true), new(0x64, 0, true), new(0, 0x1BC, true)]);
        }

        if (variant == 0x02)
        {
            U16(glyphs[1], 0x08, 0x309);
            U16(glyphs[0x02], 0x08, 0x14D);
        }
        else if (variant == 0x03)
        {
            glyphs[1] = Convert.FromHexString("00000032006401C20309");
            glyphs[0x02] = Convert.FromHexString("00000032003201C2014D");
        }
        else if (variant == 0x04)
        {
            glyphs[1] = [];
            glyphs[0x02] = [];
        }
        else if (variant == 0x05)
        {
            U16(glyphs[1], 0x08, -0x64);
            U16(glyphs[0x02], 0x08, -0xC8);
        }
        else if (variant == 0x06)
        {
            U16(glyphs[1], 0x04, -0x64);
            U16(glyphs[0x02], 0x04, -0xC8);
        }
        else if (variant >= 0x07)
        {
            U16(glyphs[1], 0x08, heights.H);
            U16(glyphs[0x02], 0x08, heights.X);
        }
    }

    /// <summary>Maps H and x independently of the standard geometry fixture's characters.</summary>
    /// <param name="glyphZero">Whether both characters map to the missing-glyph index.</param>
    /// <returns>The complete Windows Unicode cmap.</returns>
    private static byte[] LetterHeightMap(bool glyphZero)
    {
        var map = new byte[0x34];
        U16(map, 0x02, 1);
        U16(map, 0x04, 0x03);
        U16(map, 0x06, 1);
        U32(map, 0x08, 0x0C);
        U16(map, 0x0C, 0x04);
        U16(map, 0x0E, 0x28);
        U16(map, 0x12, 0x06);
        U16(map, 0x14, 0x04);
        U16(map, 0x16, 1);
        U16(map, 0x18, 0x02);
        int[] codes = [0x48, 0x78, 0xFFFF];
        int[] glyphs = glyphZero ? [0, 0, 0] : [1, 0x02, 0];
        for (var index = 0; index < codes.Length; index++)
        {
            U16(map, 0x1A + (0x02 * index), codes[index]);
            U16(map, 0x22 + (0x02 * index), codes[index]);
            U16(map, 0x28 + (0x02 * index), glyphs[index] - codes[index]);
        }

        return map;
    }
}
