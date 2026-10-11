// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia;

/// <summary>Creates WPF's default premultiplied source for supported sixteen-bit PNGs.</summary>
internal static class WideAlphaPng
{
    /// <summary>Checks whether the PNG decodes to WPF's premultiplied BGRA source.</summary>
    /// <param name="data">The encoded PNG.</param>
    /// <returns>Whether the PNG is supported.</returns>
    internal static bool IsSupported(ReadOnlySpan<byte> data)
    {
        const int HeaderLength = 26;
        const int DepthOffset = 24;
        const int ColorTypeOffset = 25;
        const byte SixteenBits = 16;
        const byte GrayAlpha = 4;
        const byte Rgba = 6;
        const byte Rgb = 2;
        ReadOnlySpan<byte> signature = [137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 13, 73, 72, 68, 82];
        if (data.Length < HeaderLength || !data.StartsWith(signature) || data[DepthOffset] != SixteenBits)
        {
            return false;
        }

        byte colorType = data[ColorTypeOffset];
        return colorType is GrayAlpha or Rgba || ((colorType is 0 or Rgb) && HasTransparency(data, colorType == 0));
    }

    /// <summary>Creates a source snapshot retaining original bytes and native premultiplied pixels.</summary>
    /// <param name="bitmap">The decoded bitmap dimensions and resolution.</param>
    /// <param name="encoded">The original encoded bytes.</param>
    /// <param name="pixels">Straight-alpha BGRA pixels owned by the caller.</param>
    /// <returns>The combined source snapshot.</returns>
    internal static BitmapSource Create(BitmapSource bitmap, ReadOnlySpan<byte> encoded, byte[] pixels)
    {
        const int Channels = 4;
        const int AlphaOffset = 3;
        const int Half = 127;
        for (int offset = 0; offset < pixels.Length; offset += Channels)
        {
            int alpha = pixels[offset + AlphaOffset];
            for (int channel = 0; channel < AlphaOffset; channel++)
            {
                pixels[offset + channel] = (byte)(((pixels[offset + channel] * alpha) + Half) / byte.MaxValue);
            }
        }

        int stride = checked(bitmap.PixelWidth * Channels);
        var decoded = BitmapSource.Create(bitmap.PixelWidth, bitmap.PixelHeight, bitmap.DpiX, bitmap.DpiY, PixelFormats.Pbgra32, null, pixels, stride);
        return RPF.Presentation.BitmapSourceHost.CreateEncodedSnapshot(encoded, decoded);
    }

    /// <summary>Finds a valid transparency key before image data.</summary>
    /// <param name="data">The encoded PNG.</param>
    /// <param name="gray">Whether the source is grayscale.</param>
    /// <returns>Whether a key is present.</returns>
    private static bool HasTransparency(ReadOnlySpan<byte> data, bool gray)
    {
        const int FirstChunk = 8;
        const int Overhead = 12;
        const int TypeOffset = 4;
        const int GraySize = 2;
        const int RgbSize = 6;
        for (int offset = FirstChunk; offset <= data.Length - Overhead;)
        {
            uint length = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset, sizeof(uint)));
            if (length > (uint)(data.Length - offset - Overhead))
            {
                return false;
            }

            ReadOnlySpan<byte> type = data.Slice(offset + TypeOffset, sizeof(uint));
            if (type.SequenceEqual("tRNS"u8))
            {
                return length == (gray ? GraySize : RgbSize);
            }

            if (type.SequenceEqual("IDAT"u8))
            {
                return false;
            }

            offset += (int)length + Overhead;
        }

        return false;
    }
}
