// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using AppKit;
using CoreGraphics;

namespace RPF.Platform.MacOS;

/// <summary>Provides the host's window services over Cocoa.</summary>
internal sealed partial class MacNativeWindowBackend : INativeWindowBackend, IInputSuppressionBackend, IDialogModalBackend, INativeCursorBackend, INativeWindowStateBackend, IDisposable
{
    /// <summary>The status for an unknown window handle.</summary>
    private const int InvalidHandle = -1;

    /// <summary>The status for an incompatible packet version or size.</summary>
    private const int IncompatibleAbi = -2;

    /// <summary>The status when a clipboard operation fails.</summary>
    private const int ClipboardFailed = -2;

    /// <summary>The status when a feature is unavailable.</summary>
    private const int Unsupported = -4;

    /// <summary>The popup capability for popups placed in screen coordinates.</summary>
    private const int ScreenPopups = 1;

    /// <summary>The ordered input packet version this backend writes.</summary>
    private const uint InputVersion = 1;

    /// <summary>The ordered input packet size in bytes.</summary>
    private const uint InputPacketSize = 48;

    /// <summary>Maps window handles to windows.</summary>
    private readonly Dictionary<ulong, MacWindow> _windows = [];

    /// <summary>The next window handle.</summary>
    private ulong _nextHandle = 1;

    /// <inheritdoc />
    public void Dispose()
    {
        _inputSources?.Dispose();
        foreach (var window in _windows.Values)
        {
            window.Dispose();
        }

        _windows.Clear();
    }

    /// <inheritdoc />
    public int IsMainThread() => Environment.CurrentManagedThreadId == 1 || NSThreadIsMain() ? 1 : 0;

    /// <inheritdoc />
    public IDisposable? EnterDialogModal(ulong handle) =>
        _windows.TryGetValue(handle, out var window) && window.IsOpen ? window.EnterDialogModal() : null;

    /// <inheritdoc />
    public void SetInputSuppressed(ulong handle, bool suppressed)
    {
        if (!_windows.TryGetValue(handle, out var window))
        {
            return;
        }

        window.Input.SetSuppressed(suppressed);
    }

    /// <inheritdoc />
    public ulong Create(ReadOnlySpan<byte> title, uint width, uint height)
    {
        var window = MacWindow.Create(Encoding.UTF8.GetString(title), checked((int)width), checked((int)height));
        var handle = _nextHandle++;
        _windows[handle] = window;
        return handle;
    }

    /// <inheritdoc />
    public int SetIconPath(ulong handle, ReadOnlySpan<byte> path) => _windows.ContainsKey(handle) ? 0 : InvalidHandle;

    /// <inheritdoc />
    public int Poll(ulong handle, out NativeWindowState state)
    {
        if (!_windows.TryGetValue(handle, out var window))
        {
            state = default;
            return InvalidHandle;
        }

        MacWindow.PumpEvents();
        window.GetClientSize(out var width, out var height);
        var scale = window.Scale;
        state = new()
        {
            Width = (uint)Math.Max(width * scale, 0),
            Height = (uint)Math.Max(height * scale, 0),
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
    public bool SetCursor(ulong handle, CursorType type, byte[] customCursor)
    {
        if (!_windows.TryGetValue(handle, out var window))
        {
            return false;
        }

        if (MacCursorRules.TryDecodeCustom(customCursor, out var decoded) && window.SetCustomCursor(decoded))
        {
            return true;
        }

        window.SetCursor(customCursor.Length == 0 ? type : CursorType.Arrow);
        return customCursor.Length == 0;
    }

    /// <inheritdoc />
    public WindowState GetWindowState(ulong handle) => _windows.TryGetValue(handle, out var window) ? window.State() : WindowState.Normal;

    /// <inheritdoc />
    public void SetWindowState(ulong handle, WindowState state)
    {
        if (!_windows.TryGetValue(handle, out var window))
        {
            return;
        }

        window.SetState(state);
    }

    /// <inheritdoc />
    public bool BeginMove(ulong handle) => _windows.TryGetValue(handle, out var window) && window.BeginMove();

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

        var popup = MacWindow.CreatePopup(ownerWindow, ToBounds(configuration));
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

        popup.MoveTo(ToBounds(configuration));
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

        window.GetClientSize(out var width, out var height);
        var origin = window.ClientOrigin();
        var work = window.WorkArea();
        geometry = new()
        {
            Version = version,
            ClientX = origin.X,
            ClientY = origin.Y,
            ClientWidth = width,
            ClientHeight = height,
            WorkX = work.X,
            WorkY = work.Y,
            WorkWidth = work.Width,
            WorkHeight = work.Height,
            Scale = window.Scale,
        };
        return 0;
    }

    /// <inheritdoc />
    public int GetSystemScale(out double pixelsPerDip)
    {
        pixelsPerDip = MacWindow.SystemScale();
        return 0;
    }

    /// <inheritdoc />
    public int GetClipboard(out byte[]? packet)
    {
        var records = MacClipboard.Get();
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

        return MacClipboard.Set(records) ? 0 : ClipboardFailed;
    }

    /// <inheritdoc />
    public int ClearClipboard() => MacClipboard.Clear() ? 0 : ClipboardFailed;

    /// <summary>Resolves an open managed host owned by this backend to its Cocoa window.</summary>
    /// <param name="host">The managed presentation host.</param>
    /// <returns>The Cocoa owner, or null when the host does not belong to this backend.</returns>
    internal NSWindow? GetCocoaWindow(PlatformWpfWindow host)
    {
        var handle = host.GetBackendHandle(this);
        return handle != 0 && _windows.TryGetValue(handle, out var window) ? window.CocoaWindow : null;
    }

    /// <summary>Reports whether the calling thread is the Cocoa main thread.</summary>
    /// <returns>Whether it is the main thread.</returns>
    private static bool NSThreadIsMain() => Foundation.NSThread.IsMain;

    /// <summary>Converts a popup placement to a rectangle in logical screen points.</summary>
    /// <param name="configuration">The placement.</param>
    /// <returns>The rectangle.</returns>
    private static CGRect ToBounds(NativePopupConfiguration configuration) =>
        new(configuration.X, configuration.Y, Math.Max(1, configuration.Width), Math.Max(1, configuration.Height));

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
        Device = packet.Device,
        PointerId = packet.PointerId,
        Pressure = packet.Pressure,
        TiltX = packet.TiltX,
        TiltY = packet.TiltY,
        PenFlags = packet.PenFlags,
        ContactWidth = packet.ContactWidth,
        ContactHeight = packet.ContactHeight,
    };
}
