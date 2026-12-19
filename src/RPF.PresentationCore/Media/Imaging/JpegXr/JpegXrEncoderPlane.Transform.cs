// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/encode/strFwdTransform.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Runs the JPEG XR forward overlap filter and transform of the full-resolution channels.</summary>
internal sealed partial class JpegXrEncoderPlane
{
    /// <summary>Whether the transform column is the first.</summary>
    private bool _left;

    /// <summary>Whether the transform column is the one after the last.</summary>
    private bool _right;

    /// <summary>Whether the transform row is the first.</summary>
    private bool _top;

    /// <summary>Whether the transform row is the one after the last.</summary>
    private bool _bottom;

    /// <summary>Applies the 4-point boundary pre filter.</summary>
    /// <param name="a">The first sample.</param>
    /// <param name="b">The second sample.</param>
    /// <param name="c">The third sample.</param>
    /// <param name="d">The fourth sample.</param>
    private static void Pre4(ref int a, ref int b, ref int c, ref int d) => JpegXrForwardLifting.Pre4(ref a, ref b, ref c, ref d);

    /// <summary>Applies the first-level 4x4 pre filter across the corner of four blocks in two buffers.</summary>
    /// <param name="r0">The buffer of the upper blocks.</param>
    /// <param name="p0">The position of the top-left block.</param>
    /// <param name="r1">The buffer of the lower blocks.</param>
    /// <param name="p1">The position of the bottom-left block.</param>
    /// <param name="offset">The distance correction of the right blocks: zero for full-resolution and 4:2:2 macroblocks, 32 for 4:2:0.</param>
    private static void Pre4x4Split(int[] r0, int p0, int[] r1, int p1, int offset) =>
        JpegXrForwardLifting.Pre4x4Stage1(
            r0.AsSpan(p0 + Number12),
            r1.AsSpan(p1 + Number4),
            r0.AsSpan(p0 + Number72 - offset),
            r1.AsSpan(p1 + Number64 - offset));

    /// <summary>Applies the first-level 4x4 pre filter across the corner of four blocks in one buffer.</summary>
    /// <param name="r">The buffer.</param>
    /// <param name="p">The position of the top-left block.</param>
    /// <param name="offset">The distance correction of the right blocks.</param>
    private static void Pre4x4(int[] r, int p, int offset) => Pre4x4Split(r, p, r, p + BlockLength, offset);

    /// <summary>Applies the first stage of the 4x4 core transform to one block.</summary>
    /// <param name="r">The buffer.</param>
    /// <param name="p">The position of the block.</param>
    private static void Dct4x4(int[] r, int p) => JpegXrForwardLifting.Dct4x4Stage1(r.AsSpan(p, BlockLength));

    /// <summary>Applies the pre filter along the top image edge between two horizontally adjacent blocks.</summary>
    /// <param name="r">The current row.</param>
    /// <param name="q">The position of the left block.</param>
    /// <param name="distance">The distance to the right block.</param>
    private static void TopEdge(int[] r, int q, int distance)
    {
        Pre4(ref r[q + Number5], ref r[q + Number4], ref r[q + distance], ref r[q + distance + 1]);
        Pre4(ref r[q + Number7], ref r[q + Number6], ref r[q + distance + Number2], ref r[q + distance + Number3]);
    }

    /// <summary>Applies the pre filter along the bottom image edge between two horizontally adjacent blocks.</summary>
    /// <param name="r">The previous row.</param>
    /// <param name="q">The position of the left block.</param>
    /// <param name="distance">The distance to the right block, plus twelve.</param>
    private static void BottomEdge(int[] r, int q, int distance)
    {
        Pre4(ref r[q + Number15], ref r[q + Number14], ref r[q + distance + Number14], ref r[q + distance + Number15]);
        Pre4(ref r[q + Number13], ref r[q + Number12], ref r[q + distance + Number12], ref r[q + distance + Number13]);
    }

    /// <summary>Applies the pre filter along the left image edge between two vertically adjacent blocks of the current row.</summary>
    /// <param name="r">The current row.</param>
    /// <param name="q">The position of the upper block.</param>
    private static void LeftEdge(int[] r, int q)
    {
        Pre4(ref r[q + Number10], ref r[q + Number8], ref r[q + Number16], ref r[q + Number18]);
        Pre4(ref r[q + Number11], ref r[q + Number9], ref r[q + Number17], ref r[q + Number19]);
    }

