// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/encode/strenc.c and jxrencoderdecoder/JxrEncApp.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Holds the codestream parameters the encoder options select for a source format.</summary>
internal sealed class JpegXrEncoderPlan
{
    /// <summary>The number 2.</summary>
    private const int Number2 = 2;

    /// <summary>The number 5.</summary>
    private const int Number5 = 5;

    /// <summary>The number 6.</summary>
    private const int Number6 = 6;

    /// <summary>The number 8.</summary>
    private const int Number8 = 8;

    /// <summary>The number 10.</summary>
    private const int Number10 = 10;

    /// <summary>The number 16.</summary>
    private const int Number16 = 16;

    /// <summary>The number 32.</summary>
    private const int Number32 = 32;

    /// <summary>The number of lines and columns of a macroblock.</summary>
    private const int MacroblockSize = 16;

    /// <summary>The smallest quantizer index that is not lossless.</summary>
    private const int LossyIndex = 2;

    /// <summary>The position of the U highpass index in the quality indices.</summary>
    private const int UHighpass = 4;

    /// <summary>The position of the V highpass index in the quality indices.</summary>
    private const int VHighpass = 5;

    /// <summary>The position of the Y highpass index in the quality indices.</summary>
    private const int YHighpass = 3;

    /// <summary>The number of quality indices.</summary>
    private const int QualityIndices = 7;

    /// <summary>The optional independent chroma lowpass index used by WPF.</summary>
    private const int ChromaLowpass = 6;

    /// <summary>The number of channels of a CMYK image.</summary>
    private const int CmykChannels = 4;

    /// <summary>The number of channels of a YUV image.</summary>
    private const int YuvChannels = 3;

    /// <summary>The alpha discard level that drops the alpha channel.</summary>
    private const int DropAlpha = 4;

    /// <summary>The narrowest subsampled image, in macroblocks, with two overlap levels.</summary>
    private const int NarrowSubsampled = 2;

    /// <summary>The bits per sample above which the image keeps full-resolution chroma.</summary>
    private const int DeepSample = 8;

    /// <summary>The quality below which the image quality mapping subsamples chroma and uses two overlap levels.</summary>
    private const float LowQualityLimit = 0.5F;

    /// <summary>The narrowest image that uses two overlap levels at low quality.</summary>
    private const int NarrowWidthLimit = 32;

    /// <summary>Gets the source format.</summary>
    internal required JpegXrNativeFormat Format { get; init; }

    /// <summary>Gets the image width and height.</summary>
    internal required (int Width, int Height) Size { get; init; }

    /// <summary>Gets the codestream orientation.</summary>
    internal required int Orientation { get; init; }

    /// <summary>Gets a value indicating whether the codestream is in frequency order.</summary>
    internal required bool Frequency { get; init; }

    /// <summary>Gets the main plane settings.</summary>
    internal required JpegXrEncoderPlaneSettings Main { get; init; }

    /// <summary>Gets the alpha plane settings, or <see langword="null"/> without alpha.</summary>
    internal JpegXrEncoderPlaneSettings? Alpha { get; init; }

    /// <summary>Gets a value indicating whether the alpha plane is interleaved with the main plane.</summary>
    internal bool InterleavedAlpha { get; init; }

    /// <summary>Chooses the codestream parameters, as the jxrlib reference encoder application maps its options.</summary>
    /// <param name="format">The source format.</param>
    /// <param name="size">The image width and height.</param>
    /// <param name="options">The encoder options.</param>
    /// <returns>The parameters.</returns>
    internal static JpegXrEncoderPlan Create(JpegXrNativeFormat format, (int Width, int Height) size, JpegXrEncoderOptions options)
    {
        Span<int> quality = stackalloc int[QualityIndices];
        quality.Clear();
        var (colorFormat, overlap) = Choose(format, size.Width, options, quality);
        var main = MainSettings(format, size, options, (colorFormat, overlap), quality);
        var hasAlpha = format.HasAlpha && options.AlphaDataDiscardLevel < DropAlpha;
        return new JpegXrEncoderPlan
        {
            Format = format,
            Size = size,
            Orientation = options.Orientation,
            Frequency = options.FrequencyOrder,
            Main = main,
            Alpha = hasAlpha ? AlphaSettings(format, options, main, quality[0]) : null,
            InterleavedAlpha = hasAlpha && options.InterleavedAlpha,
        };
    }

    /// <summary>Returns a value, or a fallback when the value is zero.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fallback">The fallback.</param>
    /// <returns>The value or the fallback.</returns>
    private static int NonZero(int value, int fallback) => value != 0 ? value : fallback;

    /// <summary>Maps the quantizer indices below two to the lossless index zero.</summary>
    /// <param name="index">The index.</param>
    /// <returns>The clamped index.</returns>
    private static int Clamp(int index) => index < LossyIndex ? 0 : index;

