// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Media;

/// <summary>Represents PolyBezierSegment path data.</summary>
[ContentProperty(nameof(Points))]
public sealed class PolyBezierSegment : PathSegment
{
    /// <summary>Identifies the Points dependency property.</summary>
    public static readonly DependencyProperty PointsProperty = DependencyProperty.Register(
        nameof(Points),
        typeof(PointCollection),
        typeof(PolyBezierSegment),
        PropertyMetadata.CreateFreezableDefault(PointCollection.Empty));

    /// <summary>Initializes a new instance of the <see cref="PolyBezierSegment"/> class.</summary>
    public PolyBezierSegment()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PolyBezierSegment"/> class.</summary>
    /// <param name="points">The points value.</param>
    /// <param name="isStroked">The isStroked value.</param>
    public PolyBezierSegment(IEnumerable<Point> points, bool isStroked)
        : this()
    {
        Points = new(points);
        IsStroked = isStroked;
    }

    /// <summary>Initializes a new instance of the <see cref="PolyBezierSegment"/> class.</summary>
    /// <param name="points">The control points and endpoints.</param>
    /// <param name="isStroked">Whether the segment is stroked.</param>
    /// <param name="isSmoothJoin">Whether joins to following segments are smooth.</param>
    internal PolyBezierSegment(IEnumerable<Point> points, bool isStroked, bool isSmoothJoin)
        : this(points, isStroked) => IsSmoothJoin = isSmoothJoin;

    /// <summary>Gets or sets the Points value.</summary>
    public PointCollection Points
    {
        get => (PointCollection)GetValue(PointsProperty)!;
        set => SetValue(PointsProperty, value);
    }

    /// <summary>Creates an independent mutable copy.</summary>
    /// <returns>The copy.</returns>
    public new PolyBezierSegment Clone() => (PolyBezierSegment)base.Clone();

    /// <summary>Copies current property values.</summary>
    /// <returns>The copy.</returns>
    public new PolyBezierSegment CloneCurrentValue() => (PolyBezierSegment)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new PolyBezierSegment();
}
