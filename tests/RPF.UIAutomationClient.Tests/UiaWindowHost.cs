// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.UIAutomationClient.Tests;

/// <summary>A window host with a fixed client origin and a native handle but no operating system window.</summary>
/// <param name="handle">The handle the host reports while it is open.</param>
internal sealed class UiaWindowHost(IntPtr handle) : IWin32WindowHost, IPopupWindowHost
{
    /// <summary>The horizontal place of the client area on the desktop.</summary>
    internal const double OriginX = 100;

    /// <summary>The vertical place of the client area on the desktop.</summary>
    internal const double OriginY = 50;

    /// <summary>The side of the square desktop.</summary>
    internal const double DesktopSize = 2000;

    /// <inheritdoc/>
    public bool IsOpen { get; private set; }

    /// <inheritdoc/>
    public bool Topmost { get; set; }

    /// <inheritdoc/>
    public Point ClientOrigin => new(OriginX, OriginY);

    /// <inheritdoc/>
    public Rect WorkArea => new(0, 0, DesktopSize, DesktopSize);

    /// <inheritdoc/>
    IntPtr IWin32WindowHost.WindowHandle => IsOpen ? handle : IntPtr.Zero;

    /// <inheritdoc/>
    public void ConfigurePopup(Rect bounds, bool activate)
    {
    }

    /// <inheritdoc/>
    public void Show() => IsOpen = true;

    /// <inheritdoc/>
    public void Pump()
    {
    }

    /// <inheritdoc/>
    public void Invalidate()
    {
    }

    /// <inheritdoc/>
    public void Dispose() => IsOpen = false;
}
