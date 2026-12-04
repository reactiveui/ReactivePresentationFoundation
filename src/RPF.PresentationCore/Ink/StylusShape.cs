// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/StylusShape.cs.
using System.Windows.Media;
using MS.Internal.Ink;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Describes the shape of a stylus tip, which a stroke is drawn with.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "WPF exposes an abstract stylus shape base whose contract is supplied by the framework.")]
public abstract class StylusShape
{
    /// <summary>The factor that turns a size into the distance from the centre to an edge.</summary>
    private const double HalfSize = 0.5;

    /// <summary>The number of degrees of a full turn.</summary>
    private const double FullTurn = 360;

    /// <summary>The number of vertices of a rectangle.</summary>
    private const int RectangleVertexCount = 4;

    /// <summary>The third vertex of a rectangle.</summary>
    private const int ThirdVertex = 2;

    /// <summary>The fourth vertex of a rectangle.</summary>
    private const int FourthVertex = 3;

    /// <summary>The factor that makes a cubic Bezier approximate a quarter of an ellipse.</summary>
    private const double ArcAsBezier = 0.5522847498307933984;

    /// <summary>The number of control points of the Bezier contour of an ellipse.</summary>
    private const int EllipseControlPointCount = 12;

    /// <summary>The width of the tip.</summary>
    private readonly double _width;

    /// <summary>The height of the tip.</summary>
    private readonly double _height;

    /// <summary>The rotation of the tip in degrees.</summary>
    private readonly double _rotation;

    /// <summary>The vertices of a rectangular tip, or null for an ellipse.</summary>
    private readonly Point[] _vertices;

    /// <summary>The transform that the drawing attributes apply to the tip.</summary>
    private Matrix _transform = Matrix.Identity;

    /// <summary>Initializes a new instance of the <see cref="StylusShape"/> class.</summary>
    /// <param name="tip">The kind of the tip.</param>
    /// <param name="width">The width of the shape.</param>
    /// <param name="height">The height of the shape.</param>
    /// <param name="rotation">The rotation of the shape in degrees.</param>
    internal StylusShape(StylusTip tip, double width, double height, double rotation)
    {
        ValidateSize(width, DrawingAttributes.MinWidth, DrawingAttributes.MaxWidth, nameof(width));
        ValidateSize(height, DrawingAttributes.MinHeight, DrawingAttributes.MaxHeight, nameof(height));
        ValidateSize(rotation, double.MinValue, double.MaxValue, nameof(rotation));

        if (!Enum.IsDefined(tip))
        {
            throw new ArgumentOutOfRangeException(nameof(tip));
        }

        _width = width;
        _height = height;
        _rotation = rotation == 0 ? 0 : rotation % FullTurn;
        _vertices = tip == StylusTip.Rectangle ? ComputeRectangleVertices(width, height, _rotation) : null;
    }

    /// <summary>Gets the width of the shape.</summary>
    public double Width => _width;

    /// <summary>Gets the height of the shape.</summary>
    public double Height => _height;

    /// <summary>Gets the rotation of the shape in degrees.</summary>
    public double Rotation => _rotation;

    /// <summary>Gets or sets the transform that the drawing attributes apply to the tip.</summary>
    internal Matrix Transform
    {
        get => _transform;
        set => _transform = value;
    }

    /// <summary>Gets a value indicating whether the tip is an ellipse.</summary>
    internal bool IsEllipse => _vertices is null;

    /// <summary>Gets a value indicating whether the tip is a polygon.</summary>
    internal bool IsPolygon => _vertices is not null;

    /// <summary>Gets the bounding box of the untransformed tip around its centre.</summary>
    internal Rect BoundingBox
    {
        get
        {
            if (_vertices is null)
            {
                return new(-(_width * HalfSize), -(_height * HalfSize), _width, _height);
            }

            var bounds = Rect.Empty;
            foreach (var vertex in _vertices)
            {
                bounds.Union(vertex);
            }

            return bounds;
        }
    }

