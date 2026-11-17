// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using CoreGraphics;

namespace RPF.Platform.MacOS;

/// <summary>Reads and sets the position of the window, shows it with or without activation and sets the icon of the application.</summary>
internal sealed partial class MacWindow
{
    /// <summary>The bytes in one pixel of an icon image.</summary>
    private const int IconBytesPerPixel = 4;

    /// <summary>The largest value of a colour component.</summary>
    private const int MaximumComponent = 255;

    /// <summary>The byte offset of the green component in a pixel.</summary>
    private const int GreenOffset = 1;

    /// <summary>The byte offset of the red component in a pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The byte offset of the alpha component in a pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The frame the window had when it was last seen neither zoomed nor miniaturized.</summary>
    private CGRect? _normalFrame;

    /// <summary>Reads the work area of the screen that holds the mouse pointer.</summary>
    /// <param name="workArea">Receives the work area in logical top-left screen coordinates.</param>
    /// <returns>Whether a screen holds the pointer.</returns>
    internal static bool TryGetPointerWorkArea(out Rect workArea)
    {
        workArea = Rect.Empty;
        var mouse = NSEvent.CurrentMouseLocation;
        foreach (var screen in NSScreen.Screens)
        {
            if (!screen.Frame.Contains(mouse))
            {
                continue;
            }

            var visible = screen.VisibleFrame;
            workArea = new(visible.X, PrimaryScreenHeight() - (visible.Y + visible.Height), visible.Width, visible.Height);
            return true;
        }

        return false;
    }

    /// <summary>Shows an image as the icon of the application, because Cocoa has no icon for a single window.</summary>
    /// <param name="width">The width of the image in pixels.</param>
    /// <param name="height">The height of the image in pixels.</param>
    /// <param name="bgra">The pixels with straight alpha, or null to restore the icon of the bundle.</param>
    /// <returns>Whether the icon was set.</returns>
    internal static bool SetApplicationIcon(int width, int height, byte[]? bgra)
    {
        if (bgra is null)
        {
            NSApplication.SharedApplication.ApplicationIconImage = null!;
            return true;
        }

        var pixels = new byte[bgra.Length];
        for (var offset = 0; offset + IconBytesPerPixel <= bgra.Length; offset += IconBytesPerPixel)
        {
            var alpha = bgra[offset + AlphaOffset];
            pixels[offset] = (byte)((bgra[offset] * alpha) / MaximumComponent);
            pixels[offset + GreenOffset] = (byte)((bgra[offset + GreenOffset] * alpha) / MaximumComponent);
            pixels[offset + RedOffset] = (byte)((bgra[offset + RedOffset] * alpha) / MaximumComponent);
            pixels[offset + AlphaOffset] = alpha;
        }

        using var space = CGColorSpace.CreateDeviceRGB();
        using CGBitmapContext context = new(pixels, width, height, BitsPerComponent, width * IconBytesPerPixel, space, CGBitmapFlags.PremultipliedFirst | CGBitmapFlags.ByteOrder32Little);
        using var image = context.ToImage();
        if (image is null)
        {
            return false;
        }

        NSApplication.SharedApplication.ApplicationIconImage = new(image, new CGSize(width, height));
        return true;
    }

    /// <summary>Reads the outer bounds the window has when it is neither zoomed nor miniaturized.</summary>
    /// <param name="bounds">Receives the bounds in logical top-left screen coordinates.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    internal bool TryGetBounds(out NativeWindowBounds bounds)
    {
        var current = _window.Frame;
        var content = _window.ContentView!.Frame;
        var frame = NormalFrame(current);
        var chromeWidth = current.Width - content.Width;
        var chromeHeight = current.Height - content.Height;
        bounds = new(frame.X, PrimaryScreenHeight() - (frame.Y + frame.Height), frame.Width, frame.Height, frame.Width - chromeWidth, frame.Height - chromeHeight);
        return true;
    }

    /// <summary>Moves the window, or moves its restore frame when it is zoomed or miniaturized.</summary>
    /// <param name="left">The left edge in logical screen coordinates.</param>
    /// <param name="top">The top edge in logical screen coordinates, measured from the top of the primary screen.</param>
    internal void SetPosition(double left, double top)
    {
        var current = _window.Frame;
        var frame = NormalFrame(current);
        var origin = new CGPoint(left, PrimaryScreenHeight() - top - frame.Height);
        if (_window.IsZoomed || _window.IsMiniaturized)
        {
            _normalFrame = new(origin, frame.Size);
            return;
        }

        _window.SetFrameOrigin(origin);
    }

    /// <summary>Sets the outer size of the window while its top left corner stays where it is.</summary>
    /// <param name="width">The outer width in points, or NaN to keep it.</param>
    /// <param name="height">The outer height in points, or NaN to keep it.</param>
    internal void SetRequestedSize(double width, double height)
    {
        var frame = NormalFrame(_window.Frame);
        var newWidth = double.IsNaN(width) ? frame.Width : width;
        var newHeight = double.IsNaN(height) ? frame.Height : height;
        var target = new CGRect(frame.X, frame.Y + frame.Height - newHeight, newWidth, newHeight);
        if (_window.IsZoomed || _window.IsMiniaturized)
        {
            _normalFrame = target;
            return;
        }

        _window.SetFrame(target, true);
    }

    /// <summary>Shows the window, with or without making it the key window.</summary>
    /// <param name="activate">Whether the window becomes the key window.</param>
    internal void Show(bool activate)
    {
        if (activate)
        {
            _window.MakeKeyAndOrderFront(null);
            return;
        }

        _window.OrderFront(null);
    }

    /// <summary>Chooses the frame to report: the current frame, or the last normal frame while zoomed or miniaturized.</summary>
    /// <param name="current">The current frame.</param>
    /// <returns>The normal frame.</returns>
    private CGRect NormalFrame(CGRect current)
    {
        if (_window.IsZoomed || _window.IsMiniaturized)
        {
            return _normalFrame ?? current;
        }

        _normalFrame = current;
        return current;
    }
}
