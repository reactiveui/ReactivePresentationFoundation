// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.Platform.Linux;

/// <summary>Minimizes, maximizes and moves windows through the compositor.</summary>
internal sealed partial class WaylandNativeWindowBackend : INativeWindowStateBackend
{
    /// <inheritdoc />
    public WindowState GetWindowState(ulong handle)
    {
        if (!_windows.TryGetValue(handle, out var window))
        {
            return WindowState.Normal;
        }

        if (window.IsMinimized)
        {
            return WindowState.Minimized;
        }

        return window.IsMaximized ? WindowState.Maximized : WindowState.Normal;
    }

    /// <inheritdoc />
    public void SetWindowState(ulong handle, WindowState state)
    {
        if (!_windows.TryGetValue(handle, out var window))
        {
            return;
        }

        if (state == WindowState.Minimized)
        {
            window.Minimize();
            return;
        }

        window.SetMaximized(state == WindowState.Maximized);
    }

    /// <inheritdoc />
    public bool BeginMove(ulong handle) => _windows.TryGetValue(handle, out var window) && window.BeginMove();
}
