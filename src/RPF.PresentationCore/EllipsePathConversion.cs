// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
// Adapted from dotnet/wpf v10.0.13 EllipseGeometry.cs.
namespace System.Windows.Media;

/// <summary>Creates the native cubic path representation of an ellipse.</summary>
internal static class EllipsePathConversion
{
    /// <summary>The WPF quarter-ellipse cubic control factor.</summary>
    private const double BezierCoefficient = 0.5522847498307933984;

    /// <summary>Copies the current ellipse coordinates into an independent cubic path.</summary>
    /// <param name="ellipse">The source ellipse.</param>
    /// <returns>The mutable path with a separately cloned transform.</returns>
    internal static PathGeometry Create(EllipseGeometry ellipse)
    {
        Point center = ellipse.Center;
        double radiusX = Math.Abs(ellipse.RadiusX);
        double radiusY = Math.Abs(ellipse.RadiusY);
        double controlX = radiusX * BezierCoefficient;
        double controlY = radiusY * BezierCoefficient;
        double x = center.X;
        double y = center.Y;
        Point[] controls =
        [
            new(x + radiusX, y + controlY), new(x + controlX, y + radiusY), new(x, y + radiusY),
            new(x - controlX, y + radiusY), new(x - radiusX, y + controlY), new(x - radiusX, y),
            new(x - radiusX, y - controlY), new(x - controlX, y - radiusY), new(x, y - radiusY),
            new(x + controlX, y - radiusY), new(x + radiusX, y - controlY), new(x + radiusX, y),
        ];
        PolyBezierSegment segment = new(controls, true) { IsSmoothJoin = true };
        PathFigure figure = new(new(x + radiusX, y), [segment], true);
        PathGeometry path = new([figure]);
        Transform? transform = ellipse.Transform;
        if (transform?.Value.IsIdentity == false)
        {
            path.Transform = transform.Clone();
        }

        return path;
    }
}
