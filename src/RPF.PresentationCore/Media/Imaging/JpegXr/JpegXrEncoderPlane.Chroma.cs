// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/encode/strFwdTransform.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Runs the JPEG XR forward overlap filter and transform of the subsampled chroma channels.</summary>
internal sealed partial class JpegXrEncoderPlane
{
    /// <summary>Applies the 2-point boundary pre filter.</summary>
    /// <param name="a">The first sample.</param>
    /// <param name="b">The second sample.</param>
    private static void Pre2(ref int a, ref int b) => JpegXrForwardLifting.Pre2(ref a, ref b);

    /// <summary>Applies the 2x2 DC butterfly of a subsampled chroma macroblock.</summary>
    /// <param name="scaled">Whether the plane uses scaled arithmetic.</param>
    /// <param name="a">The first DC.</param>
    /// <param name="b">The second DC.</param>
    /// <param name="c">The third DC.</param>
    /// <param name="d">The fourth DC.</param>
    private static void ChromaDct2x2(bool scaled, ref int a, ref int b, ref int c, ref int d)
    {
        if (scaled)
        {
            JpegXrForwardLifting.Dct2x2DownHalved(ref a, ref b, ref c, ref d);
        }
        else
        {
            JpegXrForwardLifting.Dct2x2Down(ref a, ref b, ref c, ref d);
        }
    }

    /// <summary>Transforms the current position of one 4:2:0 chroma channel.</summary>
    /// <param name="i">Zero for U, one for V.</param>
    private void TransformChroma420(int i)
    {
        var r0 = Row0[1 + i];
        var r1 = Row1[1 + i];
        var p = Guard + (_column * Chroma420Length);
        var g = JpegXrTransformGeometry.Chroma420;
        TransformBlocks(r0, r1, p, g);
        if (_settings.Overlap == JpegXrOverlap.Two)
        {
            SaveCorners(r0, r1, p, i, g, true);
            Overlap420SecondLevel(r0, r1, p);
            SaveCorners(r0, r1, p, i, g, false);
        }

        if (!_top && !_left)
        {
            ChromaDct2x2(_settings.Scaled, ref r0[p - Number64], ref r0[p - Number32], ref r0[p - Number48], ref r0[p - Number16]);
        }
    }

    /// <summary>Applies the second-level overlap filter of a 4:2:0 chroma channel.</summary>
    /// <param name="r0">The previous row.</param>
    /// <param name="r1">The current row.</param>
    /// <param name="p">The position of the current column.</param>
    private void Overlap420SecondLevel(int[] r0, int[] r1, int p)
    {
        var edge = _top || _bottom;
        if (_left || _right)
        {
            if (!edge)
            {
                Overlap420SecondLevelSides(r0, r1, p);
            }

            return;
        }

        if (!edge)
        {
            JpegXrForwardLifting.Pre2x2(ref r0[p - Number16], ref r0[p + Number16], ref r1[p - Number32], ref r1[p]);
            return;
        }

        if (_top)
        {
            Pre2(ref r1[p - Number32], ref r1[p]);
        }

        if (_bottom)
        {
            Pre2(ref r0[p - Number16], ref r0[p + Number16]);
        }
    }

    /// <summary>Applies the second-level overlap filter of a 4:2:0 chroma channel along the left and right image edges.</summary>
    /// <param name="r0">The previous row.</param>
    /// <param name="r1">The current row.</param>
    /// <param name="p">The position of the current column.</param>
    private void Overlap420SecondLevelSides(int[] r0, int[] r1, int p)
    {
        if (_left)
        {
            Pre2(ref r0[p + Number16], ref r1[p]);
        }

        if (_right)
        {
            Pre2(ref r0[p - Number16], ref r1[p - Number32]);
        }
    }

    /// <summary>Transforms the current position of one 4:2:2 chroma channel.</summary>
    /// <param name="i">Zero for U, one for V.</param>
    private void TransformChroma422(int i)
    {
        var r0 = Row0[1 + i];
        var r1 = Row1[1 + i];
        var p = Guard + (_column * Chroma422Length);
        var g = JpegXrTransformGeometry.Chroma422;
        TransformBlocks(r0, r1, p, g);
        if (_settings.Overlap == JpegXrOverlap.Two)
        {
            SaveCorners(r0, r1, p, i, g, true);
            Overlap422SecondLevel(r0, r1, p);
            SaveCorners(r0, r1, p, i, g, false);
        }

        if (!_top && !_left)
        {
            var scaled = _settings.Scaled;
            ChromaDct2x2(scaled, ref r0[p - Number128], ref r0[p - Number64], ref r0[p - Number112], ref r0[p - Number48]);
            ChromaDct2x2(scaled, ref r0[p - Number96], ref r0[p - Number32], ref r0[p - Number80], ref r0[p - Number16]);
            r0[p - Number96] -= r0[p - Number128];
            r0[p - Number128] += (r0[p - Number96] + 1) >> 1;
        }
    }

