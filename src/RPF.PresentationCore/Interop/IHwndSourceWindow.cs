// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation;

/// <summary>The native window that a <see cref="System.Windows.Interop.HwndSource"/> created for its parameters.</summary>
public interface IHwndSourceWindow : IDisposable
{
    /// <summary>Gets the native handle: the HWND on Windows, the NSWindow or NSView pointer on macOS, the wl_surface object identity on Wayland.</summary>
    nint Handle { get; }

    /// <summary>Gets whether the window procedure of the platform passes its messages to the hooks of the source.</summary>
    bool SupportsWindowMessages { get; }

    /// <summary>Gets the device pixels of one logical unit horizontally.</summary>
    double DpiScaleX { get; }

    /// <summary>Gets the device pixels of one logical unit vertically.</summary>
    double DpiScaleY { get; }

    /// <summary>Gets the width of the client area in device pixels.</summary>
    int ClientWidth { get; }

    /// <summary>Gets the height of the client area in device pixels.</summary>
    int ClientHeight { get; }

    /// <summary>Asks for the window to be drawn again.</summary>
    void Invalidate();

    /// <summary>Handles waiting native events and draws the window when it was invalidated.</summary>
    void Pump();

    /// <summary>Changes the size of the window.</summary>
    /// <param name="pixelWidth">The width in device pixels.</param>
    /// <param name="pixelHeight">The height in device pixels.</param>
    /// <param name="isClientSize">Whether the size is the one of the client area, or of the whole window.</param>
    void Resize(int pixelWidth, int pixelHeight, bool isClientSize);

    /// <summary>Selects whether the window is drawn without the graphics processor.</summary>
    /// <param name="softwareOnly">Whether to draw on the processor only.</param>
    void SetSoftwareOnly(bool softwareOnly);

    /// <summary>Sets the color the window is cleared to before the content is drawn.</summary>
    /// <param name="color">The color.</param>
    void SetBackgroundColor(Color color);
}