    /// <summary>Gets the vertices of the tip as vectors from its centre, which are the corners of a rectangle or the Bezier control points of an ellipse.</summary>
    /// <returns>The vectors.</returns>
    internal Vector[] GetVerticesAsVectors()
    {
        if (_vertices is null)
        {
            var controlPoints = GetBezierControlPoints();
            var bezierVectors = new Vector[controlPoints.Length];
            for (var i = 0; i < bezierVectors.Length; i++)
            {
                bezierVectors[i] = (Vector)controlPoints[i];
            }

            return bezierVectors;
        }

        var vertices = new Vector[_vertices.Length];
        if (_transform.IsIdentity)
        {
            for (var i = 0; i < vertices.Length; i++)
            {
                vertices[i] = (Vector)_vertices[i];
            }

            return vertices;
        }

        for (var i = 0; i < vertices.Length; i++)
        {
            vertices[i] = _transform.Transform((Vector)_vertices[i]);
        }

        FixCounterClockwiseVertices(vertices);
        return vertices;
    }

    /// <summary>Checks that a size is a finite number within a range.</summary>
    /// <param name="value">The size.</param>
    /// <param name="min">The smallest permitted size.</param>
    /// <param name="max">The largest permitted size.</param>
    /// <param name="name">The name of the parameter.</param>
    private static void ValidateSize(double value, double min, double max, string name)
    {
        if (!double.IsNaN(value) && !double.IsInfinity(value) && value >= min && value <= max)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(name);
    }

    /// <summary>Reverses the vertices when the transform turned them counter-clockwise.</summary>
    /// <param name="vertices">The four vertices of the transformed rectangle.</param>
    private static void FixCounterClockwiseVertices(Vector[] vertices)
    {
        var previous = (Point)vertices[RectangleVertexCount - 1];
        var counterClockwise = 0;
        for (var i = 0; i < RectangleVertexCount; i++)
        {
            var vertex = (Point)vertices[i];
            var edge = vertex - previous;
            var determinant = Vector.Determinant(edge, (Point)vertices[(i + 1) % RectangleVertexCount] - vertex);
            if (determinant < 0)
            {
                counterClockwise++;
            }

            previous = vertex;
        }

        if (counterClockwise != RectangleVertexCount)
        {
            return;
        }

        (vertices[0], vertices[FourthVertex]) = (vertices[FourthVertex], vertices[0]);
        (vertices[1], vertices[ThirdVertex]) = (vertices[ThirdVertex], vertices[1]);
    }

    /// <summary>Computes the corners of a rectangular tip around its centre.</summary>
    /// <param name="width">The width of the rectangle.</param>
    /// <param name="height">The height of the rectangle.</param>
    /// <param name="rotation">The rotation of the rectangle in degrees.</param>
    /// <returns>The four corners, starting at the top left.</returns>
    private static Point[] ComputeRectangleVertices(double width, double height, double rotation)
    {
        var topLeft = new Point(-(width * HalfSize), -(height * HalfSize));
        Point[] vertices =
        [
            topLeft,
            topLeft + new Vector(width, 0),
            topLeft + new Vector(width, height),
            topLeft + new Vector(0, height),
        ];
        if (DoubleUtil.IsZero(rotation))
        {
            return vertices;
        }

        var rotationTransform = Matrix.Identity;
        rotationTransform.Rotate(rotation);
        rotationTransform.Transform(vertices);
        return vertices;
    }

    /// <summary>Gets the Bezier control points of the contour of an elliptical tip, after its rotation and transform.</summary>
    /// <returns>The twelve control points, starting at the left of the ellipse.</returns>
    private Point[] GetBezierControlPoints()
    {
        var radiusX = _width * HalfSize;
        var radiusY = _height * HalfSize;
        var borderX = radiusX * ArcAsBezier;
        var borderY = radiusY * ArcAsBezier;
        Point[] controlPoints =
        [
            new(-radiusX, -borderY),
            new(-borderX, -radiusY),
            new(0, -radiusY),
            new(borderX, -radiusY),
            new(radiusX, -borderY),
            new(radiusX, 0),
            new(radiusX, borderY),
            new(borderX, radiusY),
            new(0, radiusY),
            new(-borderX, radiusY),
            new(-radiusX, borderY),
            new(-radiusX, 0),
        ];
        var matrix = Matrix.Identity;
        if (!DoubleUtil.IsZero(_rotation))
        {
            matrix.Rotate(_rotation);
        }

        if (!_transform.IsIdentity)
        {
            matrix *= _transform;
        }

        if (!matrix.IsIdentity)
        {
            for (var i = 0; i < EllipseControlPointCount; i++)
            {
                controlPoints[i] = matrix.Transform(controlPoints[i]);
            }
        }

        return controlPoints;
    }
}

#nullable restore annotations
