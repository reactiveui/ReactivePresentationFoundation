// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Makes the Win32 calls of the child window manager.</summary>
internal sealed unsafe class Win32ChildApi : IWindowsChildApi
{
    /// <summary>The style index GWL_STYLE.</summary>
    private const int StyleIndex = -16;

    /// <summary>The flag that posts the move to the thread of the window (SWP_ASYNCWINDOWPOS).</summary>
    private const uint AsyncWindowPos = 0x4000;

    /// <summary>The flag that keeps the z-order (SWP_NOZORDER).</summary>
    private const uint NoZOrder = 0x0004;

    /// <summary>The flag that stops the system from copying old pixels (SWP_NOCOPYBITS).</summary>
    private const uint NoCopyBits = 0x0100;

    /// <summary>The flag that keeps the window inactive (SWP_NOACTIVATE).</summary>
    private const uint NoActivate = 0x0010;

    /// <summary>The command that hides a window (SW_HIDE).</summary>
    private const int ShowHide = 0;

    /// <summary>The command that shows a window without activating it (SW_SHOWNA).</summary>
    private const int ShowNoActivate = 8;

    /// <inheritdoc/>
    public bool IsWindow(nint window) => UnsafeNativeMethods.IsWindow(window) != 0;

    /// <inheritdoc/>
    public nint GetParent(nint window) => UnsafeNativeMethods.GetParent(window);

    /// <inheritdoc/>
    public void SetParent(nint window, nint parent) => _ = UnsafeNativeMethods.SetParent(window, parent);

    /// <inheritdoc/>
    public nint ReadStyle(nint window) =>
        IntPtr.Size == sizeof(long) ? UnsafeNativeMethods.GetWindowLongPtr64(window, StyleIndex) : UnsafeNativeMethods.GetWindowLong32(window, StyleIndex);

    /// <inheritdoc/>
    public bool TryGetSize(nint window, out int width, out int height)
    {
        NativeRect rect = default;
        var read = UnsafeNativeMethods.GetWindowRect(window, &rect) != 0;
        width = read ? rect.Width : 0;
        height = read ? rect.Height : 0;
        return read;
    }

    /// <inheritdoc/>
    public void SetBounds(nint window, int x, int y, int width, int height) =>
        _ = UnsafeNativeMethods.SetWindowPos(window, 0, x, y, width, height, AsyncWindowPos | NoZOrder | NoCopyBits | NoActivate);

    /// <inheritdoc/>
    public bool SetRegion(nint window, int x, int y, int width, int height)
    {
        var region = UnsafeNativeMethods.CreateRectRgn(x, y, x + width, y + height);
        if (region == 0)
        {
            return false;
        }

        if (UnsafeNativeMethods.SetWindowRgn(window, region, 1) != 0)
        {
            return true;
        }

        _ = UnsafeNativeMethods.DeleteObject(region);
        return false;
    }

    /// <inheritdoc/>
    public void ClearRegion(nint window) => _ = UnsafeNativeMethods.SetWindowRgn(window, 0, 1);

    /// <inheritdoc/>
    public void Show(nint window, bool visible) => _ = UnsafeNativeMethods.PostShowWindow(window, visible ? ShowNoActivate : ShowHide);

    /// <inheritdoc/>
    public void Enable(nint window, bool enabled) => _ = UnsafeNativeMethods.EnableWindow(window, enabled ? 1 : 0);

    /// <inheritdoc/>
    public void SetFocus(nint window) => _ = UnsafeNativeMethods.SetFocus(window);

    /// <inheritdoc/>
    public bool HasFocus(nint window)
    {
        var focus = UnsafeNativeMethods.GetFocus();
        return focus != 0 && (focus == window || UnsafeNativeMethods.IsChild(window, focus) != 0);
    }

    /// <inheritdoc/>
    public bool IsOwnThread(nint window)
    {
        uint process = 0;
        var thread = UnsafeNativeMethods.GetWindowThreadProcessId(window, &process);
        return thread == UnsafeNativeMethods.GetCurrentThreadId() && process == (uint)Environment.ProcessId;
    }

    /// <inheritdoc/>
    public bool Subclass(nint window, nuint reference) =>
        UnsafeNativeMethods.SetWindowSubclass(window, &WindowsChildWindows.SubclassProcedure, WindowsChildWindows.SubclassIdentifier, reference) != 0;

    /// <inheritdoc/>
    public void RemoveSubclass(nint window) =>
        _ = UnsafeNativeMethods.RemoveWindowSubclass(window, &WindowsChildWindows.SubclassProcedure, WindowsChildWindows.SubclassIdentifier);

    /// <inheritdoc/>
    public nint DefaultProcedure(nint window, uint message, nuint wordParameter, nint longParameter) =>
        UnsafeNativeMethods.DefSubclassProc(window, message, wordParameter, longParameter);
}
