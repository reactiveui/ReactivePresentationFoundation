// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/AlphaFlattener/Utility.cs.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace System.Windows.Xps.Serialization;

/// <summary>
/// Renders content that fixed page markup cannot express to a bitmap at the rasterization resolution of the XPS serializer. The pixels
/// come from the visual rasterizer the rendering host registered; without one nothing is rendered and the caller writes what markup can hold.
/// </summary>
internal static class XpsRasterizer
{
    /// <summary>The resolution, in dots per inch, content is rasterized at, which is the one WPF uses.</summary>
    private const double RasterDpi = 150;

    /// <summary>The resolution of device independent units.</summary>
    private const double DeviceIndependentDpi = 96;

    /// <summary>The width of the largest bitmap in pixels, which together with its height limits the pixels one bitmap holds.</summary>
    private const double MaximumWidth = 3840;

    /// <summary>The height of the largest bitmap in pixels.</summary>
    private const double MaximumHeight = 2160;

    /// <summary>The most pixels one bitmap holds; a larger region is rasterized at a lower resolution.</summary>
    private const double MaximumPixels = MaximumWidth * MaximumHeight;

    /// <summary>Gets a value indicating whether the rendering host registered a visual rasterizer.</summary>
    internal static bool IsAvailable => ImageServices.VisualRasterizer is not null;

    /// <summary>Cuts a region of the drawing space to the part that lies on the page.</summary>
    /// <param name="region">The region in the drawing space.</param>
    /// <param name="toPage">The transform from the drawing space to the page, as the canvases above the content set it.</param>
    /// <param name="page">The size of the page, whose top-left corner is the origin; an empty size or a transform that cannot be inverted cuts nothing.</param>
    /// <returns>The part of the region on the page, in the drawing space (the bounding box of the page there when the transform rotates); empty when none of it is on the page.</returns>
    internal static Rect ClipToPage(Rect region, Matrix toPage, Size page)
    {
        if (region.IsEmpty || page.IsEmpty || page.Width <= 0 || page.Height <= 0 || !toPage.HasInverse)
        {
            return region;
        }

        var fromPage = toPage;
        fromPage.Invert();
        return Rect.Intersect(region, Rect.Transform(new(0, 0, page.Width, page.Height), fromPage));
    }

    /// <summary>Renders a region of the drawing space to a bitmap at the resolution of the page.</summary>
    /// <typeparam name="TState">The type of the state the drawing needs.</typeparam>
    /// <param name="region">The region of the drawing space the bitmap covers.</param>
    /// <param name="toPage">The transform from the drawing space to the page; its scale sets the resolution on the page.</param>
    /// <param name="state">The state passed to <paramref name="draw"/>.</param>
    /// <param name="draw">Draws the content into a context whose origin is the top-left corner of the region.</param>
    /// <returns>The bitmap, or null when no rasterizer is registered or the region has no area.</returns>
    internal static BitmapSource? Render<TState>(Rect region, Matrix toPage, TState state, Action<DrawingContext, TState> draw)
    {
        if (!IsAvailable || !XpsMarkupText.IsRenderable(region) || region.Width <= 0 || region.Height <= 0)
        {
            return null;
        }

        var (width, height, dpiFactor) = PixelSize(region, toPage);
        var host = new DrawingVisual();
        using (var context = host.RenderOpen())
        {
            context.PushTransform(new TranslateTransform(-region.X, -region.Y));
            draw(context, state);
            context.Pop();
        }

        // WPF retains the raster DPI after truncating the device extent.
        var bitmap = new RenderTargetBitmap(
            width,
            height,
            AxisLength(toPage.M11, toPage.M12) * RasterDpi * dpiFactor,
            AxisLength(toPage.M21, toPage.M22) * RasterDpi * dpiFactor,
            PixelFormats.Pbgra32);
        bitmap.Render(host);
        return bitmap;
    }

    /// <summary>Gets the size in pixels of the bitmap of a region.</summary>
    /// <param name="region">The region.</param>
    /// <param name="toPage">The transform from the region to the page.</param>
    /// <returns>The size, at least one pixel in each direction and with at most the pixel limit.</returns>
    private static (int Width, int Height, double DpiFactor) PixelSize(Rect region, Matrix toPage)
    {
        // The canvases above the content scale and rotate it, so the bitmap has the resolution of the page along the axes the content is drawn on.
        var scaleX = AxisLength(toPage.M11, toPage.M12);
        var scaleY = AxisLength(toPage.M21, toPage.M22);
        var width = Math.Max(1, Math.Floor(region.Width * scaleX * RasterDpi / DeviceIndependentDpi));
        var height = Math.Max(1, Math.Floor(region.Height * scaleY * RasterDpi / DeviceIndependentDpi));
        var dpiFactor = 1D;
        if (width * height > MaximumPixels)
        {
            var factor = Math.Sqrt(MaximumPixels / (width * height));
            dpiFactor = factor;
            width = Math.Max(1, Math.Floor(width * factor));
            height = Math.Max(1, Math.Floor(height * factor));
        }

        return ((int)width, (int)height, dpiFactor);
    }

    /// <summary>Gets the length of an axis of a transform.</summary>
    /// <param name="x">The x component of the axis.</param>
    /// <param name="y">The y component of the axis.</param>
    /// <returns>The length; one for an axis that has none, so a degenerate transform leaves the resolution as it is.</returns>
    private static double AxisLength(double x, double y)
    {
        var length = Math.Sqrt((x * x) + (y * y));
        return double.IsFinite(length) && length > 0 ? length : 1;
    }
}
