// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Captures immutable input for rectangle-dependent grayscale conversion.</summary>
internal sealed class GrayDitherSource : IPackedDitherSource
{
    /// <summary>The owned source BGRA bytes.</summary>
    private readonly byte[] _pixels;

    /// <summary>The corresponding Gray8 samples.</summary>
    private readonly byte[] _gray;

    /// <summary>The complete image width.</summary>
    private readonly int _width;

    /// <summary>The complete image height.</summary>
    private readonly int _height;

    /// <summary>The alpha threshold percentage.</summary>
    private readonly double _alphaThreshold;

    /// <summary>The output bit count.</summary>
    private readonly int _bits;

    /// <summary>The converted full-image rows.</summary>
    private readonly byte[] _fullImage;

    /// <summary>Initializes a new instance of the <see cref="GrayDitherSource"/> class.</summary>
    /// <param name="pixels">Owned BGRA pixels.</param>
    /// <param name="width">The source width.</param>
    /// <param name="alphaThreshold">The alpha threshold percentage.</param>
    /// <param name="bits">The destination bits per pixel.</param>
    internal GrayDitherSource(byte[] pixels, int width, double alphaThreshold, int bits)
    {
        const int Channels = 4;
        _pixels = pixels;
        _gray = GrayBitmapConversion.ToGray8(pixels);
        _width = width;
        _height = pixels.Length / (width * Channels);
        _alphaThreshold = alphaThreshold;
        _bits = bits;
        _fullImage = GrayBitmapConversion.Dither(_gray, _pixels, _width, new(0, 0, _width, _height), _bits, _alphaThreshold);
    }

    /// <summary>Converts a rectangle using the WPF diffusion context.</summary>
    /// <param name="region">The requested source region.</param>
    /// <param name="bits">The destination bits per pixel.</param>
    /// <returns>The tightly packed output rows.</returns>
    internal byte[] Convert(Int32Rect region, int bits) =>
        region.X == 0 && region.Y == 0 && region.Width == _width && region.Height == _height && bits == _bits
            ? _fullImage
            : GrayBitmapConversion.Dither(_gray, _pixels, _width, region, bits, _alphaThreshold);

    /// <inheritdoc/>
    byte[] IPackedDitherSource.Convert(Int32Rect region, int bits) => Convert(region, bits);
}
