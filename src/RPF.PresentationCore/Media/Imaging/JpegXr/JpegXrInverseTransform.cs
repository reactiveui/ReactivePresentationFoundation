// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/decode/strInvTransform.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Runs the JPEG XR inverse transform and overlap filter of one image plane, one macroblock at a time.</summary>
/// <remarks>The transform lags the entropy decoder by one macroblock row and column, as in the reference decoder.</remarks>
internal sealed partial class JpegXrInverseTransform
{
    /// <summary>The number of samples before each macroblock row buffer.</summary>
    internal const int Guard = JpegXrBlockTransform.MacroblockLength;

    /// <summary>The highpass quantizer used when the highpass band is absent.</summary>
    private const int AbsentQuantizer = 255;

    /// <summary>The offset of 4x4 block 1 from the start of a macroblock in the sample buffer.</summary>
    private const int Block1 = 1 * JpegXrCodingContext.BlockLength;

    /// <summary>The offset of 4x4 block 2 from the start of a macroblock in the sample buffer.</summary>
    private const int Block2 = 2 * JpegXrCodingContext.BlockLength;

    /// <summary>The offset of 4x4 block 3 from the start of a macroblock in the sample buffer.</summary>
    private const int Block3 = 3 * JpegXrCodingContext.BlockLength;

    /// <summary>The offset of 4x4 block 4 from the start of a macroblock in the sample buffer.</summary>
    private const int Block4 = 4 * JpegXrCodingContext.BlockLength;

    /// <summary>The offset of 4x4 block 5 from the start of a macroblock in the sample buffer.</summary>
    private const int Block5 = 5 * JpegXrCodingContext.BlockLength;

    /// <summary>The offset of 4x4 block 6 from the start of a macroblock in the sample buffer.</summary>
    private const int Block6 = 6 * JpegXrCodingContext.BlockLength;

    /// <summary>The offset of 4x4 block 7 from the start of a macroblock in the sample buffer.</summary>
    private const int Block7 = 7 * JpegXrCodingContext.BlockLength;

    /// <summary>The offset of 4x4 block 8 from the start of a macroblock in the sample buffer.</summary>
    private const int Block8 = 8 * JpegXrCodingContext.BlockLength;

    /// <summary>The offset of 4x4 block 10 from the start of a macroblock in the sample buffer.</summary>
    private const int Block10 = 10 * JpegXrCodingContext.BlockLength;

    /// <summary>The offset of 4x4 block 11 from the start of a macroblock in the sample buffer.</summary>
    private const int Block11 = 11 * JpegXrCodingContext.BlockLength;

    /// <summary>The offset of 4x4 block 12 from the start of a macroblock in the sample buffer.</summary>
    private const int Block12 = 12 * JpegXrCodingContext.BlockLength;

    /// <summary>The offset of 4x4 block 13 from the start of a macroblock in the sample buffer.</summary>
    private const int Block13 = 13 * JpegXrCodingContext.BlockLength;

    /// <summary>The offset of 4x4 block 14 from the start of a macroblock in the sample buffer.</summary>
    private const int Block14 = 14 * JpegXrCodingContext.BlockLength;

    /// <summary>The offset of 4x4 block 15 from the start of a macroblock in the sample buffer.</summary>
    private const int Block15 = 15 * JpegXrCodingContext.BlockLength;

    /// <summary>The offset of 4x4 block 17 from the start of a macroblock in the sample buffer.</summary>
    private const int Block17 = 17 * JpegXrCodingContext.BlockLength;

    /// <summary>The offset of 4x4 block 19 from the start of a macroblock in the sample buffer.</summary>
    private const int Block19 = 19 * JpegXrCodingContext.BlockLength;

    /// <summary>The storage index 2 of a sample inside a 4x4 block.</summary>
    private const int Sample2 = 2;

    /// <summary>The storage index 4 of a sample inside a 4x4 block.</summary>
    private const int Sample4 = 4;

    /// <summary>The storage index 8 of a sample inside a 4x4 block.</summary>
    private const int Sample8 = 8;

    /// <summary>The storage index 10 of a sample inside a 4x4 block.</summary>
    private const int Sample10 = 10;

    /// <summary>The storage index 12 of a sample inside a 4x4 block.</summary>
    private const int Sample12 = 12;

    /// <summary>The storage index 14 of a sample inside a 4x4 block.</summary>
    private const int Sample14 = 14;

    /// <summary>
    /// The corner DC indices of the 4:2:0 chroma overlap predictions: top-left, top-right, bottom-left and bottom-right of the previous macroblock,
    /// then bottom-left of the current one.
    /// </summary>
    private static readonly int[] Corners420 = [Block12, Block14, Block13, Block15, Block17];

