// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Converts straight-alpha BGRA pixels between ICC profiles.</summary>
/// <remarks>The managed path supports RGB matrix/TRC profiles and approximates WPF color management.</remarks>
internal static class IccBitmapColorTransform
{
    /// <summary>Converts one tightly packed bitmap, preserving alpha.</summary>
    /// <param name="sourceProfile">The source ICC profile.</param>
    /// <param name="destinationProfile">The destination ICC profile.</param>
    /// <param name="pixels">The source BGRA bytes.</param>
    /// <param name="width">The pixel width.</param>
    /// <param name="height">The pixel height.</param>
    /// <returns>An independently owned converted buffer.</returns>
    internal static byte[] Convert(byte[] sourceProfile, byte[] destinationProfile, byte[] pixels, int width, int height)
    {
        const int Channels = 4;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        ArgumentNullException.ThrowIfNull(sourceProfile);
        ArgumentNullException.ThrowIfNull(destinationProfile);
        ArgumentNullException.ThrowIfNull(pixels);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (pixels.Length != checked(width * height * Channels))
        {
            throw new ArgumentException("The buffer must contain exactly four bytes per pixel.", nameof(pixels));
        }

        if (OperatingSystem.IsWindows())
        {
            return WindowsIccColorTransform.ConvertBgra(sourceProfile, destinationProfile, pixels, width, height);
        }

        var source = IccMatrixProfile.Parse(sourceProfile);
        var destination = IccMatrixProfile.Parse(destinationProfile);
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

    /// <summary>Rounds a normalized channel to the nearest byte.</summary>
    /// <param name="value">The normalized channel.</param>
    /// <returns>The channel byte.</returns>
    private static byte ToByte(float value)
    {
        const float Half = 0.5F;
        return (byte)((Math.Clamp(value, 0F, 1F) * byte.MaxValue) + Half);
    }
}
