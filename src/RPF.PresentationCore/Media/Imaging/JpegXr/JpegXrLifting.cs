// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/sys/strTransform.c and image/decode/strInvTransform.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Holds the JPEG XR inverse lifting steps that work on four or fewer samples.</summary>
internal static class JpegXrLifting
{
    /// <summary>The multiplier of the three-eighths and three-sixteenths lifting steps.</summary>
    private const int Three = 3;

    /// <summary>The rounding term of the eighth steps.</summary>
    private const int Four = 4;

    /// <summary>The rounding term of the sixteenth steps.</summary>
    private const int Eight = 8;

    /// <summary>The rounding term of the thirty-second steps.</summary>
    private const int Sixteen = 16;

    /// <summary>The rounding term of the corner rotation's first step.</summary>
    private const int Six = 6;

    /// <summary>The rounding term of a division by four.</summary>
    private const int QuarterRounding = 2;

    /// <summary>Applies the 2x2 Hadamard butterfly that rounds down.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pb">The second sample.</param>
    /// <param name="pc">The third sample.</param>
    /// <param name="pd">The fourth sample.</param>
    internal static void Dct2x2Down(ref int pa, ref int pb, ref int pc, ref int pd)
    {
        var a = pa + pd;
        var b = pb - pc;
        var t = (a - b) >> 1;
        var c = t - pd;
        var d = t - pc;
        pa = a - d;
        pb = b + c;
        pc = c;
        pd = d;
    }

    /// <summary>Applies the 2x2 Hadamard butterfly that rounds up.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pb">The second sample.</param>
    /// <param name="pc">The third sample.</param>
    /// <param name="pd">The fourth sample.</param>
    internal static void Dct2x2Up(ref int pa, ref int pb, ref int pc, ref int pd)
    {
        var a = pa + pd;
        var b = pb - pc;
        var t = (a - b + 1) >> 1;
        var c = t - pd;
        var d = t - pc;
        pa = a - d;
        pb = b + c;
        pc = c;
        pd = d;
    }

    /// <summary>Applies the scaled-arithmetic 2x2 butterfly, which doubles its results.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pb">The second sample.</param>
    /// <param name="pc">The third sample.</param>
    /// <param name="pd">The fourth sample.</param>
    internal static void Dct2x2DownScaled(ref int pa, ref int pb, ref int pc, ref int pd)
    {
        Dct2x2Down(ref pa, ref pb, ref pc, ref pd);
        pa <<= 1;
        pb <<= 1;
        pc <<= 1;
        pd <<= 1;
    }

    /// <summary>Applies the inverse odd rotation of a 2x2 group.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pb">The second sample.</param>
    /// <param name="pc">The third sample.</param>
    /// <param name="pd">The fourth sample.</param>
    internal static void InverseOdd(ref int pa, ref int pb, ref int pc, ref int pd)
    {
        var a = pa;
        var b = pb;
        var c = pc;
        var d = pd;
        b += d;
        a -= c;
        d -= b >> 1;
        c += (a + 1) >> 1;
        a -= ((b * Three) + Four) >> Three;
        b += ((a * Three) + Four) >> Three;
        c -= ((d * Three) + Four) >> Three;
        d += ((c * Three) + Four) >> Three;
        c -= (b + 1) >> 1;
        d = ((a + 1) >> 1) - d;
        pa = a - d;
        pb = b + c;
        pc = c;
        pd = d;
    }

