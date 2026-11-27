// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Declares the desktop window manager calls the window frame makes; signatures follow Microsoft Learn.</summary>
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>Extends the frame of a window into its client area.</summary>
    /// <param name="window">The window.</param>
    /// <param name="margins">The width of the glass on each side; -1 on every side extends the glass over the whole window.</param>
    /// <returns>An <c>HRESULT</c>; zero or positive on success.</returns>
    [LibraryImport("dwmapi.dll", EntryPoint = "DwmExtendFrameIntoClientArea")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DwmExtendFrameIntoClientArea(nint window, DwmMargins* margins);

    /// <summary>Lets the window manager handle a message for the caption buttons it draws.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <param name="result">Receives the result of the window manager.</param>
    /// <returns>Nonzero when the window manager handled the message.</returns>
    [LibraryImport("dwmapi.dll", EntryPoint = "DwmDefWindowProc")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DwmDefWindowProc(nint window, uint message, nuint wordParameter, nint longParameter, nint* result);

    /// <summary>Tells whether the desktop composition is on.</summary>
    /// <param name="enabled">Receives nonzero when it is on.</param>
    /// <returns>An <c>HRESULT</c>; zero or positive on success.</returns>
    [LibraryImport("dwmapi.dll", EntryPoint = "DwmIsCompositionEnabled")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DwmIsCompositionEnabled(int* enabled);

    /// <summary>Reads a system metric for a DPI.</summary>
    /// <param name="index">The metric.</param>
    /// <param name="dpi">The DPI.</param>
    /// <returns>The value in pixels.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetSystemMetricsForDpi")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GetSystemMetricsForDpi(int index, uint dpi);
}
