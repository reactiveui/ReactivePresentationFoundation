// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/decode/strInvTransform.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Holds the altered-operator inverse transform, which can treat tile edges as image edges.</summary>
internal sealed partial class JpegXrInverseTransform
{
    /// <summary>Gets a value indicating whether the left side of the macroblock is an image or tile edge.</summary>
    private bool LeftEdge => _left || _verticalBoundary;

    /// <summary>Gets a value indicating whether the right side of the macroblock is an image or tile edge.</summary>
    private bool RightEdge => _right || _verticalBoundary;

    /// <summary>Gets a value indicating whether the top of the macroblock is an image or tile edge.</summary>
    private bool TopEdge => _top || _horizontalBoundary;

    /// <summary>Gets a value indicating whether the bottom of the macroblock is an image or tile edge.</summary>
    private bool BottomEdge => _bottom || _horizontalBoundary;

    /// <summary>Gets a value indicating whether the macroblock is one column right of an image or tile edge.</summary>
    private bool AfterLeftEdge => _plane.Column == 1 || _oneRightOfBoundary;

    /// <summary>Gets a value indicating whether the macroblock is one column left of an image or tile edge.</summary>
    private bool BeforeRightEdge => _plane.Column == _plane.MacroblockWidth - 1 || _oneLeftOfBoundary;

    /// <summary>Updates the tile edge state for the current macroblock.</summary>
    /// <remarks>
    /// The reference decoder compares columns with tile row starts and rows with tile column starts.
    /// The raw reference path keeps that; WPF decoding follows the actual tile axes.
    /// </remarks>
    private void UpdateTileBoundaries()
    {
        var plane = _plane;
        if (!plane.HardTiles)
        {
            _verticalBoundary = false;
            _horizontalBoundary = false;
            _oneLeftOfBoundary = false;
            _oneRightOfBoundary = false;
            _lastRow = plane.Row;
            return;
        }

        UpdateVerticalBoundary(plane.Column, plane.WpfTileGeometry ? plane.TileColumnStarts : plane.TileRowStarts, plane.WpfTileGeometry ? plane.TileColumnsMinus1 : plane.TileRowsMinus1);
        var row = plane.Row;
        var starts = plane.WpfTileGeometry ? plane.TileRowStarts : plane.TileColumnStarts;
        if (row == 0)
        {
            _horizontalBoundary = false;
            _tileColumn = 0;
        }
        else if (_lastRow != row)
        {
            _horizontalBoundary = _tileColumn < (plane.WpfTileGeometry ? plane.TileRowsMinus1 : plane.TileColumnsMinus1) && row == starts[_tileColumn + 1];
            if (_horizontalBoundary)
            {
                _tileColumn++;
            }
        }

        _lastRow = row;
    }

    /// <summary>Updates the vertical tile edge state for the current column.</summary>
    /// <param name="column">The macroblock column.</param>
    /// <param name="starts">The tile starts compared with the column.</param>
    /// <param name="countMinus1">The number of those tiles minus one.</param>
    private void UpdateVerticalBoundary(int column, int[] starts, int countMinus1)
    {
        if (column == 0)
        {
            _verticalBoundary = false;
            _tileRow = 0;
        }

        _oneRightOfBoundary = _tileRow > 0 && _tileRow <= countMinus1 && column - 1 == starts[_tileRow];
        _verticalBoundary = _tileRow < countMinus1 && column == starts[_tileRow + 1];
        if (_verticalBoundary)
        {
            _tileRow++;
        }

        _oneLeftOfBoundary = _tileRow < countMinus1 && column + 1 == starts[_tileRow + 1];
    }

    /// <summary>Transforms one full-resolution channel with the altered operators.</summary>
    /// <param name="channel">The channel.</param>
    private void HardLuma(int channel)
    {
        var plane = _plane;
        var r0 = plane.Row0[channel];
        var r1 = plane.Row1[channel];
        var p = Guard + (plane.Column * JpegXrBlockTransform.MacroblockLength);
        var a = r0.AsSpan(p - Guard);
        var b = r1.AsSpan(p - Guard);
        Stage2(r1, p, channel);
        if (plane.Overlap == JpegXrOverlap.Two)
        {
            HardLumaOverlapTwo(a, b);
        }

        LumaStage1(r0, r1, p);
        if (plane.Overlap != JpegXrOverlap.None)
        {
            HardLumaOverlapOne(r0, r1, p);
        }
    }

    /// <summary>Applies the altered 2x2 DC overlap filter of a full-resolution channel.</summary>
    /// <param name="a">The previous row, starting one guard before the macroblock.</param>
    /// <param name="b">The current row, starting one guard before the macroblock.</param>
    private void HardLumaOverlapTwo(Span<int> a, Span<int> b)
    {
        HardLumaCornersOverlapTwo(a, b);
        var inside = !(_top || _bottom || _horizontalBoundary);
        if (_left || _right || _verticalBoundary)
        {
            if (inside)
            {
                HardColumnsOverlapTwo(a, b);
            }

            return;
        }

        if (inside)
        {
            JpegXrBlockTransform.Post4x4Stage2(a, b, alternate: true);
            return;
        }

        if (TopEdge)
        {
            OverlapTwoRow(b, alternate: true);
        }

        if (BottomEdge)
        {
            OverlapTwoRow(a[Block2..], alternate: true);
        }
    }

