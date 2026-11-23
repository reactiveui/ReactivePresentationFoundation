// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Describes how a packed pixel format stores gray or RGB samples.</summary>
/// <param name="ColorChannels">The number of colour channels: one for gray, three for RGB, four for CMYK.</param>
/// <param name="HasAlpha">Whether the format stores alpha.</param>
/// <param name="Premultiplied">Whether the colour channels are multiplied by alpha.</param>
/// <param name="ChannelBytes">The bytes of one channel: one, two or four.</param>
/// <param name="BytesPerPixel">The bytes of one pixel including padding.</param>
/// <param name="RedFirst">Whether red precedes blue in memory.</param>
/// <param name="Float">Whether channels are linear 32-bit floats rather than sRGB-encoded integers.</param>
internal readonly record struct IccPixelLayout(int ColorChannels, bool HasAlpha, bool Premultiplied, int ChannelBytes, int BytesPerPixel, bool RedFirst, bool Float = false)
{
    /// <summary>The number of bytes of the 8-bit formats with four bytes.</summary>
    private const int Four = 4;

    /// <summary>The number of bytes of a 16-bit channel.</summary>
    private const int Wide = 2;

    /// <summary>The number of channels of RGB.</summary>
    private const int Rgb = 3;

    /// <summary>Gets the layout of straight BGRA, which carries 8-bit conversion input and output.</summary>
    internal static IccPixelLayout Bgra32 { get; } = new(Rgb, true, false, 1, Four, false);

    /// <summary>Gets the layout of a pixel format the managed converter reads or writes.</summary>
    /// <param name="format">The pixel format.</param>
    /// <param name="layout">Receives the layout.</param>
    /// <returns>Whether the format is supported.</returns>
    internal static bool TryGet(PixelFormat format, out IccPixelLayout layout)
    {
        layout = GrayLayout(format);
        if (layout.BytesPerPixel == 0)
        {
            layout = RgbLayout(format);
        }

        return layout.BytesPerPixel != 0;
    }

    /// <summary>Gets the layout of a gray pixel format.</summary>
    /// <param name="format">The pixel format.</param>
    /// <returns>The layout, or the default layout when the format is not gray.</returns>
    private static IccPixelLayout GrayLayout(PixelFormat format)
    {
        if (format == PixelFormats.Gray8)
        {
            return new(1, false, false, 1, 1, false);
        }

        return format == PixelFormats.Gray16 ? new(1, false, false, Wide, Wide, false) : default;
    }

    /// <summary>Gets the layout of an RGB pixel format.</summary>
    /// <param name="format">The pixel format.</param>
    /// <returns>The layout, or the default layout when the format is not an RGB format the converter handles.</returns>
    private static IccPixelLayout RgbLayout(PixelFormat format)
    {
        if (format == PixelFormats.Bgra32)
        {
            return Bgra32;
        }

        if (format == PixelFormats.Bgr32)
        {
            return new(Rgb, false, false, 1, Four, false);
        }

        if (format == PixelFormats.Pbgra32)
        {
            return new(Rgb, true, true, 1, Four, false);
        }

        if (format == PixelFormats.Bgr24 || format == PixelFormats.Rgb24)
        {
            return new(Rgb, false, false, 1, Rgb, format == PixelFormats.Rgb24);
        }

        if (format == PixelFormats.Rgb48)
        {
            return new(Rgb, false, false, Wide, Rgb * Wide, true);
        }

        return format == PixelFormats.Rgba64 ? new(Rgb, true, false, Wide, Four * Wide, true) : ExtendedLayout(format);
    }

    /// <summary>Gets the layout of CMYK, premultiplied 64-bit and floating-point pixel formats.</summary>
    /// <param name="format">The pixel format.</param>
    /// <returns>The layout, or the default layout when the format is not one of them.</returns>
    private static IccPixelLayout ExtendedLayout(PixelFormat format) => format.Id switch
    {
        PixelFormatId.Cmyk32 => new(Four, false, false, 1, Four, false),
        PixelFormatId.Prgba64 => new(Rgb, true, true, Wide, Four * Wide, true),
        PixelFormatId.Gray32Float => new(1, false, false, Four, Four, false, true),
        PixelFormatId.Rgb128Float => new(Rgb, false, false, Four, Four * Four, true, true),
        PixelFormatId.Rgba128Float => new(Rgb, true, false, Four, Four * Four, true, true),
        PixelFormatId.Prgba128Float => new(Rgb, true, true, Four, Four * Four, true, true),
        _ => default,
    };
}
