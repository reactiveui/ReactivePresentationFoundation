// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia;

/// <summary>Uploads internal bitmap pixel snapshots to Skia.</summary>
internal static class SkiaBitmapSourceFactory
{
    /// <summary>Determines whether an image's native snapshot can be reused across draws.</summary>
    /// <param name="source">The source image.</param>
    /// <returns>Whether the snapshot is safe to cache.</returns>
    internal static bool CanCache(ImageSource source)
    {
        if (!source.IsFrozen)
        {
            return false;
        }

        if (source is not BitmapSource bitmap)
        {
            return true;
        }

        // A frozen deferred image can start downloading only when its dimensions are read.
        _ = bitmap.PixelWidth;
        if (bitmap.IsDownloading)
        {
            return false;
        }

        // Keep delayed and converted sources uncached while their broader lifetime semantics remain incomplete.
        return bitmap is not (FormatConvertedBitmap or ColorConvertedBitmap) &&
            (bitmap is not BitmapImage image || (image.CreateOptions & BitmapCreateOptions.DelayCreation) == 0);
    }

    /// <summary>Creates an owned image from tightly packed BGRA pixels.</summary>
    /// <param name="source">The source pixel snapshot.</param>
    /// <returns>The Skia image.</returns>
    internal static SKImage CreateBgraImage(BitmapSource source)
    {
        bool premultiplied = source.Format == PixelFormats.Pbgra32;
        var info = new SKImageInfo(source.PixelWidth, source.PixelHeight, SKColorType.Bgra8888, premultiplied ? SKAlphaType.Premul : SKAlphaType.Unpremul);
        using var bitmap = new SKBitmap(info);
        if (premultiplied)
        {
            source.CopyPixels(Int32Rect.Empty, bitmap.GetPixels(), checked(info.RowBytes * info.Height), info.RowBytes);
        }
        else
        {
            ((RPF.Presentation.IBgraBitmapPixels)source).CopyBgra32Pixels(bitmap.GetPixelSpan());
        }

        bitmap.SetImmutable();
        return SKImage.FromBitmap(bitmap) ?? throw new InvalidOperationException("The BGRA pixels cannot be uploaded.");
    }
}
