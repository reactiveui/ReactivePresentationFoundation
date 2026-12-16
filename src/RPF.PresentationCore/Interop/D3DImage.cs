// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RPF.Presentation.Native;

namespace System.Windows.Interop;

/// <summary>
/// Presents a Direct3D 9 surface as an image. On Windows the dirty rectangles of the surface are copied into the pixels of the image when the image is unlocked.
/// Linux and macOS have no Direct3D, so a back buffer cannot be set there.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "WPF declares IsFrontBufferAvailableChanged as DependencyPropertyChangedEventHandler.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1159", Justification = "WPF declares IsFrontBufferAvailableChanged as DependencyPropertyChangedEventHandler.")]
public class D3DImage : ImageSource
{
    /// <summary>Identifies the <see cref="IsFrontBufferAvailable"/> dependency property.</summary>
    public static readonly DependencyProperty IsFrontBufferAvailableProperty = AvailabilityKey.Key.DependencyProperty;

    /// <summary>The default resolution in dots per inch.</summary>
    private const double DefaultDpi = 96.0;

    /// <summary>Stores the horizontal resolution.</summary>
    private double _dpiX;

    /// <summary>Stores the vertical resolution.</summary>
    private double _dpiY;

    /// <summary>Stores how many times the image is locked.</summary>
    private int _lockCount;

    /// <summary>Stores the surface that the image reads, or null when there is no back buffer.</summary>
    private ID3DBackBuffer? _backBuffer;

    /// <summary>Stores the pointer of the surface that the user set, or zero.</summary>
    private IntPtr _surface;

    /// <summary>Stores whether a lost device may leave the image rendering the last pixels instead of releasing the surface.</summary>
    private bool _softwareFallback;

    /// <summary>Stores the pixels of the image, four bytes each in the order blue, green, red, alpha.</summary>
    private byte[] _pixels = [];

    /// <summary>Stores the width of the back buffer in pixels.</summary>
    private int _pixelWidth;

    /// <summary>Stores the height of the back buffer in pixels.</summary>
    private int _pixelHeight;

    /// <summary>Stores the part of the back buffer that changed since the last unlock, or the empty rectangle.</summary>
    private Int32Rect _dirty;

    /// <summary>Stores whether the image changed while it was locked, so that unlocking raises the change.</summary>
    private bool _changePending;

    /// <summary>Stores the bitmap that <see cref="CopyBackBuffer"/> returned for the current pixels.</summary>
    private BitmapSource? _copy;

    /// <summary>Stores the handlers of <see cref="IsFrontBufferAvailableChanged"/>.</summary>
    private DependencyPropertyChangedEventHandler? _availabilityChanged;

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
        add
        {
            WritePreamble();
            _availabilityChanged += value;
        }

