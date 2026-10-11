// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/decode/strInvTransform.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Holds the subsampled chroma part of the original-operator inverse transform.</summary>
internal sealed partial class JpegXrInverseTransform
{
    /// <summary>The number of samples of one 4:2:0 chroma channel in a macroblock.</summary>
    internal const int Chroma420Length = 64;

    /// <summary>The number of samples of one 4:2:2 chroma channel in a macroblock.</summary>
    internal const int Chroma422Length = 128;

    /// <summary>The stride adjustment of the 4:2:0 overlap window.</summary>
    private const int Chroma420Offset = 32;

    /// <summary>Applies the 4:2:0 edge overlap filter along the right edge of the image.</summary>
    /// <param name="a">The previous row, starting one guard before the macroblock.</param>
    /// <param name="b">The current row, starting one guard before the macroblock.</param>
    /// <param name="across">Whether to filter across the two rows.</param>
    /// <param name="alternate">Whether to use the altered filter.</param>
    private static void Chroma420RightEdge(Span<int> a, Span<int> b, bool across, bool alternate)
    {
        if (across)
        {
            JpegXrLifting.Post4(ref a[254], ref a[252], ref b[228], ref b[230], alternate);
            JpegXrLifting.Post4(ref a[255], ref a[253], ref b[229], ref b[231], alternate);
        }

        JpegXrLifting.Post4(ref a[238], ref a[236], ref a[244], ref a[246], alternate);
        JpegXrLifting.Post4(ref a[239], ref a[237], ref a[245], ref a[247], alternate);
    }

    /// <summary>Applies the 4:2:0 edge overlap filter along the bottom of the image.</summary>
    /// <param name="s">The samples, starting at the left block.</param>
    /// <param name="alternate">Whether to use the altered filter.</param>
    private static void Chroma420BottomEdge(Span<int> s, bool alternate)
    {
        JpegXrLifting.Post4(ref s[15], ref s[14], ref s[42], ref s[43], alternate);
        JpegXrLifting.Post4(ref s[13], ref s[12], ref s[40], ref s[41], alternate);
    }

    /// <summary>Applies the 4:2:0 edge overlap filter along the top of the image.</summary>
    /// <param name="s">The samples, starting four into the left block.</param>
    /// <param name="alternate">Whether to use the altered filter.</param>
    private static void Chroma420TopEdge(Span<int> s, bool alternate)
    {
        JpegXrLifting.Post4(ref s[1], ref s[0], ref s[28], ref s[29], alternate);
        JpegXrLifting.Post4(ref s[3], ref s[2], ref s[30], ref s[31], alternate);
    }

    /// <summary>Applies the 4:2:2 edge overlap filter along the top or bottom of the image.</summary>
    /// <param name="row">The samples, starting one guard before the sample left of the first filtered position.</param>
    /// <param name="start">The first block offset.</param>
    /// <param name="end">The block offset that ends the loop.</param>
    /// <param name="alternate">Whether to use the altered filter.</param>
    private static void Chroma422HorizontalEdges(Span<int> row, int start, int end, bool alternate)
    {
        for (var j = start; j < end; j += Block4)
        {
            var s = row[(Guard + j)..];
            JpegXrLifting.Post4(ref s[1], ref s[0], ref s[60], ref s[61], alternate);
            JpegXrLifting.Post4(ref s[3], ref s[2], ref s[62], ref s[63], alternate);
        }
    }

    /// <summary>Applies the 4:2:0 second inverse stage to the current macroblock when it is inside the image.</summary>
    /// <param name="b">The current row, starting one guard before the macroblock.</param>
    private void Stage2Chroma420(Span<int> b)
    {
        if (_bottom || _right)
        {
            return;
        }

        if (_plane.ScaledArithmetic)
        {
            JpegXrLifting.Dct2x2DownScaled(ref b[256], ref b[288], ref b[272], ref b[304]);
        }
        else
        {
            JpegXrLifting.Dct2x2Down(ref b[256], ref b[288], ref b[272], ref b[304]);
        }
    }

    /// <summary>Applies the 4:2:2 second inverse stage to the current macroblock when it is inside the image.</summary>
    /// <param name="b">The current row, starting one guard before the macroblock.</param>
    private void Stage2Chroma422(Span<int> b)
    {
        if (_bottom || _right)
        {
            return;
        }

        b[256] -= (b[288] + 1) >> 1;
        b[288] += b[256];
        if (_plane.ScaledArithmetic)
        {
            JpegXrLifting.Dct2x2DownScaled(ref b[256], ref b[320], ref b[272], ref b[336]);
            JpegXrLifting.Dct2x2DownScaled(ref b[288], ref b[352], ref b[304], ref b[368]);
        }
        else
        {
            JpegXrLifting.Dct2x2Down(ref b[256], ref b[320], ref b[272], ref b[336]);
            JpegXrLifting.Dct2x2Down(ref b[288], ref b[352], ref b[304], ref b[368]);
        }
    }

