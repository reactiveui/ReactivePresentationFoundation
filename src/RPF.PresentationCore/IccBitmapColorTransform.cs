// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.IO;

namespace System.Windows.Media;

/// <summary>Converts straight-alpha BGRA pixels between ICC profiles.</summary>
/// <remarks>
/// Windows uses the system color manager and falls back to the managed converter when it cannot build a transform.
/// Elsewhere RGB matrix/TRC profiles use <see cref="IccMatrixProfile"/> and other RGB profiles, such as lookup tables, use the managed ICC pipeline.
/// </remarks>
internal static class IccBitmapColorTransform
{
    /// <summary>Converts one tightly packed bitmap from profile bytes, which are parsed for this call only.</summary>
    /// <param name="sourceProfile">The source ICC profile.</param>
    /// <param name="destinationProfile">The destination ICC profile.</param>
    /// <param name="pixels">The source BGRA bytes.</param>
    /// <param name="width">The pixel width.</param>
    /// <param name="height">The pixel height.</param>
    /// <returns>An independently owned converted buffer.</returns>
    internal static byte[] Convert(byte[] sourceProfile, byte[] destinationProfile, byte[] pixels, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(sourceProfile);
        ArgumentNullException.ThrowIfNull(destinationProfile);
        ColorContext source = new(sourceProfile);
        ColorContext destination = new(destinationProfile);
        return Convert(source, destination, pixels, width, height);
    }

    /// <summary>Converts one tightly packed bitmap, preserving alpha.</summary>
    /// <param name="sourceContext">The source ICC profile.</param>
    /// <param name="destinationContext">The destination ICC profile.</param>
    /// <param name="pixels">The source BGRA bytes.</param>
    /// <param name="width">The pixel width.</param>
    /// <param name="height">The pixel height.</param>
    /// <returns>An independently owned converted buffer.</returns>
    internal static byte[] Convert(ColorContext sourceContext, ColorContext destinationContext, byte[] pixels, int width, int height)
    {
        const int Channels = 4;
        ArgumentNullException.ThrowIfNull(sourceContext);
        ArgumentNullException.ThrowIfNull(destinationContext);
        ArgumentNullException.ThrowIfNull(pixels);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (pixels.Length != checked(width * height * Channels))
        {
            throw new ArgumentException("The buffer must contain exactly four bytes per pixel.", nameof(pixels));
        }

        if (OperatingSystem.IsWindows())
        {
            try
            {
                return WindowsIccColorTransform.ConvertBgra(sourceContext.ProfileSnapshot, destinationContext.ProfileSnapshot, pixels, width, height);
            }
            catch (Win32Exception)
            {
                // The system color manager could not build a transform; the managed converter handles the profiles instead.
            }
        }

        try
        {
            return ConvertMatrix(sourceContext, destinationContext, pixels);
        }
        catch (NotSupportedException)
        {
            return ConvertPipeline(sourceContext, destinationContext, pixels, width, height);
        }
    }

    /// <summary>Converts with the managed RGB matrix/TRC converter.</summary>
    /// <param name="sourceContext">The source ICC profile.</param>
    /// <param name="destinationContext">The destination ICC profile.</param>
    /// <param name="pixels">The source BGRA bytes.</param>
    /// <returns>The converted bytes.</returns>
    private static byte[] ConvertMatrix(ColorContext sourceContext, ColorContext destinationContext, byte[] pixels)
    {
        const int Channels = 4;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        var source = sourceContext.ReadMatrixProfile();
        var destination = destinationContext.ReadMatrixProfile();
        var transform = source.CreateTransformTo(destination);
        byte[] result = new byte[pixels.Length];
        for (int offset = 0; offset < pixels.Length; offset += Channels)
        {
            var converted = transform.Convert(pixels[offset + RedOffset] / (float)byte.MaxValue, pixels[offset + 1] / (float)byte.MaxValue, pixels[offset] / (float)byte.MaxValue);
            result[offset] = ToByte(converted.B);
            result[offset + 1] = ToByte(converted.G);
            result[offset + RedOffset] = ToByte(converted.R);
            result[offset + AlphaOffset] = pixels[offset + AlphaOffset];
        }

        return result;
    }

    /// <summary>Converts with the managed ICC pipeline, which reads lookup table profiles.</summary>
    /// <param name="sourceContext">The source ICC profile.</param>
    /// <param name="destinationContext">The destination ICC profile.</param>
    /// <param name="pixels">The source BGRA bytes.</param>
    /// <param name="width">The pixel width.</param>
    /// <param name="height">The pixel height.</param>
    /// <returns>The converted bytes.</returns>
    private static byte[] ConvertPipeline(ColorContext sourceContext, ColorContext destinationContext, byte[] pixels, int width, int height)
    {
        var source = sourceContext.ReadStages();
        var destination = destinationContext.ReadStages();
        if (source.Space != IccColorSpace.Rgb || destination.Space != IccColorSpace.Rgb)
        {
            throw new FileFormatException("Bitmap color context is not valid.");
        }

        var transform = IccTransform.Create(source, destination);
        return IccPixelConverter.Convert(transform, pixels, IccPixelLayout.Bgra32, IccPixelLayout.Bgra32, width, height);
    }

    /// <summary>Rounds a normalized channel to the nearest byte.</summary>
    /// <param name="value">The normalized channel.</param>
    /// <returns>The channel byte.</returns>
    private static byte ToByte(float value)
    {
        const float Half = 0.5F;
        return (byte)((Math.Clamp(value, 0F, 1F) * byte.MaxValue) + Half);
    }
}
