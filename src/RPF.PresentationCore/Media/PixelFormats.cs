// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13, licensed by the .NET Foundation under the MIT license.
namespace System.Windows.Media;

/// <summary>Provides the built-in pixel formats.</summary>
public static class PixelFormats
{
    /// <summary>Gets the Bgr101010 pixel format.</summary>
    public static PixelFormat Bgr101010 => new(PixelFormatId.Bgr101010);

    /// <summary>Gets the Bgr24 pixel format.</summary>
    public static PixelFormat Bgr24 => new(PixelFormatId.Bgr24);

    /// <summary>Gets the Bgr32 pixel format.</summary>
    public static PixelFormat Bgr32 => new(PixelFormatId.Bgr32);

    /// <summary>Gets the Bgr555 pixel format.</summary>
    public static PixelFormat Bgr555 => new(PixelFormatId.Bgr555);

    /// <summary>Gets the Bgr565 pixel format.</summary>
    public static PixelFormat Bgr565 => new(PixelFormatId.Bgr565);

    /// <summary>Gets the Bgra32 pixel format.</summary>
    public static PixelFormat Bgra32 => new(PixelFormatId.Bgra32);

    /// <summary>Gets the BlackWhite pixel format.</summary>
    public static PixelFormat BlackWhite => new(PixelFormatId.BlackWhite);

    /// <summary>Gets the Cmyk32 pixel format.</summary>
    public static PixelFormat Cmyk32 => new(PixelFormatId.Cmyk32);

    /// <summary>Gets the Default pixel format.</summary>
    public static PixelFormat Default => new(PixelFormatId.Default);

    /// <summary>Gets the Gray16 pixel format.</summary>
    public static PixelFormat Gray16 => new(PixelFormatId.Gray16);

    /// <summary>Gets the Gray2 pixel format.</summary>
    public static PixelFormat Gray2 => new(PixelFormatId.Gray2);

    /// <summary>Gets the Gray32Float pixel format.</summary>
    public static PixelFormat Gray32Float => new(PixelFormatId.Gray32Float);

    /// <summary>Gets the Gray4 pixel format.</summary>
    public static PixelFormat Gray4 => new(PixelFormatId.Gray4);

    /// <summary>Gets the Gray8 pixel format.</summary>
    public static PixelFormat Gray8 => new(PixelFormatId.Gray8);

    /// <summary>Gets the Indexed1 pixel format.</summary>
    public static PixelFormat Indexed1 => new(PixelFormatId.Indexed1);

    /// <summary>Gets the Indexed2 pixel format.</summary>
    public static PixelFormat Indexed2 => new(PixelFormatId.Indexed2);

    /// <summary>Gets the Indexed4 pixel format.</summary>
    public static PixelFormat Indexed4 => new(PixelFormatId.Indexed4);

    /// <summary>Gets the Indexed8 pixel format.</summary>
    public static PixelFormat Indexed8 => new(PixelFormatId.Indexed8);

    /// <summary>Gets the Pbgra32 pixel format.</summary>
    public static PixelFormat Pbgra32 => new(PixelFormatId.Pbgra32);

    /// <summary>Gets the Prgba128Float pixel format.</summary>
    public static PixelFormat Prgba128Float => new(PixelFormatId.Prgba128Float);

    /// <summary>Gets the Prgba64 pixel format.</summary>
    public static PixelFormat Prgba64 => new(PixelFormatId.Prgba64);

    /// <summary>Gets the Rgb128Float pixel format.</summary>
    public static PixelFormat Rgb128Float => new(PixelFormatId.Rgb128Float);

    /// <summary>Gets the Rgb24 pixel format.</summary>
    public static PixelFormat Rgb24 => new(PixelFormatId.Rgb24);

    /// <summary>Gets the Rgb48 pixel format.</summary>
    public static PixelFormat Rgb48 => new(PixelFormatId.Rgb48);

    /// <summary>Gets the Rgba128Float pixel format.</summary>
    public static PixelFormat Rgba128Float => new(PixelFormatId.Rgba128Float);

    /// <summary>Gets the Rgba64 pixel format.</summary>
    public static PixelFormat Rgba64 => new(PixelFormatId.Rgba64);
}
