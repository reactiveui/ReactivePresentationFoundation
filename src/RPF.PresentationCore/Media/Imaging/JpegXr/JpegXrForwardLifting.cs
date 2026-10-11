// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/encode/strFwdTransform.c and image/sys/strTransform.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Holds the JPEG XR forward lifting steps, the 4x4 forward transform and the forward overlap filters.</summary>
internal static class JpegXrForwardLifting
{
    /// <summary>The number 16.</summary>
    private const int Number16 = 16;

    /// <summary>The number 32.</summary>
    private const int Number32 = 32;

    /// <summary>The number 48.</summary>
    private const int Number48 = 48;

    /// <summary>The number 64.</summary>
    private const int Number64 = 64;

    /// <summary>The number 80.</summary>
    private const int Number80 = 80;

    /// <summary>The number 96.</summary>
    private const int Number96 = 96;

    /// <summary>The number 112.</summary>
    private const int Number112 = 112;

    /// <summary>The number 128.</summary>
    private const int Number128 = 128;

    /// <summary>The multiplier of the three-eighths and three-sixteenths lifting steps.</summary>
    private const int Three = 3;

    /// <summary>The rounding term of the eighth steps.</summary>
    private const int Four = 4;

    /// <summary>The shift of the eighth steps.</summary>
    private const int EighthShift = 3;

    /// <summary>The shift of the sixteenth steps.</summary>
    private const int SixteenthShift = 4;

    /// <summary>The shift of the quarter steps.</summary>
    private const int QuarterShift = 2;

    /// <summary>The rounding term of the quarter steps.</summary>
    private const int QuarterRounding = 2;

    /// <summary>The rounding term of the corner rotation's last step.</summary>
    private const int Six = 6;

    /// <summary>The first small correction shift of the scaling steps.</summary>
    private const int Shift5 = 5;

    /// <summary>The second small correction shift of the scaling steps.</summary>
    private const int Shift7 = 7;

    /// <summary>The third small correction shift of the scaling steps.</summary>
    private const int Shift9 = 9;

    /// <summary>The fourth small correction shift of the scaling steps.</summary>
    private const int Shift10 = 10;

    /// <summary>The fifth small correction shift of the scaling steps.</summary>
    private const int Shift13 = 13;

    /// <summary>The number of samples in a 4x4 block.</summary>
    private const int BlockLength = 16;

    /// <summary>Applies the 2x2 Hadamard butterfly that rounds down.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pb">The second sample.</param>
    /// <param name="pc">The third sample.</param>
    /// <param name="pd">The fourth sample.</param>
    internal static void Dct2x2Down(ref int pa, ref int pb, ref int pc, ref int pd) =>
        JpegXrLifting.Dct2x2Down(ref pa, ref pb, ref pc, ref pd);

    /// <summary>Applies the 2x2 butterfly after halving the samples, as the scaled-arithmetic encoder does.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pb">The second sample.</param>
    /// <param name="pc">The third sample.</param>
    /// <param name="pd">The fourth sample.</param>
    internal static void Dct2x2DownHalved(ref int pa, ref int pb, ref int pc, ref int pd)
    {
        pa >>= 1;
        pb >>= 1;
        pc >>= 1;
        pd >>= 1;
        JpegXrLifting.Dct2x2Down(ref pa, ref pb, ref pc, ref pd);
    }

    /// <summary>Applies the 2-point pre filter of a boundary.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pb">The second sample.</param>
    internal static void Pre2(ref int pa, ref int pb)
    {
        var a = pa;
        var b = pb;
        Rotate(ref a, ref b);
        pa = a;
        pb = b;
    }

    /// <summary>Applies the 2x2 pre filter.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pb">The second sample.</param>
    /// <param name="pc">The third sample.</param>
    /// <param name="pd">The fourth sample.</param>
    internal static void Pre2x2(ref int pa, ref int pb, ref int pc, ref int pd)
    {
        var a = pa;
        var b = pb;
        var c = pc;
        var d = pd;
        a += d;
        b += c;
        d -= (a + 1) >> 1;
        c -= (b + 1) >> 1;
        Rotate(ref a, ref b);
        d += (a + 1) >> 1;
        c += (b + 1) >> 1;
        a -= d;
        b -= c;
        pa = a;
        pb = b;
        pc = c;
        pd = d;
    }

