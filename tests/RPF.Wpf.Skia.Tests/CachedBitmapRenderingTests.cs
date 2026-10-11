// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies cached bitmap playback through the production Skia renderer.</summary>
public sealed class CachedBitmapRenderingTests
{
    /// <summary>The one-pixel, opaque red BMP fixture.</summary>
    private const string EncodedRedPixel = "Qk06AAAAAAAAADYAAAAoAAAAAQAAAAEAAAABABgAAAAAAAQAAAAAAAAAAAAAAAAAAAAAAAAAAAD/AA==";

    /// <summary>Checks that a frozen cached snapshot renders as the decoded source image.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawImageRendersAFrozenCachedBitmap()
    {
        var source = new SkiaImageDecoder().Decode(Convert.FromBase64String(EncodedRedPixel));
        var cached = new CachedBitmap(source, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        var frozen = (CachedBitmap)cached.GetAsFrozen();
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawImage(frozen, new(0, 0, source.Width, source.Height));
        }

        using var target = new SKBitmap(source.PixelWidth, source.PixelHeight);
        using var canvas = new SKCanvas(target);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);

        await Assert.That(target.GetPixel(0, 0)).IsEqualTo(SKColors.Red);
    }
}
