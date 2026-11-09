// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace RPF.Wpf.Skia;

/// <summary>Decodes the uncompressed RGB555 DIB representation of an icon.</summary>
internal static class IcoRgb555Decoder
{
    /// <summary>Size of a BITMAPINFOHEADER.</summary>
    private const int InfoHeaderSize = 40;

    /// <summary>Bit depth field offset.</summary>
    private const int DepthOffset = 14;

    /// <summary>Compression field offset.</summary>
    private const int CompressionOffset = 16;

    /// <summary>Palette count field offset.</summary>
    private const int ColorsUsedOffset = 32;

    /// <summary>Bits per RGB555 pixel.</summary>
    private const int BitsPerPixel = 16;

    /// <summary>Bytes per RGB555 pixel.</summary>
    private const int BytesPerPixel = 2;

    /// <summary>Bytes per output BGRA pixel.</summary>
    private const int BgraBytes = 4;

    /// <summary>The red component offset.</summary>
    private const int RedOffset = 2;

    /// <summary>The alpha component offset.</summary>
    private const int AlphaOffset = 3;

    /// <summary>Combined image and mask height multiplier.</summary>
    private const int HeightMultiplier = 2;

    /// <summary>Malformed image message.</summary>
    private const string InvalidImage = "The icon image data cannot be decoded.";

    /// <summary>Checks whether the DIB uses uncompressed 16-bit pixels.</summary>
    /// <param name="payload">The encoded DIB.</param>
    /// <returns>Whether this decoder supports the header.</returns>
    internal static bool IsRgb555(ReadOnlySpan<byte> payload) =>
        payload.Length >= InfoHeaderSize && BinaryPrimitives.ReadUInt32LittleEndian(payload) == InfoHeaderSize &&
        BinaryPrimitives.ReadUInt16LittleEndian(payload[DepthOffset..]) == BitsPerPixel &&
        BinaryPrimitives.ReadUInt32LittleEndian(payload[CompressionOffset..]) == 0;

    /// <summary>Decodes bottom-up RGB555 pixels and applies the bottom-up AND mask.</summary>
    /// <param name="payload">The DIB image payload.</param>
    /// <param name="width">The expected frame width.</param>
    /// <param name="height">The expected frame height.</param>
    /// <param name="thumbnail">Whether to return tightly packed Bgr565 instead of BGRA32.</param>
    /// <returns>The decoded, top-down pixel bytes.</returns>
    internal static byte[] Decode(ReadOnlySpan<byte> payload, int width, int height, bool thumbnail)
    {
        const int BitsPerByte = 8;
        const int BitsPerDword = 32;
        const int BytesPerDword = 4;
        const uint MaximumPaletteColors = 256;
        uint headerSize = BinaryPrimitives.ReadUInt32LittleEndian(payload);
        uint colorCount = BinaryPrimitives.ReadUInt32LittleEndian(payload[ColorsUsedOffset..]);
        if (headerSize > payload.Length || colorCount > MaximumPaletteColors)
        {
            throw new FormatException(InvalidImage);
        }

        ValidateDimensions(payload, width, height);
        int imageStride = checked(((width * BytesPerPixel) + BytesPerDword - 1) & ~(BytesPerDword - 1));
        int maskStride = checked(((width + BitsPerDword - 1) / BitsPerDword) * BytesPerDword);
        long imageOffset = headerSize + ((long)colorCount * BytesPerDword);
        long maskOffset = imageOffset + ((long)imageStride * height);
        if (maskOffset + ((long)maskStride * height) > payload.Length)
        {
            throw new FormatException(InvalidImage);
        }

        int outputBytes = thumbnail ? BytesPerPixel : BgraBytes;
        byte[] pixels = new byte[checked(width * height * outputBytes)];
        for (int y = 0; y < height; y++)
        {
            int sourceRow = height - y - 1;
            ReadOnlySpan<byte> image = payload.Slice((int)imageOffset + (sourceRow * imageStride), imageStride);
            ReadOnlySpan<byte> mask = payload.Slice((int)maskOffset + (sourceRow * maskStride), maskStride);
            for (int x = 0; x < width; x++)
            {
                if ((mask[x / BitsPerByte] & (0x80 >> (x % BitsPerByte))) != 0)
                {
                    continue;
                }

                ushort color = BinaryPrimitives.ReadUInt16LittleEndian(image[(x * BytesPerPixel)..]);
                int offset = ((y * width) + x) * outputBytes;
                if (thumbnail)
                {
                    ushort bgr565 = (ushort)(((color & 0x7fe0) << 1) | ((color & 0x0200) >> 4) | (color & 0x001f));
                    BinaryPrimitives.WriteUInt16LittleEndian(pixels.AsSpan(offset), bgr565);
                }
                else
                {
                    pixels[offset] = Expand5(color & 0x1f);
                    pixels[offset + 1] = Expand5((color >> 5) & 0x1f);
                    pixels[offset + RedOffset] = Expand5((color >> 10) & 0x1f);
                    pixels[offset + AlphaOffset] = byte.MaxValue;
                }
            }
        }

        return pixels;
    }

    /// <summary>Expands a five-bit color channel to eight bits.</summary>
    /// <param name="value">The five-bit value.</param>
    /// <returns>The expanded value.</returns>
    private static byte Expand5(int value) => (byte)((value << 3) | (value >> 2));

    /// <summary>Checks dimensions and planes against the decoded directory entry.</summary>
    /// <param name="payload">The encoded DIB.</param>
    /// <param name="width">The expected width.</param>
    /// <param name="height">The expected height.</param>
    private static void ValidateDimensions(ReadOnlySpan<byte> payload, int width, int height)
    {
        const int WidthOffset = 4;
        const int HeightOffset = 8;
        const int PlanesOffset = 12;
        if (width > 0 && height > 0 && BinaryPrimitives.ReadInt32LittleEndian(payload[WidthOffset..]) == width &&
            BinaryPrimitives.ReadInt32LittleEndian(payload[HeightOffset..]) == (long)height * HeightMultiplier &&
            BinaryPrimitives.ReadUInt16LittleEndian(payload[PlanesOffset..]) == 1)
        {
            return;
        }

        throw new FormatException(InvalidImage);
    }
}
