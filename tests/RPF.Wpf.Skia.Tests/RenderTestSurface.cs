// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Renders visuals onto small transparent surfaces for pixel assertions.</summary>
internal static class RenderTestSurface
{
    /// <summary>The default surface edge.</summary>
    internal const int Edge = 64;

    /// <summary>Renders a visual onto a transparent premultiplied surface.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="edge">The surface edge in pixels.</param>
    /// <returns>The owned bitmap.</returns>
    internal static SKBitmap Render(Visual visual, int edge = Edge) => Render(new(), visual, edge);

    /// <summary>Renders a visual with an existing renderer onto a transparent premultiplied surface.</summary>
    /// <param name="renderer">The renderer.</param>
    /// <param name="visual">The visual.</param>
    /// <param name="edge">The surface edge in pixels.</param>
    /// <returns>The owned bitmap.</returns>
    internal static SKBitmap Render(SkiaVisualRenderer renderer, Visual visual, int edge = Edge)
    {
        SKBitmap bitmap = new(new SKImageInfo(edge, edge, SKColorType.Bgra8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        renderer.Render(visual, canvas);
        return bitmap;
    }

    /// <summary>Records one filled rectangle.</summary>
    /// <param name="brush">The fill.</param>
    /// <param name="rect">The rectangle.</param>
    /// <returns>The visual.</returns>
    internal static DrawingVisual Rectangle(Brush brush, Rect rect)
    {
        DrawingVisual visual = new();
        using var context = visual.RenderOpen();
        context.DrawRectangle(brush, null, rect);
        return visual;
    }

    /// <summary>Checks that an alpha value is neither transparent nor opaque.</summary>
    /// <param name="alpha">The alpha.</param>
    /// <returns>Whether the pixel is partially covered.</returns>
    internal static bool IsPartial(byte alpha) => alpha is not 0 and < byte.MaxValue;

    /// <summary>Compares two bitmaps byte for byte.</summary>
    /// <param name="left">The first bitmap.</param>
    /// <param name="right">The second bitmap.</param>
    /// <returns>Whether the pixels are identical.</returns>
    internal static bool AreEqual(SKBitmap left, SKBitmap right) => left.Bytes.AsSpan().SequenceEqual(right.Bytes);
}