    /// <summary>Applies the inverse odd-odd rotation of a 2x2 group.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pb">The second sample.</param>
    /// <param name="pc">The third sample.</param>
    /// <param name="pd">The fourth sample.</param>
    internal static void InverseOddOdd(ref int pa, ref int pb, ref int pc, ref int pd)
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
        a -= ((b * Three) + Three) >> Three;
        b += ((a * Three) + Three) >> 2;
        a -= ((b * Three) + Four) >> Three;
        b -= t2;
        a += t1;
        c += b;
        d -= a;
        pa = a;
        pb = -b;
        pc = -c;
        pd = d;
    }

    /// <summary>Applies the inverse odd-odd rotation of the overlap filter.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pb">The second sample.</param>
    /// <param name="pc">The third sample.</param>
    /// <param name="pd">The fourth sample.</param>
    internal static void InverseOddOddPost(ref int pa, ref int pb, ref int pc, ref int pd)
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
        a -= ((b * Three) + Six) >> Three;
        b += ((a * Three) + QuarterRounding) >> 2;
        a -= ((b * Three) + Four) >> Three;
        b -= t2;
        a += t1;
        c += b;
        d -= a;
        pa = a;
        pb = b;
        pc = c;
        pd = d;
    }

    /// <summary>Applies the first rotation of the overlap filter.</summary>
    /// <param name="a">The first sample.</param>
    /// <param name="b">The second sample.</param>
    internal static void Rotate(ref int a, ref int b)
    {
        a -= (b + 1) >> 1;
        b += (a + 1) >> 1;
    }

    /// <summary>Applies the scaling half of the Hadamard-and-scale step.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pd">The second sample.</param>
    internal static void HadamardScaleFirst(ref int pa, ref int pd)
    {
        var a = pa + pd;
        var d = (a >> 1) - pd;
        a += (d * Three) >> Three;
        d += (a * Three) >> Four;
        pa = a;
        pd = d;
    }

    /// <summary>Applies the altered scaling half of the Hadamard-and-scale step.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pd">The second sample.</param>
    internal static void HadamardScaleFirstAlternate(ref int pa, ref int pd)
    {
        var a = pa + pd;
        var d = (a >> 1) - pd;
        a += (d * Three) >> Three;
        d += (a * Three) >> Four;
        d += a >> 7;
        d -= a >> 10;
        pa = a;
        pd = d;
    }

    /// <summary>Applies the one-dimensional scaling used on image edges.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pd">The second sample.</param>
    internal static void HadamardScaleEdge(ref int pa, ref int pd)
    {
        var a = pa + pd;
        var d = (a >> 1) - pd;
        a += (d * Three) >> Three;
        d += (a * Three) >> Four;
        d += a >> 7;
        d -= a >> 10;
        a += ((d * Three) + Four) >> Three;
        d -= a >> 1;
        a += d;
        pa = a;
        pd = -d;
    }

    /// <summary>Applies the Hadamard half of the Hadamard-and-scale step.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pb">The second sample.</param>
    /// <param name="pc">The third sample.</param>
    /// <param name="pd">The fourth sample.</param>
    internal static void HadamardScale(ref int pa, ref int pb, ref int pc, ref int pd)
    {
        var a = pa;
        var b = pb;
        var c = pc;
        var d = pd;
        b -= c;
        a += ((d * Three) + Four) >> Three;
        d -= b >> 1;
        c = ((a - b) >> 1) - c;
        pc = d;
        pd = c;
        pa = a - c;
        pb = b + d;
    }

    /// <summary>Applies the two-sample overlap filter.</summary>
    /// <param name="a">The first sample.</param>
    /// <param name="b">The second sample.</param>
    internal static void Post2(ref int a, ref int b)
    {
        b += (a + Four) >> Three;
        a += (b + QuarterRounding) >> 2;
        b += (a + Four) >> Three;
    }

    /// <summary>Applies the two-sample overlap filter of the selected variant.</summary>
    /// <param name="a">The first sample.</param>
    /// <param name="b">The second sample.</param>
    /// <param name="alternate">Whether to use the altered filter.</param>
    internal static void Post2(ref int a, ref int b, bool alternate)
    {
        if (alternate)
        {
            Post2Alternate(ref a, ref b);
        }
        else
        {
            Post2(ref a, ref b);
        }
    }

    /// <summary>Applies the altered two-sample overlap filter.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pb">The second sample.</param>
    internal static void Post2Alternate(ref int pa, ref int pb)
    {
        var a = pa;
        var b = pb;
        b += (a + QuarterRounding) >> 2;
        a += (b + 1) >> 1;
        a += b >> 5;
        a += b >> 9;
        a += b >> 13;
        b += (a + QuarterRounding) >> 2;
        pa = a;
        pb = b;
    }

    /// <summary>Applies the 2x2 overlap filter.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pb">The second sample.</param>
    /// <param name="pc">The third sample.</param>
    /// <param name="pd">The fourth sample.</param>
    /// <param name="alternate">Whether to use the altered rotation.</param>
    internal static void Post2x2(ref int pa, ref int pb, ref int pc, ref int pd, bool alternate)
    {
        var a = pa + pd;
        var b = pb + pc;
        var d = pd - ((a + 1) >> 1);
        var c = pc - ((b + 1) >> 1);
        b += (a + QuarterRounding) >> 2;
        a += (b + 1) >> 1;
        if (alternate)
        {
            a += b >> 5;
            a += b >> 9;
            a += b >> 13;
        }

        b += (a + QuarterRounding) >> 2;
        d += (a + 1) >> 1;
        c += (b + 1) >> 1;
        pa = a - d;
        pb = b - c;
        pc = c;
        pd = d;
    }

    /// <summary>Applies the four-sample overlap filter.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pb">The second sample.</param>
    /// <param name="pc">The third sample.</param>
    /// <param name="pd">The fourth sample.</param>
    internal static void Post4(ref int pa, ref int pb, ref int pc, ref int pd)
    {
        var a = pa + pd;
        var b = pb + pc;
        var d = pd - ((a + 1) >> 1);
        var c = pc - ((b + 1) >> 1);
        Rotate(ref c, ref d);
        d += (a + 1) >> 1;
        c += (b + 1) >> 1;
        a -= d - (((d * Three) + Sixteen) >> 5);
        b -= c - (((c * Three) + Sixteen) >> 5);
        d += ((a * Three) + Eight) >> Four;
        c += ((b * Three) + Eight) >> Four;
        a += ((d * Three) + Sixteen) >> 5;
        b += ((c * Three) + Sixteen) >> 5;
        pa = a;
        pb = b;
        pc = c;
        pd = d;
    }

    /// <summary>Applies the four-sample overlap filter of the selected variant.</summary>
    /// <param name="a">The first sample.</param>
    /// <param name="b">The second sample.</param>
    /// <param name="c">The third sample.</param>
    /// <param name="d">The fourth sample.</param>
    /// <param name="alternate">Whether to use the altered filter.</param>
    internal static void Post4(ref int a, ref int b, ref int c, ref int d, bool alternate)
    {
        if (alternate)
        {
            Post4Alternate(ref a, ref b, ref c, ref d);
        }
        else
        {
            Post4(ref a, ref b, ref c, ref d);
        }
    }

    /// <summary>Applies the altered four-sample overlap filter.</summary>
    /// <param name="pa">The first sample.</param>
    /// <param name="pb">The second sample.</param>
    /// <param name="pc">The third sample.</param>
    /// <param name="pd">The fourth sample.</param>
    internal static void Post4Alternate(ref int pa, ref int pb, ref int pc, ref int pd)
    {
        var a = pa + pd;
        var b = pb + pc;
        var d = pd - ((a + 1) >> 1);
        var c = pc - ((b + 1) >> 1);
        HadamardScaleEdge(ref a, ref d);
        HadamardScaleEdge(ref b, ref c);
        Rotate(ref c, ref d);
        d += (a + 1) >> 1;
        c += (b + 1) >> 1;
        pa = a - d;
        pb = b - c;
        pc = c;
        pd = d;
    }
}
