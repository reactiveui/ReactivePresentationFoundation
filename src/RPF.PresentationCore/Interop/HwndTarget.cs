// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using RPF.Presentation;

namespace System.Windows.Interop;

/// <summary>Renders a visual tree into a window. The target of a source that owns a native window draws into that window; the target of a wrapped window only holds its settings.</summary>
public class HwndTarget : CompositionTarget
{
    /// <summary>The number of device pixels of one logical unit at the default resolution.</summary>
    private const double DefaultScale = 1;

    /// <summary>The window the target draws into, or null when the target only holds settings.</summary>
    private IHwndSourceWindow? _window;

    /// <summary>Stores whether the target has been disposed.</summary>
    private bool _isDisposed;

    /// <summary>Initializes a new instance of the <see cref="HwndTarget"/> class.</summary>
    /// <param name="hwnd">The window that is rendered into.</param>
    public HwndTarget(IntPtr hwnd)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(hwnd, IntPtr.Zero);
        Handle = hwnd;
    }

    /// <summary>Gets or sets the render mode preference.</summary>
    public RenderMode RenderMode
    {
        get
        {
            VerifyNotDisposed();
            return field;
        }

        set
        {
            VerifyNotDisposed();
            if (value is not (RenderMode.Default or RenderMode.SoftwareOnly))
            {
                throw new ComponentModel.InvalidEnumArgumentException(nameof(value), (int)value, typeof(RenderMode));
            }

            field = value;
            _window?.SetSoftwareOnly(value == RenderMode.SoftwareOnly);
        }
    }

    /// <inheritdoc/>
    public override Visual? RootVisual
    {
        get
        {
            VerifyNotDisposed();
            return base.RootVisual;
        }

        set
        {
            VerifyNotDisposed();
            base.RootVisual = value;
            _window?.Invalidate();
        }
    }

    /// <inheritdoc/>
    public override Matrix TransformToDevice
    {
        get
        {
            VerifyNotDisposed();
            return base.TransformToDevice;
        }
    }

    /// <inheritdoc/>
    public override Matrix TransformFromDevice
    {
        get
        {
            VerifyNotDisposed();
            return base.TransformFromDevice;
        }
    }

    /// <summary>Gets or sets the color painted behind the content.</summary>
    public Color BackgroundColor
    {
        get
        {
            VerifyNotDisposed();
            return field;
        }

        set
        {
            VerifyNotDisposed();
            field = value;
            _window?.SetBackgroundColor(value);
        }
    } = Colors.Transparent;

    /// <summary>Gets whether the window uses per-pixel opacity.</summary>
    public bool UsesPerPixelOpacity
    {
        get
        {
            VerifyNotDisposed();
            return field;
        }

        internal set => field = value;
    }

    /// <summary>Gets whether the target has been disposed.</summary>
    internal bool IsDisposed => _isDisposed;

    /// <summary>Gets the window that is rendered into.</summary>
    internal IntPtr Handle { get; }

    /// <inheritdoc/>
    public override void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _window = null;
        base.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>Connects the target to the native window it draws into.</summary>
    /// <param name="window">The native window.</param>
    internal void AttachWindow(IHwndSourceWindow window)
    {
        _window = window;
        window.SetSoftwareOnly(RenderMode == RenderMode.SoftwareOnly);
        window.SetBackgroundColor(BackgroundColor);
        SetDpi(window.DpiScaleX, window.DpiScaleY);
    }

    /// <summary>Sets the resolution that the device transforms are computed from.</summary>
    /// <param name="scaleX">The horizontal device pixels per logical unit.</param>
    /// <param name="scaleY">The vertical device pixels per logical unit.</param>
    internal void SetDpi(double scaleX, double scaleY)
    {
        var x = scaleX > 0 ? scaleX : DefaultScale;
        var y = scaleY > 0 ? scaleY : DefaultScale;
        base.TransformToDevice = new(x, 0, 0, y, 0, 0);
        base.TransformFromDevice = new(DefaultScale / x, 0, 0, DefaultScale / y, 0, 0);
    }

    /// <summary>Throws when the target has been disposed.</summary>
    private void VerifyNotDisposed() => ObjectDisposedException.ThrowIf(_isDisposed, this);
}
