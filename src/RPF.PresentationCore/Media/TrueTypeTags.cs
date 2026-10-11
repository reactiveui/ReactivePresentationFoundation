// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Four-byte table tags used when subsetting TrueType fonts.</summary>
internal static class TrueTypeTags
{
    /// <summary>The font header table.</summary>
    internal const uint Head = 0x68656164;

    /// <summary>The horizontal header table.</summary>
    internal const uint Hhea = 0x68686561;

    /// <summary>The maximum profile table.</summary>
    internal const uint Maxp = 0x6D617870;

    /// <summary>The horizontal metrics table.</summary>
    internal const uint Hmtx = 0x686D7478;

    /// <summary>The glyph locations table.</summary>
    internal const uint Loca = 0x6C6F6361;

    /// <summary>The glyph data table.</summary>
    internal const uint Glyf = 0x676C7966;

    /// <summary>The control value table.</summary>
    internal const uint Cvt = 0x63767420;

    /// <summary>The font program table.</summary>
    internal const uint Fpgm = 0x6670676D;

    /// <summary>The control value program table.</summary>
    internal const uint Prep = 0x70726570;

    /// <summary>The character map table.</summary>
    internal const uint Cmap = 0x636D6170;

    /// <summary>The naming table.</summary>
    internal const uint Name = 0x6E616D65;

    /// <summary>The OS/2 metrics table.</summary>
    internal const uint Os2 = 0x4F532F32;

    /// <summary>The PostScript table.</summary>
    internal const uint Post = 0x706F7374;

    /// <summary>The compact font format table.</summary>
    internal const uint Cff = 0x43464620;
}
