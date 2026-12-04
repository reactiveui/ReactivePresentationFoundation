// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace RPF.Presentation.Native;

/// <summary>Writes the bytes of a static cursor file (.cur) that holds one 32 bit image.</summary>
internal static class CursorFileEncoder
{
    /// <summary>The bytes in one 32 bit pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The factor between the height of the image and the height in the header, which counts the mask.</summary>
    private const int MaskHeightFactor = 2;

    /// <summary>The offset of the directory type in the file.</summary>
    private const int DirectoryTypeOffset = 2;

    /// <summary>The offset of the image count in the file.</summary>
    private const int ImageCountOffset = 4;

    /// <summary>The offset of the horizontal hot spot in a directory entry.</summary>
    private const int EntryHotspotXOffset = 4;

    /// <summary>The offset of the vertical hot spot in a directory entry.</summary>
    private const int EntryHotspotYOffset = 6;

    /// <summary>The offset of the image size in a directory entry.</summary>
    private const int EntrySizeOffset = 8;

    /// <summary>The offset of the image position in a directory entry.</summary>
    private const int EntryPositionOffset = 12;

    /// <summary>The size of the directory that starts a cursor file.</summary>
    private const int DirectorySize = 6;

    /// <summary>The size of one directory entry.</summary>
    private const int EntrySize = 16;

    /// <summary>The size of the bitmap header that starts the image.</summary>
    private const int HeaderSize = 40;

    /// <summary>The directory type of a cursor file.</summary>
    private const ushort DirectoryType = 2;

    /// <summary>The bits in one image pixel.</summary>
    private const ushort ImageBits = 32;

    /// <summary>The offset of the alpha byte in a pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The largest side that a directory entry stores in its single byte.</summary>
    private const int EntrySideLimit = 255;

    /// <summary>The bits in a byte of the mask.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The bytes to which each row of the mask is padded.</summary>
    private const int MaskRowAlignment = 4;

    /// <summary>The offset of the image width in the bitmap header.</summary>
    private const int WidthOffset = 4;

    /// <summary>The offset of the image height in the bitmap header.</summary>
    private const int HeightOffset = 8;

    /// <summary>The offset of the plane count in the bitmap header.</summary>
    private const int PlanesOffset = 12;

    /// <summary>The offset of the bit count in the bitmap header.</summary>
    private const int BitCountOffset = 14;

    /// <summary>The offset of the image size in the bitmap header.</summary>
    private const int ImageSizeOffset = 20;

    /// <summary>Writes a cursor file.</summary>
    /// <param name="width">The width of the image in pixels.</param>
    /// <param name="height">The height of the image in pixels.</param>
    /// <param name="bgra">The pixels with straight alpha, top row first, four bytes each in the order blue, green, red, alpha.</param>
    /// <param name="hotspotX">The horizontal hot spot in pixels.</param>
    /// <param name="hotspotY">The vertical hot spot in pixels.</param>
    /// <returns>The bytes of the cursor file.</returns>
    internal static byte[] Encode(int width, int height, ReadOnlySpan<byte> bgra, int hotspotX, int hotspotY)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        var rowBytes = checked(width * BytesPerPixel);
        if (bgra.Length != checked(rowBytes * height))
        {
            throw new ArgumentException("The pixels must hold four bytes for each pixel of the image.", nameof(bgra));
        }

        var maskRowBytes = ((width + (MaskRowAlignment * BitsPerByte) - 1) / (MaskRowAlignment * BitsPerByte)) * MaskRowAlignment;
        var imageSize = checked((rowBytes * height) + (maskRowBytes * height));
        var file = new byte[checked(DirectorySize + EntrySize + HeaderSize + imageSize)];
        WriteDirectory(file, width, height, (hotspotX, hotspotY), HeaderSize + imageSize);
        var header = file.AsSpan(DirectorySize + EntrySize, HeaderSize);
        BinaryPrimitives.WriteInt32LittleEndian(header, HeaderSize);
        BinaryPrimitives.WriteInt32LittleEndian(header[WidthOffset..], width);
        BinaryPrimitives.WriteInt32LittleEndian(header[HeightOffset..], checked(height * MaskHeightFactor));
        BinaryPrimitives.WriteUInt16LittleEndian(header[PlanesOffset..], 1);
        BinaryPrimitives.WriteUInt16LittleEndian(header[BitCountOffset..], ImageBits);
        BinaryPrimitives.WriteInt32LittleEndian(header[ImageSizeOffset..], imageSize);
        var colors = file.AsSpan(DirectorySize + EntrySize + HeaderSize, rowBytes * height);
        var mask = file.AsSpan(DirectorySize + EntrySize + HeaderSize + (rowBytes * height));
        for (var row = 0; row < height; row++)
        {
            var source = bgra.Slice(row * rowBytes, rowBytes);
            var bottomUp = height - 1 - row;
            source.CopyTo(colors.Slice(bottomUp * rowBytes, rowBytes));
            var maskRow = mask.Slice(bottomUp * maskRowBytes, maskRowBytes);
            for (var column = 0; column < width; column++)
            {
                if (source[(column * BytesPerPixel) + AlphaOffset] == 0)
                {
                    maskRow[column / BitsPerByte] |= (byte)(0x80 >> (column % BitsPerByte));
                }
            }
        }

        return file;
    }

    /// <summary>Writes the directory and its single entry.</summary>
    /// <param name="file">The file bytes.</param>
    /// <param name="width">The width of the image.</param>
    /// <param name="height">The height of the image.</param>
    /// <param name="hotspot">The hot spot of the cursor.</param>
    /// <param name="resourceSize">The size of the image data in bytes.</param>
    private static void WriteDirectory(byte[] file, int width, int height, (int X, int Y) hotspot, int resourceSize)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(DirectoryTypeOffset), DirectoryType);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(ImageCountOffset), 1);
        var entry = file.AsSpan(DirectorySize, EntrySize);
        entry[0] = width > EntrySideLimit ? (byte)0 : (byte)width;
        entry[1] = height > EntrySideLimit ? (byte)0 : (byte)height;
        BinaryPrimitives.WriteUInt16LittleEndian(entry[EntryHotspotXOffset..], (ushort)Math.Clamp(hotspot.X, 0, ushort.MaxValue));
        BinaryPrimitives.WriteUInt16LittleEndian(entry[EntryHotspotYOffset..], (ushort)Math.Clamp(hotspot.Y, 0, ushort.MaxValue));
        BinaryPrimitives.WriteInt32LittleEndian(entry[EntrySizeOffset..], resourceSize);
        BinaryPrimitives.WriteInt32LittleEndian(entry[EntryPositionOffset..], DirectorySize + EntrySize);
    }
}
