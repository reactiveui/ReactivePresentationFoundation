// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Declares Windows default-owner entry points.</summary>
internal static partial class NativeMethods
{
    /// <summary>Gets the active window attached to the calling thread.</summary>
    /// <returns>The active HWND, or zero.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll")]
    internal static partial nint GetActiveWindow();

    /// <summary>Creates a hidden temporary owner using the predefined static window class.</summary>
    /// <returns>The HWND, or zero on failure.</returns>
    internal static nint CreateDialogOwner() => CreateWindowEx(0, "STATIC", string.Empty, 0, 0, 0, 0, 0, 0, 0, 0, 0);

    /// <summary>Destroys a temporary owner on the thread that created it.</summary>
    /// <param name="window">The temporary HWND.</param>
    /// <returns>Nonzero on success.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll", EntryPoint = "DestroyWindow", SetLastError = true)]
    internal static partial int DestroyDialogOwner(nint window);

    /// <summary>Creates a native window.</summary>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("user32.dll", EntryPoint = "CreateWindowExW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint CreateWindowEx(
        uint extendedStyle,
        string className,
        string windowName,
        uint style,
        int x,
        int y,
        int width,
        int height,
        nint parent,
        nint menu,
        nint instance,
        nint parameter);
}
