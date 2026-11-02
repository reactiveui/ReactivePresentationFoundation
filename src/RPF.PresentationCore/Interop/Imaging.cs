// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace System.Windows.Interop;

/// <summary>Creates bitmap sources from native bitmaps, icons, and memory sections. Native objects are not supported on this platform, so each method throws.</summary>
public static class Imaging
{
    /// <summary>The message for a native object, which this platform cannot use.</summary>
    private const string NativeMessage = "Native bitmap objects are not supported on this platform.";

    /// <summary>Creates a bitmap source from a native bitmap. This platform cannot use native bitmaps.</summary>
    /// <param name="bitmap">The native bitmap handle.</param>
    /// <param name="palette">The native palette handle.</param>
    /// <param name="sourceRect">The part of the bitmap to use.</param>
    /// <param name="sizeOptions">The size options of the bitmap source.</param>
    /// <returns>Never returns a bitmap source.</returns>
    /// <exception cref="PlatformNotSupportedException">Always thrown.</exception>
    public static BitmapSource CreateBitmapSourceFromHBitmap(IntPtr bitmap, IntPtr palette, Int32Rect sourceRect, BitmapSizeOptions sizeOptions)
    {
        _ = bitmap;
        _ = palette;
        _ = sourceRect;
        _ = sizeOptions;
        throw new PlatformNotSupportedException(NativeMessage);
    }

    /// <summary>Creates a bitmap source from a native icon. This platform cannot use native icons.</summary>
    /// <param name="icon">The native icon handle.</param>
    /// <param name="sourceRect">The part of the icon to use.</param>
    /// <param name="sizeOptions">The size options of the bitmap source.</param>
    /// <returns>Never returns a bitmap source.</returns>
    /// <exception cref="PlatformNotSupportedException">Always thrown.</exception>
    public static BitmapSource CreateBitmapSourceFromHIcon(IntPtr icon, Int32Rect sourceRect, BitmapSizeOptions sizeOptions)
    {
        _ = icon;
        _ = sourceRect;
        _ = sizeOptions;
        throw new PlatformNotSupportedException(NativeMessage);
    }

    /// <summary>Creates a bitmap source from a memory section. This platform cannot use memory sections.</summary>
    /// <param name="section">The memory section handle.</param>
    /// <param name="pixelWidth">The width of the pixels.</param>
    /// <param name="pixelHeight">The height of the pixels.</param>
    /// <param name="format">The pixel format.</param>
    /// <param name="stride">The byte count of a row of pixels.</param>
    /// <param name="offset">The offset of the pixels in the section.</param>
    /// <returns>Never returns a bitmap source.</returns>
    /// <exception cref="PlatformNotSupportedException">Always thrown.</exception>
    public static BitmapSource CreateBitmapSourceFromMemorySection(IntPtr section, int pixelWidth, int pixelHeight, PixelFormat format, int stride, int offset)
    {
        _ = section;
        _ = pixelWidth;
        _ = pixelHeight;
        _ = format;
        _ = stride;
        _ = offset;
        throw new PlatformNotSupportedException(NativeMessage);
    }
}
