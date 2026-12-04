// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Connects the border style, resize mode, taskbar setting and transparency of the framework window to the native window.</summary>
public sealed partial class PlatformWpfWindow : IWindowChromeHost, IWindowChromeFrameHost, INativeChromeHitTester
{
    /// <inheritdoc />
    Thickness IWindowChromeFrameHost.GetNonClientFrameBorder() =>
        HasNativeWindow && _backend is INativeWindowChromeBackend backend ? backend.GetNonClientFrameBorder(_handle) : default;

    /// <inheritdoc />
    bool INativeChromeHitTester.ElementDecides(Point position) =>
        _window.InputHitTest(position) is { } element
        && (WindowChrome.GetIsHitTestVisibleInChrome(element) || WindowChrome.GetResizeGripDirection(element) != ResizeGripDirection.None);

    /// <inheritdoc />
    WindowChromeRegion INativeChromeHitTester.HitTest(Point position, out ResizeGripDirection direction) =>
        WindowChromeHitTester.HitTest(_window, position, out direction);

    /// <inheritdoc />
    void IWindowChromeHost.UpdateNativeChrome()
    {
        VerifyAccess();
        if (!HasNativeWindow || _backend is not INativeWindowChromeBackend backend || PopupPresentationRuntime.TryGetPopupBounds(_window, out _))
        {
            return;
        }

        backend.SetChrome(_handle, CurrentChrome());
        _presentationInvalidation.Invalidate();
    }

    /// <summary>Starts a move or a resize of the native window when the pointer press is on the caption, a resize border or the resize grip of the window.</summary>
    /// <param name="position">The logical client point of the press.</param>
    /// <returns>Whether the operating system took over the gesture, so that the press must not reach the content.</returns>
    private bool TryStartChromeGesture(Point position)
    {
        if (_window.WindowState != WindowState.Normal)
        {
            return false;
        }

        var region = WindowChromeHitTester.HitTest(_window, position, out var direction);
        return region switch
        {
            WindowChromeRegion.Caption => ((IWindowStateHost)this).BeginNativeMove(),
            WindowChromeRegion.ResizeBorder => BeginResize(direction),
            _ => false,
        };
    }

    /// <summary>Starts a resize from an edge or corner when the window can be resized.</summary>
    /// <param name="direction">The edge or corner.</param>
    /// <returns>Whether the resize began.</returns>
    private bool BeginResize(ResizeGripDirection direction) =>
        _window.ResizeMode is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip && CanPump && _backend is INativeWindowEdgeResizeBackend backend && backend.BeginResize(_handle, direction);

    /// <summary>Reads the chrome that the properties of the window ask for.</summary>
    /// <returns>The chrome.</returns>
    private NativeWindowChrome CurrentChrome() => new(
        _window.WindowStyle,
        _window.ResizeMode,
        _window.ShowInTaskbar,
        _window.AllowsTransparency,
        NativeWindowFrame.Of(WindowChrome.GetWindowChrome(_window), this));
}
