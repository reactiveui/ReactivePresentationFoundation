// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Declares the GDI, kernel and clipboard calls the window backend makes.</summary>
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>Copies a device-independent bitmap to a device, scaling as needed.</summary>
    /// <param name="deviceContext">The destination.</param>
    /// <param name="destX">The destination left edge.</param>
    /// <param name="destY">The destination top edge.</param>
    /// <param name="destWidth">The destination width.</param>
    /// <param name="destHeight">The destination height.</param>
    /// <param name="srcX">The source left edge.</param>
    /// <param name="srcY">The source top edge.</param>
    /// <param name="srcWidth">The source width.</param>
    /// <param name="srcHeight">The source height.</param>
    /// <param name="bits">The pixel data.</param>
    /// <param name="info">The bitmap description.</param>
    /// <param name="usage">Whether the colour table holds RGB values.</param>
    /// <param name="rop">The raster operation.</param>
    /// <returns>The scan lines copied, or zero on failure.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "StretchDIBits")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int StretchDIBits(
        nint deviceContext,
        int destX,
        int destY,
        int destWidth,
        int destHeight,
        int srcX,
        int srcY,
        int srcWidth,
        int srcHeight,
        byte* bits,
        BitmapInfoHeader* info,
        uint usage,
        uint rop);

    /// <summary>Gets the module handle of the process executable or a named module.</summary>
    /// <param name="moduleName">The module name, or null for the executable.</param>
    /// <returns>The module handle.</returns>
    [LibraryImport("kernel32.dll", EntryPoint = "GetModuleHandleW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint GetModuleHandle(string? moduleName);

    /// <summary>Allocates global memory.</summary>
    /// <param name="flags">The allocation flags.</param>
    /// <param name="bytes">The size in bytes.</param>
    /// <returns>The memory handle, or zero.</returns>
    [LibraryImport("kernel32.dll", EntryPoint = "GlobalAlloc", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint GlobalAlloc(uint flags, nuint bytes);

    /// <summary>Locks global memory and returns its address.</summary>
    /// <param name="memory">The memory handle.</param>
    /// <returns>The address, or zero.</returns>
    [LibraryImport("kernel32.dll", EntryPoint = "GlobalLock", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint GlobalLock(nint memory);

    /// <summary>Unlocks global memory.</summary>
    /// <param name="memory">The memory handle.</param>
    /// <returns>Nonzero while still locked.</returns>
    [LibraryImport("kernel32.dll", EntryPoint = "GlobalUnlock", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GlobalUnlock(nint memory);

    /// <summary>Frees global memory.</summary>
    /// <param name="memory">The memory handle.</param>
    /// <returns>Zero on success, otherwise the handle.</returns>
    [LibraryImport("kernel32.dll", EntryPoint = "GlobalFree", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint GlobalFree(nint memory);

    /// <summary>Gets the size of a global memory block.</summary>
    /// <param name="memory">The memory handle.</param>
    /// <returns>The size in bytes.</returns>
    [LibraryImport("kernel32.dll", EntryPoint = "GlobalSize", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nuint GlobalSize(nint memory);

    /// <summary>Opens the clipboard for this thread.</summary>
    /// <param name="owner">The window that will own the contents.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "OpenClipboard", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int OpenClipboard(nint owner);

    /// <summary>Closes the clipboard.</summary>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "CloseClipboard", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int CloseClipboard();

    /// <summary>Empties the clipboard and assigns ownership to the window that opened it.</summary>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "EmptyClipboard", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int EmptyClipboard();

    /// <summary>Places data on the clipboard; the system owns the memory afterwards.</summary>
    /// <param name="format">The clipboard format.</param>
    /// <param name="memory">The global memory handle.</param>
    /// <returns>The handle, or zero on failure.</returns>
    [LibraryImport("user32.dll", EntryPoint = "SetClipboardData", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint SetClipboardData(uint format, nint memory);

    /// <summary>Gets clipboard data; the clipboard keeps ownership.</summary>
    /// <param name="format">The clipboard format.</param>
    /// <returns>The global memory handle, or zero.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetClipboardData", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint GetClipboardData(uint format);

    /// <summary>Checks whether a format is on the clipboard.</summary>
    /// <param name="format">The clipboard format.</param>
    /// <returns>Nonzero when available.</returns>
    [LibraryImport("user32.dll", EntryPoint = "IsClipboardFormatAvailable")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int IsClipboardFormatAvailable(uint format);

    /// <summary>Registers a custom clipboard format.</summary>
    /// <param name="name">The format name.</param>
    /// <returns>The format id, or zero.</returns>
    [LibraryImport("user32.dll", EntryPoint = "RegisterClipboardFormatW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint RegisterClipboardFormat(string name);

    /// <summary>Enumerates the formats on the clipboard.</summary>
    /// <param name="format">The previous format, or zero to start.</param>
    /// <returns>The next format, or zero at the end.</returns>
    [LibraryImport("user32.dll", EntryPoint = "EnumClipboardFormats", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint EnumClipboardFormats(uint format);

    /// <summary>Gets the name of a registered clipboard format.</summary>
    /// <param name="format">The format id.</param>
    /// <param name="buffer">Receives the name.</param>
    /// <param name="maxCount">The buffer size in characters.</param>
    /// <returns>The length copied, or zero.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetClipboardFormatNameW", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GetClipboardFormatName(uint format, char* buffer, int maxCount);
}
