// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Declares the Win32 position and icon calls the window backend makes; signatures follow Microsoft Learn.</summary>
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>Reads a pointer-sized window attribute on 64-bit Windows.</summary>
    /// <param name="window">The window.</param>
    /// <param name="index">The attribute index.</param>
    /// <returns>The value.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint GetWindowLongPtr64(nint window, int index);

    /// <summary>Reads a pointer-sized window attribute on 32-bit Windows.</summary>
    /// <param name="window">The window.</param>
    /// <param name="index">The attribute index.</param>
    /// <returns>The value.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongW", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint GetWindowLong32(nint window, int index);

    /// <summary>Reads the position of the mouse pointer in screen pixels.</summary>
    /// <param name="point">Receives the position.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetCursorPos", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GetCursorPos(NativePoint* point);

    /// <summary>Gets the monitor that holds a point.</summary>
    /// <param name="point">The point in screen pixels.</param>
    /// <param name="flags">The fallback behaviour.</param>
    /// <returns>The monitor.</returns>
    [LibraryImport("user32.dll", EntryPoint = "MonitorFromPoint")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint MonitorFromPoint(NativePoint point, uint flags);

    /// <summary>Creates an icon from a colour bitmap and a mask bitmap.</summary>
    /// <param name="info">The bitmaps of the icon.</param>
    /// <returns>The icon, or zero on failure.</returns>
    [LibraryImport("user32.dll", EntryPoint = "CreateIconIndirect", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint CreateIconIndirect(IconInfo* info);

    /// <summary>Creates a bitmap whose pixels the caller can write.</summary>
    /// <param name="deviceContext">The device context, or zero.</param>
    /// <param name="header">The description of the bitmap.</param>
    /// <param name="usage">The colour usage, which is DIB_RGB_COLORS.</param>
    /// <param name="bits">Receives the address of the pixels.</param>
    /// <param name="section">The file mapping, or zero.</param>
    /// <param name="offset">The offset into the file mapping.</param>
    /// <returns>The bitmap, or zero on failure.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "CreateDIBSection", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint CreateDIBSection(nint deviceContext, BitmapInfoHeader* header, uint usage, out nint bits, nint section, uint offset);

    /// <summary>Creates a monochrome or colour bitmap.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="planes">The colour planes.</param>
    /// <param name="bitsPerPixel">The bits per pixel.</param>
    /// <param name="bits">The initial pixels, or null.</param>
    /// <returns>The bitmap, or zero on failure.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "CreateBitmap", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint CreateBitmap(int width, int height, uint planes, uint bitsPerPixel, void* bits);

    /// <summary>Deletes a graphics object.</summary>
    /// <param name="handle">The object.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "DeleteObject")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DeleteObject(nint handle);
}
