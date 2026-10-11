// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/decode/strInvTransform.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Holds the JPEG XR inverse core transform and the 4x4 overlap filters.</summary>
internal static class JpegXrBlockTransform
{
    /// <summary>The number of samples in a 4x4 block.</summary>
    internal const int BlockLength = 16;

    /// <summary>The number of samples in a macroblock of one channel.</summary>
    internal const int MacroblockLength = 256;

    /// <summary>The threshold above which the highpass quantizer allows DC compensation.</summary>
    private const int CompensationQuantizer = 20;

    /// <summary>The fixed-point factor that approximates 27/5947 in the DC compensation.</summary>
    private const int CompensationFactor = 595;

    /// <summary>The rounding term of the DC compensation.</summary>
    private const int CompensationRounding = 65_536;

    /// <summary>The shift of the DC compensation.</summary>
    private const int CompensationShift = 17;

    /// <summary>The offset of the second block of the third quadrant within the overlap window.</summary>
    private const int FirstQuadrant = 12;

    /// <summary>The offset of the second quadrant within the overlap window.</summary>
    private const int SecondQuadrant = 4;

    /// <summary>The offset of the third quadrant before the stride adjustment.</summary>
    private const int ThirdQuadrant = 72;

    /// <summary>The offset of the fourth quadrant before the stride adjustment.</summary>
    private const int FourthQuadrant = 64;

    /// <summary>Applies the first stage of the inverse core transform to a 4x4 block.</summary>
    /// <param name="p">The block.</param>
    internal static void InverseStage1(Span<int> p)
    {
        JpegXrLifting.Dct2x2Up(ref p[0], ref p[1], ref p[2], ref p[3]);
        JpegXrLifting.InverseOdd(ref p[5], ref p[4], ref p[7], ref p[6]);
        JpegXrLifting.InverseOdd(ref p[10], ref p[8], ref p[11], ref p[9]);
        JpegXrLifting.InverseOddOdd(ref p[15], ref p[14], ref p[13], ref p[12]);
        JpegXrLifting.Dct2x2Down(ref p[0], ref p[4], ref p[8], ref p[12]);
        JpegXrLifting.Dct2x2Down(ref p[1], ref p[5], ref p[9], ref p[13]);
        JpegXrLifting.Dct2x2Down(ref p[2], ref p[6], ref p[10], ref p[14]);
        JpegXrLifting.Dct2x2Down(ref p[3], ref p[7], ref p[11], ref p[15]);
    }

    /// <summary>Applies the second stage of the inverse core transform to the DC values of a macroblock.</summary>
    /// <param name="p">The macroblock.</param>
    internal static void InverseStage2(Span<int> p)
    {
        JpegXrLifting.InverseOdd(ref p[32], ref p[48], ref p[96], ref p[112]);
        JpegXrLifting.InverseOdd(ref p[128], ref p[192], ref p[144], ref p[208]);
        JpegXrLifting.InverseOddOdd(ref p[160], ref p[224], ref p[176], ref p[240]);
        JpegXrLifting.Dct2x2Up(ref p[0], ref p[64], ref p[16], ref p[80]);
        JpegXrLifting.Dct2x2Down(ref p[0], ref p[192], ref p[48], ref p[240]);
        JpegXrLifting.Dct2x2Down(ref p[64], ref p[128], ref p[112], ref p[176]);
        JpegXrLifting.Dct2x2Down(ref p[16], ref p[208], ref p[32], ref p[224]);
        JpegXrLifting.Dct2x2Down(ref p[80], ref p[144], ref p[96], ref p[160]);
    }

    /// <summary>Doubles the DC values of a chroma macroblock coded with scaled arithmetic.</summary>
    /// <param name="p">The macroblock.</param>
    internal static void NormalizeChroma(Span<int> p)
    {
        for (var i = 0; i < MacroblockLength; i += BlockLength)
        {
            p[i] += p[i];
        }
    }

