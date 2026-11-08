// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace System.Windows.Media.Imaging;

#nullable disable annotations

/// <summary>Creates the color-converted bitmap snapshot.</summary>
public sealed partial class ColorConvertedBitmap
{
    /// <summary>Gets unassociated source channels without applying an embedded profile.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <param name="width">The source width.</param>
    /// <param name="height">The source height.</param>
    /// <returns>Owned straight-alpha BGRA bytes.</returns>
    internal static byte[] GetStraightPixels(BitmapSource source, int width, int height)
    {
        const int Channels = 4;
        var pixelSource = (RPF.Presentation.IBgraBitmapPixels)source;
        if (pixelSource.HasBgra32Pixels)
        {
            var pixels = new byte[checked(width * height * Channels)];
            pixelSource.CopyBgra32Pixels(pixels);
            return pixels;
        }

        if (ImageServices.Decoder is not IUnmanagedColorImageDecoder decoder)
        {
            throw new NotSupportedException("The image decoder cannot provide pixels without applying an embedded color profile.");
        }

        var decoded = decoder.DecodeBgra32(source.GetEncodedBytes(), out int decodedWidth, out int decodedHeight);
        if (decodedWidth != width || decodedHeight != height || decoded.Length != checked(width * height * Channels))
        {
            throw new FormatException("The decoded bitmap dimensions do not match the source.");
        }

        return decoded;
    }

    /// <summary>Associates the output color channels with alpha.</summary>
    /// <param name="pixels">The straight-alpha BGRA pixels to update.</param>
    internal static void Premultiply(byte[] pixels)
    {
        const int Channels = 4;
        const int AlphaOffset = 3;
        const int Half = 127;
        for (int offset = 0; offset < pixels.Length; offset += Channels)
        {
            int alpha = pixels[offset + AlphaOffset];
            for (int channel = 0; channel < AlphaOffset; channel++)
            {
                pixels[offset + channel] = (byte)(((pixels[offset + channel] * alpha) + Half) / byte.MaxValue);
            }
        }
    }

    /// <summary>Converts the supported source and destination bitmap representations.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <param name="sourceContext">The source profile.</param>
    /// <param name="destinationContext">The destination profile.</param>
    /// <param name="format">The requested pixel format.</param>
    /// <returns>The converted bitmap snapshot.</returns>
    private static BitmapSource ConvertSnapshot(BitmapSource source, ColorContext sourceContext, ColorContext destinationContext, PixelFormat format)
    {
        const int Channels = 4;
        if (format != PixelFormats.Bgra32 && format != PixelFormats.Pbgra32)
        {
            throw new NotSupportedException("Pixel format not supported.");
        }

        int width = source.PixelWidth;
        int height = source.PixelHeight;
        byte[] sourceProfile = sourceContext.GetProfileBytes();
        byte[] destinationProfile = destinationContext.GetProfileBytes();
        ValidateGraySourceProfile(source.Format, sourceProfile);
        ValidateCmykLutProfiles(source.Format, sourceProfile, destinationProfile);
        byte[] pixels = GetStraightPixels(source, width, height);
        byte[] converted = IccBitmapColorTransform.Convert(sourceProfile, destinationProfile, pixels, width, height);
        if (format == PixelFormats.Pbgra32)
        {
            Premultiply(converted);
        }

        return BitmapSource.Create(width, height, source.DpiX, source.DpiY, format, null, converted, checked(width * Channels));
    }

    /// <summary>Rejects an RGB matrix profile on a single-channel Gray8 source, as WIC does.</summary>
    /// <param name="format">The source pixel format before normalization.</param>
    /// <param name="profile">The source ICC profile.</param>
    private static void ValidateGraySourceProfile(PixelFormat format, byte[] profile)
    {
        if (format != PixelFormats.Gray8)
        {
            return;
        }

        try
        {
            _ = IccMatrixProfile.Parse(profile);
        }
        catch (FormatException)
        {
            return;
        }
        catch (NotSupportedException)
        {
            return;
        }

        throw new FileFormatException("Bitmap color context is not valid.");
    }
}

#nullable restore annotations
