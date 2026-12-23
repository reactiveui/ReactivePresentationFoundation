// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace RPF.Presentation.Native.Gdi;

/// <summary>Declares the GDI, user and kernel calls that read native bitmaps, icons and memory sections. The structures are passed as byte buffers that the caller lays out.</summary>
[SupportedOSPlatform("windows")]
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>The DIB_RGB_COLORS usage of <see cref="GetDIBits"/>.</summary>
    internal const uint DibRgbColors = 0;

    /// <summary>The FILE_MAP_READ access of <see cref="MapViewOfFile"/>.</summary>
    internal const uint FileMapRead = 4;

    /// <summary>Gets the description of a graphics object.</summary>
    /// <param name="handle">The object.</param>
    /// <param name="size">The size of the buffer.</param>
    /// <param name="buffer">Receives the description, which for a bitmap is the start of a BITMAP.</param>
    /// <returns>The number of bytes written, or zero.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "GetObjectW")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GetObject(nint handle, int size, byte* buffer);

    /// <summary>Copies the bits of a bitmap.</summary>
    /// <param name="device">The device context.</param>
    /// <param name="bitmap">The bitmap, which must not be selected into a device context.</param>
    /// <param name="start">The first scan line.</param>
    /// <param name="lines">The number of scan lines.</param>
    /// <param name="bits">Receives the pixels.</param>
    /// <param name="info">The requested format, a BITMAPINFO.</param>
    /// <param name="usage">The colour usage.</param>
    /// <returns>The number of scan lines copied, or zero.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "GetDIBits")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GetDIBits(nint device, nint bitmap, uint start, uint lines, byte* bits, byte* info, uint usage);

    /// <summary>Creates a memory device context compatible with a device.</summary>
    /// <param name="device">The device, or zero for the screen.</param>
    /// <returns>The device context, or zero.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "CreateCompatibleDC")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint CreateCompatibleDC(nint device);

    /// <summary>Deletes a device context.</summary>
    /// <param name="device">The device context.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "DeleteDC")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DeleteDC(nint device);

    /// <summary>Selects a palette into a device context.</summary>
    /// <param name="device">The device context.</param>
    /// <param name="palette">The palette.</param>
    /// <param name="background">Nonzero to make the palette a background palette.</param>
    /// <returns>The previous palette, or zero.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "SelectPalette")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint SelectPalette(nint device, nint palette, int background);

    /// <summary>Maps the palette of a device context to the system palette.</summary>
    /// <param name="device">The device context.</param>
    /// <returns>The number of entries that changed.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "RealizePalette")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint RealizePalette(nint device);

    /// <summary>Deletes a graphics object.</summary>
    /// <param name="handle">The object.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "DeleteObject")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DeleteObject(nint handle);

    /// <summary>Gets the bitmaps and hot spot of an icon or cursor.</summary>
    /// <param name="icon">The icon or cursor.</param>
    /// <param name="info">Receives an ICONINFO; the caller deletes the bitmaps.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetIconInfo")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GetIconInfo(nint icon, byte* info);

    /// <summary>Gets the bitmaps and hot spot of a cursor; the marshaller holds a counted reference to the handle during the call.</summary>
    /// <param name="icon">The cursor.</param>
    /// <param name="info">Receives an ICONINFO; the caller deletes the bitmaps.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetIconInfo")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GetCursorInfo(SafeHandle icon, byte* info);

    /// <summary>Maps a view of a file mapping into the address space.</summary>
    /// <param name="mapping">The file mapping handle.</param>
    /// <param name="access">The access of the view.</param>
    /// <param name="offsetHigh">The high part of the file offset.</param>
    /// <param name="offsetLow">The low part of the file offset.</param>
    /// <param name="bytes">The number of bytes to map, or zero for the whole mapping.</param>
    /// <returns>The address of the view, or zero.</returns>
    [LibraryImport("kernel32.dll", EntryPoint = "MapViewOfFile")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint MapViewOfFile(nint mapping, uint access, uint offsetHigh, uint offsetLow, nuint bytes);

    /// <summary>Unmaps a view of a file mapping.</summary>
    /// <param name="view">The address of the view.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("kernel32.dll", EntryPoint = "UnmapViewOfFile")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int UnmapViewOfFile(nint view);

    /// <summary>Balances successful COM apartment initialization.</summary>
    [LibraryImport("ole32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial void CoUninitialize();

    /// <summary>Enters a COM apartment on the calling thread.</summary>
    /// <param name="reserved">The reserved value, which is zero.</param>
    /// <param name="model">The apartment model.</param>
    /// <returns>The result.</returns>
    [LibraryImport("ole32.dll", EntryPoint = "CoInitializeEx")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int CoInitializeEx(nint reserved, uint model);

    /// <summary>Creates a COM object.</summary>
    /// <param name="clsid">The class.</param>
    /// <param name="outer">The aggregating object, or zero.</param>
    /// <param name="context">The context of the server.</param>
    /// <param name="iid">The interface.</param>
    /// <param name="instance">Receives the object.</param>
    /// <returns>The result.</returns>
    [LibraryImport("ole32.dll", EntryPoint = "CoCreateInstance")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int CoCreateInstance(Guid* clsid, nint outer, uint context, Guid* iid, out nint instance);

    /// <summary>Gets the keyboard layout of a thread.</summary>
    /// <param name="thread">The thread, or zero for the calling thread.</param>
    /// <returns>The handle of the layout: the language identifier in its low word.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetKeyboardLayout")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint GetKeyboardLayout(uint thread);

    /// <summary>Gets the keyboard layouts that are installed for the user.</summary>
    /// <param name="count">The size of the buffer.</param>
    /// <param name="layouts">Receives the handles of the layouts.</param>
    /// <returns>The number of layouts.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetKeyboardLayoutList")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GetKeyboardLayoutList(int count, ref nint layouts);
}
