// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Describes a line segment as geometric content.</summary>
public sealed class LineGeometry : Geometry
{
    /// <summary>Identifies the start point dependency property.</summary>
    public static readonly DependencyProperty StartPointProperty = DependencyProperty.Register(
        nameof(StartPoint),
        typeof(Point),
        typeof(LineGeometry),
        new(default(Point)));

    /// <summary>Identifies the end point dependency property.</summary>
    public static readonly DependencyProperty EndPointProperty = DependencyProperty.Register(
        nameof(EndPoint),
        typeof(Point),
        typeof(LineGeometry),
        new(default(Point)));

    /// <summary>Initializes a new instance of the <see cref="LineGeometry"/> class.</summary>
    public LineGeometry()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LineGeometry"/> class.</summary>
    /// <param name="startPoint">The start point.</param>
    /// <param name="endPoint">The end point.</param>
    public LineGeometry(Point startPoint, Point endPoint)
    {
        StartPoint = startPoint;
        EndPoint = endPoint;
    }

    /// <summary>Initializes a new instance of the <see cref="LineGeometry"/> class with a transform.</summary>
    /// <param name="startPoint">The start point.</param>
    /// <param name="endPoint">The end point.</param>
    /// <param name="transform">The transform applied to the geometry.</param>
    public LineGeometry(Point startPoint, Point endPoint, Transform transform)
        : this(startPoint, endPoint) => Transform = transform;

    /// <summary>Gets or sets the start point.</summary>
    public Point StartPoint
    {
        get => (Point)GetValue(StartPointProperty)!;
        set => SetValue(StartPointProperty, value);
    }

    /// <summary>Gets or sets the end point.</summary>
    public Point EndPoint
    {
        get => (Point)GetValue(EndPointProperty)!;
        set => SetValue(EndPointProperty, value);
    }

    /// <inheritdoc/>
    public override Rect Bounds
    {
        get
        {
            ReadPreamble();
            var startPoint = StartPoint;
            var endPoint = EndPoint;
            var transform = Transform;
            if (transform is not null)
            {
                startPoint = transform.Value.Transform(startPoint);
                endPoint = transform.Value.Transform(endPoint);
            }

            return new(startPoint, endPoint);
        }
    }

    /// <inheritdoc/>
    public override bool IsEmpty() => false;

    /// <inheritdoc/>
    public override bool MayHaveCurves() => false;

    /// <inheritdoc/>
    public override double GetArea(double tolerance, ToleranceType type)
    {
        ReadPreamble();
        return 0;
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new LineGeometry Clone() => (LineGeometry)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new LineGeometry CloneCurrentValue() => (LineGeometry)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new LineGeometry();
}