    /// <summary>Applies the 4x4 overlap filter across a block corner held in one row of blocks.</summary>
    /// <param name="p">The window, starting at its first block.</param>
    /// <param name="offset">The stride adjustment of the chroma planes, or zero.</param>
    /// <param name="highpassQuantizer">The highpass quantizer of the macroblock.</param>
    /// <param name="highpassAbsent">Whether the highpass band is absent.</param>
    internal static void Post4x4(Span<int> p, int offset, int highpassQuantizer, bool highpassAbsent) =>
        Post4x4(p, p[BlockLength..], offset, highpassQuantizer, highpassAbsent);

    /// <summary>Applies the 4x4 overlap filter across a block corner split over two rows of blocks.</summary>
    /// <param name="p0">The upper part of the window.</param>
    /// <param name="p1">The lower part of the window.</param>
    /// <param name="offset">The stride adjustment of the chroma planes, or zero.</param>
    /// <param name="highpassQuantizer">The highpass quantizer of the macroblock.</param>
    /// <param name="highpassAbsent">Whether the highpass band is absent.</param>
    internal static void Post4x4(Span<int> p0, Span<int> p1, int offset, int highpassQuantizer, bool highpassAbsent)
    {
        var q0 = p0[FirstQuadrant..];
        var q1 = p1[SecondQuadrant..];
        var q2 = p0[(ThirdQuadrant - offset)..];
        var q3 = p1[(FourthQuadrant - offset)..];
        Post4x4Core(q0, q1, q2, q3, alternate: false);
        if (highpassAbsent || highpassQuantizer > CompensationQuantizer)
        {
            for (var k = 0; k < SecondQuadrant; k++)
            {
                CompensateDc(ref q0[k], ref q2[k], ref q1[k], ref q3[k], highpassQuantizer, highpassAbsent);
            }
        }
    }

    /// <summary>Applies the altered 4x4 overlap filter across a block corner held in one row of blocks.</summary>
    /// <param name="p">The window, starting at its first block.</param>
    /// <param name="offset">The stride adjustment of the chroma planes, or zero.</param>
    internal static void Post4x4Alternate(Span<int> p, int offset) => Post4x4Alternate(p, p[BlockLength..], offset);

    /// <summary>Applies the altered 4x4 overlap filter across a block corner split over two rows of blocks.</summary>
    /// <param name="p0">The upper part of the window.</param>
    /// <param name="p1">The lower part of the window.</param>
    /// <param name="offset">The stride adjustment of the chroma planes, or zero.</param>
    internal static void Post4x4Alternate(Span<int> p0, Span<int> p1, int offset) =>
        Post4x4Core(p0[FirstQuadrant..], p1[SecondQuadrant..], p0[(ThirdQuadrant - offset)..], p1[(FourthQuadrant - offset)..], alternate: true);

    /// <summary>Applies the 4x4 overlap filter across the DC values of four macroblocks.</summary>
    /// <param name="a">The upper row, starting one macroblock before the current one.</param>
    /// <param name="b">The lower row, starting one macroblock before the current one.</param>
    /// <param name="alternate">Whether to use the altered filter.</param>
    internal static void Post4x4Stage2(Span<int> a, Span<int> b, bool alternate)
    {
        JpegXrLifting.Dct2x2Down(ref a[160], ref a[352], ref b[144], ref b[336]);
        JpegXrLifting.Dct2x2Down(ref a[224], ref a[288], ref b[208], ref b[272]);
        JpegXrLifting.Dct2x2Down(ref a[176], ref a[368], ref b[128], ref b[320]);
        JpegXrLifting.Dct2x2Down(ref a[240], ref a[304], ref b[192], ref b[256]);
        JpegXrLifting.InverseOddOddPost(ref b[256], ref b[320], ref b[272], ref b[336]);
        JpegXrLifting.Rotate(ref a[304], ref a[288]);
        JpegXrLifting.Rotate(ref a[368], ref a[352]);
        JpegXrLifting.Rotate(ref b[192], ref b[128]);
        JpegXrLifting.Rotate(ref b[208], ref b[144]);
        ScaleFirst(ref a[160], ref b[336], alternate);
        ScaleFirst(ref a[224], ref b[272], alternate);
        ScaleFirst(ref a[176], ref b[320], alternate);
        ScaleFirst(ref a[240], ref b[256], alternate);
        JpegXrLifting.HadamardScale(ref a[160], ref b[144], ref a[352], ref b[336]);
        JpegXrLifting.HadamardScale(ref a[224], ref b[208], ref a[288], ref b[272]);
        JpegXrLifting.HadamardScale(ref a[176], ref b[128], ref a[368], ref b[320]);
        JpegXrLifting.HadamardScale(ref a[240], ref b[192], ref a[304], ref b[256]);
    }

