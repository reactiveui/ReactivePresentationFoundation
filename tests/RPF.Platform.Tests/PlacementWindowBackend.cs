// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows.Shell;

namespace RPF.Platform.Tests;

/// <summary>A hidden-window backend that records the order of creation, placement, icon and show requests.</summary>
internal sealed class PlacementWindowBackend : INativeWindowBackend, IHiddenNativeWindowBackend, INativeWindowShowBackend,
    INativeWindowPlacementBackend, INativeWindowIconBackend, INativeWindowResizeBackend, INativeWindowChromeBackend, INativeWindowStateBackend, INativeWindowEdgeResizeBackend,
    INativeWindowBackdropBackend
{
    /// <summary>The window width in pixels.</summary>
    private const uint Pixels = 100;

    /// <summary>The unavailable status.</summary>
    private const int Unavailable = -4;

    /// <summary>The pointer category of the ordered input packets.</summary>
    private const uint PointerCategory = 2;

    /// <summary>The pointer button press kind.</summary>
    private const uint PointerPressed = 4;

    /// <summary>The bytes in one pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The bounds of a new window.</summary>
    private static readonly NativeWindowBounds DefaultBounds = new(10, 20, 300, 200, 290, 170);

    /// <summary>The work area of the monitor that holds the pointer.</summary>
    private static readonly Rect PointerWorkArea = new(0, 40, 1000, 760);

    /// <summary>The pending native events.</summary>
    private readonly Queue<NativeWindowEvent> _events = new();

    /// <summary>The number of windows that were created.</summary>
    private ulong _created;

    /// <summary>Gets the requests in the order the host made them.</summary>
    internal List<string> Log { get; } = [];

    /// <summary>Gets the outer bounds the fake operating system reports for each window.</summary>
    internal Dictionary<ulong, NativeWindowBounds> Bounds { get; } = [];

    /// <summary>Gets the icon pixels the host sent last.</summary>
    internal byte[]? LastIcon { get; private set; }

    /// <summary>Gets the outer sizes the host requested.</summary>
    internal List<Size> SizeRequests { get; } = [];

    /// <summary>Gets the windows that were created with a chrome.</summary>
    internal List<(NativeWindowChrome Chrome, bool Hidden)> Created { get; } = [];

    /// <summary>Gets the chromes that the host set after the creation.</summary>
    internal List<NativeWindowChrome> Chromes { get; } = [];

    /// <summary>Gets the backdrops the host set, in order.</summary>
    internal List<WindowBackdropKind> Backdrops { get; } = [];

    /// <summary>Gets the dark mode values the host set, in order.</summary>
    internal List<bool> DarkModes { get; } = [];

    /// <summary>Gets or sets a value indicating whether the fake window shows what is behind it through transparent pixels.</summary>
    internal bool ShowsBehindResult { get; set; }

    /// <summary>Gets or sets the backdrop the fake system cannot draw.</summary>
    internal WindowBackdropKind? Unsupported { get; set; }

    /// <summary>Gets the number of moves that the host started.</summary>
    internal int Moves { get; private set; }

    /// <summary>Gets the resizes that the host started.</summary>
    internal List<ResizeGripDirection> Resizes { get; } = [];

    /// <summary>Gets the last frame that the host presented, or null before the first one.</summary>
    internal byte[]? LastFrame { get; private set; }

    /// <inheritdoc />
    public bool TryGetBounds(ulong handle, out NativeWindowBounds bounds)
    {
        bounds = Bounds.GetValueOrDefault(handle, DefaultBounds);
        return true;
    }

    /// <inheritdoc />
    public void SetPosition(ulong handle, double left, double top)
    {
        Log.Add(string.Create(CultureInfo.InvariantCulture, $"position {left},{top}"));
        Bounds[handle] = Bounds.GetValueOrDefault(handle, DefaultBounds) with { Left = left, Top = top };
    }

    /// <inheritdoc />
    public bool TryGetPointerWorkArea(ulong handle, out Rect workArea)
    {
        workArea = PointerWorkArea;
        return true;
    }

    /// <inheritdoc />
    public int ShowPrepared(ulong handle, bool activate)
    {
        Log.Add(activate ? "show activated" : "show not activated");
        return 0;
    }

    /// <inheritdoc />
    public int ShowPrepared(ulong handle)
    {
        Log.Add("show");
        return 0;
    }

    /// <inheritdoc />
    public bool SetIcon(ulong handle, int width, int height, byte[]? bgra)
    {
        LastIcon = bgra;
        Log.Add(bgra is null ? "icon default" : string.Create(CultureInfo.InvariantCulture, $"icon {width}x{height}"));
        return true;
    }

    /// <inheritdoc />
    public void SetRequestedSize(ulong handle, double width, double height) => SizeRequests.Add(new(width, height));

    /// <inheritdoc />
    public ulong CreateHidden(ReadOnlySpan<byte> title, uint width, uint height)
    {
        Log.Add("create hidden");
        return ++_created;
    }

    /// <inheritdoc />
    public ulong CreateWindow(ReadOnlySpan<byte> title, uint width, uint height, in NativeWindowChrome chrome, bool hidden)
    {
        Log.Add(hidden ? "create hidden" : "create");
        Created.Add((chrome, hidden));
        return ++_created;
    }

    /// <inheritdoc />
    public void SetChrome(ulong handle, in NativeWindowChrome chrome) => Chromes.Add(chrome);

    /// <inheritdoc />
    public WindowState GetWindowState(ulong handle) => WindowState.Normal;

    /// <inheritdoc />
    public void SetWindowState(ulong handle, WindowState state)
    {
    }

    /// <inheritdoc />
    public bool BeginMove(ulong handle)
    {
        Moves++;
        return true;
    }

    /// <inheritdoc />
    public bool BeginResize(ulong handle, ResizeGripDirection direction)
    {
        Resizes.Add(direction);
        return true;
    }

    /// <inheritdoc />
    public int IsMainThread() => 1;

    /// <inheritdoc />
    public ulong Create(ReadOnlySpan<byte> title, uint width, uint height)
    {
        Log.Add("create");
        return ++_created;
    }

    /// <inheritdoc />
    public int SetIconPath(ulong handle, ReadOnlySpan<byte> path) => Unavailable;

    /// <inheritdoc />
    public int Poll(ulong handle, out NativeWindowState state)
    {
        state = new() { Width = Pixels, Height = Pixels, Open = 1 };
        return 0;
    }

    /// <inheritdoc />
    public int Present(ulong handle, nint pixels, ulong count, uint width, uint height)
    {
        var bytes = new byte[checked((int)(width * height * BytesPerPixel))];
        Marshal.Copy(pixels, bytes, 0, bytes.Length);
        LastFrame = bytes;
        return 0;
    }

    /// <inheritdoc />
    public int Close(ulong handle) => 0;

    /// <inheritdoc />
    public int SetTopmost(ulong handle, uint topmost) => 0;

    /// <inheritdoc />
    public int NextEvent(ulong handle, uint version, uint size, out NativeWindowEvent input)
    {
        if (_events.TryDequeue(out input))
        {
            return 1;
        }

        input = default;
        return 0;
    }

    /// <inheritdoc />
    public int IsActive(ulong handle) => 1;

    /// <inheritdoc />
    public int SupportsPopup(ulong owner) => 0;

    /// <inheritdoc />
    public int CreatePopup(ulong owner, ReadOnlySpan<byte> title, uint version, uint size, NativePopupConfiguration configuration, out ulong handle)
    {
        handle = 0;
        return Unavailable;
    }

    /// <inheritdoc />
    public int ConfigurePopup(ulong handle, uint version, uint size, NativePopupConfiguration configuration) => Unavailable;

    /// <inheritdoc />
    public int GetGeometry(ulong handle, uint version, uint size, out NativeWindowGeometry geometry)
    {
        geometry = default;
        return Unavailable;
    }

    /// <inheritdoc />
    public int GetSystemScale(out double pixelsPerDip)
    {
        pixelsPerDip = 1;
        return Unavailable;
    }

    /// <inheritdoc />
    public int GetClipboard(out byte[]? packet)
    {
        packet = null;
        return Unavailable;
    }

    /// <inheritdoc />
    public int SetClipboard(ReadOnlySpan<byte> packet, bool persist) => Unavailable;

    /// <inheritdoc />
    public int ClearClipboard() => Unavailable;

    /// <inheritdoc />
    public bool IsBackdropSupported(WindowBackdropKind kind) => kind != Unsupported;

    /// <inheritdoc />
    public bool SetBackdrop(ulong handle, WindowBackdropKind kind)
    {
        Backdrops.Add(kind);
        return kind != Unsupported;
    }

    /// <inheritdoc />
    public bool SetImmersiveDarkMode(ulong handle, bool useDarkMode)
    {
        DarkModes.Add(useDarkMode);
        return true;
    }

    /// <inheritdoc />
    public bool ShowsBehind(ulong handle) => ShowsBehindResult;

    /// <summary>Queues a press of the left button.</summary>
    /// <param name="x">The horizontal position.</param>
    /// <param name="y">The vertical position.</param>
    internal void Press(float x, float y) => _events.Enqueue(new() { Version = 1, Category = PointerCategory, Kind = PointerPressed, X = x, Y = y, Button = 1 });
}
