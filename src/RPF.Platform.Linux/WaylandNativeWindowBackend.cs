// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Presentation;

namespace RPF.Platform.Linux;

/// <summary>Provides the host's window services over a pure managed Wayland client.</summary>
internal sealed partial class WaylandNativeWindowBackend : INativeWindowBackend, INativeTextInputBackend, INativeWindowSizeConstraintsBackend, INativeWindowResizeBackend, IWaylandDialogParentBackend,
    IDialogOwnerFocusBackend, IInputSuppressionBackend, IDialogModalBackend, INativeMetricsBackend, INativeInputLanguageBackend, INativeWindowIconBackend,
    INativeGpuFrameBackend, IPresentationEventLoop, INativeHwndSourceBackend, IDisposable
{
    /// <summary>The status for an unknown window handle.</summary>
    private const int InvalidHandle = -1;

    /// <summary>The status for an incompatible packet version or size.</summary>
    private const int IncompatibleAbi = -2;

    /// <summary>The popup capability for compositor popups placed relative to their owner.</summary>
    private const int OwnerRelativePopups = 2;

    /// <summary>The status for an operation this backend does not provide.</summary>
    private const int Unsupported = -4;

    /// <summary>The status when a clipboard operation fails or the clipboard is empty.</summary>
    private const int ClipboardFailed = -2;

    /// <summary>The status when a copy must outlive the process but Wayland has no clipboard manager guarantee.</summary>
    private const int PersistenceUnavailable = -3;

    /// <summary>The ordered input packet version this backend writes.</summary>
    private const uint InputVersion = 1;

    /// <summary>The ordered input packet size in bytes.</summary>
    private const uint InputPacketSize = 48;

    /// <summary>The geometry version that reports the local client scale.</summary>
    private const uint LocalGeometryVersion = 2;

    /// <summary>The status for geometry that has a local scale but no screen position.</summary>
    private const int LocalGeometryOnly = 1;

    /// <summary>Maps window handles to windows.</summary>
    private readonly Dictionary<ulong, WaylandWindow> _windows = [];

    /// <summary>The compositor connection, created on first use.</summary>
    private WaylandClient? _client;

    /// <summary>The next window handle.</summary>
    private ulong _nextHandle = 1;

    /// <inheritdoc />
    public bool SupportsEventWait => Client().Connection.EnableIdleWait();

    /// <inheritdoc />
    public void SignalPresentationWork() => Volatile.Read(ref _client)?.Connection.SignalIdleWait();

    /// <inheritdoc />
    public void WaitForPresentationWork(int timeoutMilliseconds)
    {
        foreach (var window in _windows.Values)
        {
            timeoutMilliseconds = Earliest(timeoutMilliseconds, window.KeyRepeatTimeout);
            timeoutMilliseconds = Earliest(timeoutMilliseconds, window.CursorAnimationTimeout);
        }

        timeoutMilliseconds = Earliest(timeoutMilliseconds, _ibus?.TimeUntilRelease() ?? -1);

        var client = Client();
        client.Connection.WaitForWork(timeoutMilliseconds);
        if (_windows.Count == 0)
        {
            _ = client.Pump();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        DetachInputMethod();
        _ibus?.Dispose();
        _ibus = null;
        DisposeGpuFrames();
        foreach (var window in _windows.Values)
        {
            window.Dispose();
        }

        _windows.Clear();
        var client = _client;
        Volatile.Write(ref _client, null);
        client?.Dispose();
    }

    /// <inheritdoc />
    public int IsMainThread() => 1;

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

        window.SetInputSuppressed(suppressed);
    }

    /// <inheritdoc />
    public void SetSizeConstraints(ulong handle, double minWidth, double minHeight, double maxWidth, double maxHeight)
    {
        if (!_windows.TryGetValue(handle, out var window))
        {
            return;
        }

        window.SetSizeConstraints(minWidth, minHeight, maxWidth, maxHeight);
    }

    /// <inheritdoc />
    public void SetRequestedSize(ulong handle, double width, double height)
    {
        if (!_windows.TryGetValue(handle, out var window))
        {
            return;
        }

        window.SetRequestedSize(width, height);
    }

    /// <inheritdoc />
    public IDisposable? TryExportDialogParent(ulong identity, Action<string> handleReady)
    {
        ArgumentNullException.ThrowIfNull(handleReady);
        return _windows.TryGetValue(identity, out var window) ? window.TryExportHandle(handleReady) : null;
    }

    /// <inheritdoc />
    public ulong Create(ReadOnlySpan<byte> title, uint width, uint height)
    {
        var window = WaylandWindow.Open(Client(), title, checked((int)width), checked((int)height));
        var handle = _nextHandle++;
        _windows[handle] = window;
        return handle;
    }

    /// <inheritdoc />
    public int Poll(ulong handle, out NativeWindowState state)
    {
        if (!_windows.TryGetValue(handle, out var window))
        {
            state = default;
            return InvalidHandle;
        }

        window.Update();
        ReleaseInputMethodKeys();
        state = new()
        {
            Width = (uint)window.PixelWidth,
            Height = (uint)window.PixelHeight,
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

        _ibus?.Forget(window.SurfaceId);
        try
        {
            if (_gpuFrames.Remove(handle, out var frames))
            {
                frames.Dispose();
            }
        }
        finally
        {
            window.Dispose();
        }

        return 0;
    }

    /// <inheritdoc />
    public int SetTopmost(ulong handle, uint topmost) => _windows.ContainsKey(handle) ? 0 : InvalidHandle;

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
    public bool? HasDialogOwnerFocus(ulong identity) => _client is not null && _windows.TryGetValue(identity, out var window)
        ? _client.HasDialogOwnerFocus(window)
        : null;

    /// <inheritdoc />
    public int SupportsPopup(ulong owner) => _windows.TryGetValue(owner, out var window) && window.PopupRoot is not null ? OwnerRelativePopups : 0;

    /// <inheritdoc />
    public int CreatePopup(ulong owner, ReadOnlySpan<byte> title, uint version, uint size, NativePopupConfiguration configuration, out ulong handle)
    {
        handle = 0;
        if (configuration.Activate != 0 || !_windows.TryGetValue(owner, out var ownerWindow) || ownerWindow.PopupRoot is null)
        {
            return Unsupported;
        }

        var popup = WaylandWindow.OpenPopup(Client(), ownerWindow, ToBounds(configuration));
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

        return popup.Reposition(ToBounds(configuration)) ? 0 : Unsupported;
    }

    /// <inheritdoc />
    public int GetGeometry(ulong handle, uint version, uint size, out NativeWindowGeometry geometry)
    {
        geometry = default;
        if (!_windows.TryGetValue(handle, out var window))
        {
            return InvalidHandle;
        }

        if (version < LocalGeometryVersion)
        {
            return Unsupported;
        }

        geometry = new()
        {
            Version = version,
            ClientWidth = window.Width,
            ClientHeight = window.Height,
            Scale = window.ScaleFactor,
        };
        return LocalGeometryOnly;
    }

    /// <inheritdoc />
    public int GetSystemScale(out double pixelsPerDip)
    {
        pixelsPerDip = Client().SystemScale;
        return 0;
    }

    /// <inheritdoc />
    public int GetClipboard(out byte[]? packet)
    {
        packet = null;
        var records = Client().GetClipboard()?.Get();
        if (records is null)
        {
            return ClipboardFailed;
        }

        packet = ClipboardPacket.Encode(records);
        return 0;
    }

    /// <inheritdoc />
    public int SetClipboard(ReadOnlySpan<byte> packet, bool persist)
    {
        if (persist)
        {
            return PersistenceUnavailable;
        }

        var records = ClipboardPacket.Decode(packet);
        if (records is null)
        {
            return InvalidHandle;
        }

        return Client().GetClipboard()?.Set(records) == true ? 0 : ClipboardFailed;
    }

    /// <inheritdoc />
    public int ClearClipboard() => Client().GetClipboard()?.Clear() == true ? 0 : ClipboardFailed;

    /// <summary>Converts a popup placement to whole logical units, rounding to the nearest.</summary>
    /// <param name="configuration">The placement.</param>
    /// <returns>The bounds.</returns>
    private static PopupBounds ToBounds(NativePopupConfiguration configuration) => new(
        (int)Math.Round(configuration.X),
        (int)Math.Round(configuration.Y),
        Math.Max(1, (int)Math.Round(configuration.Width)),
        Math.Max(1, (int)Math.Round(configuration.Height)));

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

    /// <summary>Gets the compositor connection, opening it on first use.</summary>
    /// <returns>The client.</returns>
    private WaylandClient Client()
    {
        if (_client is { } client)
        {
            return client;
        }

        client = WaylandClient.Connect();
        Volatile.Write(ref _client, client);
        return client;
    }
}
