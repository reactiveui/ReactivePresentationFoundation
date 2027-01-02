// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using CoreGraphics;

namespace RPF.Platform.MacOS;

/// <summary>Minimizes, maximizes, restores and moves the window.</summary>
internal sealed partial class MacWindow
{
    /// <summary>The event of the latest pointer press, which an interactive move continues.</summary>
    private NSEvent? _lastPress;

    /// <summary>Whether a window the user cannot resize was maximized. Cocoa reports every such window as zoomed and does not zoom it.</summary>
    private bool _fixedMaximized;

    /// <summary>Gets whether the window is maximized.</summary>
    private bool IsMaximized => IsResizable ? _window.IsZoomed : _fixedMaximized;

    /// <summary>Gets whether the user can resize the window.</summary>
    private bool IsResizable => (_window.StyleMask & NSWindowStyle.Resizable) != 0;

    /// <summary>Reads whether the window is minimized, maximized (zoomed) or normal.</summary>
    /// <returns>The state.</returns>
    internal WindowState State()
    {
        if (_window.IsMiniaturized)
        {
            return WindowState.Minimized;
        }

        return IsMaximized ? WindowState.Maximized : WindowState.Normal;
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

        // The frame to restore is read before the state hides it. It can also change while the window is zoomed or miniaturized.
        _ = NormalFrame(_window.Frame);
        if (state == WindowState.Minimized)
        {
            _window.Miniaturize(null);
            return;
        }

        if (current == WindowState.Minimized)
        {
            _window.Deminiaturize(null);
        }

        SetMaximized(state == WindowState.Maximized);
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

    /// <summary>Changes the style of the window and keeps whether it is maximized.</summary>
    /// <param name="mask">The style.</param>
    private void SetStyleMask(NSWindowStyle mask)
    {
        _fixedMaximized = IsMaximized;
        _window.StyleMask = mask;
    }

    /// <summary>Maximizes the window or brings back its normal frame.</summary>
    /// <param name="maximized">Whether the window fills the work area.</param>
    private void SetMaximized(bool maximized)
    {
        if (maximized == IsMaximized)
        {
            return;
        }

        var restored = _normalFrame;
        if (IsResizable)
        {
            _window.Zoom(null);
        }
        else
        {
            _fixedMaximized = maximized;
            if (maximized && (_window.Screen ?? NSScreen.MainScreen) is { } screen)
            {
                _window.SetFrame(MaximizedFrame(screen.VisibleFrame), true);
            }
        }

        if (maximized || restored is not { } frame || IsMaximized)
        {
            return;
        }

        _window.SetFrame(frame, true);
    }

    /// <summary>Limits the work area to the largest size of the window.</summary>
    /// <param name="area">The work area of the screen.</param>
    /// <returns>The frame at the top left of the work area.</returns>
    private CGRect MaximizedFrame(CGRect area)
    {
        var width = _limits.ConstrainWidth(area.Width);
        var height = _limits.ConstrainHeight(area.Height);
        return new(area.X, area.Y + area.Height - height, width, height);
    }
}