    /// <summary>Transforms one 4:2:0 chroma channel with the original operators.</summary>
    /// <param name="index">The chroma channel, zero for U and one for V.</param>
    private void SoftChroma420(int index)
    {
        var plane = _plane;
        var r0 = plane.Row0[index + 1];
        var r1 = plane.Row1[index + 1];
        var p = Guard + (plane.Column * Chroma420Length);
        var a = r0.AsSpan(p - Guard);
        var b = r1.AsSpan(p - Guard);
        Stage2Chroma420(b);
        if (plane.Overlap == JpegXrOverlap.Two)
        {
            SoftChroma420OverlapTwo(a, b);
        }

        Chroma420Stage1(r0, r1, p, _left ? Block1 : -Block1, _right ? Block1 : Block3, _left ? 0 : -Block2, _right ? 0 : Block2);
        if (plane.Overlap != JpegXrOverlap.None)
        {
            SoftChroma420OverlapOne(r0, r1, p, HighpassQuantizer(index));
        }
    }

    /// <summary>Applies the 2x2 DC overlap filter of a 4:2:0 chroma channel.</summary>
    /// <param name="a">The previous row, starting one guard before the macroblock.</param>
    /// <param name="b">The current row, starting one guard before the macroblock.</param>
    private void SoftChroma420OverlapTwo(Span<int> a, Span<int> b)
    {
        if ((_left || _right) && !(_top || _bottom))
        {
            if (_left)
            {
                JpegXrLifting.Post2(ref a[272], ref b[256]);
            }
            else
            {
                JpegXrLifting.Post2(ref a[240], ref b[224]);
            }
        }
        else if (!(_left || _right))
        {
            if (_top)
            {
                JpegXrLifting.Post2(ref b[224], ref b[256]);
            }
            else if (_bottom)
            {
                JpegXrLifting.Post2(ref a[240], ref a[272]);
            }
            else
            {
                JpegXrLifting.Post2x2(ref a[240], ref a[272], ref b[224], ref b[256], alternate: false);
            }
        }
    }

    /// <summary>Applies the first inverse stage to the 4:2:0 chroma blocks that are complete.</summary>
    /// <param name="r0">The previous macroblock row.</param>
    /// <param name="r1">The current macroblock row.</param>
    /// <param name="p">The position of the current macroblock.</param>
    /// <param name="start0">The first block offset in the previous row.</param>
    /// <param name="end0">The block offset that ends the previous row's loop.</param>
    /// <param name="start1">The first block offset in the current row.</param>
    /// <param name="end1">The block offset that ends the current row's loop.</param>
    private void Chroma420Stage1(int[] r0, int[] r1, int p, int start0, int end0, int start1, int end1)
    {
        if (!_top)
        {
            for (var j = start0; j < end0; j += Block2)
            {
                JpegXrBlockTransform.InverseStage1(r0.AsSpan(p + j));
            }
        }

        if (!_bottom)
        {
            for (var j = start1; j < end1; j += Block2)
            {
                JpegXrBlockTransform.InverseStage1(r1.AsSpan(p + j));
            }
        }
    }

    /// <summary>Applies the 4x4 overlap filter of a 4:2:0 chroma channel.</summary>
    /// <param name="r0">The previous macroblock row.</param>
    /// <param name="r1">The current macroblock row.</param>
    /// <param name="p">The position of the current macroblock.</param>
    /// <param name="hpqp">The highpass quantizer for the DC compensation.</param>
    private void SoftChroma420OverlapOne(int[] r0, int[] r1, int p, int hpqp)
    {
        if (!_left && !_top)
        {
            SoftChroma420Interior(r0, r1, p, hpqp);
        }
        else if (_top)
        {
            var start = _left ? 0 : -Block4;
            var end = _right ? -Block2 : 0;
            for (var j = start; j < end; j += Block2)
            {
                Chroma420TopEdge(r1.AsSpan(p + j + Sample4), alternate: false);
            }
        }
        else
        {
            SoftChroma420LeftEdge(r0.AsSpan(p - Guard), r1.AsSpan(p - Guard));
        }
    }

