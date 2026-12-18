// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/decode/decode.c and image/sys/image.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Holds the adaptive entropy coding state of one JPEG XR tile column.</summary>
internal sealed class JpegXrCodingContext
{
    /// <summary>The number of adaptive codes for the coefficient symbols.</summary>
    internal const int CodeCount = 21;

    /// <summary>The number of coefficient codes of the DC band.</summary>
    internal const int DcCodes = 5;

    /// <summary>The number of coefficient codes of each of the lowpass and highpass bands.</summary>
    internal const int BandCodes = 8;

    /// <summary>The number of coefficients in a 4x4 block.</summary>
    internal const int BlockLength = 16;

    /// <summary>The alphabet size of the luma coded-block-pattern code without chroma.</summary>
    private const int SmallCbpAlphabet = 5;

    /// <summary>The alphabet size of the luma coded-block-pattern code with chroma.</summary>
    private const int LargeCbpAlphabet = 9;

    /// <summary>The initial number of flexible bits of the lowpass model.</summary>
    private const int LowpassBits = 4;

    /// <summary>The initial number of flexible bits of the DC model.</summary>
    private const int DcBits = 8;

    /// <summary>The initial first count of the coded-block-pattern model.</summary>
    private const int InitialCount0 = -4;

    /// <summary>The initial second count of the coded-block-pattern model.</summary>
    private const int InitialCount1 = 4;

    /// <summary>The alphabet sizes of the coefficient codes.</summary>
    private static readonly int[] Alphabets = [5, 4, 8, 7, 7, 12, 6, 6, 12, 6, 6, 7, 7, 12, 6, 6, 12, 6, 6, 7, 7];

    /// <summary>The initial lowpass scan order.</summary>
    private static readonly int[] LowpassScan = [0, 1, 4, 5, 2, 8, 6, 9, 3, 12, 10, 7, 13, 11, 14, 15];

    /// <summary>The initial horizontal highpass scan order, already mapped to transform positions.</summary>
    private static readonly int[] HorizontalScan = [0, 5, 10, 12, 1, 2, 8, 4, 6, 9, 3, 14, 13, 7, 11, 15];

    /// <summary>The initial vertical highpass scan order, already mapped to transform positions.</summary>
    private static readonly int[] VerticalScan = [0, 10, 2, 12, 5, 9, 4, 8, 1, 13, 6, 15, 14, 3, 11, 7];

    /// <summary>Initializes a new instance of the <see cref="JpegXrCodingContext"/> class.</summary>
    /// <param name="largeCbp">Whether the luma coded-block-pattern code includes chroma.</param>
    internal JpegXrCodingContext(bool largeCbp)
    {
        CbpY = new(largeCbp ? LargeCbpAlphabet : SmallCbpAlphabet);
        CbpY1 = new(SmallCbpAlphabet);
        for (var k = 0; k < CodeCount; k++)
        {
            Codes[k] = new(Alphabets[k]);
        }
    }

    /// <summary>Gets the code of the per-block coded-block patterns.</summary>
    internal JpegXrAdaptiveHuffman CbpY { get; }

    /// <summary>Gets the code of the macroblock coded-block-pattern counts.</summary>
    internal JpegXrAdaptiveHuffman CbpY1 { get; }

    /// <summary>Gets the coefficient codes.</summary>
    internal JpegXrAdaptiveHuffman[] Codes { get; } = new JpegXrAdaptiveHuffman[CodeCount];

    /// <summary>Gets the lowpass scan order.</summary>
    internal int[] ScanLowpass { get; } = new int[BlockLength];

    /// <summary>Gets the lowpass scan statistics.</summary>
    internal int[] TotalLowpass { get; } = new int[BlockLength];

    /// <summary>Gets the horizontal highpass scan order.</summary>
    internal int[] ScanHorizontal { get; } = new int[BlockLength];

