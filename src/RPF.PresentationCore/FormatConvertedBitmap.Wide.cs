// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Creates wide RGB bitmap snapshots.</summary>
public sealed partial class FormatConvertedBitmap
{
    /// <summary>Converts a source into sixteen-bit RGB or RGBA channels.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <param name="format">The destination pixel format.</param>
    /// <param name="width">The image width.</param>
    /// <param name="height">The image height.</param>
    /// <returns>Little-endian native pixel bytes.</returns>
    private static byte[] GetWideDestinationPixels(BitmapSource source, PixelFormat format, int width, int height)
    {
        var available = (RPF.Presentation.IBgraBitmapPixels)source;
        if (available.HasBgra32Pixels && source.Format == PixelFormats.Gray16)
        {
            return ConvertGray16Channels(source, format, width, height);
        }

        if (available.HasBgra32Pixels && RawBitmapConversion.IsWideRgb(source.Format))
        {
            return ConvertWideChannels(source, format, width, height);
        }

        byte[] pixels = GetFormatConversionPixels(source, width, height);
        return ExpandBgraChannels(pixels, format == PixelFormats.Rgba64);
    }

    /// <summary>Expands native Gray16 samples using the WPF-reference wide mapping.</summary>
    /// <param name="source">The native Gray16 source.</param>
    /// <param name="format">The destination format.</param>
    /// <param name="width">The image width.</param>
    /// <param name="height">The image height.</param>
    /// <returns>The converted native pixels.</returns>
    private static byte[] ConvertGray16Channels(BitmapSource source, PixelFormat format, int width, int height)
    {
        const int RgbBytes = 6;
        const int RgbaBytes = 8;
        const int BitsPerByte = 8;
        int outputSize = format == PixelFormats.Rgba64 ? RgbaBytes : RgbBytes;
        int stride = checked(width * sizeof(ushort));
        byte[] input = new byte[checked(stride * height)];
        byte[] output = new byte[checked(width * height * outputSize)];
        source.CopyPixels(input, stride, 0);
        for (int src = 0, dest = 0; src < input.Length; src += sizeof(ushort), dest += outputSize)
        {
            int sample = input[src] | (input[src + 1] << BitsPerByte);
            int value = Gray16WideProjection.Convert(sample);
            for (int channel = 0; channel < RgbBytes; channel += sizeof(ushort))
            {
                output[dest + channel] = (byte)value;
                output[dest + channel + 1] = (byte)(value >> BitsPerByte);
            }

            if (outputSize == RgbaBytes)
            {
                output[dest + RgbBytes] = byte.MaxValue;
                output[dest + RgbBytes + 1] = byte.MaxValue;
            }
        }

        return output;
    }

    /// <summary>Copies native wide RGB channels, adding or removing alpha.</summary>
    /// <param name="source">The native wide source.</param>
    /// <param name="format">The destination format.</param>
    /// <param name="width">The image width.</param>
    /// <param name="height">The image height.</param>
    /// <returns>The converted native pixels.</returns>
    private static byte[] ConvertWideChannels(BitmapSource source, PixelFormat format, int width, int height)
    {
        const int RgbBytes = 6;
        const int RgbaBytes = 8;
        int inputSize = source.Format == PixelFormats.Rgba64 ? RgbaBytes : RgbBytes;
        int outputSize = format == PixelFormats.Rgba64 ? RgbaBytes : RgbBytes;
        int stride = checked(width * inputSize);
        byte[] input = new byte[checked(stride * height)];
        byte[] output = new byte[checked(width * height * outputSize)];
        source.CopyPixels(input, stride, 0);
        for (int src = 0, dest = 0; src < input.Length; src += inputSize, dest += outputSize)
        {
            input.AsSpan(src, RgbBytes).CopyTo(output.AsSpan(dest));
            if (outputSize == RgbaBytes)
            {
                output[dest + RgbBytes] = byte.MaxValue;
                output[dest + RgbBytes + 1] = byte.MaxValue;
            }
        }

        return output;
    }

    /// <summary>Expands straight BGRA bytes into little-endian wide RGB channels.</summary>
    /// <param name="pixels">The source BGRA pixels.</param>
    /// <param name="alpha">Whether the destination includes alpha.</param>
    /// <returns>The converted native pixels.</returns>
    private static byte[] ExpandBgraChannels(byte[] pixels, bool alpha)
    {
        const int InputSize = 4;
        const int RgbBytes = 6;
        const int RgbaBytes = 8;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        int outputSize = alpha ? RgbaBytes : RgbBytes;
        var output = new byte[checked((pixels.Length / InputSize) * outputSize)];
        for (int src = 0, dest = 0; src < pixels.Length; src += InputSize, dest += outputSize)
        {
            for (int channel = 0; channel < AlphaOffset; channel++)
            {
                byte value = pixels[src + RedOffset - channel];
                output[dest + (channel * sizeof(ushort))] = value;
                output[dest + (channel * sizeof(ushort)) + 1] = value;
            }

            if (alpha)
            {
                output[dest + RgbBytes] = pixels[src + AlphaOffset];
                output[dest + RgbBytes + 1] = pixels[src + AlphaOffset];
            }
        }

        return output;
    }
}