    /// <summary>Applies the 4x4 overlap filter of a 4:2:0 chroma channel away from the left and top image edges.</summary>
    /// <param name="r0">The previous macroblock row.</param>
    /// <param name="r1">The current macroblock row.</param>
    /// <param name="p">The position of the current macroblock.</param>
    /// <param name="hpqp">The highpass quantizer.</param>
    private void SoftChroma420Interior(int[] r0, int[] r1, int p, int hpqp)
    {
        var absent = _plane.HighpassAbsent;
        var end = _right ? -Block1 : Block1;
        for (var j = -48; j < end; j += Block2)
        {
            if (_bottom)
            {
                Chroma420BottomEdge(r0.AsSpan(p + j), alternate: false);
            }
            else
            {
                JpegXrBlockTransform.Post4x4(r0.AsSpan(p + j), r1.AsSpan(p + j - Block1), Chroma420Offset, hpqp, absent);
            }
        }

        if (_right)
        {
            Chroma420RightEdge(r0.AsSpan(p - Guard), r1.AsSpan(p - Guard), !_bottom, alternate: false);
        }
        else
        {
            JpegXrBlockTransform.Post4x4(r0.AsSpan(p - Block2), Chroma420Offset, hpqp, absent);
        }

        JpegXrBlockTransform.Post4x4(r0.AsSpan(p - Block4), Chroma420Offset, hpqp, absent);
    }

    /// <summary>Applies the 4x4 overlap filter of a 4:2:0 chroma channel along the left image edge.</summary>
    /// <param name="a">The previous row, starting one guard before the macroblock.</param>
    /// <param name="b">The current row, starting one guard before the macroblock.</param>
    private void SoftChroma420LeftEdge(Span<int> a, Span<int> b)
    {
        if (!_bottom)
        {
            JpegXrLifting.Post4(ref a[282], ref a[280], ref b[256], ref b[258]);
            JpegXrLifting.Post4(ref a[283], ref a[281], ref b[257], ref b[259]);
        }

        JpegXrLifting.Post4(ref a[266], ref a[264], ref a[272], ref a[274]);
        JpegXrLifting.Post4(ref a[267], ref a[265], ref a[273], ref a[275]);
    }

    /// <summary>Transforms one 4:2:2 chroma channel with the original operators.</summary>
    /// <param name="index">The chroma channel, zero for U and one for V.</param>
    private void SoftChroma422(int index)
    {
        var plane = _plane;
        var r0 = plane.Row0[index + 1];
        var r1 = plane.Row1[index + 1];
        var p = Guard + (plane.Column * Chroma422Length);
        var a = r0.AsSpan(p - Guard);
        var b = r1.AsSpan(p - Guard);
        Stage2Chroma422(b);
        if (plane.Overlap == JpegXrOverlap.Two)
        {
            SoftChroma422OverlapTwo(a, b);
        }

        Chroma422Stage1(r0, r1, p, _left ? Block3 : -Block1, _right ? Block3 : Block7, _left ? 0 : -Block4, _right ? 0 : Block4);
        if (plane.Overlap != JpegXrOverlap.None)
        {
            SoftChroma422OverlapOne(r0, r1, p, HighpassQuantizer(index));
        }
    }

    /// <summary>Applies the 2x2 DC overlap filter of a 4:2:2 chroma channel.</summary>
    /// <param name="a">The previous row, starting one guard before the macroblock.</param>
    /// <param name="b">The current row, starting one guard before the macroblock.</param>
    private void SoftChroma422OverlapTwo(Span<int> a, Span<int> b)
    {
        if (_bottom)
        {
            if (!(_left || _right))
            {
                JpegXrLifting.Post2(ref a[240], ref a[304]);
            }

            return;
        }

        if (_left)
        {
            if (!_top)
            {
                JpegXrLifting.Post2(ref a[304], ref b[256]);
            }

            JpegXrLifting.Post2(ref b[272], ref b[288]);
        }
        else if (_right)
        {
            if (!_top)
            {
                JpegXrLifting.Post2(ref a[240], ref b[192]);
            }

            JpegXrLifting.Post2(ref b[208], ref b[224]);
        }
        else
        {
            if (_top)
            {
                JpegXrLifting.Post2(ref b[192], ref b[256]);
            }
            else
            {
                JpegXrLifting.Post2x2(ref a[240], ref a[304], ref b[192], ref b[256], alternate: false);
            }

            JpegXrLifting.Post2x2(ref b[208], ref b[272], ref b[224], ref b[288], alternate: false);
        }
    }

    /// <summary>Applies the first inverse stage to the 4:2:2 chroma blocks that are complete.</summary>
    /// <param name="r0">The previous macroblock row.</param>
    /// <param name="r1">The current macroblock row.</param>
    /// <param name="p">The position of the current macroblock.</param>
    /// <param name="start0">The first block offset in the previous row.</param>
    /// <param name="end0">The block offset that ends the previous row's loop.</param>
    /// <param name="start1">The first block offset in the current row.</param>
    /// <param name="end1">The block offset that ends the current row's loop.</param>
    private void Chroma422Stage1(int[] r0, int[] r1, int p, int start0, int end0, int start1, int end1)
    {
        if (!_top)
        {
            for (var j = start0; j < end0; j += Block4)
            {
                JpegXrBlockTransform.InverseStage1(r0.AsSpan(p + j));
            }
        }

        if (!_bottom)
        {
            for (var j = start1; j < end1; j += Block4)
            {
                JpegXrBlockTransform.InverseStage1(r1.AsSpan(p + j));
                JpegXrBlockTransform.InverseStage1(r1.AsSpan(p + j + Block1));
                JpegXrBlockTransform.InverseStage1(r1.AsSpan(p + j + Block2));
            }
        }
    }

