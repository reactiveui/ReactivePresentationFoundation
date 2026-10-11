// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Presentation.Native;

/// <summary>Reads the native bitmap, icon, cursor and memory section objects that the interop classes receive as handles.</summary>
internal interface IInteropNative
{
    /// <summary>Gets the size and depth of a native bitmap.</summary>
    /// <param name="bitmap">The bitmap handle.</param>
    /// <param name="info">Receives the description of the bitmap.</param>
    /// <returns>Whether the handle is a bitmap.</returns>
    bool TryGetBitmapInfo(IntPtr bitmap, out NativeBitmapInfo info);

    /// <summary>Reads a native bitmap as top-down 32 bit pixels, four bytes each in the order blue, green, red, alpha.</summary>
    /// <param name="bitmap">The bitmap handle.</param>
    /// <param name="palette">The palette handle for bitmaps of eight bits or fewer, or zero.</param>
    /// <param name="info">The description of the bitmap.</param>
    /// <param name="pixels">Receives the pixels; it holds width times height times four bytes.</param>
    /// <returns>Whether the bitmap could be read.</returns>
    bool TryReadBitmap(IntPtr bitmap, IntPtr palette, NativeBitmapInfo info, byte[] pixels);

    /// <summary>Gets the bitmaps and the hot spot of a native icon or cursor. The caller releases the bitmaps with <see cref="DeleteBitmap"/>.</summary>
    /// <param name="icon">The icon or cursor handle.</param>
    /// <param name="bitmaps">Receives the bitmaps.</param>
    /// <returns>Whether the handle is an icon or a cursor.</returns>
    bool TryGetIconBitmaps(IntPtr icon, out NativeIconBitmaps bitmaps);

    /// <summary>Releases a bitmap that <see cref="TryGetIconBitmaps"/> returned.</summary>
    /// <param name="bitmap">The bitmap handle.</param>
    void DeleteBitmap(IntPtr bitmap);

    /// <summary>Maps a memory section for reading.</summary>
    /// <param name="section">The section handle, or the file descriptor of a shared memory file on Linux and macOS.</param>
    /// <param name="length">The number of bytes from the start of the section that are read.</param>
    /// <returns>The address of the view, or zero when the section cannot be mapped.</returns>
    IntPtr MapSection(IntPtr section, long length);

    /// <summary>Releases a view of <see cref="MapSection"/>.</summary>
    /// <param name="view">The address of the view.</param>
    /// <param name="length">The length that was mapped.</param>
    void UnmapSection(IntPtr view, long length);

    /// <summary>Reads the image and hot spot of a native cursor handle of a platform that has no GDI, such as an NSCursor on macOS.</summary>
    /// <param name="cursor">The cursor handle.</param>
    /// <param name="image">Receives the image.</param>
    /// <returns>Whether the cursor could be read.</returns>
    bool TryReadCursor(SafeHandle cursor, out NativeCursorImage image);

    /// <summary>Gets the bitmaps and hot spot of a cursor handle, which is counted while the call reads it.</summary>
    /// <param name="cursor">The cursor handle.</param>
    /// <param name="bitmaps">Receives the bitmaps.</param>
    /// <returns>Whether the handle is a cursor that could be read.</returns>
    bool TryGetCursorBitmaps(SafeHandle cursor, out NativeIconBitmaps bitmaps);
}
