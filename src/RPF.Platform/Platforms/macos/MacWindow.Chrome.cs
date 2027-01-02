// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using CoreGraphics;
using Foundation;

namespace RPF.Platform.MacOS;

/// <summary>Applies the border style, resize mode, window menu entry and per-pixel alpha of the window.</summary>
internal sealed partial class MacWindow
{
    /// <summary>Whether the window has per-pixel alpha, which is fixed when it is created.</summary>
    private bool _transparent;

    /// <summary>Changes the chrome of the window and keeps the size of its content, or the work area it fills when it is maximized.</summary>
    /// <param name="chrome">The new chrome, whose transparency is ignored because it is fixed at creation.</param>
    internal void SetChrome(NativeWindowChrome chrome)
    {
        var content = _window.ContentView!.Frame.Size;
        var frame = _window.Frame;
        var maximized = IsMaximized;
        SetStyleMask(StyleMaskOf(chrome, _window is KeyablePanel));
        if (maximized)
        {
            _window.SetFrame(frame, true);
        }
        else
        {
            _window.SetContentSize(content);
        }

        ApplyChromeDetails(chrome);
    }

    /// <summary>Creates the Cocoa window of a chrome: a panel for a tool window, a window that can become key even without a title bar otherwise.</summary>
    /// <param name="frame">The content rectangle.</param>
    /// <param name="chrome">The chrome.</param>
    /// <returns>The window.</returns>
    private static NSWindow CreateCocoaWindow(CGRect frame, NativeWindowChrome chrome)
    {
        var tool = chrome.Style == WindowStyle.ToolWindow;
        var mask = StyleMaskOf(chrome, tool);
        return tool
            ? new KeyablePanel(frame, mask, NSBackingStore.Buffered, false)
            : new KeyableWindow(frame, mask, NSBackingStore.Buffered, false);
    }

    /// <summary>Maps a chrome to the style mask of a Cocoa window.</summary>
    /// <param name="chrome">The chrome.</param>
    /// <param name="tool">Whether the window is a panel that can have the utility look.</param>
    /// <returns>The style mask.</returns>
    private static NSWindowStyle StyleMaskOf(NativeWindowChrome chrome, bool tool)
    {
        var plan = MacWindowStyle.Of(chrome.Style, chrome.ResizeMode, tool);
        var mask = plan.Titled ? NSWindowStyle.Titled : NSWindowStyle.Borderless;
        mask |= plan.Closable ? NSWindowStyle.Closable : 0;
        mask |= plan.Miniaturizable ? NSWindowStyle.Miniaturizable : 0;
        mask |= plan.Resizable ? NSWindowStyle.Resizable : 0;
        mask |= plan.Utility ? NSWindowStyle.Utility : 0;
        return mask;
    }

    /// <summary>Applies the parts of a chrome that are not in the style mask.</summary>
    /// <param name="chrome">The chrome.</param>
    private void ApplyChromeDetails(NativeWindowChrome chrome)
    {
        // Cocoa has no taskbar button for a window; the closest setting keeps the window out of the Window menu.
        _window.SetExcludedFromWindowsMenu(!chrome.ShowInTaskbar);
        var zoom = _window.StandardWindowButton(NSWindowButton.ZoomButton);
        if (zoom is not null)
        {
            zoom.Enabled = chrome.ResizeMode is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip;
        }

        if (!_transparent)
        {
            return;
        }

        _window.IsOpaque = false;
        _window.BackgroundColor = NSColor.Clear;
        _window.HasShadow = false;
    }

    /// <summary>A window that can become the key window although it has no title bar.</summary>
    /// <param name="frame">The content rectangle.</param>
    /// <param name="mask">The style mask.</param>
    /// <param name="backing">The backing store.</param>
    /// <param name="defer">Whether the device is created lazily.</param>
    [Register("RpfKeyableWindow")]
    private sealed class KeyableWindow(CGRect frame, NSWindowStyle mask, NSBackingStore backing, bool defer) : NSWindow(frame, mask, backing, defer)
    {
        /// <inheritdoc />
        public override bool CanBecomeKeyWindow => true;

        /// <inheritdoc />
        public override bool CanBecomeMainWindow => true;
    }

    /// <summary>A panel that can become the key window although it is a tool window.</summary>
    /// <param name="frame">The content rectangle.</param>
    /// <param name="mask">The style mask.</param>
    /// <param name="backing">The backing store.</param>
    /// <param name="defer">Whether the device is created lazily.</param>
    [Register("RpfKeyablePanel")]
    private sealed class KeyablePanel(CGRect frame, NSWindowStyle mask, NSBackingStore backing, bool defer) : NSPanel(frame, mask, backing, defer)
    {
        /// <inheritdoc />
        public override bool CanBecomeKeyWindow => true;

        /// <inheritdoc />
        public override bool CanBecomeMainWindow => true;
    }
}
