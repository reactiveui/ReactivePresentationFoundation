// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Media;

namespace RPF.Presentation.Native;

/// <summary>Reads native bitmaps, icons and cursors through <see cref="IInteropNative"/> into managed pixels.</summary>
internal static class InteropImageReader
{
    /// <summary>The factor between the height of a monochrome icon and the image: the bitmap holds the mask above the image.</summary>
    private const int MaskHeightFactor = 2;

    /// <summary>Reads a native bitmap.</summary>
    /// <param name="native">The native services.</param>
    /// <param name="bitmap">The bitmap handle.</param>
    /// <param name="palette">The palette handle, or zero.</param>
    /// <param name="width">Receives the width in pixels.</param>
    /// <param name="height">Receives the height in pixels.</param>
    /// <param name="format">Receives the pixel format of <paramref name="pixels"/>.</param>
    /// <param name="pixels">Receives the tightly packed 32 bit pixels.</param>
    /// <returns>Whether the handle is a bitmap that could be read.</returns>
    internal static bool TryReadBitmap(IInteropNative native, IntPtr bitmap, IntPtr palette, out int width, out int height, out PixelFormat format, out byte[] pixels)
    {
        width = 0;
        height = 0;
        format = PixelFormats.Bgr32;
        pixels = [];
        if (!native.TryGetBitmapInfo(bitmap, out var info) || info.Width <= 0 || info.Height <= 0)
        {
            return false;
        }

        var buffer = new byte[checked(info.Width * info.Height * NativeBitmapComposer.BytesPerPixel)];
        if (!native.TryReadBitmap(bitmap, palette, info, buffer))
        {
            return false;
        }

        width = info.Width;
        height = info.Height;
        format = NativeBitmapComposer.PrepareBitmap(buffer, info.BitsPerPixel);
        pixels = buffer;
        return true;
    }

    /// <summary>Reads a native icon or cursor.</summary>
    /// <param name="native">The native services.</param>
    /// <param name="icon">The icon or cursor handle.</param>
    /// <param name="image">Receives the image with straight alpha and the hot spot.</param>
    /// <returns>Whether the handle is an icon or cursor that could be read.</returns>
    internal static bool TryReadIcon(IInteropNative native, IntPtr icon, out NativeCursorImage image) =>
        native.TryGetIconBitmaps(icon, out var bitmaps) ? TryReadBitmaps(native, in bitmaps, out image) : NoImage(out image);

    /// <summary>Reads a native cursor, first through the platform reader and then as a cursor of bitmaps.</summary>
    /// <param name="native">The native services.</param>
    /// <param name="cursor">The cursor handle.</param>
    /// <param name="image">Receives the image with straight alpha and the hot spot.</param>
    /// <returns>Whether the cursor could be read.</returns>
    internal static bool TryReadCursor(IInteropNative native, SafeHandle cursor, out NativeCursorImage image)
    {
        if (native.TryReadCursor(cursor, out image))
        {
            return true;
        }

        return native.TryGetCursorBitmaps(cursor, out var bitmaps) ? TryReadBitmaps(native, in bitmaps, out image) : NoImage(out image);
    }

    /// <summary>Gives the result of a read that found nothing.</summary>
    /// <param name="image">Receives the empty image.</param>
    /// <returns>Always false.</returns>
    private static bool NoImage(out NativeCursorImage image)
    {
        image = default;
        return false;
    }

    /// <summary>Reads the bitmaps of an icon or cursor and releases them.</summary>
    /// <param name="native">The native services.</param>
    /// <param name="bitmaps">The bitmaps.</param>
    /// <param name="image">Receives the image.</param>
    /// <returns>Whether the bitmaps could be read.</returns>
    private static bool TryReadBitmaps(IInteropNative native, in NativeIconBitmaps bitmaps, out NativeCursorImage image)
    {
        image = default;
        try
        {
            return bitmaps.GetColor() == IntPtr.Zero ? TryReadMonochrome(native, in bitmaps, out image) : TryReadColor(native, in bitmaps, out image);
        }
        finally
        {
            ReleaseBitmaps(native, in bitmaps);
        }
    }

    /// <summary>Reads an icon that has a colour bitmap and a mask.</summary>
    /// <param name="native">The native services.</param>
    /// <param name="bitmaps">The bitmaps of the icon.</param>
    /// <param name="image">Receives the image.</param>
    /// <returns>Whether the bitmaps could be read.</returns>
    private static bool TryReadColor(IInteropNative native, in NativeIconBitmaps bitmaps, out NativeCursorImage image)
    {
        image = default;
        if (!native.TryGetBitmapInfo(bitmaps.GetColor(), out var info) || info.Width <= 0 || info.Height <= 0)
        {
            return false;
        }

        var color = new byte[checked(info.Width * info.Height * NativeBitmapComposer.BytesPerPixel)];
        if (!native.TryReadBitmap(bitmaps.GetColor(), IntPtr.Zero, info, color))
        {
            return false;
        }

        byte[]? mask = null;
        if (bitmaps.GetMask() != IntPtr.Zero)
        {
            mask = new byte[color.Length];
            var maskInfo = new NativeBitmapInfo(info.Width, info.Height, 1);
            if (!native.TryReadBitmap(bitmaps.GetMask(), IntPtr.Zero, maskInfo, mask))
            {
                mask = null;
            }
        }

        image = new(info.Width, info.Height, bitmaps.HotspotX, bitmaps.HotspotY, NativeBitmapComposer.ComposeIcon(color, mask));
        return true;
    }

    /// <summary>Reads an icon that has only a monochrome bitmap.</summary>
    /// <param name="native">The native services.</param>
    /// <param name="bitmaps">The bitmaps of the icon.</param>
    /// <param name="image">Receives the image.</param>
    /// <returns>Whether the bitmap could be read.</returns>
    private static bool TryReadMonochrome(IInteropNative native, in NativeIconBitmaps bitmaps, out NativeCursorImage image)
    {
        image = default;
        if (bitmaps.GetMask() == IntPtr.Zero || !native.TryGetBitmapInfo(bitmaps.GetMask(), out var info) || info.Width <= 0 || info.Height < MaskHeightFactor)
        {
            return false;
        }

        var height = info.Height / MaskHeightFactor;
        var mask = new byte[checked(info.Width * info.Height * NativeBitmapComposer.BytesPerPixel)];
        if (!native.TryReadBitmap(bitmaps.GetMask(), IntPtr.Zero, info, mask))
        {
            return false;
        }

        image = new(info.Width, height, bitmaps.HotspotX, bitmaps.HotspotY, NativeBitmapComposer.ComposeMonochromeIcon(mask, info.Width, height));
        return true;
    }

    /// <summary>Releases the bitmaps that describe an icon.</summary>
    /// <param name="native">The native services.</param>
    /// <param name="bitmaps">The bitmaps.</param>
    private static void ReleaseBitmaps(IInteropNative native, in NativeIconBitmaps bitmaps)
    {
        if (bitmaps.GetColor() != IntPtr.Zero)
        {
            native.DeleteBitmap(bitmaps.GetColor());
        }

        if (bitmaps.GetMask() != IntPtr.Zero)
        {
            native.DeleteBitmap(bitmaps.GetMask());
        }
    }
}
