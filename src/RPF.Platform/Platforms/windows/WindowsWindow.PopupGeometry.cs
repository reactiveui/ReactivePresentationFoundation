// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/Popup.cs (GetScreenBounds, GetMouseCursorSize).
using System.Buffers;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Reads the monitor of a rectangle and the size of the mouse cursor, which popup placement needs.</summary>
internal sealed unsafe partial class WindowsWindow
{
    /// <summary>The size of a cursor in pixels when its bitmaps cannot be read, which is what the shell assumes too.</summary>
    private const int FallbackCursorSize = 16;

    /// <summary>The number of masks of a cursor that has no colour bitmap: the AND mask and the XOR mask are stacked in one bitmap.</summary>
    private const int StackedMaskCount = 2;

    /// <summary>The number of pixels in a byte of a monochrome bitmap.</summary>
    private const int MaskPixelsPerByte = 8;

    /// <summary>Finds the monitor that holds most of a rectangle, or the nearest one.</summary>
    /// <param name="area">The rectangle in logical screen units.</param>
    /// <param name="monitor">Receives the monitor in logical screen units.</param>
    /// <returns>Whether a monitor was found.</returns>
    internal bool TryGetMonitor(Rect area, out NativeMonitor monitor)
    {
        monitor = default;
        if (Handle == 0 || area.IsEmpty)
        {
            return false;
        }

        var scale = Scale;
        NativeRect rect = new()
        {
            Left = (int)Math.Floor(area.Left * scale),
            Top = (int)Math.Floor(area.Top * scale),
            Right = (int)Math.Ceiling(area.Right * scale),
            Bottom = (int)Math.Ceiling(area.Bottom * scale),
        };

        // A rectangle without extent is a point, which MonitorFromRect would not find.
        var handle = rect.Width > 0 && rect.Height > 0
            ? UnsafeNativeMethods.MonitorFromRect(&rect, NearestMonitor)
            : UnsafeNativeMethods.MonitorFromPoint(new() { X = rect.Left, Y = rect.Top }, NearestMonitor);
        MonitorInfo info = new() { Size = (uint)sizeof(MonitorInfo) };
        if (handle == 0 || UnsafeNativeMethods.GetMonitorInfo(handle, &info) == 0)
        {
            return false;
        }

        monitor = new(ToLogical(info.Monitor, scale), ToLogical(info.Work, scale));
        return true;
    }

    /// <summary>Reads the position of the mouse pointer.</summary>
    /// <param name="position">Receives the position in logical screen units.</param>
    /// <returns>Whether the position could be read.</returns>
    internal bool TryGetPointerPosition(out Point position)
    {
        position = default;
        NativePoint point = default;
        if (UnsafeNativeMethods.GetCursorPos(&point) == 0)
        {
            return false;
        }

        var scale = Scale;
        position = new(point.X / scale, point.Y / scale);
        return true;
    }

    /// <summary>Reads the size of the mouse cursor that is shown now.</summary>
    /// <param name="size">Receives the size of the drawn part of the cursor image in logical units.</param>
    /// <param name="hotSpot">Receives the hot spot relative to the drawn part.</param>
    /// <returns>Always true: a missing cursor has no size.</returns>
    internal bool TryGetCursorSize(out Size size, out Point hotSpot)
    {
        size = default;
        hotSpot = default;
        var cursor = UnsafeNativeMethods.GetCursor();
        if (cursor == 0)
        {
            return true;
        }

        var extent = new NativeCursorExtent(FallbackCursorSize, FallbackCursorSize, 0, 0);
        IconInfo info = default;
        if (UnsafeNativeMethods.GetIconInfo(cursor, &info) != 0)
        {
            try
            {
                extent = MeasureMask(info, extent);
            }
            finally
            {
                _ = UnsafeNativeMethods.DeleteObject(info.Mask);
                if (info.Color != 0)
                {
                    _ = UnsafeNativeMethods.DeleteObject(info.Color);
                }
            }
        }

        var scale = Scale;
        size = new(extent.Width / scale, extent.Height / scale);
        hotSpot = new(extent.HotX / scale, extent.HotY / scale);
        return true;
    }

    /// <summary>Converts a rectangle of pixels to logical units.</summary>
    /// <param name="rect">The rectangle in pixels.</param>
    /// <param name="scale">The pixels per logical unit.</param>
    /// <returns>The rectangle in logical units.</returns>
    private static Rect ToLogical(NativeRect rect, double scale) => new(rect.Left / scale, rect.Top / scale, rect.Width / scale, rect.Height / scale);

    /// <summary>Reads the mask of a cursor and measures the part of the image that is drawn.</summary>
    /// <param name="info">The bitmaps and the hot spot of the cursor.</param>
    /// <param name="fallback">The extent that stands for the cursor when its mask cannot be read.</param>
    /// <returns>The drawn part of the cursor in pixels.</returns>
    private static NativeCursorExtent MeasureMask(IconInfo info, NativeCursorExtent fallback)
    {
        NativeBitmap bitmap = default;
        if (UnsafeNativeMethods.GetObject(info.Mask, sizeof(NativeBitmap), &bitmap) == 0 || bitmap.Width <= 0 || bitmap.Height <= 0)
        {
            return fallback;
        }

        var length = checked(bitmap.Width * bitmap.Height / MaskPixelsPerByte * StackedMaskCount);
        var bits = ArrayPool<byte>.Shared.Rent(length);
        try
        {
            int copied;
            fixed (byte* buffer = bits)
            {
                copied = UnsafeNativeMethods.GetBitmapBits(info.Mask, length, buffer);
            }

            return copied == 0
                ? fallback
                : NativeCursorMask.Measure(bits.AsSpan(0, copied), new(bitmap.Width, bitmap.Height, info.Color != 0, (int)info.HotspotX, (int)info.HotspotY));
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(bits);
        }
    }
}
