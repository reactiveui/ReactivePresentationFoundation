// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;

namespace RPF.Platform.MacOS;

/// <summary>Minimizes, maximizes, restores and moves the window.</summary>
internal sealed partial class MacWindow
{
    /// <summary>The event of the latest pointer press, which an interactive move continues.</summary>
    private NSEvent? _lastPress;

    /// <summary>Reads whether the window is minimized, maximized (zoomed) or normal.</summary>
    /// <returns>The state.</returns>
    internal WindowState State()
    {
        if (_window.IsMiniaturized)
        {
            return WindowState.Minimized;
        }

        return _window.IsZoomed ? WindowState.Maximized : WindowState.Normal;
    }

    /// <summary>Minimizes, zooms or restores the window.</summary>
    /// <param name="state">The requested state.</param>
    internal void SetState(WindowState state)
    {
        var current = State();
        if (current == state)
        {
            return;
        }

        if (state == WindowState.Minimized)
        {
            _window.Miniaturize(null);
            return;
        }

        if (current == WindowState.Minimized)
        {
            _window.Deminiaturize(null);
        }

        if ((state == WindowState.Maximized) == _window.IsZoomed)
        {
            return;
        }

        _window.Zoom(null);
    }

    /// <summary>Starts a window drag that follows the pointer press in progress.</summary>
    /// <returns>Whether a drag began.</returns>
    internal bool BeginMove()
    {
        if (_lastPress is null || !LeftButtonDown)
        {
            return false;
        }

        _window.PerformWindowDrag(_lastPress);
        return true;
    }
}
