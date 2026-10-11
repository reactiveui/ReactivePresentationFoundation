// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Window.cs (GetNormalRectDeviceUnits, UpdateHwndPositionOnTopLeftChange, nCmdForShow, UpdateIcon).
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Reads and sets the position of the window, shows it with or without activation and sets its icon.</summary>
internal sealed unsafe partial class WindowsWindow
{
    /// <summary>The GWL_STYLE index.</summary>
    private const int StyleIndex = -16;

    /// <summary>The GWL_EXSTYLE index.</summary>
    private const int ExtendedStyleIndex = -20;

    /// <summary>The SW_SHOWNA show command, which shows the window without activating it.</summary>
    private const int ShowNotActive = 8;

    /// <summary>The MONITOR_DEFAULTTONEAREST flag.</summary>
    private const uint NearestMonitor = 2;

    /// <summary>The bits per pixel of an icon image.</summary>
    private const uint IconBitsPerPixel = 32;

    /// <summary>The icon the window owns and destroys, or zero.</summary>
    private nint _ownedIcon;

    /// <summary>Reads the outer bounds the window has when it is neither minimized nor maximized.</summary>
    /// <param name="bounds">Receives the bounds in logical screen units.</param>
    /// <returns>Whether the bounds could be read.</returns>
    internal bool TryGetBounds(out NativeWindowBounds bounds)
    {
        bounds = default;
        if (Handle == 0 || !TryGetNormalRect(out var rect))
        {
            return false;
        }

        var scale = Scale;
        var frame = FrameSize();
        bounds = new(rect.Left / scale, rect.Top / scale, rect.Width / scale, rect.Height / scale, (rect.Width - frame.X) / scale, (rect.Height - frame.Y) / scale);
        return true;
    }

    /// <summary>Moves the window without activating it, or moves its restore rectangle when it is minimized or maximized.</summary>
    /// <param name="left">The left edge in logical screen units.</param>
    /// <param name="top">The top edge in logical screen units.</param>
    internal void SetPosition(double left, double top)
    {
        if (Handle == 0)
        {
            return;
        }

        var scale = Scale;
        var x = (int)Math.Round(left * scale);
        var y = (int)Math.Round(top * scale);
        if (!IsNonNormal())
        {
            _ = UnsafeNativeMethods.SetWindowPos(Handle, 0, x, y, 0, 0, Win32.SwpNoSize | Win32.SwpNoZOrder | Win32.SwpNoActivate);
            return;
        }

        NativeWindowPlacement placement = new() { Length = (uint)sizeof(NativeWindowPlacement) };
        if (UnsafeNativeMethods.GetWindowPlacement(Handle, &placement) == 0)
        {
            return;
        }

        var offset = WorkspaceOffset();
        var normal = placement.NormalPosition;
        var width = normal.Width;
        var height = normal.Height;
        normal.Left = x - offset.X;
        normal.Top = y - offset.Y;
        normal.Right = normal.Left + width;
        normal.Bottom = normal.Top + height;
        placement.NormalPosition = normal;
        if (UnsafeNativeMethods.IsWindowVisible(Handle) == 0)
        {
            placement.ShowCommand = 0;
        }

        _ = UnsafeNativeMethods.SetWindowPlacement(Handle, &placement);
    }

    /// <summary>Reads the work area of the monitor that holds the mouse pointer.</summary>
    /// <param name="workArea">Receives the work area in logical screen units.</param>
    /// <returns>Whether the work area could be read.</returns>
    internal bool TryGetPointerWorkArea(out Rect workArea)
    {
        workArea = Rect.Empty;
        NativePoint point = default;
        if (UnsafeNativeMethods.GetCursorPos(&point) == 0)
        {
            return false;
        }

        var monitor = UnsafeNativeMethods.MonitorFromPoint(point, NearestMonitor);
        MonitorInfo info = new() { Size = (uint)sizeof(MonitorInfo) };
        if (monitor == 0 || UnsafeNativeMethods.GetMonitorInfo(monitor, &info) == 0)
        {
            return false;
        }

        var scale = Scale;
        var work = info.Work;
        workArea = new(work.Left / scale, work.Top / scale, work.Width / scale, work.Height / scale);
        return true;
    }

    /// <summary>Shows the window, with or without taking activation.</summary>
    /// <param name="activate">Whether the window becomes the active window.</param>
    internal void Show(bool activate) => _ = UnsafeNativeMethods.ShowWindow(Handle, activate ? Win32.ShowNormal : ShowNotActive);

    /// <summary>Shows an image as the title bar and task switcher icon of the window.</summary>
    /// <param name="width">The width of the image in pixels.</param>
    /// <param name="height">The height of the image in pixels.</param>
    /// <param name="bgra">The pixels as blue, green, red and alpha bytes with straight alpha, or null for the default icon.</param>
    /// <returns>Whether the icon was set.</returns>
    internal bool SetIcon(int width, int height, byte[]? bgra)
    {
        if (Handle == 0)
        {
            return false;
        }

        nint icon = 0;
        if (bgra is not null)
        {
            icon = CreateIcon(width, height, bgra);
            if (icon == 0)
            {
                return false;
            }
        }

        _ = UnsafeNativeMethods.SendMessage(Handle, Win32.WmSetIcon, Win32.IconBig, icon);
        _ = UnsafeNativeMethods.SendMessage(Handle, Win32.WmSetIcon, Win32.IconSmall, icon);
        ReleaseOwnedIcon();
        _ownedIcon = icon;
        return true;
    }

