// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia;

/// <summary>Builds indexed TIFF palettes in WIC color order.</summary>
internal static partial class TiffFrameDecoder
{
    /// <summary>Sorts the palette and reuses its byte storage for the source-to-output index map.</summary>
    /// <param name="colors">The opaque BGRA entries in file order.</param>
    /// <returns>The palette in WIC order.</returns>
    private static BitmapPalette OrderPalette(byte[] colors)
    {
        // Each octree level compares blue, green and red, from the most significant bits down.
        // Keep the original index in the low byte to make equal colors deterministic.
        int count = colors.Length / BytesPerPixel;
        Span<uint> storage = stackalloc uint[1 << ByteBits];
        var keys = storage[..count];
        for (int index = 0; index < count; index++)
        {
            int offset = index * BytesPerPixel;
            uint key = 0;
            for (int bit = ByteBits - 1; bit >= 0; bit--)
            {
                key = (key << 1) | ((uint)(colors[offset] >> bit) & 1);
                key = (key << 1) | ((uint)(colors[offset + 1] >> bit) & 1);
                key = (key << 1) | ((uint)(colors[offset + RedOffset] >> bit) & 1);
            }

            keys[index] = (key << ByteBits) | (uint)index;
        }

        keys.Sort();
        var entries = new Color[count];
        for (int index = 0; index < count; index++)
        {
            int offset = (byte)keys[index] * BytesPerPixel;
            entries[index] = Color.FromRgb(colors[offset + RedOffset], colors[offset + 1], colors[offset]);
        }

        for (int index = 0; index < count; index++)
        {
            colors[(byte)keys[index]] = (byte)index;
        }

        return new(entries);
    }
}