    /// <summary>Gets the horizontal highpass scan statistics.</summary>
    internal int[] TotalHorizontal { get; } = new int[BlockLength];

    /// <summary>Gets the vertical highpass scan order.</summary>
    internal int[] ScanVertical { get; } = new int[BlockLength];

    /// <summary>Gets the vertical highpass scan statistics.</summary>
    internal int[] TotalVertical { get; } = new int[BlockLength];

    /// <summary>Gets the flexible-bit model of the DC band.</summary>
    internal JpegXrAdaptiveModel ModelDc { get; } = new(JpegXrAdaptiveModel.DcBand);

    /// <summary>Gets the flexible-bit model of the lowpass band.</summary>
    internal JpegXrAdaptiveModel ModelLp { get; } = new(JpegXrAdaptiveModel.LowpassBand);

    /// <summary>Gets the flexible-bit model of the highpass band.</summary>
    internal JpegXrAdaptiveModel ModelAc { get; } = new(JpegXrAdaptiveModel.HighpassBand);

    /// <summary>Gets the first counts of the coded-block-pattern prediction model.</summary>
    internal int[] CbpCount0 { get; } = new int[2];

    /// <summary>Gets the second counts of the coded-block-pattern prediction model.</summary>
    internal int[] CbpCount1 { get; } = new int[2];

    /// <summary>Gets the states of the coded-block-pattern prediction model.</summary>
    internal int[] CbpState { get; } = new int[2];

    /// <summary>Gets or sets the counter of macroblocks with every lowpass block coded.</summary>
    internal int CbpCountMax { get; set; }

    /// <summary>Gets or sets the counter of macroblocks with no lowpass block coded.</summary>
    internal int CbpCountZero { get; set; }

    /// <summary>Gets or sets the number of flexible bits trimmed from the highpass band.</summary>
    internal int TrimFlexBits { get; set; }

    /// <summary>Gets or sets the reader of the DC band.</summary>
    internal JpegXrBitReader? Dc { get; set; }

    /// <summary>Gets or sets the reader of the lowpass band.</summary>
    internal JpegXrBitReader? Lowpass { get; set; }

    /// <summary>Gets or sets the reader of the highpass band.</summary>
    internal JpegXrBitReader? Highpass { get; set; }

    /// <summary>Gets or sets the reader of the flexible bits.</summary>
    internal JpegXrBitReader? Flexbits { get; set; }

    /// <summary>Resets every adaptive state, as at the start of a tile.</summary>
    internal void Reset()
    {
        CbpY.Reset();
        CbpY1.Reset();
        for (var k = 0; k < CodeCount; k++)
        {
            Codes[k].Reset();
        }

        AdaptLowpass();
        AdaptHighpass();
        LowpassScan.CopyTo(ScanLowpass, 0);
        HorizontalScan.CopyTo(ScanHorizontal, 0);
        VerticalScan.CopyTo(ScanVertical, 0);
        ModelAc.Reset(0);
        ModelLp.Reset(LowpassBits);
        ModelDc.Reset(DcBits);
        CbpCountMax = 1;
        CbpCountZero = 1;
        CbpCount0[0] = InitialCount0;
        CbpCount0[1] = InitialCount0;
        CbpCount1[0] = InitialCount1;
        CbpCount1[1] = InitialCount1;
        CbpState[0] = 0;
        CbpState[1] = 0;
    }

    /// <summary>Adapts the codes of the DC and lowpass bands.</summary>
    internal void AdaptLowpass()
    {
        for (var k = 0; k < DcCodes + BandCodes; k++)
        {
            Codes[k].Adapt();
        }
    }

    /// <summary>Adapts the codes of the highpass band.</summary>
    internal void AdaptHighpass()
    {
        CbpY.Adapt();
        CbpY1.Adapt();
        for (var k = 0; k < BandCodes; k++)
        {
            Codes[k + BandCodes + DcCodes].Adapt();
        }
    }
}
