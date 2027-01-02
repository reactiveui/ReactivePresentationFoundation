// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.FontOracle;

/// <summary>Builds independent face classification tables.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Creates a uniquely named, checksum-correct face classification fixture.</summary>
    /// <param name="weight">The raw OS/2 weight.</param>
    /// <param name="width">The raw OS/2 width.</param>
    /// <param name="selection">The raw OS/2 selection flags.</param>
    /// <param name="macStyle">The independent head style flags.</param>
    /// <param name="angle">The independent post italic angle.</param>
    /// <param name="length">The OS/2 length; null removes the table.</param>
    /// <param name="version">The OS/2 version.</param>
    /// <returns>The complete standalone font.</returns>
    internal static byte[] CreateFaceTraits(int weight = 0x190, int width = 0x05, int selection = 0x40, int macStyle = 0, int angle = 0, int? length = 0x60, int version = 0x04)
    {
        var tables = CopyFixtureTables(Create(curve: new(Guid.NewGuid().ToString("N"), null, null)));
        if (length is { } size)
        {
            var os2 = Os2();
            U16(os2, 0, version);
            U16(os2, 0x04, weight);
            U16(os2, 0x06, width);
            U16(os2, 0x3E, selection);
            Array.Resize(ref os2, size);
            tables[0x4F532F32] = os2;
        }
        else
        {
            _ = tables.Remove(0x4F532F32);
        }

        U16(tables[0x68656164], 0x2C, macStyle);
        U32(tables[0x706F7374], 0x04, unchecked((uint)angle));
        U32(tables[0x68656164], 0x08, 0);
        return Wrap(tables);
    }
}
