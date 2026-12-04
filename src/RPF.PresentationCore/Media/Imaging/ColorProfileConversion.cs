// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Imaging/BitmapImage.cs and BitmapSource.cs.
using System.Collections.ObjectModel;
using RPF.Presentation;

namespace System.Windows.Media.Imaging;

/// <summary>Converts decoded pixels through the color profile embedded in the image to the profile of the rendering format, as WPF does.</summary>
internal static class ColorProfileConversion
{
    /// <summary>Reads the color profile that the first frame of an encoded image embeds.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <returns>The profile of the first frame, or null when the image embeds no valid profile.</returns>
    internal static ColorContext? ReadFirstContext(byte[] bytes)
    {
        var format = BitmapContainers.Detect(bytes);
        if (format is not (BitmapContainerFormat.Jpeg or BitmapContainerFormat.Png or BitmapContainerFormat.Tiff))
        {
            return null;
        }

        try
        {
            MetadataNode? root = null;
            if (format == BitmapContainerFormat.Tiff)
            {
                var roots = ImageMetadataReader.ReadFrames(bytes, format);
                root = roots.Count == 0 ? null : roots[0];
            }

            return FirstContext(EmbeddedColorProfiles.Read(bytes, format, 0, root));
        }
        catch (Exception exception) when (exception is FormatException or InvalidDataException or ArgumentException or IOException)
        {
            return null;
        }
    }

    /// <summary>Gets the first color context of a frame.</summary>
    /// <param name="contexts">The contexts of the frame, or null.</param>
    /// <returns>The first context, or null.</returns>
    internal static ColorContext? FirstContext(ReadOnlyCollection<ColorContext>? contexts) => contexts is { Count: > 0 } ? contexts[0] : null;

    /// <summary>Converts a bitmap from the profile of its image to the standard profile of its closest rendering format.</summary>
    /// <param name="source">The decoded bitmap.</param>
    /// <param name="context">The profile embedded in the image, or null.</param>
    /// <returns>The converted bitmap, or <paramref name="source"/> when there is no profile, when the pixels are not available or when the profile cannot be applied.</returns>
    /// <remarks>
    /// A format that has no color context (gray, floating point) is left as it is. When the converter does not support the source format the pixels are first
    /// converted to the rendering format; a profile that is unusable for a conversion leaves the pixels untouched, as in WPF.
    /// </remarks>
    internal static BitmapSource Convert(BitmapSource source, ColorContext? context)
    {
        if (context is null || !((IBgraBitmapPixels)source).HasBgra32Pixels)
        {
            return source;
        }

        PixelFormat format = source.Format;
        PixelFormat target = CachedBitmap.GetClosestRenderingFormat(format);
        ColorContext destination;
        try
        {
            destination = new(target);
        }
        catch (NotSupportedException)
        {
            return source;
        }

        try
        {
            return Freeze(new(source, context, destination, target));
        }
        catch (NotSupportedException) when (format != target)
        {
            return ConvertThroughFormat(source, context, destination, target);
        }
        catch (Exception exception) when (exception is NotSupportedException or FileFormatException or FormatException or InvalidDataException)
        {
            return source;
        }
    }

    /// <summary>Converts the pixels to the rendering format first and applies the profile to the result.</summary>
    /// <param name="source">The decoded bitmap.</param>
    /// <param name="context">The profile embedded in the image.</param>
    /// <param name="destination">The standard profile of the rendering format.</param>
    /// <param name="target">The rendering format.</param>
    /// <returns>The converted bitmap, or <paramref name="source"/> when the profile cannot be applied.</returns>
    private static BitmapSource ConvertThroughFormat(BitmapSource source, ColorContext context, ColorContext destination, PixelFormat target)
    {
        try
        {
            var formatted = new FormatConvertedBitmap(source, target, source.Palette, 0);
            return Freeze(new(formatted, context, destination, target));
        }
        catch (Exception exception) when (exception is NotSupportedException or FileFormatException or FormatException or InvalidDataException)
        {
            return source;
        }
    }

    /// <summary>Freezes a converted bitmap so that it is an independent snapshot.</summary>
    /// <param name="bitmap">The converted bitmap.</param>
    /// <returns>The frozen bitmap.</returns>
    private static ColorConvertedBitmap Freeze(ColorConvertedBitmap bitmap)
    {
        bitmap.Freeze();
        return bitmap;
    }
}
