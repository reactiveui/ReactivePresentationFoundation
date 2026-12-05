// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Shell/WindowChromeWorker.cs (_SetRoundingRegion, _ClearRoundingRegion, _HandleWindowPosChanged).
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Rounds the corners of a window with a <c>WindowChrome</c> through the window region, as <c>WindowChromeWorker</c> of WPF does when the glass frame is off.</summary>
internal sealed unsafe partial class WindowsWindow
{
    /// <summary>The <c>MONITOR_DEFAULTTONEAREST</c> flag.</summary>
    private const uint MonitorNearest = 2;

    /// <summary>Handles <c>WM_WINDOWPOSCHANGED</c>: a new size gives the window a new region, and the system still handles the message.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">A pointer to the <c>WINDOWPOS</c>.</param>
    /// <returns>The default result.</returns>
    private nint WindowPositionChanged(nint window, uint message, nuint wordParameter, nint longParameter)
    {
        if (longParameter != 0)
        {
            var position = (NativeWindowPos*)longParameter;
            if ((position->Flags & Win32.SwpNoSize) == 0)
            {
                _systemMenu.Update(window, null);
                if (!_glassEnabled)
                {
                    ApplyRoundingRegion(position);
                }
            }
        }

        return Default(window, message, wordParameter, longParameter);
    }

    /// <summary>Gives the window the region that its corner radius and state ask for.</summary>
    /// <param name="position">The new position the system announced, or null to read the window rectangle.</param>
    private void ApplyRoundingRegion(NativeWindowPos* position)
    {
        if (_customFrame is not { } frame || Handle == 0)
        {
            return;
        }

        var redraw = UnsafeNativeMethods.IsWindowVisible(Handle) != 0;
        Span<WindowRegionPiece> pieces = stackalloc WindowRegionPiece[WindowsRoundingRegion.MaximumPieces];
        var count = UnsafeNativeMethods.IsZoomed(Handle) != 0
            ? PlanMaximized(position, pieces)
            : PlanNormal(frame, position, pieces);
        if (count == 0)
        {
            return;
        }

        _ = WindowsRegionWriter.Shared.Apply(Handle, pieces[..count], redraw);
    }

    /// <summary>Removes the region of the window.</summary>
    private void ClearRoundingRegion() =>
        _ = WindowsRegionWriter.Shared.Clear(Handle, UnsafeNativeMethods.IsWindowVisible(Handle) != 0);

    /// <summary>Plans the region of a maximized window: the work area of its monitor.</summary>
    /// <param name="position">The new position, or null to read the window rectangle.</param>
    /// <param name="pieces">Receives the piece.</param>
    /// <returns>The number of pieces.</returns>
    private int PlanMaximized(NativeWindowPos* position, Span<WindowRegionPiece> pieces)
    {
        NativeRect bounds = default;
        var left = 0;
        var top = 0;
        if (position is not null)
        {
            left = position->X;
            top = position->Y;
        }
        else if (UnsafeNativeMethods.GetWindowRect(Handle, &bounds) != 0)
        {
            left = bounds.Left;
            top = bounds.Top;
        }

        var monitor = UnsafeNativeMethods.MonitorFromWindow(Handle, MonitorNearest);
        MonitorInfo info = new() { Size = (uint)sizeof(MonitorInfo) };
        if (monitor == 0 || UnsafeNativeMethods.GetMonitorInfo(monitor, &info) == 0)
        {
            return 0;
        }

        pieces[0] = WindowsRoundingRegion.Maximized(info.Work, left, top);
        return 1;
    }

    /// <summary>Plans the rounded region of a window that is not maximized.</summary>
    /// <param name="frame">The frame values of the chrome.</param>
    /// <param name="position">The new position, or null to read the window rectangle.</param>
    /// <param name="pieces">Receives the pieces.</param>
    /// <returns>The number of pieces.</returns>
    private int PlanNormal(NativeWindowFrame frame, NativeWindowPos* position, Span<WindowRegionPiece> pieces)
    {
        NativeRect bounds = default;
        if (position is null && UnsafeNativeMethods.GetWindowRect(Handle, &bounds) == 0)
        {
            return 0;
        }

        var width = position is null ? bounds.Width : position->Width;
        var height = position is null ? bounds.Height : position->Height;
        return WindowsRoundingRegion.Plan(width, height, frame.CornerRadius, Scale, pieces);
    }
}