    /// <summary>Applies the 4-point pre filter of a boundary.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pb">The second sample.</param>
    /// <param name="pc">The third sample.</param>
    /// <param name="pd">The fourth sample.</param>
    internal static void Pre4(ref int pa, ref int pb, ref int pc, ref int pd)
    {
        var a = pa;
        var b = pb;
        var c = pc;
        var d = pd;
        a += d;
        b += c;
        d -= (a + 1) >> 1;
        c -= (b + 1) >> 1;
        Rotate1(ref c, ref d);
        HadamardScaleEdge(ref a, ref d);
        HadamardScaleEdge(ref b, ref c);
        d += (a + 1) >> 1;
        c += (b + 1) >> 1;
        a -= d;
        b -= c;
        pa = a;
        pb = b;
        pc = c;
        pd = d;
    }

    /// <summary>Applies the first stage of the 4x4 forward core transform to one block.</summary>
    /// <param name="p">The block.</param>
    internal static void Dct4x4Stage1(Span<int> p)
    {
        Dct2x2Down(ref p[0], ref p[4], ref p[8], ref p[12]);
        Dct2x2Down(ref p[1], ref p[5], ref p[9], ref p[13]);
        Dct2x2Down(ref p[2], ref p[6], ref p[10], ref p[14]);
        Dct2x2Down(ref p[3], ref p[7], ref p[11], ref p[15]);
        JpegXrLifting.Dct2x2Up(ref p[0], ref p[1], ref p[2], ref p[3]);
        ForwardOddOdd(ref p[15], ref p[14], ref p[13], ref p[12]);
        ForwardOdd(ref p[5], ref p[4], ref p[7], ref p[6]);
        ForwardOdd(ref p[10], ref p[8], ref p[11], ref p[9]);
    }

    /// <summary>Applies the second stage of the 4x4 forward core transform to the DC of the sixteen blocks of a macroblock.</summary>
    /// <param name="p">The macroblock.</param>
    internal static void Dct4x4SecondStage(Span<int> p)
    {
        Dct2x2Down(ref p[0], ref p[192], ref p[48], ref p[240]);
        Dct2x2Down(ref p[64], ref p[128], ref p[112], ref p[176]);
        Dct2x2Down(ref p[16], ref p[208], ref p[32], ref p[224]);
        Dct2x2Down(ref p[80], ref p[144], ref p[96], ref p[160]);
        JpegXrLifting.Dct2x2Up(ref p[0], ref p[64], ref p[16], ref p[80]);
        ForwardOddOdd(ref p[160], ref p[224], ref p[176], ref p[240]);
        ForwardOdd(ref p[128], ref p[192], ref p[144], ref p[208]);
        ForwardOdd(ref p[32], ref p[48], ref p[96], ref p[112]);
    }

    /// <summary>Halves the DC of the sixteen chroma blocks of a macroblock, as the scaled-arithmetic encoder does.</summary>
    /// <param name="p">The macroblock.</param>
    internal static void NormalizeChroma(Span<int> p)
    {
        for (var i = 0; i < p.Length; i += BlockLength)
        {
            p[i] >>= 1;
        }
    }

    /// <summary>Applies the first-level 4x4 overlap pre filter across a corner of four blocks.</summary>
    /// <param name="p0">The upper blocks, starting at the top-left block.</param>
    /// <param name="p1">The lower blocks, starting at the bottom-left block.</param>
    /// <param name="p2">The top-right block.</param>
    /// <param name="p3">The bottom-right block.</param>
    internal static void Pre4x4Stage1(Span<int> p0, Span<int> p1, Span<int> p2, Span<int> p3)
    {
        for (var i = 0; i < Four; i++)
        {
            HadamardScale(ref p0[i], ref p2[i], ref p1[i], ref p3[i]);
        }

        for (var i = 0; i < Four; i++)
        {
            HadamardScaleFirst(ref p0[i], ref p3[i]);
        }

        Rotate1(ref p1[2], ref p1[3]);
        Rotate1(ref p1[0], ref p1[1]);
        Rotate1(ref p2[1], ref p2[3]);
        Rotate1(ref p2[0], ref p2[2]);
        ForwardOddOddPre(ref p3[0], ref p3[1], ref p3[2], ref p3[3]);
        for (var i = 0; i < Four; i++)
        {
            Dct2x2Down(ref p0[i], ref p2[i], ref p1[i], ref p3[i]);
        }
    }

