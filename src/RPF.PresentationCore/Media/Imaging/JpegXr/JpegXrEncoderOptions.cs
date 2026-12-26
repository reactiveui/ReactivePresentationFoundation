// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Holds the <see cref="WmpBitmapEncoder"/> options that select the JPEG XR codestream parameters.</summary>
internal sealed class JpegXrEncoderOptions
{
    /// <summary>The default resolution in dots per inch.</summary>
    private const double DefaultDpi = 96;

    /// <summary>Gets the optional public encoder frame carrying metadata, profile and thumbnail.</summary>
    internal EncoderFrame? Frame { get; init; }

    /// <summary>Gets a value indicating whether to use the public WPF image quality mapping.</summary>
    internal bool UseWpfQuality { get; init; }

    /// <summary>Gets the image quality from 0 to 1.</summary>
    internal float ImageQualityLevel { get; init; } = 0.9F;

    /// <summary>Gets a value indicating whether the image is encoded without loss.</summary>
    internal bool Lossless { get; init; }

    /// <summary>Gets the codestream orientation, from 0 to 7.</summary>
    internal int Orientation { get; init; }

    /// <summary>Gets a value indicating whether the codec options replace the image quality.</summary>
    internal bool UseCodecOptions { get; init; }

    /// <summary>Gets the quantization index of the codec options.</summary>
    internal byte QualityLevel { get; init; } = 10;

    /// <summary>Gets the chroma subsampling of the codec options.</summary>
    internal byte SubsamplingLevel { get; init; } = 3;

    /// <summary>Gets the overlap filtering of the codec options.</summary>
    internal byte OverlapLevel { get; init; } = 1;

    /// <summary>Gets the number of horizontal tile divisions.</summary>
    internal short HorizontalTileSlices { get; init; }

    /// <summary>Gets the number of vertical tile divisions.</summary>
    internal short VerticalTileSlices { get; init; }

    /// <summary>Gets a value indicating whether the codestream is in frequency order.</summary>
    internal bool FrequencyOrder { get; init; } = true;

    /// <summary>Gets a value indicating whether the alpha channel is interleaved with the image.</summary>
    internal bool InterleavedAlpha { get; init; }

    /// <summary>Gets the quantization index of the alpha channel.</summary>
    internal byte AlphaQualityLevel { get; init; } = 1;

    /// <summary>Gets the image bands to discard, from 0 to 3.</summary>
    internal byte ImageDataDiscardLevel { get; init; }

    /// <summary>Gets the alpha bands to discard, from 0 to 3, or 4 to drop the alpha channel.</summary>
    internal byte AlphaDataDiscardLevel { get; init; }

    /// <summary>Gets the horizontal resolution.</summary>
    internal double DpiX { get; init; } = DefaultDpi;

    /// <summary>Gets the vertical resolution.</summary>
    internal double DpiY { get; init; } = DefaultDpi;
}