    /// <summary>Applies the pre filter along the right image edge between two vertically adjacent blocks of the current row.</summary>
    /// <param name="r">The current row.</param>
    /// <param name="q">The position of the upper block.</param>
    private static void RightEdge(int[] r, int q)
    {
        Pre4(ref r[q + Number15], ref r[q + Number13], ref r[q + Number21], ref r[q + Number23]);
        Pre4(ref r[q + Number14], ref r[q + Number12], ref r[q + Number20], ref r[q + Number22]);
    }

    /// <summary>Applies the pre filter along the left image edge across the macroblock rows.</summary>
    /// <param name="r0">The previous row.</param>
    /// <param name="r1">The current row.</param>
    /// <param name="p">The position of the current column.</param>
    /// <param name="upper">The position of the upper block's bottom-left sample pair in the previous row's macroblock.</param>
    private static void LeftCorner(int[] r0, int[] r1, int p, int upper)
    {
        Pre4(ref r0[p + upper], ref r0[p + upper - Number2], ref r1[p], ref r1[p + Number2]);
        Pre4(ref r0[p + upper + 1], ref r0[p + upper - 1], ref r1[p + 1], ref r1[p + Number3]);
    }

    /// <summary>Applies the pre filter along the right image edge across the macroblock rows.</summary>
    /// <param name="r0">The previous row.</param>
    /// <param name="r1">The current row.</param>
    /// <param name="p">The position of the current column.</param>
    /// <param name="last">The distance back from the column to the lower block's first right sample.</param>
    private static void RightCorner(int[] r0, int[] r1, int p, int last)
    {
        Pre4(ref r0[p - 1], ref r0[p - Number3], ref r1[p - last], ref r1[p - last + Number2]);
        Pre4(ref r0[p - Number2], ref r0[p - Number4], ref r1[p - last - 1], ref r1[p - last + 1]);
    }

    /// <summary>Applies the first transform stage to the blocks of a run of block columns.</summary>
    /// <param name="r">The row buffer.</param>
    /// <param name="p">The position of the current column.</param>
    /// <param name="range">The first and the end column offset.</param>
    /// <param name="step">The distance between two block columns.</param>
    /// <param name="blocks">The number of vertically adjacent blocks of a block column.</param>
    private static void DctBlocks(int[] r, int p, (int Start, int End) range, int step, int blocks)
    {
        for (var j = range.Start; j < range.End; j += step)
        {
            for (var b = 0; b < blocks; b++)
            {
                Dct4x4(r, p + j + (b * BlockLength));
            }
        }
    }

    /// <summary>Applies the inner pre filter of every block of the current macroblock in the current row.</summary>
    /// <param name="r1">The current row.</param>
    /// <param name="p">The position of the current column.</param>
    /// <param name="g">The block geometry of the channel.</param>
    private static void PreBlocks(int[] r1, int p, in JpegXrTransformGeometry g)
    {
        for (var j = 0; j < g.Width; j += g.Step)
        {
            for (var b = 0; b < g.Blocks; b++)
            {
                Pre4x4(r1, p + j + (b * BlockLength), g.Offset);
            }
        }
    }

    /// <summary>Transforms the current position of every channel.</summary>
    private void Transform()
    {
        var settings = _settings;
        _left = _column == 0;
        _right = _column == settings.MacroblockWidth;
        _top = _row == 0;
        _bottom = _row == settings.MacroblockHeight;
        var full = settings.Subsampled ? 1 : settings.Channels;
        for (var ch = 0; ch < full; ch++)
        {
            TransformFull(ch);
        }

        if (settings.ColorFormat == JpegXrColorFormat.Yuv420)
        {
            TransformChroma420(0);
            TransformChroma420(1);
        }
        else if (settings.ColorFormat == JpegXrColorFormat.Yuv422)
        {
            TransformChroma422(0);
            TransformChroma422(1);
        }
    }