    /// <summary>Applies the second-level 4x4 overlap pre filter across a corner of four macroblocks.</summary>
    /// <param name="p0">The upper macroblock row, positioned at the corner as the reference encoder's <c>p0</c>.</param>
    /// <param name="p1">The lower macroblock row, positioned at the corner as the reference encoder's <c>p1</c>.</param>
    /// <param name="a">The offset of <paramref name="p0"/>'s corner in its span.</param>
    /// <param name="b">The offset of <paramref name="p1"/>'s corner in its span.</param>
    internal static void Pre4x4Stage2(Span<int> p0, Span<int> p1, int a, int b)
    {
        HadamardScale(ref p0[a - Number96], ref p0[a + Number96], ref p1[b - Number112], ref p1[b + Number80]);
        HadamardScale(ref p0[a - Number32], ref p0[a + Number32], ref p1[b - Number48], ref p1[b + Number16]);
        HadamardScale(ref p0[a - Number80], ref p0[a + Number112], ref p1[b - Number128], ref p1[b + Number64]);
        HadamardScale(ref p0[a - Number16], ref p0[a + Number48], ref p1[b - Number64], ref p1[b]);
        HadamardScaleFirst(ref p0[a - Number96], ref p1[b + Number80]);
        HadamardScaleFirst(ref p0[a - Number32], ref p1[b + Number16]);
        HadamardScaleFirst(ref p0[a - Number80], ref p1[b + Number64]);
        HadamardScaleFirst(ref p0[a - Number16], ref p1[b]);
        Rotate1(ref p1[b - Number48], ref p1[b - Number112]);
        Rotate1(ref p1[b - Number64], ref p1[b - Number128]);
        Rotate1(ref p0[a + Number112], ref p0[a + Number96]);
        Rotate1(ref p0[a + Number48], ref p0[a + Number32]);
        ForwardOddOddPre(ref p1[b], ref p1[b + Number64], ref p1[b + Number16], ref p1[b + Number80]);
        Dct2x2Down(ref p0[a - Number96], ref p1[b - Number112], ref p0[a + Number96], ref p1[b + Number80]);
        Dct2x2Down(ref p0[a - Number32], ref p1[b - Number48], ref p0[a + Number32], ref p1[b + Number16]);
        Dct2x2Down(ref p0[a - Number80], ref p1[b - Number128], ref p0[a + Number112], ref p1[b + Number64]);
        Dct2x2Down(ref p0[a - Number16], ref p1[b - Number64], ref p0[a + Number48], ref p1[b]);
    }

    /// <summary>Applies the boundary rotation of the 2-point pre filters.</summary>
    /// <param name="a">The first sample.</param>
    /// <param name="b">The second sample.</param>
    private static void Rotate(ref int a, ref int b)
    {
        b -= (a + QuarterRounding) >> QuarterShift;
        a -= (b + 1) >> 1;
        a -= b >> Shift5;
        a -= b >> Shift9;
        a -= b >> Shift13;
        b -= (a + QuarterRounding) >> QuarterShift;
    }

    /// <summary>Rotates two samples by pi/8 with half steps.</summary>
    /// <param name="a">The first sample.</param>
    /// <param name="b">The second sample.</param>
    private static void Rotate1(ref int a, ref int b)
    {
        b -= (a + 1) >> 1;
        a += (b + 1) >> 1;
    }

    /// <summary>Rotates two samples by pi/8 with three-eighths steps.</summary>
    /// <param name="a">The first sample.</param>
    /// <param name="b">The second sample.</param>
    private static void Rotate2(ref int a, ref int b)
    {
        b -= ((a * Three) + Four) >> EighthShift;
        a += ((b * Three) + Four) >> EighthShift;
    }

