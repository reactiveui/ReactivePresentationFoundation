// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/decode/strdec.c, interpolateUV),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Interpolates subsampled chroma to the output resolution.</summary>
internal sealed partial class JpegXrPixelWriter
{
    /// <summary>The last pixel row of a macroblock.</summary>
    private const int LastLine = 15;

    /// <summary>The number of pixel columns of a 4:2:2 chroma macroblock row, as a shift.</summary>
    private const int Chroma422Shift = 3;

    /// <summary>The number of pixel columns of a full macroblock row, as a shift.</summary>
    private const int FullShift = 4;

    /// <summary>The number of coefficients of a 4:2:0 chroma macroblock, as a shift.</summary>
    private const int Chroma420Shift = 6;

    /// <summary>The distance between two subsampled chroma samples in full resolution.</summary>
    private const int SubsampleStep = 2;

    /// <summary>Interpolates 4:2:2 chroma horizontally to full resolution.</summary>
    /// <param name="source">The chroma of the macroblock row.</param>
    /// <param name="target">The full resolution chroma.</param>
    /// <param name="width">The coded width.</param>
    private static void Interpolate422(int[] source, int[] target, int width)
    {
        const int guard = JpegXrInverseTransform.Guard;
        var layout = JpegXrSamples.Layout;
        for (var line = 0; line < MacroblockSize; line++)
        {
            var rowStart = line << FullShift;
            var previous = 0;
            for (var column = 0; column < width; column += SubsampleStep)
            {
                var from = guard + ((column >> FullShift) << (FullShift + Chroma422Shift)) + layout[rowStart + ((column >> 1) & ByteHighBit)];
                var to = Position(line, column);
                target[to] = source[from];
                if (column > 0)
                {
                    target[Position(line, column - 1)] = (target[previous] + target[to] + 1) >> 1;
                }

                previous = to;
            }

            target[Position(line, width - 1)] = target[previous];
        }
    }

    /// <summary>Interpolates 4:2:0 chroma vertically.</summary>
    /// <param name="source">The chroma of the macroblock row.</param>
    /// <param name="below">The chroma of the macroblock row below.</param>
    /// <param name="target">The interpolated chroma.</param>
    /// <param name="width">The coded width.</param>
    /// <param name="shift">The pixel columns of a target macroblock, as a shift.</param>
    /// <param name="last">Whether the row is the last macroblock row.</param>
    private static void InterpolateVertical(int[] source, int[] below, int[] target, int width, int shift, bool last)
    {
        const int guard = JpegXrInverseTransform.Guard;
        var layout = JpegXrSamples.Layout;
        var layout420 = JpegXrSamples.Layout420;
        for (var column = 0; column < width; column += SubsampleStep)
        {
            var macroblock = guard + ((column >> FullShift) << (FullShift + shift));
            var pixel = (column >> (FullShift - shift)) & ((1 << shift) - 1);
            var sourceBase = guard + ((column >> FullShift) << Chroma420Shift);
            var chromaColumn = (column >> 1) & ByteHighBit;
            var to = 0;
            for (var line = 0; line < MacroblockSize; line += SubsampleStep)
            {
                to = macroblock + layout[(line << FullShift) + pixel];
                target[to] = source[sourceBase + layout420[((line >> 1) << 3) + chromaColumn]];
                if (line > 0)
                {
                    var above = macroblock + layout[((line - SubsampleStep) << FullShift) + pixel];
                    target[macroblock + layout[((line - 1) << FullShift) + pixel]] = (target[above] + target[to] + 1) >> 1;
                }
            }

            var bottom = macroblock + layout[(LastLine << FullShift) + pixel];
            target[bottom] = last
                ? target[to]
                : (below[sourceBase + layout420[chromaColumn]] + target[to] + 1) >> 1;
        }
    }

    /// <summary>Interpolates vertically interpolated chroma horizontally to full resolution.</summary>
    /// <param name="target">The chroma.</param>
    /// <param name="width">The coded width.</param>
    private static void InterpolateHorizontal(int[] target, int width)
    {
        for (var line = 0; line < MacroblockSize; line++)
        {
            var right = 0;
            for (var column = 1; column < width - SubsampleStep; column += SubsampleStep)
            {
                right = Position(line, column + 1);
                target[Position(line, column)] = (target[right] + target[Position(line, column - 1)] + 1) >> 1;
            }

            target[Position(line, width - 1)] = target[right];
        }
    }

    /// <summary>Interpolates the chroma of the macroblock row that is written.</summary>
    /// <param name="primary">The image plane; its current row is the row below the written row.</param>
    /// <param name="row">The written macroblock row.</param>
    private void Interpolate(JpegXrPlane primary, int row)
    {
        var width = primary.MacroblockWidth * MacroblockSize;
        if (_internal == JpegXrColorFormat.Yuv422)
        {
            Interpolate422(primary.Row0[1], _fullU!, width);
            Interpolate422(primary.Row0[2], _fullV!, width);
            return;
        }

        if (_wpf && _output != JpegXrColorFormat.Yuv422)
        {
            InterpolateWpf(primary, row);
            return;
        }

        var last = row + 1 == primary.MacroblockHeight;
        var shift = _output == JpegXrColorFormat.Yuv422 ? Chroma422Shift : FullShift;
        InterpolateVertical(primary.Row0[1], primary.Row1[1], _fullU!, width, shift, last);
        InterpolateVertical(primary.Row0[2], primary.Row1[2], _fullV!, width, shift, last);
        if (_output != JpegXrColorFormat.Yuv422)
        {
            InterpolateHorizontal(_fullU!, width);
            InterpolateHorizontal(_fullV!, width);
        }
    }
}
