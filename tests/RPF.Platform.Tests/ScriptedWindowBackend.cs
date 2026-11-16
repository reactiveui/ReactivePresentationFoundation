// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Replays scripted pointer motion and records the cursor and window state requests of the host.</summary>
internal sealed class ScriptedWindowBackend : INativeWindowBackend, INativeCursorBackend, INativeWindowStateBackend
{
    /// <summary>The pointer category.</summary>
    private const uint PointerCategory = 2;

    /// <summary>The pointer motion kind.</summary>
    private const uint PointerMoved = 3;

    /// <summary>The window width in pixels.</summary>
    private const uint Pixels = 100;

    /// <summary>The unavailable status.</summary>
    private const int Unavailable = -4;

    /// <summary>The pending native events.</summary>
    private readonly Queue<NativeWindowEvent> _events = new();

    /// <summary>Gets the cursors that were sent, by kind.</summary>
    internal List<string> Calls { get; } = [];

    /// <summary>Gets the lengths of the custom cursors that were sent.</summary>
    internal List<int> CustomLengths { get; } = [];

    /// <summary>Gets or sets the state the fake operating system reports.</summary>
    internal WindowState NativeState { get; set; }

    /// <summary>Gets the states the host asked the operating system for.</summary>
    internal List<WindowState> RequestedStates { get; } = [];

    /// <summary>Gets the number of moves the host started.</summary>
    internal int Moves { get; private set; }

    /// <inheritdoc />
    public WindowState GetWindowState(ulong handle) => NativeState;

    /// <inheritdoc />
    public void SetWindowState(ulong handle, WindowState state)
    {
        RequestedStates.Add(state);
        NativeState = state;
    }

    /// <inheritdoc />
    public bool BeginMove(ulong handle)
    {
        Moves++;
        return true;
    }

    /// <inheritdoc />
    public bool SetCursor(ulong handle, CursorType type, byte[] customCursor)
    {
        Calls.Add(type.ToString());
        if (customCursor.Length == 0)
        {
            return true;
        }

        CustomLengths.Add(customCursor.Length);
        return true;
    }

    /// <inheritdoc />
    public int IsMainThread() => 1;

    /// <inheritdoc />
    public ulong Create(ReadOnlySpan<byte> title, uint width, uint height) => 1;

    /// <inheritdoc />
    public int SetIconPath(ulong handle, ReadOnlySpan<byte> path) => Unavailable;

    /// <inheritdoc />
    public int Poll(ulong handle, out NativeWindowState state)
    {
        state = new() { Width = Pixels, Height = Pixels, Open = 1 };
        return 0;
    }

    /// <inheritdoc />
    public int Present(ulong handle, nint pixels, ulong count, uint width, uint height) => 0;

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

    /// <summary>Queues pointer motion to a position on the top row.</summary>
    /// <param name="x">The horizontal position.</param>
    internal void Move(float x) => _events.Enqueue(new() { Version = 1, Category = PointerCategory, Kind = PointerMoved, X = x, Y = 1 });
}
