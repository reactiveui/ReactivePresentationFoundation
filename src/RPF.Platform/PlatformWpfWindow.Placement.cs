// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Connects the position, startup location, size and icon of the framework window to the native window.</summary>
public sealed partial class PlatformWpfWindow : IWindowPlacementHost, IWindowIconHost
{
    /// <summary>Records that the position of the window was sent to the native window.</summary>
    private bool _placementApplied;

    /// <summary>Gets whether the native window exists, even when it is not shown yet.</summary>
    private bool HasNativeWindow => IsOpen && _handle != 0;

    /// <summary>Gets whether a regular window is created hidden, placed and then shown, so that it never appears at a wrong position.</summary>
    private bool CanStageShow =>
        _backend is IHiddenNativeWindowBackend and INativeWindowShowBackend and INativeWindowPlacementBackend &&
        !PopupPresentationRuntime.TryGetPopupBounds(_window, out _);

    /// <inheritdoc />
    bool IWindowPlacementHost.TryGetNativeBounds(out Rect bounds)
    {
        VerifyAccess();
        bounds = Rect.Empty;
        if (!HasNativeWindow || _backend is not INativeWindowPlacementBackend placement || !placement.TryGetBounds(_handle, out var native))
        {
            return false;
        }

        bounds = new(native.Left, native.Top, native.Width, native.Height);
        return true;
    }

    /// <inheritdoc />
    void IWindowPlacementHost.SetNativePosition(double left, double top)
    {
        VerifyAccess();
        if (!HasNativeWindow || _backend is not INativeWindowPlacementBackend placement || !double.IsFinite(left) || !double.IsFinite(top))
        {
            return;
        }

        placement.SetPosition(_handle, left, top);
        _presentationInvalidation.Invalidate();
    }

    /// <inheritdoc />
    bool IWindowPlacementHost.TryGetWorkArea(out Rect workArea)
    {
        VerifyAccess();
        workArea = Rect.Empty;
        if (!HasNativeWindow || _backend.GetGeometry(_handle, 1, GeometryPacketSize, out var geometry) != 0)
        {
            return false;
        }

        workArea = new(geometry.WorkX, geometry.WorkY, geometry.WorkWidth, geometry.WorkHeight);
        return true;
    }

    /// <inheritdoc />
    bool IWindowPlacementHost.TryGetPointerWorkArea(out Rect workArea)
    {
        VerifyAccess();
        workArea = Rect.Empty;
        return HasNativeWindow && _backend is INativeWindowPlacementBackend placement && placement.TryGetPointerWorkArea(_handle, out workArea);
    }

    /// <inheritdoc />
    void IWindowPlacementHost.RequestNativeClientSize(double width, double height)
    {
        VerifyAccess();
        if (!HasNativeWindow)
        {
            return;
        }

        var frameWidth = 0.0;
        var frameHeight = 0.0;
        if (_backend is INativeWindowPlacementBackend placement && placement.TryGetBounds(_handle, out var bounds))
        {
            frameWidth = bounds.Width - bounds.ClientWidth;
            frameHeight = bounds.Height - bounds.ClientHeight;
        }

        ((IWindowResizeHost)this).RequestSize(width + frameWidth, height + frameHeight);
    }

    /// <inheritdoc />
    void IWindowIconHost.SetNativeIcon(ImageSource? icon)
    {
        VerifyAccess();
        if (!HasNativeWindow)
        {
            return;
        }

        ApplyIcon(icon);
        if (icon is not null)
        {
            return;
        }

        ApplyApplicationIcon();
    }

    /// <summary>Reads where the owner of the window is and which monitor it is on.</summary>
    /// <param name="owner">The owner.</param>
    /// <param name="bounds">Receives the outer bounds of the owner when it is in its normal state and its position is known.</param>
    /// <param name="workArea">Receives the work area of the monitor of the owner, or empty.</param>
    private static void ReadOwnerPlacement(Window owner, out Rect bounds, out Rect workArea)
    {
        bounds = Rect.Empty;
        workArea = Rect.Empty;
        var host = owner.NativeHost as IWindowPlacementHost;
        _ = host?.TryGetWorkArea(out workArea);
        if (owner.WindowState != WindowState.Normal)
        {
            return;
        }

        if (host is not null && host.TryGetNativeBounds(out bounds))
        {
            return;
        }

        // An owner that is not shown has no native window yet, so its requested bounds stand in for them, as in WPF.
        var requested = new Rect(owner.Left, owner.Top, owner.Width, owner.Height);
        var known = !double.IsNaN(requested.X) && !double.IsNaN(requested.Y) && !double.IsNaN(requested.Width) && !double.IsNaN(requested.Height);
        bounds = known ? requested : Rect.Empty;
    }

    /// <summary>Checks whether a resize request changes either dimension.</summary>
    /// <param name="width">The requested width.</param>
    /// <param name="height">The requested height.</param>
    /// <returns>Whether at least one dimension is finite.</returns>
    private static bool HasFiniteDimension(double width, double height) => double.IsFinite(width) || double.IsFinite(height);