    /// <summary>Returns whether a format has 32-bit samples, which never use scaled arithmetic.</summary>
    /// <param name="format">The source format.</param>
    /// <returns><see langword="true"/> for 32-bit samples.</returns>
    private static bool IsWide(JpegXrNativeFormat format) =>
        format.BitDepth is JpegXrBitDepth.Bits32 or JpegXrBitDepth.Bits32Signed or JpegXrBitDepth.Bits32Float;

    /// <summary>Returns the number of channels of an internal color format.</summary>
    /// <param name="colorFormat">The internal color format.</param>
    /// <returns>The number of channels.</returns>
    private static int Channels(JpegXrColorFormat colorFormat) => colorFormat switch
    {
        JpegXrColorFormat.YOnly => 1,
        JpegXrColorFormat.Cmyk => CmykChannels,
        _ => YuvChannels,
    };

    /// <summary>Builds the main plane settings.</summary>
    /// <param name="format">The source format.</param>
    /// <param name="size">The image width and height.</param>
    /// <param name="options">The encoder options.</param>
    /// <param name="choice">The internal color format and the overlap.</param>
    /// <param name="quality">The DC and highpass quantizer indices of Y, U and V; zero entries default.</param>
    /// <returns>The settings.</returns>
    private static JpegXrEncoderPlaneSettings MainSettings(
        JpegXrNativeFormat format,
        (int Width, int Height) size,
        JpegXrEncoderOptions options,
        (JpegXrColorFormat ColorFormat, JpegXrOverlap Overlap) choice,
        ReadOnlySpan<int> quality)
    {
        var macroblockWidth = (size.Width + MacroblockSize - 1) / MacroblockSize;
        var macroblockHeight = (size.Height + MacroblockSize - 1) / MacroblockSize;
        var subband = (JpegXrSubband)options.ImageDataDiscardLevel;
        var subsampled = choice.ColorFormat is JpegXrColorFormat.Yuv420 or JpegXrColorFormat.Yuv422;
        var channels = Channels(choice.ColorFormat);
        var dc = new int[channels];
        var hp = new int[channels];
        var q0 = quality[0];
        for (var ch = 0; ch < channels; ch++)
        {
            var selector = Math.Min(ch, Number2);
            var chroma = selector == 0 ? q0 : NonZero(quality[selector], q0);
            dc[ch] = Clamp(chroma);
            hp[ch] = Clamp(NonZero(quality[YHighpass + selector], chroma));
        }

        return new JpegXrEncoderPlaneSettings
        {
            ColorFormat = choice.ColorFormat,
            Channels = channels,
            Overlap = choice.Overlap,
            Subband = subband,
            Scaled = !(q0 <= 1 && subband == JpegXrSubband.All && !subsampled) && !IsWide(format),
            MacroblockWidth = macroblockWidth,
            MacroblockHeight = macroblockHeight,
            TileColumnStarts = JpegXrEncoder.UniformTiles(options.VerticalTileSlices + 1, macroblockWidth),
            TileRowStarts = JpegXrEncoder.UniformTiles(options.HorizontalTileSlices + 1, macroblockHeight),
            DcIndices = dc,
            ChromaLowpassIndex = quality[ChromaLowpass],
            Adaptive = quality[ChromaLowpass] != 0 && format.BitDepth == JpegXrBitDepth.Bits16 &&
                options is { FrequencyOrder: true, InterleavedAlpha: false, ImageDataDiscardLevel: 0 },
            HighpassIndices = hp,
        };
    }

    /// <summary>Builds the alpha plane settings.</summary>
    /// <param name="format">The source format.</param>
    /// <param name="options">The encoder options.</param>
    /// <param name="main">The main plane settings.</param>
    /// <param name="q0">The quantizer index of the main plane's luma.</param>
    /// <returns>The settings.</returns>
    private static JpegXrEncoderPlaneSettings AlphaSettings(JpegXrNativeFormat format, JpegXrEncoderOptions options, JpegXrEncoderPlaneSettings main, int q0)
    {
        var alphaQuality = options.Lossless ? 1 : (int)options.AlphaQualityLevel;
        var alphaSubband = options.InterleavedAlpha ? main.Subband : (JpegXrSubband)options.AlphaDataDiscardLevel;
        var lossless = options.InterleavedAlpha ? q0 <= 1 : alphaQuality <= 1;
        int[] index = [Clamp(alphaQuality)];
        return new JpegXrEncoderPlaneSettings
        {
            ColorFormat = JpegXrColorFormat.YOnly,
            Channels = 1,
            Overlap = main.Overlap,
            Subband = alphaSubband,
            Scaled = !(lossless && alphaSubband == JpegXrSubband.All) && !IsWide(format),
            MacroblockWidth = main.MacroblockWidth,
            MacroblockHeight = main.MacroblockHeight,
            TileColumnStarts = main.TileColumnStarts,
            TileRowStarts = main.TileRowStarts,
            DcIndices = index,
            HighpassIndices = index,
        };
    }

