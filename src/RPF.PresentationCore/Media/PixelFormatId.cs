// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13, licensed by the .NET Foundation under the MIT license.
namespace System.Windows.Media;

/// <summary>Identifies built-in WIC pixel layouts.</summary>
internal enum PixelFormatId
{
    /// <summary>The Default layout.</summary>
    Default = 0,
    /// <summary>The Indexed1 layout.</summary>
    Indexed1 = 1,
    /// <summary>The Indexed2 layout.</summary>
    Indexed2 = 2,
    /// <summary>The Indexed4 layout.</summary>
    Indexed4 = 3,
    /// <summary>The Indexed8 layout.</summary>
    Indexed8 = 4,
    /// <summary>The BlackWhite layout.</summary>
    BlackWhite = 5,
    /// <summary>The Gray2 layout.</summary>
    Gray2 = 6,
    /// <summary>The Gray4 layout.</summary>
    Gray4 = 7,
    /// <summary>The Gray8 layout.</summary>
    Gray8 = 8,
    /// <summary>The Bgr555 layout.</summary>
    Bgr555 = 9,
    /// <summary>The Bgr565 layout.</summary>
    Bgr565 = 10,
    /// <summary>The Gray16 layout.</summary>
    Gray16 = 11,
    /// <summary>The Bgr24 layout.</summary>
    Bgr24 = 12,
    /// <summary>The Rgb24 layout.</summary>
    Rgb24 = 13,
    /// <summary>The Bgr32 layout.</summary>
    Bgr32 = 14,
    /// <summary>The Bgra32 layout.</summary>
    Bgra32 = 15,
    /// <summary>The Pbgra32 layout.</summary>
    Pbgra32 = 16,
    /// <summary>The Gray32Float layout.</summary>
    Gray32Float = 17,
    /// <summary>The Bgr101010 layout.</summary>
    Bgr101010 = 20,
    /// <summary>The Rgb48 layout.</summary>
    Rgb48 = 21,
    /// <summary>The Rgba64 layout.</summary>
    Rgba64 = 22,
    /// <summary>The Prgba64 layout.</summary>
    Prgba64 = 23,
    /// <summary>The Rgba128Float layout.</summary>
    Rgba128Float = 25,
    /// <summary>The Prgba128Float layout.</summary>
    Prgba128Float = 26,
    /// <summary>The Rgb128Float layout.</summary>
    Rgb128Float = 27,
    /// <summary>The Cmyk32 layout.</summary>
    Cmyk32 = 28,
}