        remove
        {
            WritePreamble();
            _availabilityChanged -= value;
        }
    }

    /// <summary>Gets whether the front buffer is available. It is not once the Direct3D device of the back buffer was lost.</summary>
    public bool IsFrontBufferAvailable => (bool)GetValue(IsFrontBufferAvailableProperty);

    /// <summary>Gets the width of the back buffer in pixels.</summary>
    public int PixelWidth
    {
        get
        {
            ReadPreamble();
            return _pixelWidth;
        }
    }

    /// <summary>Gets the height of the back buffer in pixels.</summary>
    public int PixelHeight
    {
        get
        {
            ReadPreamble();
            return _pixelHeight;
        }
    }

    /// <inheritdoc/>
    public sealed override double Width
    {
        get
        {
            ReadPreamble();
            return PixelsToDIPs(_dpiX, _pixelWidth);
        }
    }

    /// <inheritdoc/>
    public sealed override double Height
    {
        get
        {
            ReadPreamble();
            return PixelsToDIPs(_dpiY, _pixelHeight);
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

    /// <summary>Sets the back buffer. The image keeps a reference to the surface until another back buffer or none is set.</summary>
    /// <param name="backBufferType">The type of the back buffer.</param>
    /// <param name="backBuffer">The back buffer, or <see cref="IntPtr.Zero"/> to release it.</param>
    /// <param name="enableSoftwareFallback">Whether the image keeps showing its last pixels after the device was lost. Otherwise the surface is released then.</param>
    /// <exception cref="InvalidOperationException">The image is not locked.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="backBufferType"/> is not <see cref="D3DResourceType.IDirect3DSurface9"/>.</exception>
    /// <exception cref="PlatformNotSupportedException">The platform has no Direct3D, which is every platform except Windows.</exception>
    /// <exception cref="ArgumentException">The pointer is not a Direct3D 9 surface.</exception>
    /// <exception cref="NotSupportedException">The format of the surface is not supported.</exception>
    public void SetBackBuffer(D3DResourceType backBufferType, IntPtr backBuffer, bool enableSoftwareFallback)
    {
        WritePreamble();
        if (_lockCount == 0)
        {
            throw new InvalidOperationException("The D3DImage must be locked before its back buffer is set.");
        }

        if (backBufferType != D3DResourceType.IDirect3DSurface9)
        {
            throw new ArgumentOutOfRangeException(nameof(backBufferType));
        }

        if (backBuffer != IntPtr.Zero && backBuffer == _surface)
        {
            return;
        }

        Attach(backBuffer == IntPtr.Zero ? null : D3DBackBuffers.Factory.Open(backBuffer), backBuffer, enableSoftwareFallback);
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

    /// <summary>Releases one lock. When the last lock is released the dirty rectangles are read from the back buffer and the image raises its change.</summary>
    public void Unlock()
    {
        WritePreamble();
        if (_lockCount == 0)
        {
            throw new InvalidOperationException("The D3DImage is not locked.");
        }

        _lockCount--;
        if (_lockCount != 0)
        {
            return;
        }

        ReadDirtyRect();
        if (!_changePending)
        {
            return;
        }

        _changePending = false;
        WritePostscript();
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

        if (_backBuffer is null)
        {
            throw new InvalidOperationException("The D3DImage has no back buffer.");
        }

        if (IsOutside(dirtyRect))
        {
            throw new ArgumentOutOfRangeException(nameof(dirtyRect));
        }

        if (!dirtyRect.HasArea)
        {
            return;
        }

        _dirty = _dirty.IsEmpty ? dirtyRect : Union(_dirty, dirtyRect);
        _changePending = true;
    }

    /// <summary>Copies the back buffer to a bitmap.</summary>
    /// <returns>The bitmap, or null when there is no back buffer.</returns>
    protected internal virtual BitmapSource? CopyBackBuffer()
    {
        ReadPreamble();
        if (_backBuffer is null || _pixelWidth == 0 || _pixelHeight == 0)
        {
            return null;
        }

        var format = _backBuffer.HasAlpha ? PixelFormats.Pbgra32 : PixelFormats.Bgr32;
        return _copy ??= BitmapSource.Create(_pixelWidth, _pixelHeight, _dpiX, _dpiY, format, null, _pixels, _pixelWidth * D3DPixelConverter.BytesPerPixel);
    }

    /// <summary>Creates a new instance for the freezable infrastructure.</summary>
    /// <returns>A new image.</returns>
    protected override Freezable CreateInstanceCore() => new D3DImage();

    /// <summary>Makes this instance a copy of another image.</summary>
    /// <param name="sourceFreezable">The image to copy.</param>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopyFrom((D3DImage)sourceFreezable);
    }

    /// <summary>Makes this instance a copy of the current values of another image.</summary>
    /// <param name="sourceFreezable">The image to copy.</param>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopyFrom((D3DImage)sourceFreezable);
    }

    /// <summary>Makes this instance a frozen copy of another image.</summary>
    /// <param name="sourceFreezable">The image to copy.</param>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopyFrom((D3DImage)sourceFreezable);
    }

    /// <summary>Makes this instance a frozen copy of the current values of another image.</summary>
    /// <param name="sourceFreezable">The image to copy.</param>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopyFrom((D3DImage)sourceFreezable);
    }

    /// <summary>A D3DImage cannot be frozen.</summary>
    /// <param name="isChecking">Whether the call only checks if freezing is possible.</param>
    /// <returns>Always false.</returns>
    protected sealed override bool FreezeCore(bool isChecking) => false;

    /// <summary>Gets the smallest rectangle that holds two rectangles.</summary>
    /// <param name="first">The first rectangle.</param>
    /// <param name="second">The second rectangle.</param>
    /// <returns>The union.</returns>
    private static Int32Rect Union(Int32Rect first, Int32Rect second)
    {
        var left = Math.Min(first.X, second.X);
        var top = Math.Min(first.Y, second.Y);
        var right = Math.Max(first.X + first.Width, second.X + second.Width);
        var bottom = Math.Max(first.Y + first.Height, second.Y + second.Height);
        return new(left, top, right - left, bottom - top);
    }

    /// <summary>Replaces the back buffer and resets the pixels.</summary>
    /// <param name="opened">The opened surface, or null when the back buffer is released.</param>
    /// <param name="backBuffer">The pointer of the surface.</param>
    /// <param name="enableSoftwareFallback">Whether the image keeps its pixels after the device was lost.</param>
    private void Attach(ID3DBackBuffer? opened, IntPtr backBuffer, bool enableSoftwareFallback)
    {
        ReleaseBackBuffer();
        _backBuffer = opened;
        _surface = backBuffer;
        _softwareFallback = enableSoftwareFallback;
        _pixelWidth = opened?.Width ?? 0;
        _pixelHeight = opened?.Height ?? 0;
        _pixels = opened is null ? [] : new byte[checked(_pixelWidth * _pixelHeight * D3DPixelConverter.BytesPerPixel)];
        _dirty = Int32Rect.Empty;
        _copy = null;
        _changePending = true;
        SetAvailability(true);
    }

    /// <summary>Reports whether a rectangle has a negative part or reaches outside the back buffer.</summary>
    /// <param name="rect">The rectangle in pixels.</param>
    /// <returns>True when the rectangle is not inside the back buffer.</returns>
    private bool IsOutside(Int32Rect rect) =>
        rect.X < 0 || rect.Y < 0 || rect.Width < 0 || rect.Height < 0 || rect.X > _pixelWidth - rect.Width || rect.Y > _pixelHeight - rect.Height;

    /// <summary>Copies the state of another image: the resolution, and the same back buffer with a copy of its pixels.</summary>
    /// <param name="source">The image to copy.</param>
    private void CopyFrom(D3DImage source)
    {
        _dpiX = source._dpiX;
        _dpiY = source._dpiY;
        if (source._surface == IntPtr.Zero)
        {
            return;
        }

        Lock();
        try
        {
            SetBackBuffer(D3DResourceType.IDirect3DSurface9, source._surface, source._softwareFallback);
            source._pixels.CopyTo(_pixels, 0);
        }
        finally
        {
            Unlock();
        }
    }

    /// <summary>Reads the changed part of the back buffer into the pixels, and handles a lost device.</summary>
    private void ReadDirtyRect()
    {
        if (_backBuffer is null)
        {
            return;
        }

        var rect = _dirty;
        _dirty = Int32Rect.Empty;
        if (!_backBuffer.IsDeviceAvailable)
        {
            SetAvailability(false);
            if (!_softwareFallback)
            {
                ReleaseBackBuffer();
                _changePending = true;
            }

            return;
        }

        SetAvailability(true);
        if (!rect.IsEmpty && _backBuffer.TryRead(rect, _pixels))
        {
            _copy = null;
        }
    }

    /// <summary>Sets <see cref="IsFrontBufferAvailable"/>.</summary>
    /// <param name="available">Whether the front buffer is available.</param>
    private void SetAvailability(bool available)
    {
        if (available != IsFrontBufferAvailable)
        {
            SetValue(AvailabilityKey.Key, available);
        }
    }

    /// <summary>Releases the surface of the back buffer.</summary>
    private void ReleaseBackBuffer()
    {
        _backBuffer?.Dispose();
        _backBuffer = null;
        _surface = IntPtr.Zero;
    }

    /// <summary>Holds the key of the read-only <see cref="IsFrontBufferAvailable"/> property.</summary>
    private static class AvailabilityKey
    {
        /// <summary>The key that sets the property.</summary>
        internal static readonly DependencyPropertyKey Key = DependencyProperty.RegisterReadOnly(
            nameof(IsFrontBufferAvailable),
            typeof(bool),
            typeof(D3DImage),
            new UIPropertyMetadata(true, OnAvailabilityChanged));

        /// <summary>Raises <see cref="IsFrontBufferAvailableChanged"/> after the property changed.</summary>
        /// <param name="owner">The image.</param>
        /// <param name="args">The change.</param>
        private static void OnAvailabilityChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) =>
            ((D3DImage)owner)._availabilityChanged?.Invoke(owner, args);
    }
}
