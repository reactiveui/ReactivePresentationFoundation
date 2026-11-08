// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia;

/// <summary>Uploads internal bitmap pixel snapshots to Skia.</summary>
internal static class SkiaBitmapSourceFactory
{
    /// <summary>Creates an owned image from tightly packed, straight-alpha BGRA pixels.</summary>
    /// <param name="source">The source pixel snapshot.</param>
    /// <returns>The Skia image.</returns>
    internal static SKImage CreateBgraImage(BitmapSource source)
    {
        var info = new SKImageInfo(source.PixelWidth, source.PixelHeight, SKColorType.Bgra8888, SKAlphaType.Unpremul);
        using var bitmap = new SKBitmap(info);
        ((RPF.Presentation.IBgraBitmapPixels)source).CopyBgra32Pixels(bitmap.GetPixelSpan());
        bitmap.SetImmutable();
        return SKImage.FromBitmap(bitmap) ?? throw new InvalidOperationException("The BGRA pixels cannot be uploaded.");
    }
}
