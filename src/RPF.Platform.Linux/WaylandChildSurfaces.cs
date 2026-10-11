// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Linux;

/// <summary>Creates the child surfaces that an HwndHost shows over a Wayland window. This class is an RPF addition to WPF.</summary>
/// <remarks>
/// RPF talks to the compositor over its own managed connection, so an application cannot hand it a surface of another connection.
/// Instead the application asks for a wl_surface on the connection of RPF, draws into it with <see cref="SetContent"/>, and returns its
/// handle from <c>BuildWindowCore</c>. The HwndHost makes the surface a desynchronized wl_subsurface of the toplevel, above it, positions it,
/// crops it with wp_viewporter when an ancestor clips it and gives it an empty input region: pointer and keyboard input go to the toplevel
/// and reach the element that hosts the child as ordinary WPF input events. Call every member on the thread of the dispatcher.
/// </remarks>
public static class WaylandChildSurfaces
{
    /// <summary>The window backend that owns the connection, once <see cref="LinuxWpfBootstrap.Initialize"/> installed it.</summary>
    private static WaylandNativeWindowBackend? _backend;

    /// <summary>Gets whether the window backend is a Wayland backend and the compositor can place subsurfaces.</summary>
    public static bool IsAvailable => Volatile.Read(ref _backend) is { } backend && backend.SupportsSubsurfaces;

    /// <summary>Creates a wl_surface on the connection of RPF.</summary>
    /// <returns>The handle of the surface, which is the id of the wl_surface on the connection, or zero when subsurfaces are not available.</returns>
    public static nint CreateSurface() => Volatile.Read(ref _backend) is { } backend ? backend.CreateChildSurface() : 0;

    /// <summary>Replaces the pixels of a surface created by <see cref="CreateSurface"/>.</summary>
    /// <param name="surface">The handle of the surface.</param>
    /// <param name="bgra">The pixels, four bytes each, premultiplied BGRA, row by row.</param>
    /// <param name="width">The width in device pixels.</param>
    /// <param name="height">The height in device pixels.</param>
    /// <returns><see langword="true"/> if the surface exists.</returns>
    public static bool SetContent(nint surface, ReadOnlySpan<byte> bgra, int width, int height) =>
        Volatile.Read(ref _backend) is { } backend && backend.SetChildContent(surface, bgra, width, height);

    /// <summary>Destroys a surface created by <see cref="CreateSurface"/>.</summary>
    /// <param name="surface">The handle of the surface.</param>
    public static void DestroySurface(nint surface) => Volatile.Read(ref _backend)?.DestroyChildSurface(surface);

    /// <summary>Records the backend that owns the connection.</summary>
    /// <param name="backend">The backend.</param>
    internal static void Register(WaylandNativeWindowBackend backend) => Volatile.Write(ref _backend, backend);
}