    /// <summary>The corner DC indices of the 4:2:2 chroma overlap predictions, in the order of <see cref="Corners420"/>.</summary>
    private static readonly int[] Corners422 = [Block8, Block12, Block11, Block15, Block19];

    /// <summary>The plane whose buffers are transformed.</summary>
    private readonly JpegXrPlane _plane;

    /// <summary>The DC predictions saved before the chroma overlap filter of hard tiles.</summary>
    private readonly int[] _predictionBefore = new int[4];

    /// <summary>The DC predictions saved after the chroma overlap filter of hard tiles.</summary>
    private readonly int[] _predictionAfter = new int[4];

    /// <summary>The row of the previous macroblock transformed.</summary>
    private int _lastRow;

    /// <summary>The index of the current tile column for hard tile boundaries.</summary>
    private int _tileColumn;

    /// <summary>The index of the current tile row for hard tile boundaries.</summary>
    private int _tileRow;

    /// <summary>Whether the current column starts a tile.</summary>
    private bool _verticalBoundary;

    /// <summary>Whether the current row starts a tile.</summary>
    private bool _horizontalBoundary;

    /// <summary>Whether the next column starts a tile.</summary>
    private bool _oneLeftOfBoundary;

    /// <summary>Whether the previous column started a tile.</summary>
    private bool _oneRightOfBoundary;

    /// <summary>Whether the macroblock is in the first column.</summary>
    private bool _left;

    /// <summary>Whether the macroblock is the column after the last one.</summary>
    private bool _right;

    /// <summary>Whether the macroblock is in the first row.</summary>
    private bool _top;

    /// <summary>Whether the macroblock is the row after the last one.</summary>
    private bool _bottom;

    /// <summary>Initializes a new instance of the <see cref="JpegXrInverseTransform"/> class.</summary>
    /// <param name="plane">The plane whose buffers are transformed.</param>
    internal JpegXrInverseTransform(JpegXrPlane plane) => _plane = plane;

    /// <summary>Transforms the macroblock the plane is positioned on.</summary>
    internal void TransformMacroblock()
    {
        var plane = _plane;
        _left = plane.Column == 0;
        _right = plane.Column == plane.MacroblockWidth;
        _top = plane.Row == 0;
        _bottom = plane.Row == plane.MacroblockHeight;
        if (plane.SubVersion == 0)
        {
            TransformSoft();
        }
        else
        {
            UpdateTileBoundaries();
            TransformHard();
        }
    }

    /// <summary>Applies the 2x2 DC overlap filter along the first or last macroblock column.</summary>
    /// <param name="a">The previous row, starting one macroblock before the current one.</param>
    /// <param name="b">The current row, starting one macroblock before the current one.</param>
    /// <param name="left">Whether the column is the first one.</param>
    /// <param name="alternate">Whether to use the altered filter.</param>
    private static void OverlapTwoColumn(Span<int> a, Span<int> b, bool left, bool alternate)
    {
        if (left)
        {
            JpegXrLifting.Post4(ref a[288], ref a[304], ref b[256], ref b[272], alternate);
            JpegXrLifting.Post4(ref a[352], ref a[368], ref b[320], ref b[336], alternate);
        }
        else
        {
            JpegXrLifting.Post4(ref a[160], ref a[176], ref b[128], ref b[144], alternate);
            JpegXrLifting.Post4(ref a[224], ref a[240], ref b[192], ref b[208], alternate);
        }
    }

    /// <summary>Applies the 2x2 DC overlap filter along the first or last macroblock row.</summary>
    /// <param name="q">The row, starting one macroblock before the filtered position.</param>
    /// <param name="alternate">Whether to use the altered filter.</param>
    private static void OverlapTwoRow(Span<int> q, bool alternate)
    {
        JpegXrLifting.Post4(ref q[128], ref q[192], ref q[256], ref q[320], alternate);
        JpegXrLifting.Post4(ref q[144], ref q[208], ref q[272], ref q[336], alternate);
    }

    /// <summary>Applies the 4x4 edge overlap filter down a luma column edge.</summary>
    /// <param name="r0">The previous macroblock row.</param>
    /// <param name="r1">The current macroblock row.</param>
    /// <param name="p">The position of the edge, ten samples into the edge block or fourteen before it.</param>
    /// <param name="upper">Whether to filter the previous row's lower blocks.</param>
    /// <param name="lower">Whether to filter the current row's upper blocks.</param>
    /// <param name="across">Whether to filter across the two rows.</param>
    /// <param name="alternate">Whether to use the altered filter.</param>
    private static void LumaVerticalEdges(int[] r0, int[] r1, int p, bool upper, bool lower, bool across, bool alternate)
    {
        if (upper)
        {
            VerticalEdge(r0.AsSpan(p + Sample14), alternate);
            VerticalEdge(r0.AsSpan(p + (Block1 + Sample14)), alternate);
        }

        if (lower)
        {
            VerticalEdge(r1.AsSpan(p - Sample2), alternate);
        }

        if (across)
        {
            CrossEdge(r0.AsSpan(p + (Block2 + Sample14)), r1.AsSpan(p - Sample10), alternate);
        }
    }