    /// <summary>Applies the lifting steps shared by both 4x4 overlap filter variants.</summary>
    /// <param name="q0">The first quadrant.</param>
    /// <param name="q1">The second quadrant.</param>
    /// <param name="q2">The third quadrant.</param>
    /// <param name="q3">The fourth quadrant.</param>
    /// <param name="alternate">Whether to use the altered scaling.</param>
    private static void Post4x4Core(Span<int> q0, Span<int> q1, Span<int> q2, Span<int> q3, bool alternate)
    {
        for (var k = 0; k < SecondQuadrant; k++)
        {
            JpegXrLifting.Dct2x2Down(ref q0[k], ref q2[k], ref q1[k], ref q3[k]);
        }

        JpegXrLifting.InverseOddOddPost(ref q3[0], ref q3[1], ref q3[2], ref q3[3]);
        JpegXrLifting.Rotate(ref q1[2], ref q1[3]);
        JpegXrLifting.Rotate(ref q1[0], ref q1[1]);
        JpegXrLifting.Rotate(ref q2[1], ref q2[3]);
        JpegXrLifting.Rotate(ref q2[0], ref q2[2]);
        for (var k = 0; k < SecondQuadrant; k++)
        {
            ScaleFirst(ref q0[k], ref q3[k], alternate);
        }

        for (var k = 0; k < SecondQuadrant; k++)
        {
            JpegXrLifting.HadamardScale(ref q0[k], ref q2[k], ref q1[k], ref q3[k]);
        }
    }

    /// <summary>Applies the scaling half of the Hadamard-and-scale step of the selected variant.</summary>
    /// <param name="a">The first sample.</param>
    /// <param name="d">The second sample.</param>
    /// <param name="alternate">Whether to use the altered scaling.</param>
    private static void ScaleFirst(ref int a, ref int d, bool alternate)
    {
        if (alternate)
        {
            JpegXrLifting.HadamardScaleFirstAlternate(ref a, ref d);
        }
        else
        {
            JpegXrLifting.HadamardScaleFirst(ref a, ref d);
        }
    }

    /// <summary>Compensates the DC drift of one overlap-filtered 2x2 group.</summary>
    /// <param name="a">The first sample.</param>
    /// <param name="b">The second sample.</param>
    /// <param name="c">The third sample.</param>
    /// <param name="d">The fourth sample.</param>
    /// <param name="highpassQuantizer">The highpass quantizer of the macroblock.</param>
    /// <param name="highpassAbsent">Whether the highpass band is absent.</param>
    private static void CompensateDc(ref int a, ref int b, ref int c, ref int d, int highpassQuantizer, bool highpassAbsent)
    {
        var sum = (a + c + b + d) >> 1;
        var dcl = ((sum * CompensationFactor) + CompensationRounding) >> CompensationShift;
        if (!highpassAbsent && Math.Abs(dcl) >= highpassQuantizer)
        {
            return;
        }

        var alternateDcl = (a - c - b + d) >> 1;
        var clipped = ClipDcl(dcl, alternateDcl) >> 1;
        a -= clipped;
        d -= clipped;
        b += clipped;
        c += clipped;
    }

    /// <summary>Clips the DC compensation to the sign and size of the alternative estimate.</summary>
    /// <param name="dcl">The compensation estimate.</param>
    /// <param name="alternate">The alternative estimate.</param>
    /// <returns>The clipped compensation.</returns>
    private static int ClipDcl(int dcl, int alternate)
    {
        if (dcl > 0)
        {
            return alternate > 0 ? Math.Min(dcl, alternate) : 0;
        }

        return dcl < 0 && alternate < 0 ? Math.Max(dcl, alternate) : 0;
    }
}
