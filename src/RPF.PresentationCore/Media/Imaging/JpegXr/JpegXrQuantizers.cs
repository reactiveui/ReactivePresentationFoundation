// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/decode/strdec.c and image/sys/strPredQuant.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Holds the quantizers of one tile column of a JPEG XR image plane.</summary>
internal sealed class JpegXrQuantizers
{
    /// <summary>The largest number of quantizers a band can have in a tile.</summary>
    internal const int MaximumCount = 16;

    /// <summary>The width of a quantizer index.</summary>
    internal const int IndexBits = 8;

    /// <summary>The width of the channel mode.</summary>
    private const int ModeBits = 2;

    /// <summary>The channel mode that gives every chroma channel the second index.</summary>
    private const int MixedMode = 1;

    /// <summary>The largest index of the linear range of the unscaled mapping.</summary>
    private const int LinearLimit = 32;

    /// <summary>The largest index of the halved range of the unscaled mapping.</summary>
    private const int HalvedLimit = 48;

    /// <summary>The largest index of the linear range of the scaled mapping.</summary>
    private const int ScaledLimit = 16;

    /// <summary>The rounding added to the indices of the linear range.</summary>
    private const int LinearRounding = 3;

    /// <summary>The implicit leading mantissa bit.</summary>
    private const int MantissaBase = 16;

    /// <summary>The bits of the index that hold the mantissa.</summary>
    private const int MantissaMask = 15;

    /// <summary>The exponent bias of the halved range.</summary>
    private const int HalvedBias = 2;

    /// <summary>The exponent bias of the upper range.</summary>
    private const int UpperBias = 3;

    /// <summary>The width of the quantizer selector for each number of quantizers.</summary>
    private static readonly byte[] SelectorWidths = [0, 0, 1, 1, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 4, 4, 4];

    /// <summary>Initializes a new instance of the <see cref="JpegXrQuantizers"/> class.</summary>
    /// <param name="channels">The number of channels of the plane.</param>
    internal JpegXrQuantizers(int channels)
    {
        Dc = new int[channels];
        Lowpass = new int[channels * MaximumCount];
        Highpass = new int[channels * MaximumCount];
    }

    /// <summary>Gets the DC quantizer of each channel.</summary>
    internal int[] Dc { get; }

    /// <summary>Gets the lowpass quantizers, <see cref="MaximumCount"/> per channel.</summary>
    internal int[] Lowpass { get; }

    /// <summary>Gets the highpass quantizers, <see cref="MaximumCount"/> per channel.</summary>
    internal int[] Highpass { get; }

    /// <summary>Gets or sets the number of lowpass quantizers.</summary>
    internal int LowpassCount { get; set; } = 1;

    /// <summary>Gets or sets the number of highpass quantizers.</summary>
    internal int HighpassCount { get; set; } = 1;

    /// <summary>Gets or sets the width of the lowpass quantizer selector.</summary>
    internal int LowpassBits { get; set; }

    /// <summary>Gets or sets the width of the highpass quantizer selector.</summary>
    internal int HighpassBits { get; set; }

    /// <summary>Reads the indices of one quantizer from a header.</summary>
    /// <param name="reader">The header reader.</param>
    /// <param name="channels">The number of channels.</param>
    /// <param name="indices">Receives the index of each channel.</param>
    /// <returns>The channel mode.</returns>
    internal static int ReadIndices(JpegXrHeaderReader reader, int channels, Span<int> indices)
    {
        var mode = channels > 1 ? reader.ReadInt(ModeBits) : 0;
        indices[0] = reader.ReadInt(IndexBits);
        if (mode == MixedMode)
        {
            indices[1] = reader.ReadInt(IndexBits);
        }
        else if (mode > MixedMode)
        {
            for (var i = 1; i < channels; i++)
            {
                indices[i] = reader.ReadInt(IndexBits);
            }
        }

        return mode;
    }

