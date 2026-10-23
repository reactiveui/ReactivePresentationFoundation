// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Rust;

/// <summary>Supplies the native window, input, geometry and clipboard services one platform provides to the presentation host.</summary>
/// <remarks>
/// Status codes, packet layouts and handle semantics match the original native window ABI so that the Rust library and
/// the managed per-OS implementations are interchangeable.
/// </remarks>
internal interface INativeWindowBackend
{
    /// <summary>Reports whether the calling thread is the process main thread.</summary>
    /// <returns>One when it is the main thread, otherwise zero.</returns>
    int IsMainThread();

    /// <summary>Creates a top-level window.</summary>
    /// <param name="title">The UTF-8 title.</param>
    /// <param name="width">The client width in pixels.</param>
    /// <param name="height">The client height in pixels.</param>
    /// <returns>The window identity, or zero on failure.</returns>
    ulong Create(ReadOnlySpan<byte> title, uint width, uint height);

    /// <summary>Loads the window icon from an executable.</summary>
    /// <param name="handle">The window identity.</param>
    /// <param name="path">The UTF-8 executable path.</param>
    /// <returns>Zero on success or a negative error.</returns>
    int SetIconPath(ulong handle, ReadOnlySpan<byte> path);

    /// <summary>Pumps native events and samples the window state.</summary>
    /// <param name="handle">The window identity.</param>
    /// <param name="state">The sampled state.</param>
    /// <returns>Zero on success or a negative error.</returns>
    int Poll(ulong handle, out NativeWindowState state);

    /// <summary>Presents a 0x00RRGGBB frame.</summary>
    /// <param name="handle">The window identity.</param>
    /// <param name="pixels">The first pixel.</param>
    /// <param name="count">The pixel count.</param>
    /// <param name="width">The frame width.</param>
    /// <param name="height">The frame height.</param>
    /// <returns>Zero on success or a negative error.</returns>
    int Present(ulong handle, nint pixels, ulong count, uint width, uint height);

    /// <summary>Closes a window.</summary>
    /// <param name="handle">The window identity.</param>
    /// <returns>Zero on success or a negative error.</returns>
    int Close(ulong handle);

    /// <summary>Sets the always-on-top state.</summary>
    /// <param name="handle">The window identity.</param>
    /// <param name="topmost">One to stay on top, otherwise zero.</param>
    /// <returns>Zero on success or a negative error.</returns>
    int SetTopmost(ulong handle, uint topmost);

    /// <summary>Dequeues one ordered input packet.</summary>
    /// <param name="handle">The window identity.</param>
    /// <param name="version">The requested packet version.</param>
    /// <param name="size">The destination packet size.</param>
    /// <param name="input">The dequeued packet.</param>
    /// <returns>One for input, zero when empty, or a negative error.</returns>
    int NextEvent(ulong handle, uint version, uint size, out NativeWindowEvent input);

    /// <summary>Reports OS activation.</summary>
    /// <param name="handle">The window identity.</param>
    /// <returns>One when active, zero when inactive, or a negative error.</returns>
    int IsActive(ulong handle);

    /// <summary>Reports popup placement support.</summary>
    /// <param name="owner">The owner window identity.</param>
    /// <returns>Zero when unsupported, one for screen placement, two for owner-relative placement, or a negative error.</returns>
    int SupportsPopup(ulong owner);

    /// <summary>Creates a placed popup.</summary>
    /// <param name="owner">The owner window identity.</param>
    /// <param name="title">The UTF-8 title.</param>
    /// <param name="version">The configuration version.</param>
    /// <param name="size">The configuration size.</param>
    /// <param name="configuration">The placement.</param>
    /// <param name="handle">The popup identity.</param>
    /// <returns>Zero on success or a negative error.</returns>
    int CreatePopup(ulong owner, ReadOnlySpan<byte> title, uint version, uint size, NativePopupConfiguration configuration, out ulong handle);

    /// <summary>Moves or resizes a popup.</summary>
    /// <param name="handle">The popup identity.</param>
    /// <param name="version">The configuration version.</param>
    /// <param name="size">The configuration size.</param>
    /// <param name="configuration">The placement.</param>
    /// <returns>Zero on success or a negative error.</returns>
    int ConfigurePopup(ulong handle, uint version, uint size, NativePopupConfiguration configuration);

    /// <summary>Reads client and work-area geometry.</summary>
    /// <param name="handle">The window identity.</param>
    /// <param name="version">The requested geometry version.</param>
    /// <param name="size">The destination size.</param>
    /// <param name="geometry">The geometry.</param>
    /// <returns>Zero on success, one for local-only geometry, minus four when unsupported, or another negative error.</returns>
    int GetGeometry(ulong handle, uint version, uint size, out NativeWindowGeometry geometry);

    /// <summary>Reads the system display scale.</summary>
    /// <param name="pixelsPerDip">The scale.</param>
    /// <returns>Zero on success, minus four when unavailable, or another negative error.</returns>
    int GetSystemScale(out double pixelsPerDip);

    /// <summary>Reads the clipboard wire packet.</summary>
    /// <param name="packet">The packet bytes.</param>
    /// <returns>Zero on success or a negative error.</returns>
    int GetClipboard(out byte[]? packet);

    /// <summary>Publishes the clipboard wire packet.</summary>
    /// <param name="packet">The packet bytes.</param>
    /// <param name="persist">Whether the data must outlive the process.</param>
    /// <returns>Zero on success or a negative error.</returns>
    int SetClipboard(ReadOnlySpan<byte> packet, bool persist);

    /// <summary>Clears the clipboard.</summary>
    /// <returns>Zero on success or a negative error.</returns>
    int ClearClipboard();
}
