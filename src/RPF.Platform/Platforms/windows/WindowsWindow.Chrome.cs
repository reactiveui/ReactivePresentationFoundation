// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Window.cs (OnWindowStyleChanged, OnResizeModeChanged, OnShowInTaskbarChanged, SetTaskbarStatus).
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Applies the border style, resize mode, taskbar button and per-pixel alpha of the window.</summary>
internal sealed unsafe partial class WindowsWindow
{
    /// <summary>The GWLP_HWNDPARENT index, which names the owner of a top-level window.</summary>
    private const int OwnerIndex = -8;

    /// <summary>The status when the owner could not be changed.</summary>
    private const int OwnerChangeFailed = -2;

    /// <summary>The SWP_FRAMECHANGED flag, which makes Windows recalculate the non-client area.</summary>
    private const uint SwpFrameChanged = 0x0020;

    /// <summary>The SWP_SHOWWINDOW flag.</summary>
    private const uint SwpShowWindow = 0x0040;

    /// <summary>The SWP_HIDEWINDOW flag.</summary>
    private const uint SwpHideWindow = 0x0080;

    /// <summary>The SWP_NOSENDCHANGING flag, which keeps the window from receiving WM_WINDOWPOSCHANGING.</summary>
    private const uint SwpNoSendChanging = 0x0400;

    /// <summary>The AC_SRC_OVER blend operation.</summary>
    private const byte SourceOver = 0;

    /// <summary>The AC_SRC_ALPHA format of the pixels.</summary>
    private const byte SourceAlphaFormat = 1;

    /// <summary>The ULW_ALPHA flag.</summary>
    private const uint UpdateLayeredAlpha = 2;

    /// <summary>The opaque value of a constant alpha.</summary>
    private const byte OpaqueAlpha = 255;

    /// <summary>The invisible window that owns windows without a taskbar button, shared by this thread's windows.</summary>
    private static nint _taskbarOwner;

    /// <summary>The chrome of the window.</summary>
    private NativeWindowChrome _chrome = new(WindowStyle.SingleBorderWindow, ResizeMode.CanResize, true, false);

    /// <summary>The owner an application set, or zero.</summary>
    private nint _explicitOwner;

    /// <summary>Gets whether the window has per-pixel alpha.</summary>
    internal bool IsTransparent => _chrome.AllowsTransparency;

    /// <summary>Changes the owner of the window, which a window without a taskbar button replaces by an invisible owner when it has none.</summary>
    /// <param name="owner">The owner an application chose, or zero.</param>
    /// <returns>Zero on success or a negative error.</returns>
    internal int SetOwnerWindow(nint owner)
    {
        _explicitOwner = owner;
        return ApplyOwner();
    }

    /// <summary>Changes the chrome of the window and redraws its frame.</summary>
    /// <param name="chrome">The new chrome, whose transparency is ignored because it is fixed at creation.</param>
    internal void SetChrome(NativeWindowChrome chrome)
    {
        if (Handle == 0)
        {
            return;
        }

        SetFrame(chrome.Frame);
        var taskbarChanged = chrome.ShowInTaskbar != _chrome.ShowInTaskbar;
        _chrome = chrome with { AllowsTransparency = _chrome.AllowsTransparency };
        if (!taskbarChanged)
        {
            ApplyStyles();
            return;
        }

        ChangeTaskbarButton();
    }

    /// <summary>Gets the invisible window that owns windows without a taskbar button, creating it on first use.</summary>
    /// <returns>The window handle.</returns>
    private static nint TaskbarOwner()
    {
        if (_taskbarOwner == 0)
        {
            _taskbarOwner = CreateHiddenOwner();
        }

        return _taskbarOwner;
    }

    /// <summary>Changes the owner and the styles of a window whose taskbar button appears or disappears.</summary>
    private void ChangeTaskbarButton()
    {
        const uint Flags = Win32.SwpNoMove | Win32.SwpNoSize | Win32.SwpNoZOrder | Win32.SwpNoActivate | SwpNoSendChanging;
        var visible = UnsafeNativeMethods.IsWindowVisible(Handle) != 0;

        // Windows only changes the taskbar button of a window that is hidden while its owner and style change.
        if (visible)
        {
            _ = UnsafeNativeMethods.SetWindowPos(Handle, 0, 0, 0, 0, 0, Flags | SwpHideWindow);
        }

        ApplyStyles();
        _ = ApplyOwner();
        if (!visible)
        {
            return;
        }

        _ = UnsafeNativeMethods.SetWindowPos(Handle, 0, 0, 0, 0, 0, Flags | SwpShowWindow);
    }

