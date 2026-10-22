// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
// Adapted from dotnet/wpf v10.0.13 RectangleGeometry.cs.
namespace System.Windows.Media;

/// <summary>Creates WPF-compatible path data for rectangle geometries.</summary>
internal static class RectanglePathConversion
{
    /// <summary>The per-axis radius clamp factor.</summary>
    private const double Half = 0.5;

    /// <summary>The WPF quarter-ellipse cubic control factor.</summary>
    private const double BezierCoefficient = 0.5522847498307933984;

    /// <summary>Creates a path geometry with the source rectangle's path data.</summary>
    /// <param name="rectangle">The rectangle geometry to convert.</param>
    /// <returns>An independent path with current local points and a separately cloned transform.</returns>
    internal static PathGeometry Create(RectangleGeometry rectangle)
    {
        ArgumentNullException.ThrowIfNull(rectangle);

        var path = new PathGeometry();
        var transform = rectangle.Transform;
        if (transform?.Value.IsIdentity == false)
        {
            path.Transform = transform.Clone();
        }

        var rect = rectangle.Rect;
        if (rect.IsEmpty)
        {
            return path;
        }

        var radiusX = rectangle.RadiusX;
        var radiusY = rectangle.RadiusY;
        if (radiusX == 0 || radiusY == 0)
        {
            path.Figures.Add(new(
                rect.TopLeft,
                [new PolyLineSegment([rect.TopRight, rect.BottomRight, rect.BottomLeft], true)],
                true));
            return path;
        }

        radiusX = Math.Min(rect.Width * Half, Math.Abs(radiusX));
        radiusY = Math.Min(rect.Height * Half, Math.Abs(radiusY));
        var bezierX = (1 - BezierCoefficient) * radiusX;
        var bezierY = (1 - BezierCoefficient) * radiusY;
        var x = rect.X;
        var y = rect.Y;
        var right = rect.Right;
        var bottom = rect.Bottom;

        PathSegment[] segments =
        [
            new BezierSegment(new(x, y + bezierY), new(x + bezierX, y), new(x + radiusX, y), true, false),
            new LineSegment(new(right - radiusX, y), true, false),
            new BezierSegment(new(right - bezierX, y), new(right, y + bezierY), new(right, y + radiusY), true, false),
            new LineSegment(new(right, bottom - radiusY), true, false),
            new BezierSegment(new(right, bottom - bezierY), new(right - bezierX, bottom), new(right - radiusX, bottom), true, false),
            new LineSegment(new(x + radiusX, bottom), true, false),
            new BezierSegment(new(x + bezierX, bottom), new(x, bottom - bezierY), new(x, bottom - radiusY), true, false),
        ];
        path.Figures.Add(new(new(x, y + radiusY), segments, true));
        return path;
    }
}