    /// <summary>Applies the Hadamard butterfly with rescaling of the 2D pre filter.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pb">The second sample.</param>
    /// <param name="pc">The third sample.</param>
    /// <param name="pd">The fourth sample.</param>
    private static void HadamardScale(ref int pa, ref int pb, ref int pc, ref int pd)
    {
        var a = pa;
        var b = pb;
        var d = pc;
        var c = pd;
        a += c;
        b -= d;
        c = ((a - b) >> 1) - c;
        d += b >> 1;
        b += c;
        a -= ((d * Three) + Four) >> EighthShift;
        pa = a;
        pb = b;
        pc = c;
        pd = d;
    }

    /// <summary>Applies the scaling of the first pair of the 2D pre filter.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pd">The second sample.</param>
    private static void HadamardScaleFirst(ref int pa, ref int pd)
    {
        var a = pa;
        var d = pd;
        Scale(ref a, ref d);
        pa = a;
        pd = d;
    }

    /// <summary>Applies the scaling of the 1D pre filter.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pd">The second sample.</param>
    private static void HadamardScaleEdge(ref int pa, ref int pd)
    {
        var a = pa;
        var d = -pd;
        a -= d;
        d += a >> 1;
        a -= ((d * Three) + Four) >> EighthShift;
        Scale(ref a, ref d);
        pa = a;
        pd = d;
    }

    /// <summary>Applies the common scaling steps of the pre filters.</summary>
    /// <param name="a">The first sample.</param>
    /// <param name="d">The second sample.</param>
    private static void Scale(ref int a, ref int d)
    {
        d -= a >> Shift7;
        d += a >> Shift10;
        d -= (a * Three) >> SixteenthShift;
        a -= (d * Three) >> EighthShift;
        d = (a >> 1) - d;
        a -= d;
    }

    /// <summary>Applies the forward rotation of the odd-odd corner of the core transform.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pb">The second sample.</param>
    /// <param name="pc">The third sample.</param>
    /// <param name="pd">The fourth sample.</param>
    private static void ForwardOddOdd(ref int pa, ref int pb, ref int pc, ref int pd)
    {
        var a = pa;
        var b = -pb;
        var c = -pc;
        var d = pd;
        d += a;
        c -= b;
        var t1 = d >> 1;
        var t2 = c >> 1;
        a -= t1;
        b += t2;
        a += ((b * Three) + Four) >> EighthShift;
        b -= ((a * Three) + Three) >> QuarterShift;
        a += ((b * Three) + Three) >> EighthShift;
        b -= t2;
        a += t1;
        c += b;
        d -= a;
        pa = a;
        pb = b;
        pc = c;
        pd = d;
    }

    /// <summary>Applies the forward rotation of the odd-odd corner of the pre filter.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pb">The second sample.</param>
    /// <param name="pc">The third sample.</param>
    /// <param name="pd">The fourth sample.</param>
    private static void ForwardOddOddPre(ref int pa, ref int pb, ref int pc, ref int pd)
    {
        var a = pa;
        var b = pb;
        var c = pc;
        var d = pd;
        d += a;
        c -= b;
        var t1 = d >> 1;
        var t2 = c >> 1;
        a -= t1;
        b += t2;
        a += ((b * Three) + Four) >> EighthShift;
        b -= ((a * Three) + QuarterRounding) >> QuarterShift;
        a += ((b * Three) + Six) >> EighthShift;
        b -= t2;
        a += t1;
        c += b;
        d -= a;
        pa = a;
        pb = b;
        pc = c;
        pd = d;
    }

    /// <summary>Applies the forward rotation of the odd corners of the core transform.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pb">The second sample.</param>
    /// <param name="pc">The third sample.</param>
    /// <param name="pd">The fourth sample.</param>
    private static void ForwardOdd(ref int pa, ref int pb, ref int pc, ref int pd)
    {
        var a = pa;
        var b = pb;
        var c = pc;
        var d = pd;
        b -= c;
        a += d;
        c += (b + 1) >> 1;
        d = ((a + 1) >> 1) - d;
        Rotate2(ref a, ref b);
        Rotate2(ref c, ref d);
        d += b >> 1;
        c -= (a + 1) >> 1;
        b -= d;
        a += c;
        pa = a;
        pb = b;
        pc = c;
        pd = d;
    }
}