    /// <summary>Creates the native window of a new host and shows it, hidden first and placed when the backend supports that.</summary>
    /// <returns>Whether the window can go on being shown.</returns>
    private bool OpenNativeWindow()
    {
        _handle = CanStageShow ? CreateStagedWindow() : CreateNativeWindow();
        SynchronizeSizeConstraints();
        ApplyInitialOuterSize();
        ApplyMessageHook();
        if (_nativeOwner != 0)
        {
            ApplyNativeOwner();
        }

        return _handle == 0 || !_prepared || ShowPreparedWindow();
    }

    /// <summary>Applies explicit WPF dimensions as outer dimensions before showing the window.</summary>
    private void ApplyInitialOuterSize()
    {
        if (_handle == 0 || _backend is not INativeWindowResizeBackend resize || _backend is not INativeWindowPlacementBackend ||
            PopupPresentationRuntime.TryGetPopupBounds(_window, out _))
        {
            return;
        }

        var mode = _window.SizeToContent;
        var width = mode is SizeToContent.Width or SizeToContent.WidthAndHeight ? double.NaN : _window.Width;
        var height = mode is SizeToContent.Height or SizeToContent.WidthAndHeight ? double.NaN : _window.Height;
        if (HasFiniteDimension(width, height))
        {
            resize.SetRequestedSize(_handle, width, height);
        }
    }

    /// <summary>Creates the native window hidden, so that it can be placed before it is shown.</summary>
    /// <returns>The native window identity, or zero on failure.</returns>
    private ulong CreateStagedWindow()
    {
        var title = Encoding.UTF8.GetBytes(_window.Title ?? string.Empty);
        var width = ConstrainedDimension(_window.Width, _window.MinWidth, _window.MaxWidth);
        var height = ConstrainedDimension(_window.Height, _window.MinHeight, _window.MaxHeight);
        var handle = _backend is INativeWindowChromeBackend chrome
            ? chrome.CreateWindow(title, width, height, CurrentChrome(), hidden: true)
            : ((IHiddenNativeWindowBackend)_backend).CreateHidden(title, width, height);
        if (handle != 0)
        {
            _prepared = true;
            IsOpen = true;
        }

        return handle;
    }

    /// <summary>Sends the startup location and the position of the window to its native window once.</summary>
    private void ApplyInitialPlacementOnce()
    {
        if (_placementApplied || !HasNativeWindow || PopupPresentationRuntime.TryGetPopupBounds(_window, out _))
        {
            return;
        }

        _placementApplied = true;
        ApplyInitialPlacement();
    }

    /// <summary>Shows the icon of the window on its native window, after the icon of the application.</summary>
    private void ApplyWindowIcon()
    {
        if (_window.Icon is not { } icon || !HasNativeWindow || PopupPresentationRuntime.TryGetPopupBounds(_window, out _))
        {
            return;
        }

        ApplyIcon(icon);
    }

    /// <summary>Moves the native window to the position that Left, Top and the startup location of the window name.</summary>
    private void ApplyInitialPlacement()
    {
        if (_backend is not INativeWindowPlacementBackend placement || !placement.TryGetBounds(_handle, out var bounds))
        {
            return;
        }

        var position = new Point(double.IsNaN(_window.Left) ? bounds.Left : _window.Left, double.IsNaN(_window.Top) ? bounds.Top : _window.Top);
        var moved = !double.IsNaN(_window.Left) || !double.IsNaN(_window.Top);
        if (_window.WindowState == WindowState.Normal)
        {
            moved |= CalculateStartupPosition(new(bounds.Width, bounds.Height), ref position);
        }

        if (!moved)
        {
            return;
        }

        placement.SetPosition(_handle, position.X, position.Y);
    }

    /// <summary>Calculates the position of the startup location of the window.</summary>
    /// <param name="size">The outer size of the window.</param>
    /// <param name="position">The position to start from, which receives the calculated position.</param>
    /// <returns>Whether the position changed.</returns>
    private bool CalculateStartupPosition(Size size, ref Point position)
    {
        var location = _window.WindowStartupLocation;
        if (location == WindowStartupLocation.Manual)
        {
            return false;
        }

        var ownerBounds = Rect.Empty;
        var ownerWorkArea = Rect.Empty;
        if (_window.Owner is { } owner)
        {
            ReadOwnerPlacement(owner, out ownerBounds, out ownerWorkArea);
            if (location == WindowStartupLocation.CenterOwner && ownerBounds.IsEmpty && owner.WindowState != WindowState.Normal)
            {
                location = WindowStartupLocation.CenterScreen;
            }
        }

        var screenWorkArea = ownerWorkArea;
        if (screenWorkArea.IsEmpty && _backend is INativeWindowPlacementBackend placement)
        {
            _ = placement.TryGetPointerWorkArea(_handle, out screenWorkArea);
        }

        return WindowStartupPlacement.TryCalculate(location, size, ownerBounds, ownerWorkArea, screenWorkArea, ref position);
    }

    /// <summary>Shows an image as the icon of the native window.</summary>
    /// <param name="icon">The image, or null.</param>
    private void ApplyIcon(ImageSource? icon)
    {
        if (_backend is not INativeWindowIconBackend backend)
        {
            return;
        }

        if (icon is null)
        {
            _ = backend.SetIcon(_handle, 0, 0, null);
            return;
        }

        if (!WindowIconPixels.TryRead(icon, out var width, out var height, out var bgra))
        {
            return;
        }

        _ = backend.SetIcon(_handle, width, height, bgra);
    }
}