    /// <summary>Applies the altered 2x2 DC overlap filter to the image and tile corners of a full-resolution channel.</summary>
    /// <param name="a">The previous row, starting one guard before the macroblock.</param>
    /// <param name="b">The current row, starting one guard before the macroblock.</param>
    private void HardLumaCornersOverlapTwo(Span<int> a, Span<int> b)
    {
        if (TopEdge && LeftEdge)
        {
            JpegXrLifting.Post4Alternate(ref b[256], ref b[320], ref b[272], ref b[336]);
        }

        if (TopEdge && RightEdge)
        {
            JpegXrLifting.Post4Alternate(ref b[128], ref b[192], ref b[144], ref b[208]);
        }

        if (BottomEdge && LeftEdge)
        {
            JpegXrLifting.Post4Alternate(ref a[288], ref a[352], ref a[304], ref a[368]);
        }

        if (BottomEdge && RightEdge)
        {
            JpegXrLifting.Post4Alternate(ref a[160], ref a[224], ref a[176], ref a[240]);
        }
    }

    /// <summary>Applies the altered 2x2 DC overlap filter along the column edges.</summary>
    /// <param name="a">The previous row, starting one guard before the macroblock.</param>
    /// <param name="b">The current row, starting one guard before the macroblock.</param>
    private void HardColumnsOverlapTwo(Span<int> a, Span<int> b)
    {
        if (LeftEdge)
        {
            OverlapTwoColumn(a, b, left: true, alternate: true);
        }

        if (RightEdge)
        {
            OverlapTwoColumn(a, b, left: false, alternate: true);
        }
    }

    /// <summary>Applies the altered 4x4 overlap filter of a full-resolution channel.</summary>
    /// <param name="r0">The previous macroblock row.</param>
    /// <param name="r1">The current macroblock row.</param>
    /// <param name="p">The position of the current macroblock.</param>
    private void HardLumaOverlapOne(int[] r0, int[] r1, int p)
    {
        if (_left || _right || _verticalBoundary)
        {
            HardLumaEdges(r0, r1, p);
        }

        var start = _left ? 0 : -Block12;
        var end = _right ? -Block4 : Block4;
        for (var j = start; j < end; j += Block4)
        {
            if (!_verticalBoundary || j != -Block4)
            {
                HardLumaBlockColumn(r0, r1, p + j);
            }
        }
    }

    /// <summary>Applies the altered 4x4 overlap filter along the image and tile edges of a full-resolution channel.</summary>
    /// <param name="r0">The previous macroblock row.</param>
    /// <param name="r1">The current macroblock row.</param>
    /// <param name="p">The position of the current macroblock.</param>
    private void HardLumaEdges(int[] r0, int[] r1, int p)
    {
        HardLumaCorners(r0.AsSpan(p - Guard), r1.AsSpan(p - Guard));
        var across = !(_top || _bottom || _horizontalBoundary);
        if (LeftEdge)
        {
            LumaVerticalEdges(r0, r1, p + Sample10, !_top, !_bottom, across, alternate: true);
        }

        if (RightEdge)
        {
            LumaVerticalEdges(r0, r1, p - (Block3 + Sample2), !_top, !_bottom, across, alternate: true);
        }
    }

    /// <summary>Applies the altered 4x4 overlap filter to the image corners of a full-resolution channel.</summary>
    /// <param name="a">The previous row, starting one guard before the macroblock.</param>
    /// <param name="b">The current row, starting one guard before the macroblock.</param>
    private void HardLumaCorners(Span<int> a, Span<int> b)
    {
        if (TopEdge && LeftEdge)
        {
            JpegXrLifting.Post4Alternate(ref b[256], ref b[257], ref b[258], ref b[259]);
        }

        if (TopEdge && RightEdge)
        {
            JpegXrLifting.Post4Alternate(ref b[197], ref b[196], ref b[199], ref b[198]);
        }

        if (BottomEdge && LeftEdge)
        {
            JpegXrLifting.Post4Alternate(ref a[314], ref a[315], ref a[312], ref a[313]);
        }

        if (BottomEdge && RightEdge)
        {
            JpegXrLifting.Post4Alternate(ref a[255], ref a[254], ref a[253], ref a[252]);
        }
    }

    /// <summary>Applies the altered 4x4 overlap filter to one column of blocks around a macroblock row edge.</summary>
    /// <param name="r0">The previous macroblock row.</param>
    /// <param name="r1">The current macroblock row.</param>
    /// <param name="q">The position of the block column.</param>
    private void HardLumaBlockColumn(int[] r0, int[] r1, int q)
    {
        if (TopEdge)
        {
            LumaTopEdge(r1.AsSpan(q), alternate: true);
            JpegXrBlockTransform.Post4x4Alternate(r1.AsSpan(q), 0);
        }

        if (BottomEdge)
        {
            JpegXrBlockTransform.Post4x4Alternate(r0.AsSpan(q + Block1), 0);
            JpegXrBlockTransform.Post4x4Alternate(r0.AsSpan(q + Block2), 0);
            LumaBottomEdge(r0.AsSpan(q + Block3), alternate: true);
        }

        if (!_top && !_bottom && !_horizontalBoundary)
        {
            JpegXrBlockTransform.Post4x4Alternate(r0.AsSpan(q + Block1), 0);
            JpegXrBlockTransform.Post4x4Alternate(r0.AsSpan(q + Block2), 0);
            JpegXrBlockTransform.Post4x4Alternate(r0.AsSpan(q + Block3), r1.AsSpan(q), 0);
            JpegXrBlockTransform.Post4x4Alternate(r1.AsSpan(q), 0);
        }
    }
}
