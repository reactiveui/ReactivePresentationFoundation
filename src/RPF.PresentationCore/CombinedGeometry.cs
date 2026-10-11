// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Combines two geometries using a Boolean operation.</summary>
public sealed class CombinedGeometry : Geometry
{
    /// <summary>Identifies the Geometry1 dependency property.</summary>
    public static readonly DependencyProperty Geometry1Property = DependencyProperty.Register(
        nameof(Geometry1),
        typeof(Geometry),
        typeof(CombinedGeometry),
        new(Geometry.Empty));

    /// <summary>Identifies the Geometry2 dependency property.</summary>
    public static readonly DependencyProperty Geometry2Property = DependencyProperty.Register(
        nameof(Geometry2),
        typeof(Geometry),
        typeof(CombinedGeometry),
        new(Geometry.Empty));

    /// <summary>Identifies the GeometryCombineMode dependency property.</summary>
    public static readonly DependencyProperty GeometryCombineModeProperty = DependencyProperty.Register(
        nameof(GeometryCombineMode),
        typeof(GeometryCombineMode),
        typeof(CombinedGeometry),
        new(GeometryCombineMode.Union),
        static value => value is GeometryCombineMode.Union or GeometryCombineMode.Intersect or GeometryCombineMode.Xor or GeometryCombineMode.Exclude);

    /// <summary>Initializes a new instance of the <see cref="CombinedGeometry"/> class.</summary>
    public CombinedGeometry()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CombinedGeometry"/> class.</summary>
    /// <param name="geometry1">The first geometry.</param>
    /// <param name="geometry2">The second geometry.</param>
    public CombinedGeometry(Geometry geometry1, Geometry geometry2)
    {
        Geometry1 = geometry1;
        Geometry2 = geometry2;
    }

    /// <summary>Initializes a new instance of the <see cref="CombinedGeometry"/> class.</summary>
    /// <param name="geometryCombineMode">The operation to apply.</param>
    /// <param name="geometry1">The first geometry.</param>
    /// <param name="geometry2">The second geometry.</param>
    public CombinedGeometry(GeometryCombineMode geometryCombineMode, Geometry geometry1, Geometry geometry2)
    {
        GeometryCombineMode = geometryCombineMode;
        Geometry1 = geometry1;
        Geometry2 = geometry2;
    }

    /// <summary>Initializes a new instance of the <see cref="CombinedGeometry"/> class.</summary>
    /// <param name="geometryCombineMode">The operation to apply.</param>
    /// <param name="geometry1">The first geometry.</param>
    /// <param name="geometry2">The second geometry.</param>
    /// <param name="transform">The result transform.</param>
    public CombinedGeometry(GeometryCombineMode geometryCombineMode, Geometry geometry1, Geometry geometry2, Transform transform)
        : this(geometryCombineMode, geometry1, geometry2) => Transform = transform;

    /// <summary>Gets or sets the first input geometry.</summary>
    public Geometry Geometry1
    {
        get => (Geometry)GetValue(Geometry1Property)!;
        set => SetValue(Geometry1Property, value);
    }

    /// <summary>Gets or sets the second input geometry.</summary>
    public Geometry Geometry2
    {
        get => (Geometry)GetValue(Geometry2Property)!;
        set => SetValue(Geometry2Property, value);
    }

    /// <summary>Gets or sets the Boolean operation.</summary>
    public GeometryCombineMode GeometryCombineMode
    {
        get => (GeometryCombineMode)GetValue(GeometryCombineModeProperty)!;
        set => SetValue(GeometryCombineModeProperty, value);
    }

    /// <inheritdoc/>
    public override Rect Bounds
    {
        get
        {
            ReadPreamble();
            return GeometryAlgorithms.Bounds(GeometryAlgorithms.Flatten(this, StandardFlatteningTolerance, ToleranceType.Absolute));
        }
    }

    /// <inheritdoc/>
    public override bool IsEmpty()
    {
        ReadPreamble();
        return GeometryAlgorithms.Flatten(this, StandardFlatteningTolerance, ToleranceType.Absolute).Figures.Count == 0;
    }

    /// <inheritdoc/>
    public override bool MayHaveCurves()
    {
        ReadPreamble();
        return (Geometry1?.MayHaveCurves() ?? false) || (Geometry2?.MayHaveCurves() ?? false);
    }

    /// <inheritdoc/>
    public override double GetArea(double tolerance, ToleranceType type)
    {
        ReadPreamble();
        return GeometryAlgorithms.Area(GeometryAlgorithms.Flatten(this, tolerance, type));
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent copy.</returns>
    public new CombinedGeometry Clone() => (CombinedGeometry)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent copy.</returns>
    public new CombinedGeometry CloneCurrentValue() => (CombinedGeometry)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new CombinedGeometry();
}
