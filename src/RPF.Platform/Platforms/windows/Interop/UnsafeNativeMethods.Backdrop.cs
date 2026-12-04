// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Declares the window manager and region calls of the backdrop and the rounded window region; signatures follow Microsoft Learn.</summary>
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>Sets an attribute of the way the desktop window manager draws a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="attribute">The <c>DWMWINDOWATTRIBUTE</c>.</param>
    /// <param name="value">A pointer to the value.</param>
    /// <param name="size">The size of the value in bytes.</param>
    /// <returns>An <c>HRESULT</c>; zero or positive on success.</returns>
    [LibraryImport("dwmapi.dll", EntryPoint = "DwmSetWindowAttribute")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DwmSetWindowAttribute(nint window, uint attribute, int* value, uint size);

    /// <summary>Creates a region with rounded corners.</summary>
    /// <param name="left">The left edge.</param>
    /// <param name="top">The top edge.</param>
    /// <param name="right">The right edge, exclusive.</param>
    /// <param name="bottom">The bottom edge, exclusive.</param>
    /// <param name="ellipseWidth">The width of the ellipse of a corner.</param>
    /// <param name="ellipseHeight">The height of the ellipse of a corner.</param>
    /// <returns>The region, or zero on failure.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "CreateRoundRectRgn")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint CreateRoundRectRgn(int left, int top, int right, int bottom, int ellipseWidth, int ellipseHeight);

    /// <summary>Combines two regions into a third.</summary>
    /// <param name="destination">The region that receives the result.</param>
    /// <param name="first">The first region.</param>
    /// <param name="second">The second region.</param>
    /// <param name="mode">The combine mode, <c>RGN_OR</c> is 2.</param>
    /// <returns>The kind of the resulting region; zero on failure.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "CombineRgn")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int CombineRgn(nint destination, nint first, nint second, int mode);
}
