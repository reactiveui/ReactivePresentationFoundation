// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.Cryptography;
using System.Windows;
using RPF.Wpf.Skia;
using SkiaSharp;

namespace RPF.Validation.DecoratorContent;

/// <summary>Captures actual arranged content with the CPU renderer.</summary>
internal static class RasterCapture
{
    /// <summary>The largest permitted capture dimension.</summary>
    private const int MaximumExtent = 2400;

    /// <summary>The lossless PNG encoder quality parameter.</summary>
    private const int PngQuality = 100;

    /// <summary>The minimum nonwhite coverage required of a real scene.</summary>
    private const int MinimumPaintedPixels = 32;

    /// <summary>Renders a real arranged root and writes a fresh image.</summary>
    /// <param name="visual">The actual arranged element.</param>
    /// <param name="path">The fresh PNG path.</param>
    /// <returns>Scalar observations of the actual pixels.</returns>
    internal static object Capture(UIElement visual, string path)
    {
        var width = checked((int)Math.Ceiling(visual.RenderSize.Width));
        var height = checked((int)Math.Ceiling(visual.RenderSize.Height));
        if (width <= 0 || height <= 0 || width > MaximumExtent || height > MaximumExtent)
        {
            throw new InvalidOperationException("The real scene has invalid or excessive arranged dimensions.");
        }

        using var surface = SKSurface.Create(new SKImageInfo(width, height));
        surface.Canvas.Clear(SKColors.White);
        surface.Canvas.Translate(-(float)visual.Bounds.X, -(float)visual.Bounds.Y);
        new SkiaVisualRenderer().Render(visual, surface.Canvas);
        using var image = surface.Snapshot();
        using var bitmap = SKBitmap.FromImage(image) ?? throw new InvalidOperationException("The actual Skia image could not be read.");
        var painted = CountChanged(bitmap, null);
        if (painted < MinimumPaintedPixels)
        {
            throw new InvalidOperationException("The real scene has no meaningful painted area.");
        }

        using var encoded = image.Encode(SKEncodedImageFormat.Png, PngQuality) ?? throw new InvalidOperationException("The actual Skia image could not be encoded.");
        using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
        {
            encoded.SaveTo(output);
        }

        using var input = File.OpenRead(path);
        return new { path, width, height, painted, sha256 = Convert.ToHexStringLower(SHA256.HashData(input)) };
    }

    /// <summary>Counts actual pixel changes between equal-sized focused captures.</summary>
    /// <param name="beforePath">The earlier actual PNG.</param>
    /// <param name="afterPath">The later actual PNG.</param>
    /// <returns>The number of changed pixels.</returns>
    internal static int Compare(string beforePath, string afterPath)
    {
        using var before = SKBitmap.Decode(beforePath) ?? throw new InvalidDataException("The initial actual PNG could not be decoded.");
        using var after = SKBitmap.Decode(afterPath) ?? throw new InvalidDataException("The updated actual PNG could not be decoded.");
        if (before.Width != after.Width || before.Height != after.Height)
        {
            throw new InvalidOperationException("The focused frame unexpectedly changed dimensions.");
        }

        return CountChanged(before, after);
    }

    /// <summary>Reads real raster pixels without an expected-image substitute.</summary>
    /// <param name="before">The actual initial raster.</param>
    /// <param name="after">The actual updated raster, or null for white-background coverage.</param>
    /// <returns>The actual differing pixel count.</returns>
    private static int CountChanged(SKBitmap before, SKBitmap? after)
    {
        var changed = 0;
        for (var y = 0; y < before.Height; y++)
        {
            for (var x = 0; x < before.Width; x++)
            {
                if (before.GetPixel(x, y) != (after?.GetPixel(x, y) ?? SKColors.White))
                {
                    changed++;
                }
            }
        }

        return changed;
    }
}
