// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Provides the host's window services over Win32.</summary>
internal sealed class WindowsNativeWindowBackend : INativeWindowBackend, IHiddenNativeWindowBackend, IWin32OwnedHiddenWindowBackend,
    IWin32WindowHandleProvider, IWin32WindowOwnerBackend, INativeWindowSizeConstraintsBackend, INativeWindowResizeBackend, INativeCursorBackend, INativeWindowStateBackend, IDisposable
{
    /// <summary>The status for an unknown window handle.</summary>
    private const int InvalidHandle = -1;

    /// <summary>The status for an incompatible packet version or size.</summary>
    private const int IncompatibleAbi = -2;

    /// <summary>The status when a clipboard operation fails.</summary>
    private const int ClipboardFailed = -2;

    /// <summary>The status when a native owner change fails.</summary>
    private const int OwnerChangeFailed = -2;

    /// <summary>The size of a pointer on 64-bit Windows.</summary>
    private const int Pointer64Size = 8;

    /// <summary>The status when a feature is unavailable.</summary>
    private const int Unsupported = -4;

    /// <summary>The popup capability for popups placed in screen coordinates.</summary>
    private const int ScreenPopups = 1;

    /// <summary>The ordered input packet version this backend writes.</summary>
    private const uint InputVersion = 1;

    /// <summary>The ordered input packet size in bytes.</summary>
    private const uint InputPacketSize = 48;

    /// <summary>Maps window handles to windows.</summary>
    private readonly Dictionary<ulong, WindowsWindow> _windows = [];

    /// <summary>The clipboard service.</summary>
    private readonly WindowsClipboard _clipboard = new();

    /// <summary>The next window handle.</summary>
    private ulong _nextHandle = 1;

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var window in _windows.Values)
        {
            window.Dispose();
        }

        _windows.Clear();
    }

    /// <inheritdoc />
    public int IsMainThread() => 1;

    /// <inheritdoc />
    public IntPtr GetWindowHandle(ulong handle) =>
        _windows.TryGetValue(handle, out var window) && window.IsOpen ? window.Handle : IntPtr.Zero;

    /// <inheritdoc />
    public void SetSizeConstraints(ulong handle, double minWidth, double minHeight, double maxWidth, double maxHeight)
    {
        if (!_windows.TryGetValue(handle, out var window) || !window.IsOpen)
        {
            return;
        }

        window.SetSizeConstraints(minWidth, minHeight, maxWidth, maxHeight);
    }

    /// <inheritdoc />
    public bool SetCursor(ulong handle, CursorType type, byte[] customCursor) =>
        _windows.TryGetValue(handle, out var window) && window.IsOpen && window.SetCursor(type, customCursor);

    /// <inheritdoc />
    public WindowState GetWindowState(ulong handle) => _windows.TryGetValue(handle, out var window) ? window.State() : WindowState.Normal;

    /// <inheritdoc />
    public void SetWindowState(ulong handle, WindowState state)
    {
        if (!_windows.TryGetValue(handle, out var window) || !window.IsOpen)
        {
            return;
        }

        window.SetState(state);
    }

    /// <inheritdoc />
    public bool BeginMove(ulong handle) => _windows.TryGetValue(handle, out var window) && window.IsOpen && window.BeginMove();

    /// <inheritdoc />
    public void SetRequestedSize(ulong handle, double width, double height)
    {
        if (!_windows.TryGetValue(handle, out var window) || !window.IsOpen)
        {
            return;
        }

        window.SetRequestedSize(width, height);
    }

    /// <inheritdoc />
    public int SetOwner(ulong identity, nint owner)
    {
        if (!_windows.TryGetValue(identity, out var window) || !window.IsOpen || window.Handle == 0)
        {
            return InvalidHandle;
        }

        const int ownerIndex = -8; // GWLP_HWNDPARENT
        var previous = IntPtr.Size == Pointer64Size
            ? UnsafeNativeMethods.SetWindowLongPtr64(window.Handle, ownerIndex, owner)
            : UnsafeNativeMethods.SetWindowLong32(window.Handle, ownerIndex, owner);
        var error = Marshal.GetLastPInvokeError();
        return previous == 0 && error != 0 ? OwnerChangeFailed : 0;
    }

    /// <inheritdoc />
    public ulong Create(ReadOnlySpan<byte> title, uint width, uint height) => CreateWindow(title, width, height, show: true);

    /// <inheritdoc />
    public ulong CreateHidden(ReadOnlySpan<byte> title, uint width, uint height) => CreateWindow(title, width, height, show: false);

    /// <inheritdoc />
    public ulong CreateHiddenOwned(ReadOnlySpan<byte> title, uint width, uint height, nint owner) => CreateWindow(title, width, height, show: false, owner);

    /// <inheritdoc />
    public int ShowPrepared(ulong handle)
    {
        if (!_windows.TryGetValue(handle, out var window) || !window.IsOpen || window.Handle == 0)
        {
            return InvalidHandle;
        }

        window.Show();
        return window.IsOpen && window.Handle != 0 ? 0 : InvalidHandle;
    }

    /// <inheritdoc />
    public int SetIconPath(ulong handle, ReadOnlySpan<byte> path)
    {
        if (!_windows.TryGetValue(handle, out var window))
        {
            return InvalidHandle;
        }

        return window.SetIconFrom(Encoding.UTF8.GetString(path)) ? 0 : Unsupported;
    }

    /// <inheritdoc />
    public int Poll(ulong handle, out NativeWindowState state)
    {
        if (!_windows.TryGetValue(handle, out var window))
        {
            state = default;
            return InvalidHandle;
        }

        WindowsWindow.PumpMessages();
        window.GetClientSize(out var width, out var height);
        state = new()
        {
            Width = (uint)Math.Max(width, 0),
            Height = (uint)Math.Max(height, 0),
            MouseX = window.PointerX,
            MouseY = window.PointerY,
            LeftButton = window.LeftButtonDown ? 1U : 0U,
            Open = window.IsOpen ? 1U : 0U,
        };
        return 0;
    }

    /// <inheritdoc />
    public int Present(ulong handle, nint pixels, ulong count, uint width, uint height)
    {
        if (!_windows.TryGetValue(handle, out var window))
        {
            return InvalidHandle;
        }

        if (count != (ulong)width * height)
        {
            return IncompatibleAbi;
        }

        return window.Present(pixels, checked((int)width), checked((int)height)) ? 0 : InvalidHandle;
    }

    /// <inheritdoc />
    public int Close(ulong handle)
    {
        if (!_windows.Remove(handle, out var window))
        {
            return InvalidHandle;
        }

        window.Dispose();
        return 0;
    }

    /// <inheritdoc />
    public int SetTopmost(ulong handle, uint topmost)
    {
        if (!_windows.TryGetValue(handle, out var window))
        {
            return InvalidHandle;
        }

        window.SetTopmost(topmost != 0);
        return 0;
    }

    /// <inheritdoc />
    public int NextEvent(ulong handle, uint version, uint size, out NativeWindowEvent input)
    {
        input = default;
        if (version != InputVersion || size != InputPacketSize)
        {
            return IncompatibleAbi;
        }

        if (!_windows.TryGetValue(handle, out var window))
        {
            return InvalidHandle;
        }

        var status = window.Input.TryDequeue(out var packet);
        if (status == 1)
        {
            input = ToNative(packet);
        }

        return status;
    }

    /// <inheritdoc />
    public int IsActive(ulong handle)
    {
        if (!_windows.TryGetValue(handle, out var window))
        {
            return InvalidHandle;
        }

        return window.IsActive ? 1 : 0;
    }

    /// <inheritdoc />
    public int SupportsPopup(ulong owner) => _windows.ContainsKey(owner) ? ScreenPopups : 0;

    /// <inheritdoc />
    public int CreatePopup(ulong owner, ReadOnlySpan<byte> title, uint version, uint size, NativePopupConfiguration configuration, out ulong handle)
    {
        handle = 0;
        if (!_windows.TryGetValue(owner, out var ownerWindow))
        {
            return InvalidHandle;
        }

        var popup = WindowsWindow.CreatePopup(ownerWindow, ToPhysical(ownerWindow, configuration), configuration.Activate != 0);
        handle = _nextHandle++;
        _windows[handle] = popup;
        return 0;
    }

    /// <inheritdoc />
    public int ConfigurePopup(ulong handle, uint version, uint size, NativePopupConfiguration configuration)
    {
        if (!_windows.TryGetValue(handle, out var popup))
        {
            return InvalidHandle;
        }

        popup.MoveTo(ToPhysical(popup, configuration));
        return 0;
    }

    /// <inheritdoc />
    public int GetGeometry(ulong handle, uint version, uint size, out NativeWindowGeometry geometry)
    {
        geometry = default;
        if (!_windows.TryGetValue(handle, out var window))
        {
            return InvalidHandle;
        }

        var scale = window.Scale;
        var origin = window.ClientOrigin();
        window.GetClientSize(out var width, out var height);
        var work = window.WorkArea();
        geometry = new()
        {
            Version = version,
            ClientX = origin.X / scale,
            ClientY = origin.Y / scale,
            ClientWidth = width / scale,
            ClientHeight = height / scale,
            WorkX = work.Left / scale,
            WorkY = work.Top / scale,
            WorkWidth = work.Width / scale,
            WorkHeight = work.Height / scale,
            Scale = scale,
        };
        return 0;
    }

    /// <inheritdoc />
    public int GetSystemScale(out double pixelsPerDip)
    {
        pixelsPerDip = WindowsWindow.SystemScale();
        return 0;
    }

    /// <inheritdoc />
    public int GetClipboard(out byte[]? packet)
    {
        var records = _clipboard.Get();
        packet = records is null ? null : ClipboardPacket.Encode(records);
        return records is null ? ClipboardFailed : 0;
    }

    /// <inheritdoc />
    public int SetClipboard(ReadOnlySpan<byte> packet, bool persist)
    {
        var records = ClipboardPacket.Decode(packet);
        if (records is null)
        {
            return InvalidHandle;
        }

        return _clipboard.Set(records) ? 0 : ClipboardFailed;
    }

    /// <inheritdoc />
    public int ClearClipboard() => _clipboard.Clear() ? 0 : ClipboardFailed;

    /// <summary>Converts a popup rectangle in logical screen units to physical pixels.</summary>
    /// <param name="window">The window whose monitor scale applies.</param>
    /// <param name="configuration">The placement.</param>
    /// <returns>The rectangle in physical pixels.</returns>
    private static NativeRect ToPhysical(WindowsWindow window, NativePopupConfiguration configuration)
    {
        var scale = window.Scale;
        var left = (int)Math.Round(configuration.X * scale);
        var top = (int)Math.Round(configuration.Y * scale);
        return new NativeRect
        {
            Left = left,
            Top = top,
            Right = left + Math.Max(1, (int)Math.Round(configuration.Width * scale)),
            Bottom = top + Math.Max(1, (int)Math.Round(configuration.Height * scale)),
        };
    }

    /// <summary>Converts a queued packet to the host's native packet.</summary>
    /// <param name="packet">The queued packet.</param>
    /// <returns>The native packet.</returns>
    private static NativeWindowEvent ToNative(InputPacket packet) => new()
    {
        Version = InputVersion,
        Category = packet.Category,
        Kind = packet.Kind,
        Key = packet.Key,
        Scalar = packet.Scalar,
        Modifiers = packet.Modifiers,
        Repeat = packet.Repeat,
        X = packet.X,
        Y = packet.Y,
        Button = packet.Button,
        Horizontal = packet.Horizontal,
        Vertical = packet.Vertical,
    };

    /// <summary>Creates and registers a top-level window.</summary>
    /// <param name="title">The UTF-8 title.</param>
    /// <param name="width">The client width.</param>
    /// <param name="height">The client height.</param>
    /// <param name="show">Whether to show it immediately.</param>
    /// <param name="owner">The owner HWND.</param>
    /// <returns>The window identity.</returns>
    private ulong CreateWindow(ReadOnlySpan<byte> title, uint width, uint height, bool show, nint owner = 0)
    {
        var window = WindowsWindow.Create(Encoding.UTF8.GetString(title), checked((int)width), checked((int)height), show, owner);
        try
        {
            var handle = _nextHandle++;
            _windows.Add(handle, window);
            return handle;
        }
        catch
        {
            window.Dispose();
            throw;
        }
    }
}
