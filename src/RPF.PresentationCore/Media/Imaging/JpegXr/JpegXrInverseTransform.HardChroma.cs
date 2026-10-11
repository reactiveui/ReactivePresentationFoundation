// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/decode/strInvTransform.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Holds the subsampled chroma part of the altered-operator inverse transform.</summary>
internal sealed partial class JpegXrInverseTransform
{
    /// <summary>Transforms one 4:2:0 chroma channel with the altered operators.</summary>
    /// <param name="index">The chroma channel, zero for U and one for V.</param>
    private void HardChroma420(int index)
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
            CornerPrediction(a, b, index, Corners420, add: false);
            HardChroma420OverlapTwo(a, b);
            CornerPrediction(a, b, index, Corners420, add: true);
        }

        var start0 = -Block1;
        var start1 = -Block2;
        if (_left)
        {
            start0 = Block3;
            start1 = Block2;
        }
        else if (AfterLeftEdge)
        {
            start0 = -Block3;
            start1 = -Block4;
        }

        Chroma420Stage1(r0, r1, p, start0, RightEdge ? Block1 : Block3, start1, RightEdge ? 0 : Block2);
        if (plane.Overlap != JpegXrOverlap.None)
        {
            HardChroma420OverlapOne(r0, r1, p);
        }
    }

    /// <summary>Saves or applies the DC predictions of the chroma corners around the altered 2x2 overlap filter.</summary>
    /// <param name="a">The previous row, starting one guard before the macroblock.</param>
    /// <param name="b">The current row, starting one guard before the macroblock.</param>
    /// <param name="index">The chroma channel.</param>
    /// <param name="corners">
    /// The indices of the top-left, top-right, bottom-left and bottom-right corner DC values of the previous macroblock
    /// and of the bottom-left corner DC value of the current macroblock.
    /// </param>
    /// <param name="add">Whether to add the predictions back rather than subtract them.</param>
    private void CornerPrediction(Span<int> a, Span<int> b, int index, int[] corners, bool add)
    {
        var saved = add ? _predictionAfter : _predictionBefore;
        var sign = add ? 1 : -1;
        var slot = index << 1;
        if (TopEdge)
        {
            CornerPrediction(b, saved, slot, sign, corners[0], corners[1], Guard);
        }

        if (BottomEdge)
        {
            CornerPrediction(a, saved, slot + 1, sign, corners[2], corners[3], corners[4]);
        }
    }

    /// <summary>Saves or applies the DC predictions of the chroma corners of one row around the altered 2x2 overlap filter.</summary>
    /// <param name="row">The row, starting one guard before the macroblock.</param>
    /// <param name="saved">The saved predictions.</param>
    /// <param name="slot">The slot of the prediction.</param>
    /// <param name="sign">One to add the predictions back, minus one to subtract them.</param>
    /// <param name="left">The index of the left corner DC value of the previous macroblock.</param>
    /// <param name="right">The index of the right corner DC value of the previous macroblock.</param>
    /// <param name="current">The index of the left corner DC value of the current macroblock.</param>
    private void CornerPrediction(Span<int> row, int[] saved, int slot, int sign, int left, int right, int current)
    {
        if (AfterLeftEdge)
        {
            row[left] += sign * row[right];
        }

        if (BeforeRightEdge)
        {
            saved[slot] = row[current];
        }

        if (RightEdge)
        {
            row[right] += sign * saved[slot];
        }
    }

    /// <summary>Applies the altered 2x2 DC overlap filter of a 4:2:0 chroma channel.</summary>
    /// <param name="a">The previous row, starting one guard before the macroblock.</param>
    /// <param name="b">The current row, starting one guard before the macroblock.</param>
    private void HardChroma420OverlapTwo(Span<int> a, Span<int> b)
    {
        var inside = !(_top || _bottom || _horizontalBoundary);
        if (_left || _right || _verticalBoundary)
        {
            if (inside)
            {
                HardChroma420ColumnsOverlapTwo(a, b);
            }

            return;
        }

        if (inside)
        {
            JpegXrLifting.Post2x2(ref a[240], ref a[272], ref b[224], ref b[256], alternate: true);
            return;
        }

        if (TopEdge)
        {
            JpegXrLifting.Post2Alternate(ref b[224], ref b[256]);
        }

        if (BottomEdge)
        {
            JpegXrLifting.Post2Alternate(ref a[240], ref a[272]);
        }
    }

    /// <summary>Applies the altered 2x2 DC overlap filter of a 4:2:0 chroma channel along the column edges.</summary>
    /// <param name="a">The previous row, starting one guard before the macroblock.</param>
    /// <param name="b">The current row, starting one guard before the macroblock.</param>
    private void HardChroma420ColumnsOverlapTwo(Span<int> a, Span<int> b)
    {
        if (LeftEdge)
        {
            JpegXrLifting.Post2Alternate(ref a[272], ref b[256]);
        }

        if (RightEdge)
        {
            JpegXrLifting.Post2Alternate(ref a[240], ref b[224]);
        }
    }

    /// <summary>Applies the altered 4x4 overlap filter of a 4:2:0 chroma channel.</summary>
    /// <param name="r0">The previous macroblock row.</param>
    /// <param name="r1">The current macroblock row.</param>
    /// <param name="p">The position of the current macroblock.</param>
    private void HardChroma420OverlapOne(int[] r0, int[] r1, int p)
    {
        var a = r0.AsSpan(p - Guard);
        var b = r1.AsSpan(p - Guard);
        HardChroma420Corners(a, b);
        if (!_left && !_top)
        {
            HardChroma420Interior(r0, r1, p, a, b);
        }

        if (TopEdge && !_left)
        {
            Chroma420TopEdge(r1.AsSpan(p - (Block3 + Sample12)), alternate: true);
            if (!_right && !_verticalBoundary)
            {
                Chroma420TopEdge(r1.AsSpan(p - (Block1 + Sample12)), alternate: true);
            }
        }
    }

    /// <summary>Applies the altered 4x4 overlap filter to the image and tile corners of a 4:2:0 chroma channel.</summary>
    /// <param name="a">The previous row, starting one guard before the macroblock.</param>
    /// <param name="b">The current row, starting one guard before the macroblock.</param>
    private void HardChroma420Corners(Span<int> a, Span<int> b)
    {
        if (TopEdge && AfterLeftEdge)
        {
            JpegXrLifting.Post4Alternate(ref b[192], ref b[193], ref b[194], ref b[195]);
        }

        if (TopEdge && RightEdge)
        {
            JpegXrLifting.Post4Alternate(ref b[229], ref b[228], ref b[231], ref b[230]);
        }

        if (BottomEdge && AfterLeftEdge)
        {
            JpegXrLifting.Post4Alternate(ref a[218], ref a[219], ref a[216], ref a[217]);
        }

        if (BottomEdge && RightEdge)
        {
            JpegXrLifting.Post4Alternate(ref a[255], ref a[254], ref a[253], ref a[252]);
        }
    }

    /// <summary>Applies the altered 4x4 overlap filter inside the image of a 4:2:0 chroma channel.</summary>
    /// <param name="r0">The previous macroblock row.</param>
    /// <param name="r1">The current macroblock row.</param>
    /// <param name="p">The position of the current macroblock.</param>
    /// <param name="a">The previous row, starting one guard before the macroblock.</param>
    /// <param name="b">The current row, starting one guard before the macroblock.</param>
    private void HardChroma420Interior(int[] r0, int[] r1, int p, Span<int> a, Span<int> b)
    {
        var lowerInside = !_bottom && !_horizontalBoundary;
        if (AfterLeftEdge)
        {
            if (lowerInside)
            {
                JpegXrLifting.Post4Alternate(ref a[218], ref a[216], ref b[192], ref b[194]);
                JpegXrLifting.Post4Alternate(ref a[219], ref a[217], ref b[193], ref b[195]);
            }

            JpegXrLifting.Post4Alternate(ref a[202], ref a[200], ref a[208], ref a[210]);
            JpegXrLifting.Post4Alternate(ref a[203], ref a[201], ref a[209], ref a[211]);
        }

        var second = !_right && !_verticalBoundary;
        if (BottomEdge)
        {
            Chroma420BottomEdge(r0.AsSpan(p - Block3), alternate: true);
            if (second)
            {
                Chroma420BottomEdge(r0.AsSpan(p - Block1), alternate: true);
            }
        }
        else
        {
            JpegXrBlockTransform.Post4x4Alternate(r0.AsSpan(p - Block3), r1.AsSpan(p - Block4), Chroma420Offset);
            if (second)
            {
                JpegXrBlockTransform.Post4x4Alternate(r0.AsSpan(p - Block1), r1.AsSpan(p - Block2), Chroma420Offset);
            }
        }

        if (RightEdge)
        {
            Chroma420RightEdge(a, b, lowerInside, alternate: true);
        }
        else
        {
            JpegXrBlockTransform.Post4x4Alternate(r0.AsSpan(p - Block2), Chroma420Offset);
        }

        JpegXrBlockTransform.Post4x4Alternate(r0.AsSpan(p - Block4), Chroma420Offset);
    }

    /// <summary>Transforms one 4:2:2 chroma channel with the altered operators.</summary>
    /// <param name="index">The chroma channel, zero for U and one for V.</param>
    private void HardChroma422(int index)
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
            CornerPrediction(a, b, index, Corners422, add: false);
            HardChroma422OverlapTwo(a, b);
            CornerPrediction(a, b, index, Corners422, add: true);
        }

        var start0 = -Block1;
        var start1 = -Block4;
        if (_left)
        {
            start0 = Block7;
            start1 = Block4;
        }
        else if (AfterLeftEdge)
        {
            start0 = -Block5;
            start1 = -Block8;
        }

        Chroma422Stage1(r0, r1, p, start0, RightEdge ? Block3 : Block7, start1, RightEdge ? 0 : Block4);
        if (plane.Overlap != JpegXrOverlap.None)
        {
            HardChroma422OverlapOne(r0, r1, p);
        }
    }

    /// <summary>Applies the altered 2x2 DC overlap filter of a 4:2:2 chroma channel.</summary>
    /// <param name="a">The previous row, starting one guard before the macroblock.</param>
    /// <param name="b">The current row, starting one guard before the macroblock.</param>
    private void HardChroma422OverlapTwo(Span<int> a, Span<int> b)
    {
        var interiorColumn = !(_left || _right) && !_verticalBoundary;
        if (!_bottom)
        {
            if (!interiorColumn)
            {
                HardChroma422ColumnsOverlapTwo(a, b);
            }
            else
            {
                if (TopEdge)
                {
                    JpegXrLifting.Post2Alternate(ref b[192], ref b[256]);
                }
                else
                {
                    JpegXrLifting.Post2x2(ref a[240], ref a[304], ref b[192], ref b[256], alternate: true);
                }

                JpegXrLifting.Post2x2(ref b[208], ref b[272], ref b[224], ref b[288], alternate: true);
            }
        }

        if (BottomEdge && interiorColumn)
        {
            JpegXrLifting.Post2Alternate(ref a[240], ref a[304]);
        }
    }

    /// <summary>Applies the altered 2x2 DC overlap filter of a 4:2:2 chroma channel along the column edges.</summary>
    /// <param name="a">The previous row, starting one guard before the macroblock.</param>
    /// <param name="b">The current row, starting one guard before the macroblock.</param>
    private void HardChroma422ColumnsOverlapTwo(Span<int> a, Span<int> b)
    {
        if (!_top && !_horizontalBoundary)
        {
            if (LeftEdge)
            {
                JpegXrLifting.Post2Alternate(ref a[304], ref b[256]);
            }

            if (RightEdge)
            {
                JpegXrLifting.Post2Alternate(ref a[240], ref b[192]);
            }
        }

        if (LeftEdge)
        {
            JpegXrLifting.Post2Alternate(ref b[272], ref b[288]);
        }

        if (RightEdge)
        {
            JpegXrLifting.Post2Alternate(ref b[208], ref b[224]);
        }
    }

    /// <summary>Applies the altered 4x4 overlap filter of a 4:2:2 chroma channel.</summary>
    /// <param name="r0">The previous macroblock row.</param>
    /// <param name="r1">The current macroblock row.</param>
    /// <param name="p">The position of the current macroblock.</param>
    private void HardChroma422OverlapOne(int[] r0, int[] r1, int p)
    {
        HardChroma422Corners(r0.AsSpan(p - Guard), r1.AsSpan(p - Guard));
        var start = _left ? 0 : -Block8;
        var end = RightEdge ? -Block4 : 0;
        if (!_top)
        {
            HardChroma422Upper(r0, p, start, end);
        }

        if (!_bottom)
        {
            HardChroma422Lower(r1, p, start, end);
        }

        if (_top || _bottom || _horizontalBoundary)
        {
            if (TopEdge)
            {
                Chroma422HorizontalEdges(r1.AsSpan(p + Sample4 - Guard), start, end, alternate: true);
            }

            if (BottomEdge)
            {
                Chroma422HorizontalEdges(r0.AsSpan(p + (Block3 + Sample12) - Guard), start, end, alternate: true);
            }

            return;
        }

        HardChroma422Across(r0, r1, p, start, end);
    }

    /// <summary>Applies the altered 4x4 overlap filter of a 4:2:2 chroma channel across the macroblock row boundary.</summary>
    /// <param name="r0">The previous macroblock row.</param>
    /// <param name="r1">The current macroblock row.</param>
    /// <param name="p">The position of the current macroblock.</param>
    /// <param name="start">The first block offset.</param>
    /// <param name="end">The block offset that ends the loop.</param>
    private void HardChroma422Across(int[] r0, int[] r1, int p, int start, int end)
    {
        if (AfterLeftEdge)
        {
            CrossEdge(r0.AsSpan(p - (Block4 + Sample8)), r1.AsSpan(p - Block8), alternate: true);
        }

        if (RightEdge)
        {
            CrossEdge(r0.AsSpan(p - Sample4), r1.AsSpan(p - (Block3 + Sample12)), alternate: true);
        }

        for (var j = start; j < end; j += Block4)
        {
            JpegXrBlockTransform.Post4x4Alternate(r0.AsSpan(p + j + Block3), r1.AsSpan(p + j), 0);
        }
    }

    /// <summary>Applies the altered 4x4 overlap filter to the image and tile corners of a 4:2:2 chroma channel.</summary>
    /// <param name="a">The previous row, starting one guard before the macroblock.</param>
    /// <param name="b">The current row, starting one guard before the macroblock.</param>
    private void HardChroma422Corners(Span<int> a, Span<int> b)
    {
        if (TopEdge && AfterLeftEdge)
        {
            JpegXrLifting.Post4Alternate(ref b[128], ref b[129], ref b[130], ref b[131]);
        }

        if (TopEdge && RightEdge)
        {
            JpegXrLifting.Post4Alternate(ref b[197], ref b[196], ref b[199], ref b[198]);
        }

        if (BottomEdge && AfterLeftEdge)
        {
            JpegXrLifting.Post4Alternate(ref a[186], ref a[187], ref a[184], ref a[185]);
        }

        if (BottomEdge && RightEdge)
        {
            JpegXrLifting.Post4Alternate(ref a[255], ref a[254], ref a[253], ref a[252]);
        }
    }

    /// <summary>Applies the altered 4x4 overlap filter to the previous macroblock row of a 4:2:2 chroma channel.</summary>
    /// <param name="r0">The previous macroblock row.</param>
    /// <param name="p">The position of the current macroblock.</param>
    /// <param name="start">The first block offset.</param>
    /// <param name="end">The block offset that ends the loop.</param>
    private void HardChroma422Upper(int[] r0, int p, int start, int end)
    {
        if (AfterLeftEdge)
        {
            VerticalEdge(r0.AsSpan(p - (Block5 + Sample8)), alternate: true);
        }

        if (RightEdge)
        {
            VerticalEdge(r0.AsSpan(p - (Block1 + Sample4)), alternate: true);
        }

        for (var j = start; j < end; j += Block4)
        {
            JpegXrBlockTransform.Post4x4Alternate(r0.AsSpan(p + j + Block2), 0);
        }
    }

    /// <summary>Applies the altered 4x4 overlap filter to the current macroblock row of a 4:2:2 chroma channel.</summary>
    /// <param name="r1">The current macroblock row.</param>
    /// <param name="p">The position of the current macroblock.</param>
    /// <param name="start">The first block offset.</param>
    /// <param name="end">The block offset that ends the loop.</param>
    private void HardChroma422Lower(int[] r1, int p, int start, int end)
    {
        if (AfterLeftEdge)
        {
            VerticalEdge(r1.AsSpan(p - (Block7 + Sample8)), alternate: true);
            VerticalEdge(r1.AsSpan(p - (Block6 + Sample8)), alternate: true);
        }

        if (RightEdge)
        {
            VerticalEdge(r1.AsSpan(p - (Block3 + Sample4)), alternate: true);
            VerticalEdge(r1.AsSpan(p - (Block2 + Sample4)), alternate: true);
        }

        for (var j = start; j < end; j += Block4)
        {
            JpegXrBlockTransform.Post4x4Alternate(r1.AsSpan(p + j), 0);
            JpegXrBlockTransform.Post4x4Alternate(r1.AsSpan(p + j + Block1), 0);
        }
    }
}
