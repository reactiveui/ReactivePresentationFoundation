// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace MS.Internal.Printing;

/// <summary>The functions of <c>comdlg32.dll</c>, <c>kernel32.dll</c> and <c>user32.dll</c> the print dialog of Windows needs.</summary>
[SupportedOSPlatform("windows")]
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>The library of the print dialog.</summary>
    private const string DialogLibrary = "comdlg32.dll";

    /// <summary>The library of the memory functions.</summary>
    private const string MemoryLibrary = "kernel32.dll";

    /// <summary>Gets the window of the desktop, which owns a dialog that has no other owner.</summary>
    /// <returns>The window handle.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll", EntryPoint = "GetDesktopWindow")]
    internal static partial nint GetDesktopWindow();

    /// <summary>Shows the print dialog.</summary>
    /// <param name="dialog">The dialog structure.</param>
    /// <returns>The HRESULT of the call.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(DialogLibrary, EntryPoint = "PrintDlgExW")]
    internal static partial int PrintDlgEx(PrintDlgExNative* dialog);

    /// <summary>Allocates global memory.</summary>
    /// <param name="flags">The allocation flags.</param>
    /// <param name="bytes">The number of bytes.</param>
    /// <returns>The handle; zero when the memory is not available.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(MemoryLibrary, EntryPoint = "GlobalAlloc")]
    internal static partial nint GlobalAlloc(uint flags, nuint bytes);

    /// <summary>Locks global memory.</summary>
    /// <param name="memory">The handle.</param>
    /// <returns>The address; null when the handle is not valid.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(MemoryLibrary, EntryPoint = "GlobalLock")]
    internal static partial byte* GlobalLock(nint memory);

    /// <summary>Unlocks global memory.</summary>
    /// <param name="memory">The handle.</param>
    /// <returns>Nonzero while the memory stays locked.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(MemoryLibrary, EntryPoint = "GlobalUnlock")]
    internal static partial int GlobalUnlock(nint memory);

    /// <summary>Gets the size of global memory.</summary>
    /// <param name="memory">The handle.</param>
    /// <returns>The size in bytes.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(MemoryLibrary, EntryPoint = "GlobalSize")]
    internal static partial nuint GlobalSize(nint memory);

    /// <summary>Frees global memory.</summary>
    /// <param name="memory">The handle.</param>
    /// <returns>Zero when the memory was freed.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(MemoryLibrary, EntryPoint = "GlobalFree")]
    internal static partial nint GlobalFree(nint memory);
}
