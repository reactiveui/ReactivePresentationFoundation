// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.FontOracle;

/// <summary>Builds independently controlled decoration metric tables.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Creates a fixture with an independently specified post version and length.</summary>
    /// <param name="length">The post byte count.</param>
    /// <param name="version">The raw fixed-point post version.</param>
    /// <returns>The rebuilt fixture.</returns>
    internal static byte[] CreateDecorationPostVersion(int length, uint version)
    {
        var tables = CopyFixtureTables(CreateDecoration());
        var post = tables[0x706F7374];
        U32(post, 0, version);
        Array.Resize(ref post, length);
        tables[0x706F7374] = post;
        U32(tables[0x68656164], 0x08, 0);
        return Wrap(tables);
    }

    /// <summary>Creates a fixture with an independent OS/2 version.</summary>
    /// <param name="length">The OS/2 length.</param>
    /// <param name="version">The OS/2 version.</param>
    /// <returns>The rebuilt fixture.</returns>
    internal static byte[] CreateDecorationVersion(int length, int version)
    {
        var tables = CopyFixtureTables(CreateDecoration());
        var os2 = tables[0x4F532F32];
        U16(os2, 0, version);
        Array.Resize(ref os2, length);
        tables[0x4F532F32] = os2;
        U32(tables[0x68656164], 0x08, 0);
        return Wrap(tables);
    }

    /// <summary>Creates a uniquely named, checksum-correct decoration fixture.</summary>
    /// <param name="units">The design units per em.</param>
    /// <param name="underlinePosition">The signed underline position.</param>
    /// <param name="underlineThickness">The raw underline thickness word.</param>
    /// <param name="strikePosition">The signed strikethrough position.</param>
    /// <param name="strikeThickness">The raw strikethrough thickness word.</param>
    /// <param name="postLength">The post byte count; null removes the table.</param>
    /// <param name="os2Length">The OS/2 byte count; null removes the table.</param>
    /// <returns>The complete independent font.</returns>
    internal static byte[] CreateDecoration(
        int units = UnitsPerEm,
        int underlinePosition = -101,
        int underlineThickness = 51,
        int strikePosition = 301,
        int strikeThickness = 49,
        int? postLength = PostSize,
        int? os2Length = Os2Size)
    {
        var tables = CopyFixtureTables(Create(unitsPerEm: units, curve: new(Guid.NewGuid().ToString("N"), null, null)));
        var post = tables[0x706F7374];
        U16(post, 0x08, underlinePosition);
        U16(post, 0x0A, underlineThickness);
        var os2 = tables[0x4F532F32];

        U16(os2, 0x1A, strikeThickness);
        U16(os2, 0x1C, strikePosition);
        if (postLength is { } postSize)
        {
            Array.Resize(ref post, postSize);
            tables[0x706F7374] = post;
        }
        else
        {
            _ = tables.Remove(0x706F7374);
        }

        if (os2Length is { } os2Size)
        {
            Array.Resize(ref os2, os2Size);
            tables[0x4F532F32] = os2;
        }
        else
        {
            _ = tables.Remove(0x4F532F32);
        }

        U32(tables[0x68656164], 0x08, 0);
        return Wrap(tables);
    }
}