    /// <summary>Creates an icon from straight-alpha pixels.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="bgra">The pixels, top row first.</param>
    /// <returns>The icon, or zero on failure.</returns>
    private static nint CreateIcon(int width, int height, byte[] bgra)
    {
        BitmapInfoHeader header = new()
        {
            Size = (uint)sizeof(BitmapInfoHeader),
            Width = width,
            Height = -height,
            Planes = 1,
            BitCount = (ushort)IconBitsPerPixel,
            Compression = Win32.BiRgb,
        };
        var color = UnsafeNativeMethods.CreateDIBSection(0, &header, Win32.DibRgbColors, out var bits, 0, 0);
        if (color == 0 || bits == 0)
        {
            return 0;
        }

        bgra.AsSpan(0, Math.Min(bgra.Length, checked(width * height * BytesPerPixel))).CopyTo(new(bits.ToPointer(), checked(width * height * BytesPerPixel)));
        var mask = UnsafeNativeMethods.CreateBitmap(width, height, 1, 1, null);
        IconInfo info = new() { IsIcon = 1, Mask = mask, Color = color };
        var icon = mask == 0 ? 0 : UnsafeNativeMethods.CreateIconIndirect(&info);
        _ = UnsafeNativeMethods.DeleteObject(color);
        if (mask != 0)
        {
            _ = UnsafeNativeMethods.DeleteObject(mask);
        }

        return icon;
    }

    /// <summary>Destroys the icon this window created.</summary>
    private void ReleaseOwnedIcon()
    {
        if (_ownedIcon == 0)
        {
            return;
        }

        _ = UnsafeNativeMethods.DestroyIcon(_ownedIcon);
        _ownedIcon = 0;
    }

    /// <summary>Reads the outer rectangle of the normal placement of the window in screen pixels.</summary>
    /// <param name="rect">Receives the rectangle.</param>
    /// <returns>Whether the rectangle could be read.</returns>
    private bool TryGetNormalRect(out NativeRect rect)
    {
        rect = default;
        if (!IsNonNormal())
        {
            NativeRect outer = default;
            if (UnsafeNativeMethods.GetWindowRect(Handle, &outer) == 0)
            {
                return false;
            }

            rect = outer;
            return true;
        }

        NativeWindowPlacement placement = new() { Length = (uint)sizeof(NativeWindowPlacement) };
        if (UnsafeNativeMethods.GetWindowPlacement(Handle, &placement) == 0)
        {
            return false;
        }

        // GetWindowPlacement reports a window that is not a tool window relative to the work area, not to the screen.
        var offset = WorkspaceOffset();
        var normal = placement.NormalPosition;
        normal.Left += offset.X;
        normal.Right += offset.X;
        normal.Top += offset.Y;
        normal.Bottom += offset.Y;
        rect = normal;
        return true;
    }

    /// <summary>Reads the offset between work-area coordinates and screen coordinates for the window.</summary>
    /// <returns>The offset, which is zero for a tool window.</returns>
    private NativePoint WorkspaceOffset()
    {
        if ((ReadStyle(ExtendedStyleIndex) & Win32.ExToolWindow) != 0)
        {
            return default;
        }

        var monitor = UnsafeNativeMethods.MonitorFromWindow(Handle, Win32.MonitorNearest);
        MonitorInfo info = new() { Size = (uint)sizeof(MonitorInfo) };
        var known = monitor != 0 && UnsafeNativeMethods.GetMonitorInfo(monitor, &info) != 0;
        return known ? new() { X = info.Work.Left - info.Monitor.Left, Y = info.Work.Top - info.Monitor.Top } : default;
    }

    /// <summary>Measures the frame around the client area for the current style and DPI.</summary>
    /// <returns>The width and height of the frame in physical pixels.</returns>
    private NativePoint FrameSize()
    {
        if (_customFrame is { } custom)
        {
            return WindowsChromeFrame.FrameSize(custom.NonClientFrameEdges, SizingBorder(Scale));
        }

        NativeRect rect = default;
        var dpi = (uint)Math.Round(Scale * Win32.DefaultDpi);
        _ = UnsafeNativeMethods.AdjustWindowRectExForDpi(&rect, (uint)ReadStyle(StyleIndex), 0, (uint)ReadStyle(ExtendedStyleIndex), dpi);
        return new() { X = rect.Width, Y = rect.Height };
    }

    /// <summary>Reads the style or extended style bits of the window.</summary>
    /// <param name="index">GWL_STYLE or GWL_EXSTYLE.</param>
    /// <returns>The bits.</returns>
    private nint ReadStyle(int index) =>
        IntPtr.Size == sizeof(long) ? UnsafeNativeMethods.GetWindowLongPtr64(Handle, index) : UnsafeNativeMethods.GetWindowLong32(Handle, index);
}
