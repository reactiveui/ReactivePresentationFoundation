// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;
using RPF.Presentation;
using RPF.Wayland;

namespace RPF.Platform.Linux;

/// <summary>Shows the child surfaces of an HwndHost as subsurfaces of a Wayland toplevel.</summary>
internal sealed partial class WaylandNativeWindowBackend : INativeChildWindowBackend
{
    /// <summary>Gets whether the compositor can place subsurfaces.</summary>
    internal bool SupportsSubsurfaces => Volatile.Read(ref _client)?.SupportsSubsurfaces == true;

    /// <inheritdoc />
    public bool SupportsChildWindows(ulong handle) => _windows.TryGetValue(handle, out var window) && window.IsOpen && Client().SupportsSubsurfaces;

    /// <inheritdoc />
    public nint GetChildParentHandle(ulong handle) => _windows.TryGetValue(handle, out var window) && window.IsOpen ? (nint)window.SurfaceId : 0;

    /// <inheritdoc />
    public NativeChildAttachResult AttachChild(ulong handle, nint child, HwndSourceHook? messageHook) =>
        _windows.TryGetValue(handle, out var window) && ChildSurface(child) is { } surface && surface.Attach(window)
            ? NativeChildAttachResult.Attached
            : NativeChildAttachResult.NotAWindow;

    /// <inheritdoc />
    public void DetachChild(ulong handle, nint child)
    {
        if (ChildSurface(child) is not { } surface)
        {
            return;
        }

        surface.SetVisible(false);
        surface.Detach();
    }

    /// <inheritdoc />
    public bool IsChild(ulong handle, nint child) => ChildSurface(child) is not null;

    /// <inheritdoc />
    public bool TryGetChildSize(ulong handle, nint child, out int width, out int height)
    {
        width = 0;
        height = 0;
        if (ChildSurface(child) is not { ContentWidth: > 0, ContentHeight: > 0 } surface)
        {
            return false;
        }

        width = surface.ContentWidth;
        height = surface.ContentHeight;
        return true;
    }

    /// <inheritdoc />
    public void SetChildBounds(ulong handle, nint child, int x, int y, int width, int height) => ChildSurface(child)?.SetBounds(x, y, width, height);

    /// <inheritdoc />
    public void SetChildClip(ulong handle, nint child, int x, int y, int width, int height) => ChildSurface(child)?.SetClip((x, y, width, height));

    /// <inheritdoc />
    public void ClearChildClip(ulong handle, nint child) => ChildSurface(child)?.SetClip(null);

    /// <inheritdoc />
    public void SetChildVisible(ulong handle, nint child, bool visible) => ChildSurface(child)?.SetVisible(visible);

    /// <inheritdoc />
    public void SetChildEnabled(ulong handle, nint child, bool enabled)
    {
        // A subsurface takes no input of its own (its input region is empty), so there is nothing to enable or disable.
    }

    /// <inheritdoc />
    public bool FocusChild(ulong handle, nint child) => false;

    /// <inheritdoc />
    public bool ChildHasFocus(ulong handle, nint child) => false;

    /// <summary>Creates a wl_surface on the connection for a child that the application draws.</summary>
    /// <returns>The id of the surface, or zero when the compositor cannot place subsurfaces.</returns>
    internal nint CreateChildSurface() => Client().CreateChildSurface() is { } surface ? (nint)surface.Id : 0;

    /// <summary>Replaces the pixels of a child surface.</summary>
    /// <param name="child">The id of the surface.</param>
    /// <param name="bgra">The pixels, four bytes each, premultiplied BGRA.</param>
    /// <param name="width">The width in device pixels.</param>
    /// <param name="height">The height in device pixels.</param>
    /// <returns>Whether the surface exists.</returns>
    internal bool SetChildContent(nint child, ReadOnlySpan<byte> bgra, int width, int height)
    {
        if (ChildSurface(child) is not { } surface)
        {
            return false;
        }

        surface.SetContent(bgra, width, height);
        return true;
    }

    /// <summary>Destroys a child surface.</summary>
    /// <param name="child">The id of the surface.</param>
    internal void DestroyChildSurface(nint child) => ChildSurface(child)?.Dispose();

    /// <summary>Finds a child surface by its handle.</summary>
    /// <param name="child">The id of the surface.</param>
    /// <returns>The surface, or null.</returns>
    private WaylandChildSurface? ChildSurface(nint child) =>
        child > 0 && child <= uint.MaxValue ? Volatile.Read(ref _client)?.FindChildSurface((uint)child) : null;
}
