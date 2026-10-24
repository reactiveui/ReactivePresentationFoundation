// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
using System;
using System.Windows;
using System.Windows.Media;

namespace RpfDrawingVisualProbe;

/// <summary>Exercises retained containers and real geometry queries under JIT and Native AOT.</summary>
internal static class Program
{
    private static void Main()
    {
        var parent = new DrawingVisual();
        using (var drawing = parent.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.Red, null!, new(0, 0, 10, 10));
        }

        var child = new DrawingVisual { Offset = new(12, 0), Transform = new ScaleTransform(2, 2) };
        using (var drawing = child.RenderOpen())
        {
            drawing.DrawGeometry(Brushes.Blue, null!, new EllipseGeometry(new Rect(0, 0, 4, 4)));
        }

        _ = parent.Children.Add(null!);
        _ = parent.Children.Add(child);
        Require(parent.ContentBounds == new Rect(0, 0, 10, 10), "own retained bounds");
        Require(parent.DescendantBounds == new Rect(0, 0, 20, 10), "combined transformed bounds");
        Require(ReferenceEquals(parent.HitTest(new(16, 4))?.VisualHit, child), "transformed point hit");
        Require(parent.HitTest(new(12.1, 0.1)) is null, "ellipse corner excludes bounds-only hits");
        GeometryHitTestResult? result = null;
        parent.HitTest(null, hit =>
        {
            result = hit as GeometryHitTestResult;
            return HitTestResultBehavior.Stop;
        }, new GeometryHitTestParameters(new RectangleGeometry(new(15, 3, 2, 2))));
        Require(ReferenceEquals(result?.VisualHit, child), "child-local geometry traversal");
        Require(result?.IntersectionDetail != IntersectionDetail.Empty, "actual curved geometry intersection");
        parent.Clip = new RectangleGeometry(new(0, 0, 18, 10));
        Require(parent.HitTest(new(19, 4)) is null, "parent clip prunes descendants");
        Console.WriteLine("drawingvisual-container-geometry: PASS");
    }

    private static void Require(bool condition, string operation)
    {
        if (!condition)
        {
            throw new InvalidOperationException(operation);
        }
    }
}