    /// <summary>Replaces the styles the chrome controls and redraws the frame, keeping the other style bits.</summary>
    private void ApplyStyles()
    {
        var (style, extended) = WindowsChromeStyles.Compute(_chrome);
        var currentStyle = (uint)ReadStyle(StyleIndex);
        var currentExtended = (uint)ReadStyle(ExtendedStyleIndex);
        WriteStyle(StyleIndex, (currentStyle & ~WindowsChromeStyles.ManagedStyle) | (style & WindowsChromeStyles.ManagedStyle));
        WriteStyle(ExtendedStyleIndex, (currentExtended & ~WindowsChromeStyles.ManagedExtendedStyle) | (extended & WindowsChromeStyles.ManagedExtendedStyle));
        _ = UnsafeNativeMethods.SetWindowPos(Handle, 0, 0, 0, 0, 0, Win32.SwpNoMove | Win32.SwpNoSize | Win32.SwpNoZOrder | Win32.SwpNoActivate | SwpFrameChanged);
    }

    /// <summary>Writes the style or extended style bits of the window.</summary>
    /// <param name="index">GWL_STYLE or GWL_EXSTYLE.</param>
    /// <param name="value">The bits.</param>
    private void WriteStyle(int index, uint value) => _ = IntPtr.Size == sizeof(long)
        ? UnsafeNativeMethods.SetWindowLongPtr64(Handle, index, (nint)value)
        : UnsafeNativeMethods.SetWindowLong32(Handle, index, (nint)value);

    /// <summary>Sets the owner window: the owner an application chose, else the invisible owner of a window without a taskbar button.</summary>
    /// <returns>Zero on success or a negative error.</returns>
    private int ApplyOwner()
    {
        if (Handle == 0)
        {
            return OwnerChangeFailed;
        }

        var owner = _explicitOwner;
        if (owner == 0 && !_chrome.ShowInTaskbar)
        {
            owner = TaskbarOwner();
        }

        var previous = IntPtr.Size == sizeof(long)
            ? UnsafeNativeMethods.SetWindowLongPtr64(Handle, OwnerIndex, owner)
            : UnsafeNativeMethods.SetWindowLong32(Handle, OwnerIndex, owner);
        return previous == 0 && Marshal.GetLastPInvokeError() != 0 ? OwnerChangeFailed : 0;
    }

    /// <summary>Shows the stored frame, which has premultiplied alpha, as the content of a layered window.</summary>
    /// <returns>Whether the frame was shown.</returns>
    private bool PaintLayered()
    {
        if (_frame.Length == 0 || Handle == 0)
        {
            return false;
        }

        var screen = UnsafeNativeMethods.GetDC(0);
        var memory = UnsafeNativeMethods.CreateCompatibleDC(screen);
        BitmapInfoHeader header = new()
        {
            Size = (uint)sizeof(BitmapInfoHeader),
            Width = _frameWidth,
            Height = -_frameHeight,
            Planes = 1,
            BitCount = BitsPerPixel,
            Compression = Win32.BiRgb,
        };
        var bitmap = UnsafeNativeMethods.CreateDIBSection(screen, &header, Win32.DibRgbColors, out var bits, 0, 0);
        try
        {
            if (memory == 0 || bitmap == 0 || bits == 0)
            {
                return false;
            }

            _frame.AsSpan().CopyTo(new(bits.ToPointer(), _frame.Length));
            var previous = UnsafeNativeMethods.SelectObject(memory, bitmap);
            NativePoint size = new() { X = _frameWidth, Y = _frameHeight };
            NativePoint source = default;
            BlendFunction blend = new() { Operation = SourceOver, SourceAlpha = OpaqueAlpha, AlphaFormat = SourceAlphaFormat };
            var shown = UnsafeNativeMethods.UpdateLayeredWindow(Handle, screen, null, &size, memory, &source, 0, &blend, UpdateLayeredAlpha) != 0;
            _ = UnsafeNativeMethods.SelectObject(memory, previous);
            return shown;
        }
        finally
        {
            if (bitmap != 0)
            {
                _ = UnsafeNativeMethods.DeleteObject(bitmap);
            }

            if (memory != 0)
            {
                _ = UnsafeNativeMethods.DeleteDC(memory);
            }

            _ = UnsafeNativeMethods.ReleaseDC(0, screen);
        }
    }
}