    /// <summary>Returns the number of bits of one sample of a format.</summary>
    /// <param name="depth">The sample format.</param>
    /// <returns>The bits.</returns>
    private static int SampleBits(JpegXrBitDepth depth) => depth switch
    {
        JpegXrBitDepth.Bits1 => 1,
        JpegXrBitDepth.Bits5 => Number5,
        JpegXrBitDepth.Bits565 => Number6,
        JpegXrBitDepth.Bits8 => Number8,
        JpegXrBitDepth.Bits10 => Number10,
        JpegXrBitDepth.Bits16 or JpegXrBitDepth.Bits16Signed or JpegXrBitDepth.Bits16Float => Number16,
        _ => Number32,
    };

    /// <summary>Returns the internal color format of a codec subsampling level.</summary>
    /// <param name="level">The level: 0 gray, 1 4:2:0, 2 4:2:2, 3 4:4:4.</param>
    /// <returns>The color format.</returns>
    private static JpegXrColorFormat Subsampling(int level) => level switch
    {
        0 => JpegXrColorFormat.YOnly,
        1 => JpegXrColorFormat.Yuv420,
        Number2 => JpegXrColorFormat.Yuv422,
        _ => JpegXrColorFormat.Yuv444,
    };

    /// <summary>Chooses the internal color format, the overlap and the quantizer indices.</summary>
    /// <param name="format">The source format.</param>
    /// <param name="width">The image width.</param>
    /// <param name="options">The encoder options.</param>
    /// <param name="quality">The DC and highpass quantizer indices of Y, U and V; zero entries default.</param>
    /// <returns>The internal color format and the overlap.</returns>
    private static (JpegXrColorFormat ColorFormat, JpegXrOverlap Overlap) Choose(JpegXrNativeFormat format, int width, JpegXrEncoderOptions options, Span<int> quality)
    {
        var (colorFormat, overlap) = ChooseRequested(format, width, options, quality);
        colorFormat = format.ColorFormat switch
        {
            JpegXrColorFormat.YOnly => JpegXrColorFormat.YOnly,
            JpegXrColorFormat.Cmyk => JpegXrColorFormat.Cmyk,
            _ when SampleBits(format.BitDepth) > DeepSample => JpegXrColorFormat.Yuv444,
            _ => colorFormat,
        };
        var narrow = (width + MacroblockSize - 1) / MacroblockSize < NarrowSubsampled;
        if (colorFormat is JpegXrColorFormat.Yuv420 or JpegXrColorFormat.Yuv422 && overlap == JpegXrOverlap.Two && narrow)
        {
            overlap = JpegXrOverlap.One;
        }

        return (colorFormat, overlap);
    }

    /// <summary>Chooses the color format, the overlap and the quantizer indices the options request.</summary>
    /// <param name="format">The source format.</param>
    /// <param name="width">The image width.</param>
    /// <param name="options">The encoder options.</param>
    /// <param name="quality">The DC and highpass quantizer indices of Y, U and V; zero entries default.</param>
    /// <returns>The internal color format and the overlap.</returns>
    private static (JpegXrColorFormat ColorFormat, JpegXrOverlap Overlap) ChooseRequested(JpegXrNativeFormat format, int width, JpegXrEncoderOptions options, Span<int> quality)
    {
        quality[0] = 1;
        if (options.Lossless)
        {
            return (JpegXrColorFormat.Yuv444, options.UseCodecOptions ? (JpegXrOverlap)options.OverlapLevel : JpegXrOverlap.One);
        }

        if (options.UseCodecOptions)
        {
            quality[0] = options.QualityLevel;
            return (Subsampling(options.SubsamplingLevel), (JpegXrOverlap)options.OverlapLevel);
        }

        var iq = options.ImageQualityLevel;
        return options.UseWpfQuality && JpegXrWpfQuality.Supports(format)
            ? (JpegXrColorFormat.Yuv444, JpegXrWpfQuality.Apply(format, iq, quality))
            : ReferenceQuality(format, width, iq, quality);
    }

    /// <summary>Maps the reference encoder application quality to codestream settings.</summary>
    /// <param name="format">The source pixel format.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="iq">The normalized quality.</param>
    /// <param name="quality">The channel indices.</param>
    /// <returns>The color format and overlap.</returns>
    private static (JpegXrColorFormat ColorFormat, JpegXrOverlap Overlap) ReferenceQuality(JpegXrNativeFormat format, int width, float iq, Span<int> quality)
    {
        if (iq >= 1F)
        {
            return (JpegXrColorFormat.Yuv444, JpegXrOverlap.One);
        }

        var overlap = iq >= LowQualityLimit || width < NarrowWidthLimit ? JpegXrOverlap.One : JpegXrOverlap.Two;
        var low = iq < LowQualityLimit && SampleBits(format.BitDepth) <= DeepSample;
        var colorFormat = low ? JpegXrColorFormat.Yuv420 : JpegXrColorFormat.Yuv444;
        if (format.BitDepth == JpegXrBitDepth.Bits1)
        {
            quality[0] = JpegXrEncoder.BlackWhiteIndex(iq);
        }
        else
        {
            JpegXrEncoder.QualityIndices(iq, format, low, quality);
        }

        return (colorFormat, overlap);
    }
}