    /// <summary>Transforms the current position of one full-resolution channel.</summary>
    /// <param name="ch">The channel.</param>
    private void TransformFull(int ch)
    {
        var r0 = Row0[ch];
        var r1 = Row1[ch];
        var p = Guard + (_column * FullLength);
        TransformBlocks(r0, r1, p, JpegXrTransformGeometry.Full);
        if (_settings.Overlap == JpegXrOverlap.Two)
        {
            OverlapSecondLevel(r0, r1, p);
        }

        if (!_top && !_left)
        {
            var macroblock = r0.AsSpan(p - FullLength, FullLength);
            if (_settings.Scaled && ch != 0)
            {
                JpegXrForwardLifting.NormalizeChroma(macroblock);
            }

            JpegXrForwardLifting.Dct4x4SecondStage(macroblock);
        }
    }

    /// <summary>Applies the first-level overlap filter and the first transform stage to the blocks the current position completes.</summary>
    /// <param name="r0">The previous row.</param>
    /// <param name="r1">The current row.</param>
    /// <param name="p">The position of the current column.</param>
    /// <param name="g">The block geometry of the channel.</param>
    private void TransformBlocks(int[] r0, int[] r1, int p, in JpegXrTransformGeometry g)
    {
        if (_settings.Overlap != JpegXrOverlap.None)
        {
            OverlapFirstLevel(r0, r1, p, g);
        }

        if (!_top)
        {
            DctBlocks(r0, p, (_left ? g.Lower : -BlockLength, _right ? g.Lower : g.Lower + g.Width), g.Step, 1);
        }

        if (!_bottom)
        {
            DctBlocks(r1, p, (_left ? 0 : -g.Step, _right ? 0 : g.Width), g.Step, g.Blocks);
        }
    }

    /// <summary>Applies the first-level overlap filter of a channel.</summary>
    /// <param name="r0">The previous row.</param>
    /// <param name="r1">The current row.</param>
    /// <param name="p">The position of the current column.</param>
    /// <param name="g">The block geometry of the channel.</param>
    private void OverlapFirstLevel(int[] r0, int[] r1, int p, in JpegXrTransformGeometry g)
    {
        OverlapCorners(r0, r1, p, g.Last, g.BottomLeft);
        if (!_right && !_bottom)
        {
            OverlapInterior(r0, r1, p, g);
        }

        if (_bottom)
        {
            var start = _left ? g.Lower : -BlockLength;
            var end = _right ? -BlockLength : g.Lower + g.Width;
            for (var j = start; j < end; j += g.Step)
            {
                BottomEdge(r0, p + j, g.BottomDistance);
            }
        }

        if (_right && !_bottom)
        {
            OverlapRightEdge(r0, r1, p, g);
        }
    }

    /// <summary>Applies the first-level overlap filter inside the image and along its top and left edges.</summary>
    /// <param name="r0">The previous row.</param>
    /// <param name="r1">The current row.</param>
    /// <param name="p">The position of the current column.</param>
    /// <param name="g">The block geometry of the channel.</param>
    private void OverlapInterior(int[] r0, int[] r1, int p, in JpegXrTransformGeometry g)
    {
        for (var j = _left ? 0 : -g.Step; j < g.Width; j += g.Step)
        {
            if (_top)
            {
                TopEdge(r1, p + j, g.Step);
            }
            else
            {
                Pre4x4Split(r0, p + g.Lower + j, r1, p + j, g.Offset);
            }
        }

        if (_left)
        {
            OverlapLeftEdge(r0, r1, p, g);
        }
        else
        {
            for (var j = -g.Step; j < -BlockLength; j += BlockLength)
            {
                Pre4x4(r1, p + j, g.Offset);
            }
        }

        PreBlocks(r1, p, g);
    }

    /// <summary>Applies the first-level overlap filter along the left image edge.</summary>
    /// <param name="r0">The previous row.</param>
    /// <param name="r1">The current row.</param>
    /// <param name="p">The position of the current column.</param>
    /// <param name="g">The block geometry of the channel.</param>
    private void OverlapLeftEdge(int[] r0, int[] r1, int p, in JpegXrTransformGeometry g)
    {
        if (!_top)
        {
            LeftCorner(r0, r1, p, g.BottomLeft);
        }

        for (var b = 0; b < g.Blocks; b++)
        {
            LeftEdge(r1, p + (b * BlockLength));
        }
    }

