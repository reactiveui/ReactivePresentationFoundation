// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace RPF.Platform;

/// <summary>The image that follows the pointer during a drag, an RPF addition: data under <see cref="FormatName"/> in the dragged data object is the image and is not offered to targets.</summary>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
/// <param name="OffsetX">The horizontal distance from the left of the image to the pointer.</param>
/// <param name="OffsetY">The vertical distance from the top of the image to the pointer.</param>
/// <param name="Pixels">The pixels, top-down, four bytes each: blue, green, red and alpha, with the colour channels premultiplied by alpha.</param>
internal readonly record struct DragImageRecord(int Width, int Height, int OffsetX, int OffsetY, byte[] Pixels)
{
    /// <summary>The name of the data format that carries the image.</summary>
    internal const string FormatName = "RPF.DragImage";

    /// <summary>The bytes in one pixel.</summary>
    internal const int BytesPerPixel = 4;

    /// <summary>The bytes before the pixels: width, height and the two offsets.</summary>
    internal const int HeaderSize = 4 * sizeof(int);

    /// <summary>The offset of the height in the encoded form.</summary>
    private const int HeightOffset = sizeof(int);

    /// <summary>The offset of the horizontal offset in the encoded form.</summary>
    private const int OffsetXOffset = 2 * sizeof(int);

    /// <summary>The offset of the vertical offset in the encoded form.</summary>
    private const int OffsetYOffset = 3 * sizeof(int);

    /// <summary>The largest side of an image, which keeps the pixel count inside an <see cref="int"/>.</summary>
    private const int MaximumSide = 16_384;

    /// <summary>Removes the image from dragged records.</summary>
    /// <param name="records">The records; the entry that carries the image is removed.</param>
    /// <returns>The image, or null when there is none or it is invalid.</returns>
    internal static DragImageRecord? Extract(List<(string Name, byte[] Data)> records)
    {
        ArgumentNullException.ThrowIfNull(records);
        DragImageRecord? image = null;
        for (var index = records.Count - 1; index >= 0; index--)
        {
            if (records[index].Name != FormatName)
            {
                continue;
            }

            image = Decode(records[index].Data);
            records.RemoveAt(index);
        }

        return image;
    }

    /// <summary>Reads the encoded form.</summary>
    /// <param name="data">The width, height and offsets as little-endian 32-bit integers, then the pixels.</param>
    /// <returns>The image, or null when the sizes are not positive or the pixels are not the size they state.</returns>
    internal static DragImageRecord? Decode(ReadOnlySpan<byte> data)
    {
        if (data.Length < HeaderSize)
        {
            return null;
        }

        var width = BinaryPrimitives.ReadInt32LittleEndian(data);
        var height = BinaryPrimitives.ReadInt32LittleEndian(data[HeightOffset..]);
        var valid = width > 0 && height > 0 && width <= MaximumSide && height <= MaximumSide && data.Length - HeaderSize == width * height * BytesPerPixel;
        return !valid ? null : new(
            width,
            height,
            BinaryPrimitives.ReadInt32LittleEndian(data[OffsetXOffset..]),
            BinaryPrimitives.ReadInt32LittleEndian(data[OffsetYOffset..]),
            data[HeaderSize..].ToArray());
    }

    /// <summary>Gets the encoded form.</summary>
    /// <returns>The width, height and offsets as little-endian 32-bit integers, then the pixels.</returns>
    internal byte[] Encode()
    {
        var result = new byte[HeaderSize + Pixels.Length];
        BinaryPrimitives.WriteInt32LittleEndian(result, Width);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(HeightOffset), Height);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(OffsetXOffset), OffsetX);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(OffsetYOffset), OffsetY);
        Pixels.CopyTo(result, HeaderSize);
        return result;
    }
}
