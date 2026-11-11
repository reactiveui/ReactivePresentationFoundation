// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace System.Windows.Interop;

/// <summary>Presents a Direct3D surface as an image. This platform has no Direct3D devices, so only an empty back buffer can be set.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "WPF declares IsFrontBufferAvailableChanged as DependencyPropertyChangedEventHandler.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1159", Justification = "WPF declares IsFrontBufferAvailableChanged as DependencyPropertyChangedEventHandler.")]
public class D3DImage : ImageSource
{
    /// <summary>Identifies the <see cref="IsFrontBufferAvailable"/> dependency property.</summary>
    public static readonly DependencyProperty IsFrontBufferAvailableProperty = DependencyProperty.RegisterReadOnly(
        nameof(IsFrontBufferAvailable),
        typeof(bool),
        typeof(D3DImage),
        new UIPropertyMetadata(true)).DependencyProperty;

    /// <summary>The default resolution in dots per inch.</summary>
    private const double DefaultDpi = 96.0;

    /// <summary>Stores the horizontal resolution.</summary>
    private double _dpiX;

    /// <summary>Stores the vertical resolution.</summary>
    private double _dpiY;

    /// <summary>Stores how many times the image is locked.</summary>
    private int _lockCount;

    /// <summary>Initializes a new instance of the <see cref="D3DImage"/> class with a resolution of 96 dots per inch.</summary>
    public D3DImage()
        : this(DefaultDpi, DefaultDpi)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="D3DImage"/> class.</summary>
    /// <param name="dpiX">The horizontal resolution.</param>
    /// <param name="dpiY">The vertical resolution.</param>
    public D3DImage(double dpiX, double dpiY)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(dpiX);
        ArgumentOutOfRangeException.ThrowIfNegative(dpiY);
        _dpiX = dpiX;
        _dpiY = dpiY;
    }

    /// <summary>Occurs when <see cref="IsFrontBufferAvailable"/> changes.</summary>
    public event DependencyPropertyChangedEventHandler IsFrontBufferAvailableChanged
    {
        add => _ = value;
        remove => _ = value;
    }

    /// <summary>Gets whether the front buffer is available. It always is, because no device can be lost on this platform.</summary>
    public bool IsFrontBufferAvailable => (bool)GetValue(IsFrontBufferAvailableProperty);

    /// <summary>Gets the width of the back buffer in pixels.</summary>
    public int PixelWidth
    {
        get
        {
            ReadPreamble();
            return 0;
        }
    }

    /// <summary>Gets the height of the back buffer in pixels.</summary>
    public int PixelHeight
    {
        get
        {
            ReadPreamble();
            return 0;
        }
    }

    /// <inheritdoc/>
    public sealed override double Width
    {
        get
        {
            ReadPreamble();
            return PixelsToDIPs(_dpiX, 0);
        }
    }

    /// <inheritdoc/>
    public sealed override double Height
    {
        get
        {
            ReadPreamble();
            return PixelsToDIPs(_dpiY, 0);
        }
    }

    /// <inheritdoc/>
    public sealed override ImageMetadata? Metadata
    {
        get
        {
            ReadPreamble();
            return null;
        }
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent copy.</returns>
    public new D3DImage Clone() => (D3DImage)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent copy.</returns>
    public new D3DImage CloneCurrentValue() => (D3DImage)base.CloneCurrentValue();

    /// <summary>Sets the back buffer.</summary>
    /// <param name="backBufferType">The type of the back buffer.</param>
    /// <param name="backBuffer">The back buffer, or <see cref="IntPtr.Zero"/> to release it.</param>
    public void SetBackBuffer(D3DResourceType backBufferType, IntPtr backBuffer) => SetBackBuffer(backBufferType, backBuffer, false);

    /// <summary>Sets the back buffer.</summary>
    /// <param name="backBufferType">The type of the back buffer.</param>
    /// <param name="backBuffer">The back buffer, or <see cref="IntPtr.Zero"/> to release it.</param>
    /// <param name="enableSoftwareFallback">Whether the surface may be rendered in software.</param>
    /// <exception cref="PlatformNotSupportedException">A non-null back buffer is supplied, because Direct3D surfaces cannot be read on this platform.</exception>
    public void SetBackBuffer(D3DResourceType backBufferType, IntPtr backBuffer, bool enableSoftwareFallback)
    {
        _ = enableSoftwareFallback;
        WritePreamble();
        if (backBufferType != D3DResourceType.IDirect3DSurface9)
        {
            throw new ArgumentOutOfRangeException(nameof(backBufferType));
        }

        if (_lockCount == 0)
        {
            throw new InvalidOperationException("The D3DImage must be locked before its back buffer is set.");
        }

        if (backBuffer == IntPtr.Zero)
        {
            return;
        }

        throw new PlatformNotSupportedException("Direct3D surfaces cannot be read on this platform.");
    }

    /// <summary>Locks the image so the back buffer can be updated.</summary>
    public void Lock()
    {
        WritePreamble();
        _lockCount++;
    }

    /// <summary>Tries to lock the image.</summary>
    /// <param name="timeout">How long to wait for the lock.</param>
    /// <returns>Whether the lock was obtained.</returns>
    public bool TryLock(Duration timeout)
    {
        WritePreamble();
        if (timeout == Duration.Automatic)
        {
            throw new ArgumentOutOfRangeException(nameof(timeout));
        }

        _lockCount++;
        return true;
    }

    /// <summary>Releases one lock.</summary>
    public void Unlock()
    {
        WritePreamble();
        if (_lockCount == 0)
        {
            throw new InvalidOperationException("The D3DImage is not locked.");
        }

        _lockCount--;
    }

    /// <summary>Marks part of the back buffer as changed.</summary>
    /// <param name="dirtyRect">The changed part of the back buffer.</param>
    public void AddDirtyRect(Int32Rect dirtyRect)
    {
        WritePreamble();
        if (_lockCount == 0)
        {
            throw new InvalidOperationException("The D3DImage must be locked before dirty rectangles are added.");
        }

        if (dirtyRect.X < 0 || dirtyRect.Y < 0 || dirtyRect.Width < 0 || dirtyRect.Height < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(dirtyRect));
        }

        throw new InvalidOperationException("The D3DImage has no back buffer.");
    }

    /// <summary>Copies the back buffer to a bitmap.</summary>
    /// <returns>The bitmap, or null when there is no back buffer.</returns>
    protected internal virtual BitmapSource? CopyBackBuffer()
    {
        ReadPreamble();
        return null;
    }

    /// <summary>Creates a new instance for the freezable infrastructure.</summary>
    /// <returns>A new image.</returns>
    protected override Freezable CreateInstanceCore() => new D3DImage();

    /// <summary>Makes this instance a copy of another image.</summary>
    /// <param name="sourceFreezable">The image to copy.</param>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopyResolution((D3DImage)sourceFreezable);
    }

    /// <summary>Makes this instance a copy of the current values of another image.</summary>
    /// <param name="sourceFreezable">The image to copy.</param>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopyResolution((D3DImage)sourceFreezable);
    }

    /// <summary>Makes this instance a frozen copy of another image.</summary>
    /// <param name="sourceFreezable">The image to copy.</param>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopyResolution((D3DImage)sourceFreezable);
    }

    /// <summary>Makes this instance a frozen copy of the current values of another image.</summary>
    /// <param name="sourceFreezable">The image to copy.</param>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopyResolution((D3DImage)sourceFreezable);
    }

    /// <summary>A D3DImage cannot be frozen.</summary>
    /// <param name="isChecking">Whether the call only checks if freezing is possible.</param>
    /// <returns>Always false.</returns>
    protected sealed override bool FreezeCore(bool isChecking) => false;

    /// <summary>Copies the resolution of another image.</summary>
    /// <param name="source">The image to copy from.</param>
    private void CopyResolution(D3DImage source)
    {
        _dpiX = source._dpiX;
        _dpiY = source._dpiY;
    }
}