    /// <summary>Applies the first-level overlap filter along the right image edge.</summary>
    /// <param name="r0">The previous row.</param>
    /// <param name="r1">The current row.</param>
    /// <param name="p">The position of the current column.</param>
    /// <param name="g">The block geometry of the channel.</param>
    private void OverlapRightEdge(int[] r0, int[] r1, int p, in JpegXrTransformGeometry g)
    {
        if (!_top)
        {
            RightCorner(r0, r1, p, g.Last);
        }

        for (var j = -g.Step; j < -BlockLength; j += BlockLength)
        {
            RightEdge(r1, p + j);
        }
    }

    /// <summary>Applies the corner pre filters of the image corners.</summary>
    /// <param name="r0">The previous row.</param>
    /// <param name="r1">The current row.</param>
    /// <param name="p">The position of the current column.</param>
    /// <param name="last">The distance back from the column to the last sample of the previous macroblock's top-right block.</param>
    /// <param name="bottomLeft">The position of the bottom-left corner sample in the previous row's macroblock.</param>
    private void OverlapCorners(int[] r0, int[] r1, int p, int last, int bottomLeft)
    {
        if (_top && _left)
        {
            Pre4(ref r1[p], ref r1[p + 1], ref r1[p + Number2], ref r1[p + Number3]);
        }

        if (_top && _right)
        {
            Pre4(ref r1[p - last], ref r1[p - last - 1], ref r1[p - last + Number2], ref r1[p - last + 1]);
        }

        if (_bottom && _left)
        {
            Pre4(ref r0[p + bottomLeft], ref r0[p + bottomLeft + 1], ref r0[p + bottomLeft - Number2], ref r0[p + bottomLeft - 1]);
        }

        if (_bottom && _right)
        {
            Pre4(ref r0[p - 1], ref r0[p - Number2], ref r0[p - Number3], ref r0[p - Number4]);
        }
    }

    /// <summary>Applies the second-level overlap filter of a full-resolution channel.</summary>
    /// <param name="r0">The previous row.</param>
    /// <param name="r1">The current row.</param>
    /// <param name="p">The position of the current column.</param>
    private void OverlapSecondLevel(int[] r0, int[] r1, int p)
    {
        SecondLevelCorners(r0, r1, p);
        var edge = _top || _bottom;
        if (_left || _right)
        {
            if (!edge)
            {
                var j = _left ? 0 : -Number128;
                Pre4(ref r0[p + j + Number32], ref r0[p + j + Number48], ref r1[p + j], ref r1[p + j + Number16]);
                Pre4(ref r0[p + j + Number96], ref r0[p + j + Number112], ref r1[p + j + Number64], ref r1[p + j + Number80]);
            }

            return;
        }

        if (!edge)
        {
            JpegXrForwardLifting.Pre4x4Stage2(r0, r1, p, p);
            return;
        }

        if (_top)
        {
            Pre4(ref r1[p - Number128], ref r1[p - Number64], ref r1[p], ref r1[p + Number64]);
            Pre4(ref r1[p - Number112], ref r1[p - Number48], ref r1[p + Number16], ref r1[p + Number80]);
        }

        if (_bottom)
        {
            var q = p + Number32;
            Pre4(ref r0[q - Number128], ref r0[q - Number64], ref r0[q], ref r0[q + Number64]);
            Pre4(ref r0[q - Number112], ref r0[q - Number48], ref r0[q + Number16], ref r0[q + Number80]);
        }
    }

    /// <summary>Applies the second-level corner pre filters of the image corners of a full-resolution channel.</summary>
    /// <param name="r0">The previous row.</param>
    /// <param name="r1">The current row.</param>
    /// <param name="p">The position of the current column.</param>
    private void SecondLevelCorners(int[] r0, int[] r1, int p)
    {
        if (_top && _left)
        {
            Pre4(ref r1[p], ref r1[p + Number64], ref r1[p + Number16], ref r1[p + Number80]);
        }

        if (_top && _right)
        {
            Pre4(ref r1[p - Number128], ref r1[p - Number64], ref r1[p - Number112], ref r1[p - Number48]);
        }

        if (_bottom && _left)
        {
            Pre4(ref r0[p + Number32], ref r0[p + Number96], ref r0[p + Number48], ref r0[p + Number112]);
        }

        if (_bottom && _right)
        {
            Pre4(ref r0[p - Number96], ref r0[p - Number32], ref r0[p - Number80], ref r0[p - Number16]);
        }
    }
}
