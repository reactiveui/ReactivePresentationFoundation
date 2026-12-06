// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace System.Windows.Media.Imaging;

#nullable disable annotations

/// <summary>Creates the color-converted bitmap snapshot.</summary>
public sealed partial class ColorConvertedBitmap
{
    /// <summary>Message used for unsupported pixel format failures.</summary>
    private const string UnsupportedPixelFormatMessage = "Pixel format not supported.";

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
        if (format == PixelFormats.Default)
        {
            throw new NotSupportedException(UnsupportedPixelFormatMessage);
        }

        int width = source.PixelWidth;
        int height = source.PixelHeight;
        byte[] sourceProfile = sourceContext.GetProfileBytes();
        byte[] destinationProfile = destinationContext.GetProfileBytes();

        PixelFormat sourceFormat = GetValidationFormat(source);
        ValidateGraySourceProfile(sourceFormat, sourceProfile);
        ValidateCmykLutProfiles(sourceFormat, sourceProfile, destinationProfile);

        ValidateProfileSpaces(sourceFormat, sourceProfile, format, destinationProfile);
        if (IsPackedColor(format))
        {
            byte[] packed = ConvertPacked(source, sourceProfile, destinationProfile, format);
            return BitmapSource.Create(width, height, source.DpiX, source.DpiY, format, null, packed, PixelRowCodec.RowBytes(width, format));
        }

        if (!IccPixelLayout.TryGet(format, out IccPixelLayout layout))
        {
            throw new NotSupportedException(UnsupportedPixelFormatMessage);
        }

        byte[] converted = ConvertPixels(source, sourceProfile, destinationProfile, format, layout);
        return BitmapSource.Create(width, height, source.DpiX, source.DpiY, format, null, converted, checked(width * layout.BytesPerPixel));
    }

    /// <summary>Gets the source channel model when it can be identified without decoding.</summary>
    /// <param name="source">The bitmap being converted.</param>
    /// <returns>The source format for profile validation.</returns>
    private static PixelFormat GetValidationFormat(BitmapSource source)
    {
        return !((RPF.Presentation.IBgraBitmapPixels)source).HasBgra32Pixels && IsRgbPng(source.GetEncodedBytes())
            ? PixelFormats.Bgra32
            : source.Format;
    }

    /// <summary>Recognizes eight-bit RGB or RGBA PNG headers; the decoder validates the image data.</summary>
    /// <param name="data">The encoded image data.</param>
    /// <returns>Whether the header identifies eight-bit RGB or RGBA channels.</returns>
    private static bool IsRgbPng(ReadOnlySpan<byte> data)
    {
        const int HeaderLength = 33;
        const int BitDepthOffset = 24;
        const int ColorTypeOffset = 25;
        const int ChunkOffset = 8;
        const byte EightBits = 8;
        const byte Rgb = 2;
        const byte Rgba = 6;
        ReadOnlySpan<byte> signature = [137, 80, 78, 71, 13, 10, 26, 10];
        return data.Length >= HeaderLength && data.StartsWith(signature) &&
            data[ChunkOffset..].StartsWith("\0\0\0\rIHDR"u8) && data[BitDepthOffset] == EightBits && data[ColorTypeOffset] is Rgb or Rgba;
    }

    /// <summary>Rejects an RGB matrix profile on a supported single-channel grayscale source, as WIC does.</summary>
    /// <param name="format">The source pixel format before normalization.</param>
    /// <param name="profile">The source ICC profile.</param>
    private static void ValidateGraySourceProfile(PixelFormat format, byte[] profile)
    {
        bool packed = IsUnsupportedPackedGray(format);
        if (!packed && format != PixelFormats.Gray8 && format != PixelFormats.Gray16 && format != PixelFormats.Gray32Float)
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

        if (packed)
        {
            throw new NotSupportedException(UnsupportedPixelFormatMessage);
        }

        throw new FileFormatException("Bitmap color context is not valid.");
    }
}

#nullable restore annotations
