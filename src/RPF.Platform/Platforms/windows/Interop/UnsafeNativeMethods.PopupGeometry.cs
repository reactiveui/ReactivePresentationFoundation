// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Declares the Win32 monitor and cursor calls popup placement makes; signatures follow Microsoft Learn.</summary>
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>Gets the monitor that holds most of a rectangle.</summary>
    /// <param name="rect">The rectangle in screen pixels.</param>
    /// <param name="flags">The fallback behaviour.</param>
    /// <returns>The monitor.</returns>
    [LibraryImport("user32.dll", EntryPoint = "MonitorFromRect")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint MonitorFromRect(NativeRect* rect, uint flags);

    /// <summary>Gets the cursor of the calling thread that is shown now.</summary>
    /// <returns>The cursor, or zero when no cursor is shown.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetCursor")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint GetCursor();

    /// <summary>Reads the bitmaps and the hot spot of an icon or cursor.</summary>
    /// <param name="icon">The icon or cursor.</param>
    /// <param name="info">Receives the description; the caller deletes its bitmaps.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetIconInfo", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GetIconInfo(nint icon, IconInfo* info);

    /// <summary>Copies the bits of a bitmap.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <param name="count">The number of bytes to copy.</param>
    /// <param name="bits">Receives the bits.</param>
    /// <returns>The number of bytes copied, or zero.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "GetBitmapBits")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GetBitmapBits(nint bitmap, int count, byte* bits);
}
