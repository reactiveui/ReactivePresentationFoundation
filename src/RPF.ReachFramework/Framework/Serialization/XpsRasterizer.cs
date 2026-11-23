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

    /// <summary>Renders a region of the drawing space to a bitmap.</summary>
    /// <typeparam name="TState">The type of the state the drawing needs.</typeparam>
    /// <param name="region">The region of the drawing space the bitmap covers.</param>
    /// <param name="state">The state passed to <paramref name="draw"/>.</param>
    /// <param name="draw">Draws the content into a context whose origin is the top-left corner of the region.</param>
    /// <returns>The bitmap, or null when no rasterizer is registered or the region has no area.</returns>
    internal static BitmapSource? Render<TState>(Rect region, TState state, Action<DrawingContext, TState> draw)
    {
        if (!IsAvailable || !XpsMarkupText.IsRenderable(region) || region.Width <= 0 || region.Height <= 0)
        {
            return null;
        }

        var (width, height) = PixelSize(region);
        var host = new DrawingVisual();
        using (var context = host.RenderOpen())
        {
            context.PushTransform(new TranslateTransform(-region.X, -region.Y));
            draw(context, state);
            context.Pop();
        }

        // The resolution is chosen so the bitmap covers the region exactly.
        var bitmap = new RenderTargetBitmap(width, height, width * DeviceIndependentDpi / region.Width, height * DeviceIndependentDpi / region.Height, PixelFormats.Pbgra32);
        bitmap.Render(host);
        return bitmap;
    }

    /// <summary>Gets the size in pixels of the bitmap of a region.</summary>
    /// <param name="region">The region.</param>
    /// <returns>The size, at least one pixel in each direction and with at most the pixel limit.</returns>
    private static (int Width, int Height) PixelSize(Rect region)
    {
        var width = Math.Max(1, Math.Ceiling(region.Width * RasterDpi / DeviceIndependentDpi));
        var height = Math.Max(1, Math.Ceiling(region.Height * RasterDpi / DeviceIndependentDpi));
        if (width * height > MaximumPixels)
        {
            var factor = Math.Sqrt(MaximumPixels / (width * height));
            width = Math.Max(1, Math.Floor(width * factor));
            height = Math.Max(1, Math.Floor(height * factor));
        }

        return ((int)width, (int)height);
    }
}
