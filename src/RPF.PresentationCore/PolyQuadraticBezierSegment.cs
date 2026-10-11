// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Media;

/// <summary>Represents PolyQuadraticBezierSegment path data.</summary>
[ContentProperty(nameof(Points))]
public sealed class PolyQuadraticBezierSegment : PathSegment
{
    /// <summary>Identifies the Points dependency property.</summary>
    public static readonly DependencyProperty PointsProperty = DependencyProperty.Register(
        nameof(Points),
        typeof(PointCollection),
        typeof(PolyQuadraticBezierSegment),
        PropertyMetadata.CreateFreezableDefault(PointCollection.Empty));

    /// <summary>Initializes a new instance of the <see cref="PolyQuadraticBezierSegment"/> class.</summary>
    public PolyQuadraticBezierSegment()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PolyQuadraticBezierSegment"/> class.</summary>
    /// <param name="points">The points value.</param>
    /// <param name="isStroked">The isStroked value.</param>
    public PolyQuadraticBezierSegment(IEnumerable<Point> points, bool isStroked)
        : this()
    {
        Points = new(points);
        IsStroked = isStroked;
    }

    /// <summary>Initializes a new instance of the <see cref="PolyQuadraticBezierSegment"/> class.</summary>
    /// <param name="points">The control points and endpoints.</param>
    /// <param name="isStroked">Whether the segment is stroked.</param>
    /// <param name="isSmoothJoin">Whether joins to following segments are smooth.</param>
    internal PolyQuadraticBezierSegment(IEnumerable<Point> points, bool isStroked, bool isSmoothJoin)
        : this(points, isStroked) => IsSmoothJoin = isSmoothJoin;

    /// <summary>Gets or sets the Points value.</summary>
    public PointCollection Points
    {
        get => (PointCollection)GetValue(PointsProperty)!;
        set => SetValue(PointsProperty, value);
    }

    /// <summary>Creates an independent mutable copy.</summary>
    /// <returns>The copy.</returns>
    public new PolyQuadraticBezierSegment Clone() => (PolyQuadraticBezierSegment)base.Clone();

    /// <summary>Copies current property values.</summary>
    /// <returns>The copy.</returns>
    public new PolyQuadraticBezierSegment CloneCurrentValue() => (PolyQuadraticBezierSegment)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new PolyQuadraticBezierSegment();
}
