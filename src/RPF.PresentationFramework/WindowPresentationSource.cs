// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows;

/// <summary>Presents a window's visual tree through the native host that shows the window.</summary>
internal sealed class WindowPresentationSource : PresentationSource, IDisposable
{
    /// <summary>Renders the window through its composition target.</summary>
    private readonly WindowCompositionTarget _compositionTarget = new();

    /// <summary>Retains the identity of the optional provider used for source-qualified loss reports.</summary>
    private WindowMouseCaptureProvider? _mouseCaptureProvider;

    /// <summary>Initializes a new instance of the <see cref="WindowPresentationSource"/> class and registers it.</summary>
    /// <param name="window">The window that is the root of this source.</param>
    internal WindowPresentationSource(Window window)
    {
        AddSource();
        RootVisual = window;
        _compositionTarget.RootVisual = window;
    }

    /// <inheritdoc/>
    internal override IMouseCaptureProvider? MouseCaptureProvider
    {
        get
        {
            if (_mouseCaptureProvider is not null)
            {
                return _mouseCaptureProvider;
            }

            if (RootVisual is not Window { NativeHost: RPF.Presentation.IWindowHost host })
            {
                return null;
            }

            var native = host is RPF.Presentation.IMouseCaptureWindowHost { SupportsMouseCapture: true } capable ? capable : null;
            return _mouseCaptureProvider = new(this, native);
        }
    }

    /// <summary>Disposes the composition target and unregisters this source.</summary>
    public void Dispose()
    {
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        RunDisposeCleanup(RemoveSource, ref failure);
        RunDisposeCleanup(RetireMouseCaptureProvider, ref failure);
        RunDisposeCleanup(() => Mouse.PrimaryDevice.DeactivateCaptureSource(this), ref failure);
        try
        {
            _compositionTarget.Dispose();
        }
        catch (Exception exception)
        {
            failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure is null ? exception : new AggregateException(failure.SourceException, exception));
        }

        failure?.Throw();
    }

    /// <inheritdoc/>
    internal override Point GetScreenOrigin() => RootVisual is Window window ? ReadScreenOrigin(window) : default;

    /// <inheritdoc/>
    internal override bool SetCursor(Cursor cursor) =>
        RootVisual is Window { NativeHost: RPF.Presentation.ICursorWindowHost host } && host.SetCursor(cursor.GetCursorType(), cursor.GetData());

    /// <inheritdoc/>
    protected override CompositionTarget GetCompositionTargetCore() => _compositionTarget;

    /// <summary>Reads where the client area of a window or of the window of an open popup is on the screen.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The screen position, or the origin when the host does not report one.</returns>
    private static Point ReadScreenOrigin(Window window)
    {
        if (window.NativeHost is not RPF.Presentation.IPopupWindowHost host)
        {
            return default;
        }

        var ownerRelative = host.CoordinateSpace == RPF.Presentation.PopupCoordinateSpace.OwnerClient;
        if (!RPF.Presentation.PopupPresentationRuntime.TryGetPopupBounds(window, out var bounds) || bounds.IsEmpty)
        {
            return ownerRelative ? default : host.ClientOrigin;
        }

        var owner = ownerRelative && window.Owner is { } parent ? ReadScreenOrigin(parent) : default;
        return new(owner.X + bounds.X, owner.Y + bounds.Y);
    }

    /// <summary>Completes independent source retirement after application callbacks fail.</summary>
    /// <param name="cleanup">The independent cleanup action.</param>
    /// <param name="failure">The failures retained for propagation.</param>
    private static void RunDisposeCleanup(Action cleanup, ref System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            cleanup();
        }
        catch (Exception exception)
        {
            failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure is null ? exception : new AggregateException(failure.SourceException, exception));
        }
    }

    /// <summary>Clears this source's capture even when a different source has since become active.</summary>
    private void RetireMouseCaptureProvider()
    {
        if (_mouseCaptureProvider is null)
        {
            return;
        }

        Mouse.PrimaryDevice.RetireCaptureProvider(this, _mouseCaptureProvider);
    }

    /// <summary>Composes native host operations with the mouse device's stable source identity.</summary>
    /// <param name="source">The presenting source.</param>
    /// <param name="host">The optional native capture host.</param>
    private sealed class WindowMouseCaptureProvider(WindowPresentationSource source, RPF.Presentation.IMouseCaptureWindowHost? host) : IMouseCaptureProvider
    {
        /// <inheritdoc/>
        public bool CaptureMouse()
        {
            if (host?.TryCaptureMouse() == false)
            {
                return false;
            }

            Mouse.PrimaryDevice.ActivateCaptureSource(source);
            return true;
        }

        /// <inheritdoc/>
        public void ReleaseMouseCapture()
        {
            var mouse = Mouse.PrimaryDevice;
            var version = mouse.ProviderCaptureVersion;
            System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
            RunDisposeCleanup(() => host?.ReleaseMouseCapture(), ref failure);
            RunDisposeCleanup(() => mouse.CancelProviderCapture(source, this, version), ref failure);
            failure?.Throw();
        }
    }
}
