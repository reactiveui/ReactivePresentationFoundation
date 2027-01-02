// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.HitTesting.Benchmarks;

/// <summary>Exercises retained rectangle boundaries and subtree pruning.</summary>
public class VisualHitBenchmarks
{
    /// <summary>The row of transformed children.</summary>
    private readonly ContainerVisual _root = new();

    /// <summary>The target of the boundary queries.</summary>
    private readonly DrawingVisual _edge = new();

    /// <summary>The reusable rectangle query.</summary>
    private readonly GeometryHitTestParameters _geometry = new(new RectangleGeometry(new(1, 0.25, 1, 1)));

    /// <summary>The reusable point query.</summary>
    private readonly PointHitTestParameters _point = new(new(1, 1));

    /// <summary>Creates a unit square and a row of transformed, clipped siblings.</summary>
    [GlobalSetup]
    public void Setup()
    {
        const int Scale = 2;
        const int Count = 16;
        const int Spacing = 4;
        Draw(_edge);
        for (var i = 1; i <= Count; i++)
        {
            var visual = new DrawingVisual
            {
                Offset = new(i * Spacing, 0),
                Transform = new ScaleTransform(Scale, Scale),
                Clip = new RectangleGeometry(new(0, 0, 1, 1)),
            };
            Draw(visual);
            _ = _root.Children.Add(visual);
        }
    }

    /// <summary>Queries the common rectangle edge.</summary>
    [Benchmark]
    public void GeometryEdge() => VisualTreeHelper.HitTest(_edge, null, Stop, _geometry);

    /// <summary>Tests a point on the drawing.</summary>
    [Benchmark]
    public void PointHit() => VisualTreeHelper.HitTest(_edge, null, Stop, _point);

    /// <summary>Tests a rectangle outside the row.</summary>
    [Benchmark]
    public void GeometryMiss() => VisualTreeHelper.HitTest(_root, null, Stop, _geometry);

    /// <summary>Tests a point outside the row.</summary>
    [Benchmark]
    public void PointMiss() => VisualTreeHelper.HitTest(_root, null, Stop, _point);

    /// <summary>Stops on the first hit.</summary>
    /// <param name="result">The reported hit.</param>
    /// <returns>The stop instruction.</returns>
    private static HitTestResultBehavior Stop(HitTestResult result) => HitTestResultBehavior.Stop;

    /// <summary>Records a unit square.</summary>
    /// <param name="visual">The drawing to populate.</param>
    private static void Draw(DrawingVisual visual)
    {
        using var context = visual.RenderOpen();
        context.DrawRectangle(Brushes.Red, null, new(0, 0, 1, 1));
    }
}