    /// <summary>Applies the second-level overlap filter of a 4:2:2 chroma channel.</summary>
    /// <param name="r0">The previous row.</param>
    /// <param name="r1">The current row.</param>
    /// <param name="p">The position of the current column.</param>
    private void Overlap422SecondLevel(int[] r0, int[] r1, int p)
    {
        var side = _left || _right;
        if (_bottom)
        {
            if (!side)
            {
                Pre2(ref r0[p - Number16], ref r0[p + Number48]);
            }

            return;
        }

        if (side)
        {
            Overlap422SecondLevelSides(r0, r1, p);
            return;
        }

        if (_top)
        {
            Pre2(ref r1[p - Number64], ref r1[p]);
        }
        else
        {
            JpegXrForwardLifting.Pre2x2(ref r0[p - Number16], ref r0[p + Number48], ref r1[p - Number64], ref r1[p]);
        }

        JpegXrForwardLifting.Pre2x2(ref r1[p - Number48], ref r1[p + Number16], ref r1[p - Number32], ref r1[p + Number32]);
    }

    /// <summary>Applies the second-level overlap filter of a 4:2:2 chroma channel along the left and right image edges.</summary>
    /// <param name="r0">The previous row.</param>
    /// <param name="r1">The current row.</param>
    /// <param name="p">The position of the current column.</param>
    private void Overlap422SecondLevelSides(int[] r0, int[] r1, int p)
    {
        if (_left && !_top)
        {
            Pre2(ref r0[p + Number48], ref r1[p]);
        }

        if (_right && !_top)
        {
            Pre2(ref r0[p - Number16], ref r1[p - Number64]);
        }

        if (_left)
        {
            Pre2(ref r1[p + Number16], ref r1[p + Number32]);
        }

        if (_right)
        {
            Pre2(ref r1[p - Number48], ref r1[p - Number32]);
        }
    }

    /// <summary>
    /// Takes out or puts back the DC predictions of the chroma corners next to the image corners, around the second-level overlap filter.
    /// </summary>
    /// <param name="r0">The previous row.</param>
    /// <param name="r1">The current row.</param>
    /// <param name="p">The position of the current column.</param>
    /// <param name="i">Zero for U, one for V.</param>
    /// <param name="g">The block geometry of the channel.</param>
    /// <param name="before">Whether the call comes before the filter, and subtracts.</param>
    private void SaveCorners(int[] r0, int[] r1, int p, int i, in JpegXrTransformGeometry g, bool before)
    {
        var sign = before ? -1 : 1;
        var saved = before ? _predictionBefore : _predictionAfter;
        if (_top)
        {
            SaveCorner(r1, p, g.Step, saved, i * Number2, sign);
        }

        if (_bottom)
        {
            SaveCorner(r0, p + g.Lower, g.Step, saved, (i * Number2) + 1, sign);
        }
    }

    /// <summary>Takes out or puts back the DC prediction of one chroma corner next to an image corner.</summary>
    /// <param name="r">The row buffer that holds the corner.</param>
    /// <param name="q">The position of the corner DC in the current column.</param>
    /// <param name="length">The half macroblock length: 32 for 4:2:0, 64 for 4:2:2.</param>
    /// <param name="saved">The saved corner DCs.</param>
    /// <param name="slot">The slot of the corner in <paramref name="saved"/>.</param>
    /// <param name="sign">Minus one to subtract, one to add.</param>
    private void SaveCorner(int[] r, int q, int length, int[] saved, int slot, int sign)
    {
        if (_column == 1)
        {
            r[q - (length * Number2)] += sign * r[q - length];
        }

        if (_column == _settings.MacroblockWidth - 1)
        {
            saved[slot] = r[q];
        }

        if (_right)
        {
            r[q - length] += sign * saved[slot];
        }
    }
}
