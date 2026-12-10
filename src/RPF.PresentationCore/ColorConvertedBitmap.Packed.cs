// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

#nullable disable annotations

/// <summary>Converts to the packed RGB destinations that IWICColorTransform documents.</summary>
public sealed partial class ColorConvertedBitmap
{
    /// <summary>The bytes of one 16-bit sample.</summary>
    private const int WordBytes = sizeof(ushort);

    /// <summary>The largest 16-bit sample.</summary>
    private const float WordMaximum = 65_535F;

    /// <summary>Identifies the packed RGB destinations: Bgr555, Bgr565 and Bgr101010.</summary>
    /// <param name="format">The destination pixel format.</param>
    /// <returns>Whether the format is a packed RGB format.</returns>
    private static bool IsPackedColor(PixelFormat format) => format.Id is PixelFormatId.Bgr555 or PixelFormatId.Bgr565 or PixelFormatId.Bgr101010;

    /// <summary>Converts through the 16-bit RGB intermediate and packs each pixel to the destination.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <param name="sourceContext">The source profile.</param>
    /// <param name="destinationContext">The destination profile.</param>
    /// <param name="format">The packed destination format.</param>
    /// <returns>The packed rows with no padding.</returns>
    private static byte[] ConvertPacked(BitmapSource source, ColorContext sourceContext, ColorContext destinationContext, PixelFormat format)
    {
        int width = source.PixelWidth;
        int height = source.PixelHeight;
        _ = IccPixelLayout.TryGet(PixelFormats.Rgb48, out IccPixelLayout wide);
        byte[] words = ConvertPixels(source, sourceContext, destinationContext, PixelFormats.Rgb48, wide);
        int rowBytes = PixelRowCodec.RowBytes(width, format);
        byte[] result = new byte[checked(rowBytes * height)];
        float[] lanes = new float[checked(width * PixelRowCodec.Lanes)];
        for (int y = 0; y < height; y++)
        {
            FillLanes(words.AsSpan(y * width * wide.BytesPerPixel, width * wide.BytesPerPixel), lanes);
            PixelRowCodec.Write(format, lanes, result.AsSpan(y * rowBytes, rowBytes));
        }

        return result;
    }

    /// <summary>Expands one row of 16-bit RGB samples to opaque red, green, blue, alpha lanes.</summary>
    /// <param name="row">The row of red, green, blue words.</param>
    /// <param name="lanes">Receives four lanes per pixel.</param>
    private static void FillLanes(ReadOnlySpan<byte> row, Span<float> lanes)
    {
        const int Channels = 3;
        for (int x = 0; x < lanes.Length / PixelRowCodec.Lanes; x++)
        {
            for (int channel = 0; channel < Channels; channel++)
            {
                lanes[(x * PixelRowCodec.Lanes) + channel] = BinaryPrimitives.ReadUInt16LittleEndian(row[(((x * Channels) + channel) * WordBytes)..]) / WordMaximum;
            }

            lanes[(x * PixelRowCodec.Lanes) + Channels] = 1F;
        }
    }
}

#nullable restore annotations
