// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/sys/image.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Tracks how many low bits of the coefficients of one band are sent uncoded, for luma and chroma.</summary>
internal sealed class JpegXrAdaptiveModel
{
    /// <summary>The DC band.</summary>
    internal const int DcBand = 0;

    /// <summary>The lowpass band.</summary>
    internal const int LowpassBand = 1;

    /// <summary>The highpass band.</summary>
    internal const int HighpassBand = 2;

    /// <summary>The Laplacian mean the model aims for.</summary>
    private const int Target = 70;

    /// <summary>The state change that triggers a change of the bit count.</summary>
    private const int Step = 8;

    /// <summary>Half the state step, the hysteresis of a change of the bit count.</summary>
    private const int HalfStep = Step / 2;

    /// <summary>The largest number of flexible bits.</summary>
    private const int MaxBits = 15;

    /// <summary>The smallest state change in one update.</summary>
    private const int MinDelta = -16;

    /// <summary>The scale of the highpass chroma weights.</summary>
    private const int HighpassChromaShift = 4;

    /// <summary>The offset of the 4:2:2 weights in <see cref="SubsampledWeights"/>.</summary>
    private const int Weights422 = 3;

    /// <summary>The luma weight of each band.</summary>
    private static readonly int[] LumaWeights = [240, 12, 1];

    /// <summary>The chroma weights of each band by channel count.</summary>
    private static readonly int[][] ChromaWeights =
    [
        [0, 240, 120, 80, 60, 48, 40, 34, 30, 27, 24, 22, 20, 18, 17, 16],
        [0, 12, 6, 4, 3, 2, 2, 2, 2, 1, 1, 1, 1, 1, 1, 1],
        [0, 16, 8, 5, 4, 3, 3, 2, 2, 2, 2, 1, 1, 1, 1, 1],
    ];

    /// <summary>The chroma weights of each band for 4:2:0 then 4:2:2.</summary>
    private static readonly int[] SubsampledWeights = [120, 37, 2, 120, 18, 1];

    /// <summary>The band.</summary>
    private readonly int _band;

    /// <summary>Initializes a new instance of the <see cref="JpegXrAdaptiveModel"/> class.</summary>
    /// <param name="band">The band.</param>
    internal JpegXrAdaptiveModel(int band) => _band = band;

    /// <summary>Gets the flexible bit counts for luma and chroma.</summary>
    internal int[] Bits { get; } = new int[2];

    /// <summary>Gets the adaptation states for luma and chroma.</summary>
    internal int[] State { get; } = new int[2];

    /// <summary>Resets the model.</summary>
    /// <param name="bits">The initial flexible bit count.</param>
    internal void Reset(int bits)
    {
        Bits[0] = bits;
        Bits[1] = bits;
        State[0] = 0;
        State[1] = 0;
    }

    /// <summary>Updates the model at the end of a macroblock.</summary>
    /// <param name="format">The internal color format.</param>
    /// <param name="channels">The number of channels.</param>
    /// <param name="lumaMean">The number of nonzero luma coefficients.</param>
    /// <param name="chromaMean">The number of nonzero chroma coefficients.</param>
    internal void Update(JpegXrColorFormat format, int channels, int lumaMean, int chromaMean)
    {
        lumaMean *= LumaWeights[_band];
        if (format == JpegXrColorFormat.Yuv420)
        {
            chromaMean *= SubsampledWeights[_band];
        }
        else if (format == JpegXrColorFormat.Yuv422)
        {
            chromaMean *= SubsampledWeights[Weights422 + _band];
        }
        else
        {
            chromaMean *= ChromaWeights[_band][channels - 1];
            if (_band == HighpassBand)
            {
                chromaMean >>= HighpassChromaShift;
            }
        }

        UpdateChannel(0, lumaMean);
        if (format != JpegXrColorFormat.YOnly)
        {
            UpdateChannel(1, chromaMean);
        }
    }

    /// <summary>Updates the state of luma or chroma.</summary>
    /// <param name="j">Zero for luma, one for chroma.</param>
    /// <param name="mean">The weighted Laplacian mean.</param>
    private void UpdateChannel(int j, int mean)
    {
        var state = State[j];
        var delta = (mean - Target) >> 2;
        if (delta <= -Step)
        {
            state += Math.Max(delta + HalfStep, MinDelta);
            if (state < -Step)
            {
                if (Bits[j] == 0)
                {
                    state = -Step;
                }
                else
                {
                    state = 0;
                    Bits[j]--;
                }
            }
        }
        else if (delta >= Step)
        {
            state += Math.Min(delta - HalfStep, MaxBits);
            if (state > Step)
            {
                if (Bits[j] >= MaxBits)
                {
                    Bits[j] = MaxBits;
                    state = Step;
                }
                else
                {
                    state = 0;
                    Bits[j]++;
                }
            }
        }

        State[j] = state;
    }
}
