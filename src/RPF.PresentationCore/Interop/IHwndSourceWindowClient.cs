// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation;

/// <summary>Receives what happens to the native window of a <see cref="System.Windows.Interop.HwndSource"/>.</summary>
public interface IHwndSourceWindowClient
{
    /// <summary>Gets the visual the window presents.</summary>
    Visual? RootVisual { get; }

    /// <summary>Passes a window message to the hooks of the source and to its own handling, before the platform handles it.</summary>
    /// <param name="hwnd">The window.</param>
    /// <param name="msg">The message.</param>
    /// <param name="wordParameter">The first message parameter.</param>
    /// <param name="longParameter">The second message parameter.</param>
    /// <param name="handled">Set when the message was handled, so the platform does not handle it.</param>
    /// <returns>The result of the message when it was handled.</returns>
    nint OnWindowMessage(nint hwnd, int msg, nint wordParameter, nint longParameter, ref bool handled);

    /// <summary>Reports a new client size.</summary>
    /// <param name="pixelWidth">The width in device pixels.</param>
    /// <param name="pixelHeight">The height in device pixels.</param>
    void OnClientSizeChanged(int pixelWidth, int pixelHeight);

    /// <summary>Reports a new resolution of the window and lets the source raise its event.</summary>
    /// <param name="oldScaleX">The former horizontal device pixels per logical unit.</param>
    /// <param name="oldScaleY">The former vertical device pixels per logical unit.</param>
    /// <param name="newScaleX">The new horizontal device pixels per logical unit.</param>
    /// <param name="newScaleY">The new vertical device pixels per logical unit.</param>
    /// <param name="suggestedBounds">The window bounds in device pixels that the system suggests for the new resolution, or empty.</param>
    /// <returns>Whether the source handled the change, so the platform does not move the window to the suggested bounds.</returns>
    bool OnDpiChanged(double oldScaleX, double oldScaleY, double newScaleX, double newScaleY, System.Windows.Rect suggestedBounds);

    /// <summary>Reports that the native window was destroyed.</summary>
    void OnWindowDestroyed();
}
