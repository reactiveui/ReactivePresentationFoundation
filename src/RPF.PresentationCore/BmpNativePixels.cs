// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media.Imaging;

/// <summary>Reads native pixels from the supported uncompressed BMP representation.</summary>
internal static class BmpNativePixels
{
    /// <summary>Reads top-down BGR rows from a 24-bit BITMAPINFOHEADER BMP.</summary>
    /// <param name="data">The encoded bitmap.</param>
    /// <param name="width">The decoded width.</param>
    /// <param name="height">The decoded height.</param>
    /// <param name="pixels">Tightly packed native rows on success.</param>
    /// <returns>Whether the BMP representation is supported and complete.</returns>
    internal static bool TryRead(ReadOnlySpan<byte> data, int width, int height, out byte[] pixels)
    {
        const int HeaderSize = 54;
        const int PixelOffsetField = 10;
        const int HeightField = 22;
        const int BytesPerPixel = 3;
        const int Alignment = 4;
        pixels = [];
        if (!HasSupportedDimensions(width, height) || !HasSupportedHeader(data, width))
        {
            return false;
        }

        int storedHeight = BinaryPrimitives.ReadInt32LittleEndian(data[HeightField..]);
        if (storedHeight != height && storedHeight != -height)
        {
            return false;
        }

        uint offset = BinaryPrimitives.ReadUInt32LittleEndian(data[PixelOffsetField..]);
        long rowBytes = (long)width * BytesPerPixel;
        long stride = (rowBytes + Alignment - 1) & ~(Alignment - 1L);
        long length = rowBytes * height;
        if (offset < HeaderSize || length > int.MaxValue || offset + (stride * height) > data.Length)
        {
            return false;
        }

        pixels = new byte[(int)length];
        for (int y = 0; y < height; y++)
        {
            int sourceRow = storedHeight < 0 ? y : height - y - 1;
            int source = (int)(offset + (stride * sourceRow));
            int destination = (int)(rowBytes * y);
            data.Slice(source, (int)rowBytes).CopyTo(pixels.AsSpan(destination));
        }

        return true;
    }

    /// <summary>Checks the same dimension bounds as the portable Skia decoder.</summary>
    /// <param name="width">The decoded width.</param>
    /// <param name="height">The decoded height.</param>
    /// <returns>Whether the dimensions are supported.</returns>
    private static bool HasSupportedDimensions(int width, int height)
    {
        const int MaximumDimension = 32_768;
        const long MaximumPixels = 67_108_864;
        return width > 0 && height > 0 && width <= MaximumDimension && height <= MaximumDimension && (long)width * height <= MaximumPixels;
    }

    /// <summary>Checks a 24-bit uncompressed BITMAPINFOHEADER.</summary>
    /// <param name="data">The encoded bitmap.</param>
    /// <param name="width">The expected width.</param>
    /// <returns>Whether the header can be read without color-profile interpretation.</returns>
    private static bool HasSupportedHeader(ReadOnlySpan<byte> data, int width)
    {
        const int HeaderSize = 54;
        const int DibSize = 40;
        const int DibSizeField = 14;
        const int WidthField = 18;
        const int PlanesField = 26;
        const int BitsField = 28;
        const int CompressionField = 30;
        const int ColorsUsedField = 46;
        const int BitsPerPixel = 24;
        return data.Length >= HeaderSize && data[0] == (byte)'B' && data[1] == (byte)'M' &&
            BinaryPrimitives.ReadUInt32LittleEndian(data[DibSizeField..]) == DibSize &&
            BinaryPrimitives.ReadInt32LittleEndian(data[WidthField..]) == width &&
            BinaryPrimitives.ReadUInt16LittleEndian(data[PlanesField..]) == 1 &&
            BinaryPrimitives.ReadUInt16LittleEndian(data[BitsField..]) == BitsPerPixel &&
            BinaryPrimitives.ReadUInt32LittleEndian(data[CompressionField..]) == 0 &&
            BinaryPrimitives.ReadUInt32LittleEndian(data[ColorsUsedField..]) == 0;
    }
}
