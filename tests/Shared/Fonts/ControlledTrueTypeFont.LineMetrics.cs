// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.FontOracle;

/// <summary>Builds independent line metric tables for native WPF contracts.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Creates a uniquely named font from twelve independent SFNT metric words.</summary>
    /// <param name="words">Units, hhea ascent/descent/gap, typo ascent/descent/gap, Win ascent/descent, selection, OS/2 length (-1 full, -2 absent), and version.</param>
    /// <param name="kerning">Optional raw kern table for pair positioning tests.</param>
    /// <returns>The checksum-correct standalone font.</returns>
    internal static byte[] CreateLineMetrics(int[]? words = null, byte[]? kerning = null)
    {
        words ??= [0x3E8, 0x2BD, -0xD3, 0x5B, 0x259, -0x83, 0x35, 0x38F, 0x137, 0, -1, 0x04];
        var tables = CopyFixtureTables(Create(unitsPerEm: words[0], curve: new(Guid.NewGuid().ToString("N"), null, null)));
        if (kerning is not null)
        {
            tables[0x6B65726E] = kerning;
        }

        var hhea = tables[0x68686561];
        U16(hhea, 0x04, words[1]);
        U16(hhea, 0x06, words[0x02]);
        U16(hhea, 0x08, words[0x03]);
        var os2 = tables[0x4F532F32];
        U16(os2, 0, words[0x0B]);
        U16(os2, 0x3E, words[0x09]);
        U16(os2, 0x44, words[0x04]);
        U16(os2, 0x46, words[0x05]);
        U16(os2, 0x48, words[0x06]);
        U16(os2, 0x4A, words[0x07]);
        U16(os2, 0x4C, words[0x08]);
        var length = words[0x0A];
        if (length == -0x02)
        {
            _ = tables.Remove(0x4F532F32);
        }
        else if (length >= 0)
        {
            Array.Resize(ref os2, length);
            tables[0x4F532F32] = os2;
        }

        U32(tables[0x68656164], 0x08, 0);
        return Wrap(tables);
    }
}