    /// <summary>Reads the indices of one quantizer from a tile header.</summary>
    /// <param name="reader">The bit reader.</param>
    /// <param name="channels">The number of channels.</param>
    /// <param name="indices">Receives the index of each channel.</param>
    /// <returns>The channel mode.</returns>
    internal static int ReadIndices(JpegXrBitReader reader, int channels, Span<int> indices)
    {
        var mode = channels > 1 ? reader.Read(ModeBits) : 0;
        indices[0] = reader.Read(IndexBits);
        if (mode == MixedMode)
        {
            indices[1] = reader.Read(IndexBits);
        }
        else if (mode > MixedMode)
        {
            for (var i = 1; i < channels; i++)
            {
                indices[i] = reader.Read(IndexBits);
            }
        }

        return mode;
    }

    /// <summary>Maps the indices of one quantizer to quantizer values.</summary>
    /// <param name="indices">The index of each channel; chroma entries are filled in from the mode.</param>
    /// <param name="mode">The channel mode.</param>
    /// <param name="channels">The number of channels.</param>
    /// <param name="shiftedChroma">Whether the chroma quantizers of the scaled mapping are not shifted.</param>
    /// <param name="scaled">Whether the plane uses scaled arithmetic.</param>
    /// <param name="values">The quantizer values, one per <paramref name="stride"/> entries.</param>
    /// <param name="stride">The distance between the values of two channels.</param>
    internal static void Format(Span<int> indices, int mode, int channels, bool shiftedChroma, bool scaled, Span<int> values, int stride)
    {
        for (var ch = 0; ch < channels; ch++)
        {
            if (ch > 0 && mode == 0)
            {
                indices[ch] = indices[0];
            }
            else if (ch > 0 && mode == MixedMode)
            {
                indices[ch] = indices[1];
            }

            var shift = ch > 0 && shiftedChroma ? 0 : 1;
            values[ch * stride] = Remap(indices[ch], shift, scaled);
        }
    }

    /// <summary>Returns the number of bits that select one of a number of quantizers.</summary>
    /// <param name="count">The number of quantizers.</param>
    /// <returns>The width of the selector.</returns>
    internal static int SelectorBits(int count) => SelectorWidths[count];

    /// <summary>Copies the DC quantizers to the first lowpass quantizer.</summary>
    internal void UseDcForLowpass()
    {
        for (var ch = 0; ch < Dc.Length; ch++)
        {
            Lowpass[ch * MaximumCount] = Dc[ch];
        }
    }

    /// <summary>Copies the lowpass quantizers to the highpass quantizers.</summary>
    /// <param name="count">The number of quantizers to copy.</param>
    internal void UseLowpassForHighpass(int count)
    {
        for (var ch = 0; ch < Dc.Length; ch++)
        {
            Array.Copy(Lowpass, ch * MaximumCount, Highpass, ch * MaximumCount, count);
        }
    }

    /// <summary>Copies every quantizer from another tile column.</summary>
    /// <param name="source">The quantizers to copy.</param>
    internal void CopyFrom(JpegXrQuantizers source)
    {
        source.Dc.CopyTo(Dc, 0);
        source.Lowpass.CopyTo(Lowpass, 0);
        source.Highpass.CopyTo(Highpass, 0);
        LowpassCount = source.LowpassCount;
        HighpassCount = source.HighpassCount;
        LowpassBits = source.LowpassBits;
        HighpassBits = source.HighpassBits;
    }

    /// <summary>Maps a quantizer index to the quantizer value.</summary>
    /// <param name="index">The quantizer index.</param>
    /// <param name="shift">The extra shift of the scaled mapping.</param>
    /// <param name="scaled">Whether the plane uses scaled arithmetic.</param>
    /// <returns>The quantizer value.</returns>
    private static int Remap(int index, int shift, bool scaled)
    {
        if (index == 0)
        {
            return 1;
        }

        var mantissa = MantissaBase + (index & MantissaMask);
        var exponent = index >> 4;
        if (scaled)
        {
            return index < ScaledLimit ? index << shift : mantissa << (exponent - 1 + shift);
        }

        if (index < LinearLimit)
        {
            return (index + LinearRounding) >> 2;
        }

        return index < HalvedLimit
            ? ((mantissa + 1) >> 1) << (exponent - HalvedBias)
            : mantissa << (exponent - UpperBias);
    }
}
