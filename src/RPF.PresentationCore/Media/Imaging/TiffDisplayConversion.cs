// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Converts wide TIFF samples into the cached WIC display representation.</summary>
internal static class TiffDisplayConversion
{
    /// <summary>Converts the supported wide layouts, preserving all other snapshots.</summary>
    /// <param name="source">The decoded snapshot.</param>
    /// <returns>The frozen display snapshot.</returns>
    internal static BitmapSource Convert(BitmapSource source)
    {
        if (source.Format == PixelFormats.Gray32Float)
        {
            return JpegXrDisplayConversion.Convert(source);
        }

        if (source.Format != PixelFormats.Prgba64)
        {
            return source;
        }

        byte[]? pixels = source.GetStoredPixels(source.Format);
        if (pixels is null)
        {
            return source;
        }

        const int PixelBytes = 4;
        const int SourceBytes = 8;
        const int Alpha = 3;
        const int Red = 2;
        var result = new byte[checked(source.PixelWidth * source.PixelHeight * PixelBytes)];
        for (int input = 0, output = 0; output < result.Length; input += SourceBytes, output += PixelBytes)
        {
            int alpha = BinaryPrimitives.ReadUInt16LittleEndian(pixels.AsSpan(input + (Alpha * sizeof(ushort))));
            result[output] = ConvertChannel(BinaryPrimitives.ReadUInt16LittleEndian(pixels.AsSpan(input + (Red * sizeof(ushort)))), alpha);
            result[output + 1] = ConvertChannel(BinaryPrimitives.ReadUInt16LittleEndian(pixels.AsSpan(input + sizeof(ushort))), alpha);
            result[output + Red] = ConvertChannel(BinaryPrimitives.ReadUInt16LittleEndian(pixels.AsSpan(input)), alpha);
            result[output + Alpha] = (byte)(alpha >> 8);
        }

        var converted = BitmapSource.CreateFromOwnedPixels(result, source.PixelWidth, source.PixelHeight, (source.DpiX, source.DpiY), PixelFormats.Pbgra32);
        converted.Freeze();
        return converted;
    }

    /// <summary>Unpremultiplies at sixteen-bit precision before WIC's eight-bit premultiplication.</summary>
    /// <param name="channel">The associated color sample.</param>
    /// <param name="alpha">The alpha sample.</param>
    /// <returns>The associated display byte.</returns>
    private static byte ConvertChannel(int channel, int alpha)
    {
        const int HalfByteRange = 127;
        const int Scale = 65_536;
        int straight = alpha == 0 ? 0 : (int)Math.Min(ushort.MaxValue, ((long)channel * Scale) / alpha) >> 8;
        return (byte)(((straight * (alpha >> 8)) + HalfByteRange) / byte.MaxValue);
    }
}
