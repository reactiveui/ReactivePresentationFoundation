// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Holds the straight-alpha BGRA pixels of a frame being encoded.</summary>
internal sealed class EncoderFrame
{
    /// <summary>The number of bytes per BGRA pixel.</summary>
    internal const int BytesPerPixel = 4;

    /// <summary>The bits in a byte, and in the index of a 256 color palette.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The bits of an index into a palette of four colors.</summary>
    private const int Indexed2Bits = 2;

    /// <summary>The bits of an index into a palette of sixteen colors.</summary>
    private const int Indexed4Bits = 4;

    /// <summary>Initializes a new instance of the <see cref="EncoderFrame"/> class.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="dpi">The horizontal and vertical resolution.</param>
    /// <param name="pixels">The tightly packed BGRA pixels.</param>
    internal EncoderFrame(int width, int height, (double X, double Y) dpi, byte[] pixels)
    {
        Width = width;
        Height = height;
        DpiX = dpi.X;
        DpiY = dpi.Y;
        Pixels = pixels;
    }

    /// <summary>Gets the width in pixels.</summary>
    internal int Width { get; }

    /// <summary>Gets the height in pixels.</summary>
    internal int Height { get; }

    /// <summary>Gets the horizontal resolution.</summary>
    internal double DpiX { get; }

    /// <summary>Gets the vertical resolution.</summary>
    internal double DpiY { get; }

    /// <summary>Gets the tightly packed BGRA pixels.</summary>
    internal byte[] Pixels { get; }

    /// <summary>Gets the pixels in <see cref="NativeFormat"/>, or <see langword="null"/> for a BGRA frame; they can be the stored pixels of the frame, so encoders only read them.</summary>
    internal byte[]? NativePixels { get; private set; }

    /// <summary>Gets the stride of <see cref="NativePixels"/> in bytes.</summary>
    internal int NativeStride { get; private set; }

    /// <summary>Gets the pixel format of <see cref="NativePixels"/>.</summary>
    internal PixelFormat NativeFormat { get; private set; }

    /// <summary>Gets the bits of one palette index when the frame is an indexed bitmap whose indices could be read, otherwise zero.</summary>
    internal int IndexBits { get; private set; }

    /// <summary>Gets the packed palette indices of an indexed frame, or null.</summary>
    internal byte[]? Indices { get; private set; }

    /// <summary>Gets the palette of an indexed frame, or null.</summary>
    internal Color[]? PaletteColors { get; private set; }

    /// <summary>Gets or sets the thumbnail pixels the encoder stores with the frame, or null.</summary>
    internal EncoderFrame? Thumbnail { get; set; }

    /// <summary>Gets or sets the first embedded color profile for JPEG XR encoding.</summary>
    internal ColorContext? ColorProfile { get; set; }

    /// <summary>Gets or sets the metadata the encoder embeds with the frame, or null.</summary>
    internal BitmapMetadata? Metadata { get; set; }

    /// <summary>Gets a value indicating whether every pixel is fully opaque.</summary>
    internal bool IsOpaque
    {
        get
        {
            for (var i = BytesPerPixel - 1; i < Pixels.Length; i += BytesPerPixel)
            {
                if (Pixels[i] != byte.MaxValue)
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>Rejects more than one frame for single-image containers.</summary>
    /// <param name="frames">The frames.</param>
    /// <returns>The only frame.</returns>
    internal static EncoderFrame RequireSingle(IReadOnlyList<EncoderFrame> frames) =>
        frames.Count == 1 ? frames[0] : throw new NotSupportedException("The container supports only one frame.");

    /// <summary>Extracts a frame's pixels in a given format: the stored pixels when the frame already stores that format, otherwise a converted copy.</summary>
    /// <param name="frame">The source frame.</param>
    /// <param name="format">The pixel format.</param>
    /// <returns>The extracted pixels.</returns>
    internal static EncoderFrame FromNative(BitmapSource frame, PixelFormat format)
    {
        if (frame.GetStoredPixels(format) is { } stored)
        {
            return new(frame.PixelWidth, frame.PixelHeight, (frame.DpiX, frame.DpiY), []) { NativePixels = stored, NativeStride = TightStride(frame.PixelWidth, format), NativeFormat = format };
        }

        BitmapSource source = frame.Format == format ? frame : new FormatConvertedBitmap(frame, format, null, 0);
        var width = source.PixelWidth;
        var height = source.PixelHeight;
        var stride = TightStride(width, format);
        var pixels = new byte[checked(stride * height)];
        source.CopyPixels(pixels, stride, 0);
        return new(width, height, (source.DpiX, source.DpiY), []) { NativePixels = pixels, NativeStride = stride, NativeFormat = format };
    }

    /// <summary>Reads a frame as straight-alpha BGRA.</summary>
    /// <param name="frame">The source frame.</param>
    /// <returns>The extracted pixels.</returns>
    internal static EncoderFrame From(BitmapSource frame)
    {
        var native = ((RPF.Presentation.IBgraBitmapPixels)frame).HasBgra32Pixels && frame.Format == PixelFormats.Bgra32;
        BitmapSource source = native ? frame : new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
        var width = source.PixelWidth;
        var height = source.PixelHeight;
        var stride = checked(width * BytesPerPixel);
        var pixels = new byte[checked(stride * height)];
        source.CopyPixels(pixels, stride, 0);
        EncoderFrame result = new(width, height, (source.DpiX, source.DpiY), pixels);
        result.ReadIndices(frame);
        return result;
    }

    /// <summary>Returns the length of a tightly packed row.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="format">The pixel format.</param>
    /// <returns>The length in bytes.</returns>
    private static int TightStride(int width, PixelFormat format) => checked((int)((((long)width * format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte));

    /// <summary>Reads the palette indices of an indexed frame, so that an encoder that stores palettes can write them.</summary>
    /// <param name="frame">The source frame.</param>
    private void ReadIndices(BitmapSource frame)
    {
        var bits = frame.Format.Id switch
        {
            PixelFormatId.Indexed1 => 1,
            PixelFormatId.Indexed2 => Indexed2Bits,
            PixelFormatId.Indexed4 => Indexed4Bits,
            PixelFormatId.Indexed8 => BitsPerByte,
            _ => 0,
        };
        if (bits == 0 || frame.Palette is not { Colors.Count: > 0 } palette || palette.Colors.Count > (1 << bits))
        {
            return;
        }

        var stride = ((Width * bits) + BitsPerByte - 1) / BitsPerByte;
        var indices = new byte[checked(stride * Height)];
        try
        {
            frame.CopyPixels(indices, stride, 0);
        }
        catch (NotSupportedException)
        {
            return;
        }

        PaletteColors = [.. palette.Colors];
        Indices = indices;
        IndexBits = bits;
    }
}
