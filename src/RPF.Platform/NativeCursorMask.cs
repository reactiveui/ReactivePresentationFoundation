// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/Popup.cs (GetMouseCursorSize).
namespace RPF.Platform;

/// <summary>Measures the part of a cursor image that is drawn, from the monochrome mask of the cursor, which is how the shell finds the size of a cursor whose metrics are not reliable.</summary>
internal static class NativeCursorMask
{
    /// <summary>The value of a byte of the AND mask that leaves eight pixels of the screen untouched.</summary>
    private const byte TransparentByte = 0xFF;

    /// <summary>The number of pixels in a byte of a monochrome bitmap.</summary>
    private const int PixelsPerByte = 8;

    /// <summary>The number of masks that are stacked in the bitmap of a cursor without colour bitmap: the AND mask and the XOR mask.</summary>
    private const int MaskCount = 2;

    /// <summary>Finds the size and the hot spot of the drawn part of a cursor.</summary>
    /// <param name="mask">The bits of the mask bitmap: the AND mask, followed by the XOR mask when the cursor has no colour bitmap.</param>
    /// <param name="info">The size of the mask bitmap, the hot spot, and whether the cursor has a colour bitmap.</param>
    /// <returns>The drawn part; the whole bitmap when the mask draws nothing (an I-beam or a cross hair, which only invert the screen) or is too short.</returns>
    internal static NativeCursorExtent Measure(ReadOnlySpan<byte> mask, in NativeCursorMaskInfo info)
    {
        var whole = new NativeCursorExtent(info.BitmapWidth, info.BitmapHeight, info.HotSpotX, info.HotSpotY);
        var byteWidth = info.BitmapWidth / PixelsPerByte;
        var length = info.BitmapWidth * info.BitmapHeight / PixelsPerByte;
        var hasXorMask = !info.HasColorBitmap;
        if (hasXorMask)
        {
            length /= MaskCount;
        }

        if (byteWidth == 0 || length <= 0 || mask.Length < (hasXorMask ? length * MaskCount : length))
        {
            return whole;
        }

        var last = FindLast(mask, length, hasXorMask);
        if (last < 0)
        {
            return whole;
        }

        var first = FindFirst(mask, length, hasXorMask);

        // The width follows from the columns of the first and the last byte that holds a pixel, as the shell counts it.
        var right = last % byteWidth * PixelsPerByte;
        var bottom = last / byteWidth;
        var left = first % byteWidth * PixelsPerByte;
        var top = first / byteWidth;
        return new(right - left + 1, bottom - top + 1, info.HotSpotX - left, info.HotSpotY - top);
    }

    /// <summary>Tells whether a byte of the mask draws something.</summary>
    /// <param name="mask">The bits of the mask.</param>
    /// <param name="index">The index of the byte.</param>
    /// <param name="length">The number of bytes of the AND mask.</param>
    /// <param name="hasXorMask">Whether the XOR mask follows the AND mask.</param>
    /// <returns>Whether the byte of the AND mask is not transparent, or the byte of the XOR mask is not empty.</returns>
    private static bool IsDrawn(ReadOnlySpan<byte> mask, int index, int length, bool hasXorMask) =>
        mask[index] != TransparentByte || (hasXorMask && mask[index + length] != 0);

    /// <summary>Finds the last byte of the mask that draws something.</summary>
    /// <param name="mask">The bits of the mask.</param>
    /// <param name="length">The number of bytes of the AND mask.</param>
    /// <param name="hasXorMask">Whether the XOR mask follows the AND mask.</param>
    /// <returns>The index; negative when the mask draws nothing.</returns>
    private static int FindLast(ReadOnlySpan<byte> mask, int length, bool hasXorMask)
    {
        for (var index = length - 1; index >= 0; index--)
        {
            if (IsDrawn(mask, index, length, hasXorMask))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Finds the first byte of the mask that draws something.</summary>
    /// <param name="mask">The bits of the mask.</param>
    /// <param name="length">The number of bytes of the AND mask.</param>
    /// <param name="hasXorMask">Whether the XOR mask follows the AND mask.</param>
    /// <returns>The index; the length when the mask draws nothing.</returns>
    private static int FindFirst(ReadOnlySpan<byte> mask, int length, bool hasXorMask)
    {
        var index = 0;
        while (index < length && !IsDrawn(mask, index, length, hasXorMask))
        {
            index++;
        }

        return index;
    }
}
