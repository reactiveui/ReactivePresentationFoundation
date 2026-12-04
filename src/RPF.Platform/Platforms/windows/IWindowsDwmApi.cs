// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The calls to the desktop window manager that the backdrop of a window makes. A test replaces them.</summary>
internal interface IWindowsDwmApi
{
    /// <summary>Gets the build number of the operating system.</summary>
    int BuildNumber { get; }

    /// <summary>Sets an attribute of the way the desktop window manager draws a window, as <c>DwmSetWindowAttribute</c> does.</summary>
    /// <param name="window">The window.</param>
    /// <param name="attribute">The <c>DWMWINDOWATTRIBUTE</c>.</param>
    /// <param name="value">The value, which is a 32-bit integer for every attribute used here.</param>
    /// <returns>An <c>HRESULT</c>; zero or positive on success.</returns>
    int SetWindowAttribute(nint window, uint attribute, int value);

    /// <summary>Extends the frame of a window into its client area, as <c>DwmExtendFrameIntoClientArea</c> does.</summary>
    /// <param name="window">The window.</param>
    /// <param name="margins">The width of the glass on each side.</param>
    /// <returns>An <c>HRESULT</c>; zero or positive on success.</returns>
    int ExtendFrameIntoClientArea(nint window, DwmMargins margins);
}