    /// <summary>Applies the 4x4 overlap filter of a 4:2:2 chroma channel.</summary>
    /// <param name="r0">The previous macroblock row.</param>
    /// <param name="r1">The current macroblock row.</param>
    /// <param name="p">The position of the current macroblock.</param>
    /// <param name="hpqp">The highpass quantizer for the DC compensation.</param>
    private void SoftChroma422OverlapOne(int[] r0, int[] r1, int p, int hpqp)
    {
        var start = _left ? 0 : -Block8;
        var end = _right ? -Block4 : 0;
        if (!_top)
        {
            SoftChroma422Upper(r0, p, start, end, hpqp);
        }

        if (!_bottom)
        {
            SoftChroma422Lower(r1, p, start, end, hpqp);
        }

        if (_top || _bottom)
        {
            var row = _top ? r1.AsSpan(p + Sample4 - Guard) : r0.AsSpan(p + (Block3 + Sample12) - Guard);
            Chroma422HorizontalEdges(row, start, end, alternate: false);
            return;
        }

        SoftChroma422Across(r0, r1, p, start, end, hpqp);
    }

    /// <summary>Applies the 4x4 overlap filter of a 4:2:2 chroma channel inside the previous macroblock row.</summary>
    /// <param name="r0">The previous macroblock row.</param>
    /// <param name="p">The position of the current macroblock.</param>
    /// <param name="start">The first block offset.</param>
    /// <param name="end">The block offset that ends the loop.</param>
    /// <param name="hpqp">The highpass quantizer.</param>
    private void SoftChroma422Upper(int[] r0, int p, int start, int end, int hpqp)
    {
        if (_left || _right)
        {
            VerticalEdge(r0.AsSpan(p + (_left ? (Block2 + Sample8) : -(Block1 + Sample4))), alternate: false);
        }

        var absent = _plane.HighpassAbsent;
        for (var j = start; j < end; j += Block4)
        {
            JpegXrBlockTransform.Post4x4(r0.AsSpan(p + j + Block2), 0, hpqp, absent);
        }
    }

    /// <summary>Applies the 4x4 overlap filter of a 4:2:2 chroma channel inside the current macroblock row.</summary>
    /// <param name="r1">The current macroblock row.</param>
    /// <param name="p">The position of the current macroblock.</param>
    /// <param name="start">The first block offset.</param>
    /// <param name="end">The block offset that ends the loop.</param>
    /// <param name="hpqp">The highpass quantizer.</param>
    private void SoftChroma422Lower(int[] r1, int p, int start, int end, int hpqp)
    {
        if (_left || _right)
        {
            var q = p + (_left ? Sample8 : -(Block3 + Sample4));
            VerticalEdge(r1.AsSpan(q), alternate: false);
            VerticalEdge(r1.AsSpan(q + Block1), alternate: false);
        }

        var absent = _plane.HighpassAbsent;
        for (var j = start; j < end; j += Block4)
        {
            JpegXrBlockTransform.Post4x4(r1.AsSpan(p + j), 0, hpqp, absent);
            JpegXrBlockTransform.Post4x4(r1.AsSpan(p + j + Block1), 0, hpqp, absent);
        }
    }

    /// <summary>Applies the 4x4 overlap filter of a 4:2:2 chroma channel across the macroblock row boundary.</summary>
    /// <param name="r0">The previous macroblock row.</param>
    /// <param name="r1">The current macroblock row.</param>
    /// <param name="p">The position of the current macroblock.</param>
    /// <param name="start">The first block offset.</param>
    /// <param name="end">The block offset that ends the loop.</param>
    /// <param name="hpqp">The highpass quantizer.</param>
    private void SoftChroma422Across(int[] r0, int[] r1, int p, int start, int end, int hpqp)
    {
        if (_left || _right)
        {
            var j = _left ? 0 : -(Block3 + Sample12);
            CrossEdge(r0.AsSpan(p + j + (Block3 + Sample8)), r1.AsSpan(p + j), alternate: false);
        }

        var absent = _plane.HighpassAbsent;
        for (var j = start; j < end; j += Block4)
        {
            JpegXrBlockTransform.Post4x4(r0.AsSpan(p + j + Block3), r1.AsSpan(p + j), 0, hpqp, absent);
        }
    }
}
