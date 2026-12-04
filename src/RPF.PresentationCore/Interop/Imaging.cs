// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace System.Windows.Interop;

/// <summary>Creates bitmap sources from native bitmaps, icons and memory sections.</summary>
/// <remarks>
/// Native bitmaps (HBITMAP) and icons (HICON) are GDI objects and can be used on Windows only; elsewhere those two methods throw <see cref="PlatformNotSupportedException"/>.
/// On Linux and macOS a memory section is a file descriptor of a shared memory file that is mapped with <c>mmap</c>; this is an RPF addition.
/// </remarks>
public static class Imaging
{
    /// <summary>Creates a bitmap source from a native bitmap.</summary>
    /// <param name="bitmap">The native bitmap handle.</param>
    /// <param name="palette">The native palette handle, or zero.</param>
    /// <param name="sourceRect">The part of the bitmap to use, or the empty rectangle for all of it.</param>
    /// <param name="sizeOptions">The size options of the bitmap source.</param>
    /// <returns>The bitmap source.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bitmap"/> is zero.</exception>
    /// <exception cref="PlatformNotSupportedException">The platform has no native bitmaps.</exception>
    public static BitmapSource CreateBitmapSourceFromHBitmap(IntPtr bitmap, IntPtr palette, Int32Rect sourceRect, BitmapSizeOptions sizeOptions)
    {
        if (bitmap == IntPtr.Zero)
        {
            throw new ArgumentNullException(nameof(bitmap));
        }

        return InteropBitmap.FromBitmap(bitmap, palette, sourceRect, sizeOptions);
    }

    /// <summary>Creates a bitmap source from a native icon.</summary>
    /// <param name="icon">The native icon handle.</param>
    /// <param name="sourceRect">The part of the icon to use, or the empty rectangle for all of it.</param>
    /// <param name="sizeOptions">The size options of the bitmap source.</param>
    /// <returns>The bitmap source.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="icon"/> is zero.</exception>
    /// <exception cref="PlatformNotSupportedException">The platform has no native icons.</exception>
    public static BitmapSource CreateBitmapSourceFromHIcon(IntPtr icon, Int32Rect sourceRect, BitmapSizeOptions sizeOptions)
    {
        if (icon == IntPtr.Zero)
        {
            throw new ArgumentNullException(nameof(icon));
        }

        return InteropBitmap.FromIcon(icon, sourceRect, sizeOptions);
    }

    /// <summary>Creates a bitmap source from a memory section.</summary>
    /// <param name="section">The memory section handle; on Linux and macOS the file descriptor of a shared memory file.</param>
    /// <param name="pixelWidth">The width of the pixels.</param>
    /// <param name="pixelHeight">The height of the pixels.</param>
    /// <param name="format">The pixel format.</param>
    /// <param name="stride">The byte count of a row of pixels.</param>
    /// <param name="offset">The offset of the pixels in the section.</param>
    /// <returns>The bitmap source, an <see cref="InteropBitmap"/> that reads the section again when it is invalidated.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="section"/> is zero.</exception>
    public static BitmapSource CreateBitmapSourceFromMemorySection(IntPtr section, int pixelWidth, int pixelHeight, PixelFormat format, int stride, int offset)
    {
        if (section == IntPtr.Zero)
        {
            throw new ArgumentNullException(nameof(section));
        }

        return InteropBitmap.FromSection(section, pixelWidth, pixelHeight, format, stride, offset);
    }
}
