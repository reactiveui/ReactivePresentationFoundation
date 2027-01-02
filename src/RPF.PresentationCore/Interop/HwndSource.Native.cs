// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Windows.Media;
using RPF.Presentation;

namespace System.Windows.Interop;

/// <summary>The part of the source that talks to its native window: window message hooks, layout in the client area, resolution changes.</summary>
public partial class HwndSource
{
    /// <summary>Stores the size the content asked for when it was last reported to <see cref="AutoResized"/>.</summary>
    private Size _lastAutoSize = Size.Empty;

    /// <summary>Stores whether the root is being laid out, so that the resize it causes does not lay it out again.</summary>
    private bool _isLayingOut;

    /// <summary>Gets whether the source has hooks that the platform has to offer window messages to.</summary>
    internal bool HasHooks => _hooks.Length != 0;

    /// <summary>Gets the native window that the platform created for this source, or null when it has none.</summary>
    internal IHwndSourceWindow? NativeWindow => _nativeWindow;

    /// <summary>Handles the waiting native events of every source that owns a native window.</summary>
    internal static void PumpNativeWindows()
    {
        var sources = RentLiveSources(out var count);
        try
        {
            for (var i = 0; i < count; i++)
            {
                if (sources[i] is HwndSource { _isDisposed: false, _nativeWindow: { } window })
                {
                    window.Pump();
                }
            }
        }
        finally
        {
            ReturnLiveSources(sources);
        }
    }

    /// <summary>Lets a wrapped source release what it holds when it is disposed, after it left the registry.</summary>
    internal virtual void OnSourceDisposing()
    {
    }

    /// <summary>Reads the native handle of the window that the platform created for a wrapped source.</summary>
    /// <returns>The handle, or zero when the platform has none.</returns>
    internal virtual IntPtr QueryNativeHandle() => IntPtr.Zero;

    /// <summary>Tells a wrapped source that its hooks changed, so it connects its window to the hook chain.</summary>
    internal virtual void OnHooksChanged()
    {
    }

    /// <summary>Calls the hooks of the source for a window message, the last added first, until one handles it.</summary>
    /// <param name="hwnd">The window.</param>
    /// <param name="msg">The message.</param>
    /// <param name="wordParameter">The first message parameter.</param>
    /// <param name="longParameter">The second message parameter.</param>
    /// <param name="handled">Set when a hook handled the message.</param>
    /// <returns>The result of the hook that handled the message, or of the last hook that ran.</returns>
    internal IntPtr DispatchHooks(IntPtr hwnd, int msg, IntPtr wordParameter, IntPtr longParameter, ref bool handled)
    {
        var hooks = _hooks;
        var result = IntPtr.Zero;
        for (var i = hooks.Length - 1; i >= 0; i--)
        {
            result = hooks[i](hwnd, msg, wordParameter, longParameter, ref handled);
            if (handled)
            {
                break;
            }
        }

        return result;
    }

    /// <summary>Runs one step of the disposal and keeps its failure, so that the other steps still run.</summary>
    /// <param name="cleanup">The step.</param>
    /// <param name="failure">The failures so far.</param>
    private static void RunCleanup(Action cleanup, ref ExceptionDispatchInfo? failure)
    {
        try
        {
            cleanup();
        }
        catch (Exception exception)
        {
            Capture(exception, ref failure);
        }
    }

    /// <summary>Gives a visual tree the scale of the window, which hosted windows, images and text read.</summary>
    /// <param name="root">The root of the tree, or null.</param>
    /// <param name="scaleX">The horizontal device pixels per logical unit.</param>
    /// <param name="scaleY">The vertical device pixels per logical unit.</param>
    private static void ApplyRootDpi(Visual? root, double scaleX, double scaleY)
    {
        if (root is null)
        {
            return;
        }

        VisualTreeHelper.SetRootDpi(root, new(Scale(scaleX), Scale(scaleY)));
    }

    /// <summary>Gives a usable device scale.</summary>
    /// <param name="scale">The reported scale.</param>
    /// <returns>The scale, or one when it is not positive.</returns>
    private static double Scale(double scale) => scale > 0 ? scale : 1;

    /// <summary>Chooses the length that the arrangement uses.</summary>
    /// <param name="followsContent">Whether the window follows the content.</param>
    /// <param name="desired">The length the content asks for.</param>
    /// <param name="client">The length of the client area.</param>
    /// <returns>The desired length when the window follows the content or has no client area, else the client length.</returns>
    private static double Pick(bool followsContent, double desired, double client) => followsContent || double.IsPositiveInfinity(client) ? desired : client;

    /// <summary>Gives the size of the client area in logical units.</summary>
    /// <param name="window">The native window, or null.</param>
    /// <param name="scaleX">The horizontal device pixels per logical unit.</param>
    /// <param name="scaleY">The vertical device pixels per logical unit.</param>
    /// <returns>The size, which is infinite without a window.</returns>
    private static Size ClientSize(IHwndSourceWindow? window, double scaleX, double scaleY) =>
        window is null ? new Size(double.PositiveInfinity, double.PositiveInfinity) : new Size(window.ClientWidth / scaleX, window.ClientHeight / scaleY);

