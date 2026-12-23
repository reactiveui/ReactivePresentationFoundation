// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Reconstructs WPF subsampled chroma.</summary>
internal sealed partial class JpegXrPixelWriter
{
    /// <summary>The filter denominator.</summary>
    private const int FilterDivisor = 16;

    /// <summary>The central sample weight.</summary>
    private const int FilterWeight = 9;

    /// <summary>Filter geometry.</summary>
    private const int ChromaSide = 8;

    /// <summary>Filter geometry.</summary>
    private const int ChromaLast = 7;

    /// <summary>Filter geometry.</summary>
    private const int ChromaLogArea = 6;

    /// <summary>Filter geometry.</summary>
    private const int ChromaLogSide = 3;

    /// <summary>Filter geometry.</summary>
    private const int FilterShift = 4;

    /// <summary>Filter geometry.</summary>
    private const int ChromaStep = 2;

    /// <summary>Whether WPF reconstruction is requested.</summary>
    private readonly bool _wpf;

    /// <summary>Last chroma line of the preceding macroblock row.</summary>
    private int[]? _previousU;

    /// <summary>Last V chroma line of the preceding macroblock row.</summary>
    private int[]? _previousV;

    /// <summary>Computes an unrounded filter numerator.</summary>
    /// <param name="a">First sample.</param>
    /// <param name="b">Second sample.</param>
    /// <param name="c">Third sample.</param>
    /// <param name="d">Fourth sample.</param>
    /// <returns>The numerator.</returns>
    private static int CubicNumerator(int a, int b, int c, int d) => (FilterWeight * (b + c)) - a - d;

    /// <summary>Reads a chroma sample from the coefficient layout.</summary>
    /// <param name="source">The source.</param>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <returns>The sample.</returns>
    private static int ChromaSample(int[] source, int x, int y) =>
        source[JpegXrInverseTransform.Guard + ((x >> ChromaLogSide) << ChromaLogArea) + JpegXrSamples.Layout420[(y << ChromaLogSide) + (x & ChromaLast)]];

    /// <summary>Reads a sample across macroblock row boundaries.</summary>
    /// <param name="plane">The plane.</param>
    /// <param name="channel">The channel.</param>
    /// <param name="row">The row.</param>
    /// <param name="previous">The preceding line.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The sample row.</param>
    /// <returns>The sample.</returns>
    private static int WpfSample(JpegXrPlane plane, int channel, int row, int[] previous, int x, int y)
    {
        if (y < 0)
        {
            return row == 0 ? ChromaSample(plane.Row0[channel], x, 0) : previous[x];
        }

        if (y < ChromaSide)
        {
            return ChromaSample(plane.Row0[channel], x, y);
        }

        return row + 1 == plane.MacroblockHeight
            ? ChromaSample(plane.Row0[channel], x, ChromaLast)
            : ChromaSample(plane.Row1[channel], x, y - ChromaSide);
    }

    /// <summary>Filters a horizontal midpoint before vertical reconstruction.</summary>
    /// <param name="plane">The plane.</param>
    /// <param name="channel">The channel.</param>
    /// <param name="row">The row.</param>
    /// <param name="previous">The preceding line.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The sample row.</param>
    /// <returns>The horizontal midpoint.</returns>
    private static int WpfHorizontal(JpegXrPlane plane, int channel, int row, int[] previous, int x, int y)
    {
        var last = (plane.MacroblockWidth * ChromaSide) - 1;
        return CubicNumerator(
            WpfSample(plane, channel, row, previous, Math.Max(0, x - 1), y),
            WpfSample(plane, channel, row, previous, x, y),
            WpfSample(plane, channel, row, previous, Math.Min(last, x + 1), y),
            WpfSample(plane, channel, row, previous, Math.Min(last, x + ChromaStep), y));
    }

