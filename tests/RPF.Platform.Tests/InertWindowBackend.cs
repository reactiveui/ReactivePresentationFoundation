// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>A window backend that owns no native surface, for tests that drive the host's managed input entry points.</summary>
internal class InertWindowBackend : INativeWindowBackend
{
    /// <summary>The status every operation reports: the feature is unavailable.</summary>
    private const int Unavailable = -4;

    /// <summary>Gets the shared instance.</summary>
    internal static InertWindowBackend Instance { get; } = new();

    /// <inheritdoc />
    public int IsMainThread() => 1;

    /// <inheritdoc />
    public ulong Create(ReadOnlySpan<byte> title, uint width, uint height) => 0;

    /// <inheritdoc />
    public int SetIconPath(ulong handle, ReadOnlySpan<byte> path) => Unavailable;

    /// <inheritdoc />
    public virtual int Poll(ulong handle, out NativeWindowState state)
    {
        state = default;
        return Unavailable;
    }

    /// <inheritdoc />
    public virtual int Present(ulong handle, nint pixels, ulong count, uint width, uint height) => Unavailable;

    /// <inheritdoc />
    public virtual int Close(ulong handle) => 0;

    /// <inheritdoc />
    public int SetTopmost(ulong handle, uint topmost) => Unavailable;

    /// <inheritdoc />
    public virtual int NextEvent(ulong handle, uint version, uint size, out NativeWindowEvent input)
    {
        input = default;
        return 0;
    }

    /// <inheritdoc />
    public int IsActive(ulong handle) => 0;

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
    public virtual int GetGeometry(ulong handle, uint version, uint size, out NativeWindowGeometry geometry)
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
}
