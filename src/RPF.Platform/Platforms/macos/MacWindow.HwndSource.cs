// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using AppKit;
using CoreGraphics;

namespace RPF.Platform.MacOS;

/// <summary>The creation of the Cocoa window of a window source.</summary>
internal sealed partial class MacWindow
{
    /// <summary>Gets the native handle of the Cocoa window.</summary>
    internal IntPtr NativeHandle => _window.Handle;

    /// <summary>Finds the window that a native handle belongs to.</summary>
    /// <param name="handle">The NSWindow pointer a window reported as its handle.</param>
    /// <returns>The window, or null when the handle is not the one of a window of this host.</returns>
    internal static MacWindow? FromNativeHandle(IntPtr handle) => Windows.TryGetValue(handle, out var window) ? window : null;

    /// <summary>Creates the window of a window source: a window with the chrome that its style bits ask for, or a borderless child window of the window that the parent handle names.</summary>
    /// <param name="creation">The class style, style, extended style, position, size, name and parent.</param>
    /// <returns>The window, which is shown when its style says so.</returns>
    internal static MacWindow CreateSource(NativeHwndSourceCreation creation)
    {
        var scale = SystemScale();
        var parent = creation.IsChild ? FromNativeHandle((nint)creation.Parent) : null;
        var chrome = MacSourceChrome.Of(creation, parent is not null);
        var width = Math.Max(1, (int)Math.Ceiling(creation.Width / scale));
        var height = Math.Max(1, (int)Math.Ceiling(creation.Height / scale));
        var created = Create(creation.Name ?? string.Empty, width, height, show: false, chrome);
        PlaceSource(created, creation, parent, scale);
        if (creation.IsVisible)
        {
            created._window.MakeKeyAndOrderFront(null);
        }

        return created;
    }

    /// <summary>Resizes the window to a size in device pixels.</summary>
    /// <param name="pixelWidth">The width in device pixels.</param>
    /// <param name="pixelHeight">The height in device pixels.</param>
    /// <param name="isClientSize">Whether the size is the one of the client area.</param>
    /// <returns>Whether the window was resized.</returns>
    internal bool ResizeSource(int pixelWidth, int pixelHeight, bool isClientSize)
    {
        var scale = Scale > 0 ? Scale : 1;
        var size = new CGSize(pixelWidth / scale, pixelHeight / scale);
        if (isClientSize)
        {
            _window.SetContentSize(size);
            return true;
        }

        var frame = _window.Frame;
        _window.SetFrame(new(frame.X, frame.Y + frame.Height - size.Height, size.Width, size.Height), true);
        return true;
    }

    /// <summary>Places a new source window at its position, or inside its parent window.</summary>
    /// <param name="created">The new window.</param>
    /// <param name="creation">The description of the window.</param>
    /// <param name="parent">The parent window, or null.</param>
    /// <param name="scale">The display scale.</param>
    private static void PlaceSource(MacWindow created, NativeHwndSourceCreation creation, MacWindow? parent, double scale)
    {
        if (parent is null)
        {
            if (creation.X != NativeHwndSourceCreation.UseDefault && creation.Y != NativeHwndSourceCreation.UseDefault)
            {
                created._window.SetFrameTopLeftPoint(new(creation.X / scale, PrimaryScreenHeight() - (creation.Y / scale)));
            }

            return;
        }

        // A child is placed in the client area of its parent, whose top-left corner is the origin of the position.
        var origin = parent.ClientOrigin();
        var x = creation.X == NativeHwndSourceCreation.UseDefault ? 0 : creation.X / scale;
        var y = creation.Y == NativeHwndSourceCreation.UseDefault ? 0 : creation.Y / scale;
        created._window.SetFrameTopLeftPoint(new(origin.X + x, PrimaryScreenHeight() - (origin.Y + y)));
        parent._window.AddChildWindow(created._window, NSWindowOrderingMode.Above);
    }
}