    /// <summary>Applies the edge overlap filter to two pairs of samples that straddle a block edge vertically.</summary>
    /// <param name="s">The samples, starting two before the edge position.</param>
    /// <param name="alternate">Whether to use the altered filter.</param>
    private static void VerticalEdge(Span<int> s, bool alternate)
    {
        JpegXrLifting.Post4(ref s[2], ref s[0], ref s[8], ref s[10], alternate);
        JpegXrLifting.Post4(ref s[3], ref s[1], ref s[9], ref s[11], alternate);
    }

    /// <summary>Applies the edge overlap filter to samples that straddle two macroblock rows.</summary>
    /// <param name="u">The upper samples, starting two before the edge position.</param>
    /// <param name="v">The lower samples.</param>
    /// <param name="alternate">Whether to use the altered filter.</param>
    private static void CrossEdge(Span<int> u, Span<int> v, bool alternate)
    {
        JpegXrLifting.Post4(ref u[2], ref u[0], ref v[0], ref v[2], alternate);
        JpegXrLifting.Post4(ref u[3], ref u[1], ref v[1], ref v[3], alternate);
    }

    /// <summary>Applies the edge overlap filter along the top of the image.</summary>
    /// <param name="s">The samples, starting at the left block.</param>
    /// <param name="alternate">Whether to use the altered filter.</param>
    private static void LumaTopEdge(Span<int> s, bool alternate)
    {
        JpegXrLifting.Post4(ref s[5], ref s[4], ref s[64], ref s[65], alternate);
        JpegXrLifting.Post4(ref s[7], ref s[6], ref s[66], ref s[67], alternate);
    }

    /// <summary>Applies the edge overlap filter along the bottom of the image.</summary>
    /// <param name="s">The samples, starting at the left block.</param>
    /// <param name="alternate">Whether to use the altered filter.</param>
    private static void LumaBottomEdge(Span<int> s, bool alternate)
    {
        JpegXrLifting.Post4(ref s[15], ref s[14], ref s[74], ref s[75], alternate);
        JpegXrLifting.Post4(ref s[13], ref s[12], ref s[72], ref s[73], alternate);
    }

    /// <summary>Gets the highpass quantizer of a channel for the DC compensation.</summary>
    /// <param name="channel">The quantizer channel.</param>
    /// <returns>The quantizer.</returns>
    private int HighpassQuantizer(int channel) =>
        _plane.HighpassAbsent ? AbsentQuantizer : _plane.CurrentHighpassQuantizer(channel);

    /// <summary>Transforms the macroblock with the original operators.</summary>
    private void TransformSoft()
    {
        var plane = _plane;
        var format = plane.ColorFormat;
        var chromaSubsampled = format is JpegXrColorFormat.Yuv420 or JpegXrColorFormat.Yuv422;
        var channels = chromaSubsampled ? 1 : plane.ChannelCount;
        for (var i = 0; i < channels; i++)
        {
            SoftLuma(i);
        }

        if (format == JpegXrColorFormat.Yuv420)
        {
            SoftChroma420(0);
            SoftChroma420(1);
        }
        else if (format == JpegXrColorFormat.Yuv422)
        {
            SoftChroma422(0);
            SoftChroma422(1);
        }
    }

    /// <summary>Transforms the macroblock with the altered operators.</summary>
    private void TransformHard()
    {
        var plane = _plane;
        var format = plane.ColorFormat;
        var chromaSubsampled = format is JpegXrColorFormat.Yuv420 or JpegXrColorFormat.Yuv422;
        var channels = chromaSubsampled ? 1 : plane.ChannelCount;
        for (var i = 0; i < channels; i++)
        {
            HardLuma(i);
        }

        if (format == JpegXrColorFormat.Yuv420)
        {
            HardChroma420(0);
            HardChroma420(1);
        }
        else if (format == JpegXrColorFormat.Yuv422)
        {
            HardChroma422(0);
            HardChroma422(1);
        }
    }

