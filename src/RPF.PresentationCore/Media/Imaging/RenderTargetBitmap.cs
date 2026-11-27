// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Renders visuals into a premultiplied BGRA bitmap.</summary>
public sealed class RenderTargetBitmap : BitmapSource
{
    /// <summary>The number of bytes in a pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The smallest resolution that counts as different from zero.</summary>
    private const double DpiEpsilon = 2.2204460492503131e-16;

    /// <summary>The width in pixels.</summary>
    private int _width;

    /// <summary>The height in pixels.</summary>
    private int _height;

    /// <summary>The horizontal resolution.</summary>
    private double _dpiX;

    /// <summary>The vertical resolution.</summary>
    private double _dpiY;

    /// <summary>The premultiplied BGRA pixels.</summary>
    private byte[] _pixels;

    /// <summary>Whether the snapshot is stale.</summary>
    private bool _dirty = true;

    /// <summary>Initializes a new instance of the <see cref="RenderTargetBitmap"/> class.</summary>
    /// <param name="pixelWidth">The width in pixels.</param>
    /// <param name="pixelHeight">The height in pixels.</param>
    /// <param name="dpiX">The horizontal resolution.</param>
    /// <param name="dpiY">The vertical resolution.</param>
    /// <param name="pixelFormat">The pixel format: <see cref="PixelFormats.Pbgra32"/>, or <see cref="PixelFormats.Default"/>, which means the same.</param>
    public RenderTargetBitmap(int pixelWidth, int pixelHeight, double dpiX, double dpiY, PixelFormat pixelFormat)
    {
        if (pixelFormat == PixelFormats.Default)
        {
            pixelFormat = PixelFormats.Pbgra32;
        }
        else if (pixelFormat != PixelFormats.Pbgra32)
        {
            throw new ArgumentException($"'{pixelFormat}' PixelFormat is not supported for this operation.", nameof(pixelFormat));
        }

        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(pixelWidth, 0);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(pixelHeight, 0);

        _width = pixelWidth;
        _height = pixelHeight;
        _dpiX = dpiX < DpiEpsilon ? BitmapPixelOperations.DefaultDpi : dpiX;
        _dpiY = dpiY < DpiEpsilon ? BitmapPixelOperations.DefaultDpi : dpiY;
        _pixels = new byte[checked(pixelWidth * pixelHeight * BytesPerPixel)];
    }

    /// <inheritdoc/>
    public override int PixelWidth => _width;

    /// <inheritdoc/>
    public override int PixelHeight => _height;

    /// <inheritdoc/>
    public override double DpiX => _dpiX;

    /// <inheritdoc/>
    public override double DpiY => _dpiY;

    /// <summary>Makes every pixel transparent.</summary>
    public void Clear()
    {
        WritePreamble();
        Array.Clear(_pixels);
        _dirty = true;
        WritePostscript();
    }

    /// <summary>Draws a visual over the current contents.</summary>
    /// <param name="visual">The visual to draw.</param>
    public void Render(Visual visual)
    {
        ArgumentNullException.ThrowIfNull(visual);
        WritePreamble();
        var rasterizer = ImageServices.VisualRasterizer ?? throw new InvalidOperationException("The rendering host must register a visual rasterizer before rendering to a bitmap.");
        rasterizer.Rasterize(visual, _pixels, _width, _height, _dpiX, _dpiY);
        _dirty = true;
        WritePostscript();
    }

    /// <summary>Creates a modifiable copy of this bitmap.</summary>
    /// <returns>The copy.</returns>
    public new RenderTargetBitmap Clone() => (RenderTargetBitmap)base.Clone();

    /// <summary>Creates a modifiable copy using current values.</summary>
    /// <returns>The copy.</returns>
    public new RenderTargetBitmap CloneCurrentValue() => (RenderTargetBitmap)base.CloneCurrentValue();

    /// <inheritdoc/>
    internal override void EnsureImageCreated()
    {
        if (!_dirty)
        {
            return;
        }

        _dirty = false;
        SetDeferredSnapshot(Create(_width, _height, _dpiX, _dpiY, PixelFormats.Pbgra32, null, _pixels, _width * BytesPerPixel));
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new RenderTargetBitmap(1, 1, BitmapPixelOperations.DefaultDpi, BitmapPixelOperations.DefaultDpi, PixelFormats.Pbgra32);

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopyFrom((RenderTargetBitmap)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopyFrom((RenderTargetBitmap)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopyFrom((RenderTargetBitmap)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopyFrom((RenderTargetBitmap)sourceFreezable);
    }

    /// <summary>Adopts the geometry and pixels of another instance.</summary>
    /// <param name="source">The bitmap to copy.</param>
    private void CopyFrom(RenderTargetBitmap source)
    {
        _width = source._width;
        _height = source._height;
        _dpiX = source._dpiX;
        _dpiY = source._dpiY;
        _pixels = (byte[])source._pixels.Clone();
        _dirty = true;
    }
}
