// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using SkiaSharp;

namespace RPF.Wpf.Skia;

/// <summary>Rasterizes visual trees with the Skia renderer.</summary>
public sealed class SkiaVisualRasterizer : IVisualRasterizer
{
    /// <summary>The number of bytes in a BGRA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The device-independent resolution.</summary>
    private const double DeviceIndependentDpi = 96.0;

    /// <inheritdoc/>
    public void Rasterize(Visual visual, byte[] pixels, int pixelWidth, int pixelHeight, double dpiX, double dpiY)
    {
        ArgumentNullException.ThrowIfNull(visual);
        ArgumentNullException.ThrowIfNull(pixels);
        var info = new SKImageInfo(pixelWidth, pixelHeight, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var bitmap = new SKBitmap(info);
        System.Runtime.InteropServices.Marshal.Copy(pixels, 0, bitmap.GetPixels(), pixelWidth * pixelHeight * BytesPerPixel);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Scale((float)(dpiX / DeviceIndependentDpi), (float)(dpiY / DeviceIndependentDpi));
            new SkiaVisualRenderer().Render(visual, canvas);
        }

        System.Runtime.InteropServices.Marshal.Copy(bitmap.GetPixels(), pixels, 0, pixelWidth * pixelHeight * BytesPerPixel);
    }
}