    /// <summary>Reads a cached horizontal numerator or filters an adjacent macroblock row.</summary>
    /// <param name="plane">The plane.</param>
    /// <param name="channel">The channel.</param>
    /// <param name="row">The row.</param>
    /// <param name="buffers">The preceding line and output.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The sample row.</param>
    /// <returns>The horizontal numerator.</returns>
    private static int BufferedHorizontal(JpegXrPlane plane, int channel, int row, (int[] Previous, int[] Target) buffers, int x, int y) =>
        (uint)y < ChromaSide ? buffers.Target[Position(y * ChromaStep, (x * ChromaStep) + 1)] : WpfHorizontal(plane, channel, row, buffers.Previous, x, y);

    /// <summary>Caches unrounded horizontal numerators in output sample slots.</summary>
    /// <param name="primary">The plane.</param>
    /// <param name="channel">The channel.</param>
    /// <param name="row">The row.</param>
    /// <param name="previous">The preceding line.</param>
    /// <param name="target">The output.</param>
    private static void CacheHorizontal(JpegXrPlane primary, int channel, int row, int[] previous, int[] target)
    {
        var count = primary.MacroblockWidth * ChromaSide;
        for (var y = 0; y < ChromaSide; y++)
        {
            for (var x = 0; x < count; x++)
            {
                target[Position(y * ChromaStep, (x * ChromaStep) + 1)] = WpfHorizontal(primary, channel, row, previous, x, y);
            }
        }
    }

    /// <summary>Reconstructs the current row with the WPF four tap filter.</summary>
    /// <param name="primary">The primary.</param>
    /// <param name="row">The row.</param>
    private void InterpolateWpf(JpegXrPlane primary, int row)
    {
        var width = primary.MacroblockWidth * MacroblockSize;
        var count = width / ChromaStep;
        _previousU ??= new int[count];
        _previousV ??= new int[count];
        for (var channel = 1; channel <= ChromaStep; channel++)
        {
            InterpolateWpfChannel(primary, row, channel);
        }
    }

    /// <summary>Reconstructs a single chroma channel.</summary>
    /// <param name="primary">The plane.</param>
    /// <param name="row">The macroblock row.</param>
    /// <param name="channel">The channel.</param>
    private void InterpolateWpfChannel(JpegXrPlane primary, int row, int channel)
    {
        var count = primary.MacroblockWidth * ChromaSide;
        var target = channel == 1 ? _fullU! : _fullV!;
        var previous = channel == 1 ? _previousU! : _previousV!;
        var source = primary.Row0[channel];
        for (var x = 0; x < count; x++)
        {
            for (var y = 0; y < ChromaSide; y++)
            {
                var b = ChromaSample(source, x, y);
                var a = WpfSample(primary, channel, row, previous, x, y - 1);
                var c = WpfSample(primary, channel, row, previous, x, y + 1);
                var d = WpfSample(primary, channel, row, previous, x, y + ChromaStep);
                target[Position(y * ChromaStep, x * ChromaStep)] = b;
                target[Position((y * ChromaStep) + 1, x * ChromaStep)] = CubicNumerator(a, b, c, d) >> FilterShift;
            }
        }

        CacheHorizontal(primary, channel, row, previous, target);
        for (var y = 1; y < FilterDivisor; y += ChromaStep)
        {
            for (var x = 0; x < count; x++)
            {
                var cy = y / ChromaStep;
                target[Position(y, (x * ChromaStep) + 1)] = (CubicNumerator(
                    BufferedHorizontal(primary, channel, row, (previous, target), x, cy - 1),
                    BufferedHorizontal(primary, channel, row, (previous, target), x, cy),
                    BufferedHorizontal(primary, channel, row, (previous, target), x, cy + 1),
                    BufferedHorizontal(primary, channel, row, (previous, target), x, cy + ChromaStep)) + (ChromaSide * FilterDivisor)) >> (FilterShift * ChromaStep);
            }
        }

        for (var x = 0; x < count; x++)
        {
            previous[x] = ChromaSample(source, x, ChromaLast);
        }

        for (var y = 0; y < FilterDivisor; y += ChromaStep)
        {
            for (var x = 0; x < count; x++)
            {
                var index = Position(y, (x * ChromaStep) + 1);
                target[index] = (target[index] + ChromaSide) >> FilterShift;
            }
        }
    }
}