    /// <summary>Applies the inverse second stage to the current macroblock of a channel when it is inside the image.</summary>
    /// <param name="row1">The current macroblock row of the channel.</param>
    /// <param name="p">The position of the current macroblock.</param>
    /// <param name="channel">The channel.</param>
    private void Stage2(int[] row1, int p, int channel)
    {
        if (_bottom || _right)
        {
            return;
        }

        var block = row1.AsSpan(p);
        JpegXrBlockTransform.InverseStage2(block);
        if (_plane.ScaledArithmetic && channel != 0)
        {
            JpegXrBlockTransform.NormalizeChroma(block);
        }
    }

    /// <summary>Transforms one full-resolution channel with the original operators.</summary>
    /// <param name="channel">The channel.</param>
    private void SoftLuma(int channel)
    {
        var plane = _plane;
        var r0 = plane.Row0[channel];
        var r1 = plane.Row1[channel];
        var p = Guard + (plane.Column * JpegXrBlockTransform.MacroblockLength);
        Stage2(r1, p, channel);
        if (plane.Overlap == JpegXrOverlap.Two)
        {
            SoftLumaOverlapTwo(r0.AsSpan(p - Guard), r1.AsSpan(p - Guard));
        }

        LumaStage1(r0, r1, p);
        if (plane.Overlap == JpegXrOverlap.None)
        {
            return;
        }

        if (_left || _right)
        {
            LumaVerticalEdges(r0, r1, p + (_left ? Sample10 : -(Block3 + Sample2)), !_top, !_bottom, !(_top || _bottom), alternate: false);
        }

        var hpqp = HighpassQuantizer(channel);
        var start = _left ? 0 : -Block12;
        var end = _right ? -Block4 : Block4;
        for (var j = start; j < end; j += Block4)
        {
            SoftLumaOverlapOne(r0.AsSpan(p + j), r1.AsSpan(p + j), hpqp);
        }
    }

    /// <summary>Applies the 2x2 DC overlap filter of a full-resolution channel.</summary>
    /// <param name="a">The previous row, starting one guard before the macroblock.</param>
    /// <param name="b">The current row, starting one guard before the macroblock.</param>
    private void SoftLumaOverlapTwo(Span<int> a, Span<int> b)
    {
        var edgeRow = _top || _bottom;
        if (_left || _right)
        {
            if (!edgeRow)
            {
                OverlapTwoColumn(a, b, _left, alternate: false);
            }
        }
        else if (edgeRow)
        {
            OverlapTwoRow(_top ? b : a[Block2..], alternate: false);
        }
        else
        {
            JpegXrBlockTransform.Post4x4Stage2(a, b, alternate: false);
        }
    }

    /// <summary>Applies the 4x4 overlap filter to one column of four blocks of a full-resolution channel.</summary>
    /// <param name="a">The previous row, starting at the block column.</param>
    /// <param name="b">The current row, starting at the block column.</param>
    /// <param name="hpqp">The highpass quantizer.</param>
    private void SoftLumaOverlapOne(Span<int> a, Span<int> b, int hpqp)
    {
        var absent = _plane.HighpassAbsent;
        if (_top)
        {
            LumaTopEdge(b, alternate: false);
            JpegXrBlockTransform.Post4x4(b, 0, hpqp, absent);
            return;
        }

        JpegXrBlockTransform.Post4x4(a[Block1..], 0, hpqp, absent);
        JpegXrBlockTransform.Post4x4(a[Block2..], 0, hpqp, absent);
        if (_bottom)
        {
            LumaBottomEdge(a[Block3..], alternate: false);
            return;
        }

        JpegXrBlockTransform.Post4x4(a[Block3..], b, 0, hpqp, absent);
        JpegXrBlockTransform.Post4x4(b, 0, hpqp, absent);
    }

    /// <summary>Applies the first inverse stage to the luma blocks that are complete.</summary>
    /// <param name="r0">The previous macroblock row.</param>
    /// <param name="r1">The current macroblock row.</param>
    /// <param name="p">The position of the current macroblock.</param>
    private void LumaStage1(int[] r0, int[] r1, int p)
    {
        var start0 = _left ? Block2 : -Block6;
        var end0 = _right ? Block2 : Block10;
        var start1 = _left ? 0 : -Block8;
        var end1 = _right ? 0 : Block8;
        if (!_top)
        {
            for (var j = start0; j < end0; j += Block4)
            {
                JpegXrBlockTransform.InverseStage1(r0.AsSpan(p + j));
                JpegXrBlockTransform.InverseStage1(r0.AsSpan(p + j + Block1));
            }
        }

        if (!_bottom)
        {
            for (var j = start1; j < end1; j += Block4)
            {
                JpegXrBlockTransform.InverseStage1(r1.AsSpan(p + j));
                JpegXrBlockTransform.InverseStage1(r1.AsSpan(p + j + Block1));
            }
        }
    }
}
