// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The Win32 implementation of <see cref="IWindowsSystemMenuApi"/>.</summary>
internal sealed unsafe class Win32SystemMenuApi : IWindowsSystemMenuApi
{
    /// <summary>The <c>GWL_STYLE</c> index.</summary>
    private const int StyleIndex = -16;

    /// <summary>The <c>MF_ENABLED | MF_BYCOMMAND</c> flags.</summary>
    private const uint ItemEnabled = 0x0000;

    /// <summary>The <c>MF_GRAYED | MF_DISABLED | MF_BYCOMMAND</c> flags.</summary>
    private const uint ItemDisabled = 0x0003;

    /// <summary>The <c>SW_SHOWMINIMIZED</c> show command.</summary>
    private const uint ShowMinimized = 2;

    /// <summary>The <c>SW_SHOWMAXIMIZED</c> show command.</summary>
    private const uint ShowMaximized = 3;

    /// <summary>The <c>TPM_LEFTBUTTON | TPM_RIGHTBUTTON | TPM_RETURNCMD</c> options.</summary>
    private const uint TrackOptions = 0x0102;

    /// <summary>Gets the shared instance.</summary>
    internal static Win32SystemMenuApi Instance { get; } = new();

    /// <inheritdoc />
    public uint ReadStyle(nint window) => (uint)(nint.Size == sizeof(long)
        ? UnsafeNativeMethods.GetWindowLongPtr64(window, StyleIndex)
        : UnsafeNativeMethods.GetWindowLong32(window, StyleIndex));

    /// <inheritdoc />
    public void WriteStyle(nint window, uint style) => _ = nint.Size == sizeof(long)
        ? UnsafeNativeMethods.SetWindowLongPtr64(window, StyleIndex, (nint)style)
        : UnsafeNativeMethods.SetWindowLong32(window, StyleIndex, (nint)style);

    /// <inheritdoc />
    public WindowState ReadState(nint window)
    {
        NativeWindowPlacement placement = new() { Length = (uint)sizeof(NativeWindowPlacement) };

        // A failed call leaves the show command at zero, which is the normal state.
        _ = UnsafeNativeMethods.GetWindowPlacement(window, &placement);
        return placement.ShowCommand switch
        {
            ShowMinimized => WindowState.Minimized,
            ShowMaximized => WindowState.Maximized,
            _ => WindowState.Normal,
        };
    }

    /// <inheritdoc />
    public nint GetMenu(nint window) => UnsafeNativeMethods.GetSystemMenu(window, 0);

    /// <inheritdoc />
    public void SetItemEnabled(nint menu, uint command, bool enabled) =>
        _ = UnsafeNativeMethods.EnableMenuItem(menu, command, enabled ? ItemEnabled : ItemDisabled);

    /// <inheritdoc />
    public uint Track(nint window, nint menu, int x, int y) => UnsafeNativeMethods.TrackPopupMenuEx(menu, TrackOptions, x, y, window, 0);

    /// <inheritdoc />
    public void PostCommand(nint window, uint command) => _ = UnsafeNativeMethods.PostMessage(window, WindowsSystemMenuTable.SystemCommandMessage, command, 0);
}
