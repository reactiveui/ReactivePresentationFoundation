// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Defines Fontconfig and OpenType style values.</summary>
internal static partial class LinuxFontConfig
{
    /// <summary>OpenType width classes.</summary>
    private enum OpenTypeWidth
    {
        /// <summary>Ultra-condensed width.</summary>
        UltraCondensed = 1,
        /// <summary>Extra-condensed width.</summary>
        ExtraCondensed = 2,
        /// <summary>Condensed width.</summary>
        Condensed = 3,
        /// <summary>Semi-condensed width.</summary>
        SemiCondensed = 4,
        /// <summary>Semi-expanded width.</summary>
        SemiExpanded = 6,
        /// <summary>Expanded width.</summary>
        Expanded = 7,
        /// <summary>Extra-expanded width.</summary>
        ExtraExpanded = 8,
        /// <summary>Ultra-expanded width.</summary>
        UltraExpanded = 9,
    }

    /// <summary>Fontconfig width values.</summary>
    private enum FontConfigWidth
    {
        /// <summary>Ultra-condensed width.</summary>
        UltraCondensed = 50,
        /// <summary>Extra-condensed width.</summary>
        ExtraCondensed = 63,
        /// <summary>Condensed width.</summary>
        Condensed = 75,
        /// <summary>Semi-condensed width.</summary>
        SemiCondensed = 87,
        /// <summary>Normal width.</summary>
        Normal = 100,
        /// <summary>Semi-expanded width.</summary>
        SemiExpanded = 113,
        /// <summary>Expanded width.</summary>
        Expanded = 125,
        /// <summary>Extra-expanded width.</summary>
        ExtraExpanded = 150,
        /// <summary>Ultra-expanded width.</summary>
        UltraExpanded = 200,
    }

    /// <summary>Fontconfig slant values.</summary>
    private enum FontConfigSlant
    {
        /// <summary>Upright glyphs.</summary>
        Roman = 0,
        /// <summary>Italic glyphs.</summary>
        Italic = 100,
        /// <summary>Oblique glyphs.</summary>
        Oblique = 110,
    }
}