    /// <summary>Keeps a failure of a disposal step.</summary>
    /// <param name="exception">The failure.</param>
    /// <param name="failure">The failures so far.</param>
    private static void Capture(Exception exception, ref ExceptionDispatchInfo? failure) =>
        failure = ExceptionDispatchInfo.Capture(failure is null ? exception : new AggregateException(failure.SourceException, exception));

    /// <summary>Asks the factory for the window of this source.</summary>
    /// <param name="factory">The factory.</param>
    /// <param name="parameters">The creation parameters.</param>
    /// <returns>The window, or null when the platform cannot create it.</returns>
    private IHwndSourceWindow? CreateNativeWindow(IHwndSourceWindowFactory factory, HwndSourceParameters parameters) => factory.Create(parameters, new NativeClient(this));

    /// <summary>Lays out the root visual in the client area of the window, and sizes the window to the content when asked to.</summary>
    private void LayoutRoot()
    {
        if (_isLayingOut || _isDisposed || RootVisual is not UIElement root)
        {
            return;
        }

        var mode = _sizeToContent;
        var window = _nativeWindow;
        if (window is null && mode == SizeToContent.Manual)
        {
            return;
        }

        _isLayingOut = true;
        try
        {
            LayoutCore(root, window, mode);
        }
        finally
        {
            _isLayingOut = false;
        }
    }

    /// <summary>Measures and arranges the root visual for the client area of the window.</summary>
    /// <param name="root">The root element.</param>
    /// <param name="window">The native window, or null.</param>
    /// <param name="mode">How the window follows the content.</param>
    private void LayoutCore(UIElement root, IHwndSourceWindow? window, SizeToContent mode)
    {
        var scaleX = Scale(window?.DpiScaleX ?? 1);
        var scaleY = Scale(window?.DpiScaleY ?? 1);
        var client = ClientSize(window, scaleX, scaleY);
        var sizesWidth = mode is SizeToContent.Width or SizeToContent.WidthAndHeight;
        var sizesHeight = mode is SizeToContent.Height or SizeToContent.WidthAndHeight;
        root.Measure(new(sizesWidth ? double.PositiveInfinity : client.Width, sizesHeight ? double.PositiveInfinity : client.Height));
        var desired = root.DesiredSize;
        if (mode != SizeToContent.Manual)
        {
            ReportAutoSize(window, desired, scaleX, scaleY, sizesWidth, sizesHeight);
        }

        root.Arrange(new(new(Pick(sizesWidth, desired.Width, client.Width), Pick(sizesHeight, desired.Height, client.Height))));
    }

    /// <summary>Reports the size the content asks for and resizes the window to it.</summary>
    /// <param name="window">The native window, or null.</param>
    /// <param name="desired">The size the content asks for.</param>
    /// <param name="scaleX">The horizontal device pixels per logical unit.</param>
    /// <param name="scaleY">The vertical device pixels per logical unit.</param>
    /// <param name="sizesWidth">Whether the width follows the content.</param>
    /// <param name="sizesHeight">Whether the height follows the content.</param>
    private void ReportAutoSize(IHwndSourceWindow? window, Size desired, double scaleX, double scaleY, bool sizesWidth, bool sizesHeight)
    {
        if (desired == _lastAutoSize)
        {
            return;
        }

        _lastAutoSize = desired;
        AutoResized?.Invoke(this, new(desired));
        if (window is null)
        {
            return;
        }

        var width = sizesWidth ? (int)Math.Ceiling(desired.Width * scaleX) : window.ClientWidth;
        var height = sizesHeight ? (int)Math.Ceiling(desired.Height * scaleY) : window.ClientHeight;
        window.Resize(width, height, _adjustSizingForNonClientArea);
    }

    /// <summary>Connects the hooks, the layout and the resolution of a source to the native window that the platform created for it.</summary>
    /// <param name="owner">The source.</param>
    private sealed class NativeClient(HwndSource owner) : IHwndSourceWindowClient
    {
        /// <inheritdoc/>
        public Visual? RootVisual => owner._hwndTarget?.RootVisual ?? owner.RootVisual;

        /// <inheritdoc/>
        public nint OnWindowMessage(nint hwnd, int msg, nint wordParameter, nint longParameter, ref bool handled) => owner.DispatchHooks(hwnd, msg, wordParameter, longParameter, ref handled);

        /// <inheritdoc/>
        public void OnClientSizeChanged(int pixelWidth, int pixelHeight) => owner.LayoutRoot();

        /// <inheritdoc/>
        public bool OnDpiChanged(double oldScaleX, double oldScaleY, double newScaleX, double newScaleY, Rect suggestedBounds)
        {
            owner._hwndTarget?.SetDpi(newScaleX, newScaleY);
            ApplyRootDpi(owner.RootVisual, newScaleX, newScaleY);
            var args = new HwndDpiChangedEventArgs(new(oldScaleX, oldScaleY), new(newScaleX, newScaleY), suggestedBounds);
            owner.OnDpiChanged(args);
            owner.LayoutRoot();
            return args.Handled;
        }

        /// <inheritdoc/>
        public void OnWindowDestroyed()
        {
            owner.Dispose();
        }
    }
}
