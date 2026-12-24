// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.ArcBounds.Benchmarks;

/// <summary>Measures uncached elliptical arc bounds through the public geometry API.</summary>
public class ArcBoundsBenchmarks
{
    /// <summary>The initial horizontal coordinate.</summary>
    private const int StartX = -2;

    /// <summary>The final horizontal coordinate.</summary>
    private const int EndX = 7;

    /// <summary>The final vertical coordinate.</summary>
    private const int EndY = 4;

    /// <summary>The horizontal ellipse radius.</summary>
    private const int RadiusX = 2;

    /// <summary>The shared input whose bounds are recalculated on each invocation.</summary>
    private PathGeometry _path = null!;

    /// <summary>Gets or sets the number of undersized arcs in the path.</summary>
    [Params(1, 32)]
    public int Arcs { get; set; }

    /// <summary>Creates a path whose radii must expand to fit each chord.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var figures = new PathFigure[Arcs];
        for (var index = 0; index < figures.Length; index++)
        {
            figures[index] = new(
                new Point(StartX, 1),
                [new ArcSegment(new Point(EndX, EndY), new Size(RadiusX, 1), 0, false, SweepDirection.Clockwise, true)],
                false);
        }

        _path = new(figures);
        _ = Bounds();
    }

    /// <summary>Calculates every arc conversion and cubic extremum.</summary>
    /// <returns>The public path bounds.</returns>
    [Benchmark]
    public Rect Bounds() => _path.Bounds;
}
