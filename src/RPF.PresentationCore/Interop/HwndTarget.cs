// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows.Interop;

/// <summary>Renders a visual tree into a window. This platform has no native windows, so the target only holds its settings.</summary>
public class HwndTarget : CompositionTarget
{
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
        }
    } = Colors.Transparent;

    /// <summary>Gets whether the window uses per-pixel opacity.</summary>
    public bool UsesPerPixelOpacity
    {
        get
        {
            VerifyNotDisposed();
            return false;
        }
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
        base.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>Throws when the target has been disposed.</summary>
    private void VerifyNotDisposed() => ObjectDisposedException.ThrowIf(_isDisposed, this);
}
