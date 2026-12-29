// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Media;

/// <summary>Defines shareable two-dimensional geometric content.</summary>
[TypeConverter(typeof(GeometryConverter))]
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
[ValueSerializer(typeof(Converters.GeometryValueSerializer))]
public abstract class Geometry : Animatable, IFormattable
{
    /// <summary>Identifies the transform applied to the geometry.</summary>
    public static readonly DependencyProperty TransformProperty = DependencyProperty.Register(
        nameof(Transform),
        typeof(Transform),
        typeof(Geometry),
        new(CreateIdentity()));

    /// <summary>The canonical absolute curve approximation error.</summary>
    private const double DefaultFlatteningTolerance = 0.25;

    /// <summary>Initializes a new instance of the <see cref="Geometry"/> class.</summary>
    internal Geometry()
    {
    }

    /// <summary>Gets an immutable geometry containing no figures.</summary>
    public static Geometry Empty { get; } = CreateEmpty();

    /// <summary>Gets the default absolute flattening tolerance.</summary>
    public static double StandardFlatteningTolerance => DefaultFlatteningTolerance;

    /// <summary>Gets the axis-aligned bounds of the geometry.</summary>
    public virtual Rect Bounds => CalculateBounds();

    /// <summary>Gets or sets the transform applied to the geometry.</summary>
    public Transform? Transform { get => (Transform?)GetValue(TransformProperty); set => SetValue(TransformProperty, value); }

    /// <summary>Parses WPF path markup.</summary>
    /// <param name="source">The invariant path markup.</param>
    /// <returns>The parsed geometry.</returns>
    public static Geometry Parse(string source) => StreamGeometry.FromPath(GeometryPathParser.Parse(source));

    /// <summary>Combines the filled regions of two geometries.</summary>
    /// <param name="geometry1">The first region.</param>
    /// <param name="geometry2">The second region.</param>
    /// <param name="mode">The Boolean operation.</param>
    /// <param name="transform">The output transform.</param>
    /// <returns>The combined region.</returns>
    public static PathGeometry Combine(Geometry geometry1, Geometry geometry2, GeometryCombineMode mode, Transform? transform) =>
        Combine(geometry1, geometry2, mode, transform, StandardFlatteningTolerance, ToleranceType.Absolute);

    /// <summary>Combines the filled regions using the specified flattening tolerance.</summary>
    /// <param name="geometry1">The first region.</param>
    /// <param name="geometry2">The second region.</param>
    /// <param name="mode">The Boolean operation.</param>
    /// <param name="transform">The output transform.</param>
    /// <param name="tolerance">The flattening tolerance.</param>
    /// <param name="type">The tolerance interpretation.</param>
    /// <returns>The combined region.</returns>
    public static PathGeometry Combine(Geometry geometry1, Geometry geometry2, GeometryCombineMode mode, Transform? transform, double tolerance, ToleranceType type)
    {
        ArgumentNullException.ThrowIfNull(geometry1);
        ArgumentNullException.ThrowIfNull(geometry2);
        var result = GeometryAlgorithms.Combine(geometry1, geometry2, mode, tolerance, type);
        result.Transform = transform;
        return result;
    }

    /// <summary>Determines whether there are no geometric segments.</summary>
    /// <returns>Whether this geometry is empty.</returns>
    public abstract bool IsEmpty();

    /// <summary>Determines whether curved segments may occur.</summary>
    /// <returns>Whether curves may occur.</returns>
    public abstract bool MayHaveCurves();

    /// <summary>Determines whether a transform must be serialized.</summary>
    /// <returns>Whether the transform is nonidentity.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeTransform() => Transform is { } transform && !transform.IsIdentity;

    /// <summary>Computes the filled area.</summary>
    /// <returns>The area in square device-independent units.</returns>
    public double GetArea() => GetArea(StandardFlatteningTolerance, ToleranceType.Absolute);

    /// <summary>Computes the filled area using the specified tolerance.</summary>
    /// <param name="tolerance">The flattening tolerance.</param>
    /// <param name="type">The tolerance interpretation.</param>
    /// <returns>The filled area.</returns>
    public virtual double GetArea(double tolerance, ToleranceType type) => GeometryAlgorithms.Area(GetFlattenedPathGeometry(tolerance, type));

    /// <summary>Tests a point against the fill.</summary>
    /// <param name="hitPoint">The point.</param>
    /// <returns>Whether the fill contains the point.</returns>
    public bool FillContains(Point hitPoint) => FillContains(hitPoint, StandardFlatteningTolerance, ToleranceType.Absolute);

    /// <summary>Tests a point against the fill using the specified tolerance.</summary>
    /// <param name="hitPoint">The point.</param>
    /// <param name="tolerance">The flattening tolerance.</param>
    /// <param name="type">The tolerance interpretation.</param>
    /// <returns>Whether the fill contains the point.</returns>
    public bool FillContains(Point hitPoint, double tolerance, ToleranceType type) =>
        TryFillContainsWithoutFlattening(hitPoint, out var contains)
            ? contains
            : GeometryAlgorithms.Contains(GetFlattenedPathGeometry(tolerance, type), hitPoint);

    /// <summary>Tests whether this fill contains another fill.</summary>
    /// <param name="geometry">The tested region.</param>
    /// <returns>Whether the tested region is contained.</returns>
    public bool FillContains(Geometry geometry) => FillContains(geometry, StandardFlatteningTolerance, ToleranceType.Absolute);

    /// <summary>Tests whether this fill contains another fill.</summary>
    /// <param name="geometry">The tested region.</param>
    /// <param name="tolerance">The flattening tolerance.</param>
    /// <param name="type">The tolerance interpretation.</param>
    /// <returns>Whether the tested region is contained.</returns>
    public bool FillContains(Geometry geometry, double tolerance, ToleranceType type) => FillContainsWithDetail(geometry, tolerance, type) == IntersectionDetail.FullyContains;

    /// <summary>Classifies the intersection with another fill.</summary>
    /// <param name="geometry">The tested region.</param>
    /// <returns>The intersection classification.</returns>
    public IntersectionDetail FillContainsWithDetail(Geometry geometry) => FillContainsWithDetail(geometry, StandardFlatteningTolerance, ToleranceType.Absolute);

    /// <summary>Classifies the intersection with another fill.</summary>
    /// <param name="geometry">The tested region.</param>
    /// <param name="tolerance">The flattening tolerance.</param>
    /// <param name="type">The tolerance interpretation.</param>
    /// <returns>The intersection classification.</returns>
    public virtual IntersectionDetail FillContainsWithDetail(Geometry geometry, double tolerance, ToleranceType type) => GeometryAlgorithms.Detail(this, geometry, tolerance, type);

    /// <summary>Tests a point against the stroke.</summary>
    /// <param name="pen">The stroke pen.</param>
    /// <param name="hitPoint">The tested point.</param>
    /// <returns>Whether the stroke contains the point.</returns>
    public bool StrokeContains(Pen pen, Point hitPoint) => StrokeContains(pen, hitPoint, StandardFlatteningTolerance, ToleranceType.Absolute);

    /// <summary>Tests a point against the stroke.</summary>
    /// <param name="pen">The stroke pen.</param>
    /// <param name="hitPoint">The tested point.</param>
    /// <param name="tolerance">The flattening tolerance.</param>
    /// <param name="type">The tolerance interpretation.</param>
    /// <returns>Whether the stroke contains the point.</returns>
    public bool StrokeContains(Pen pen, Point hitPoint, double tolerance, ToleranceType type) => pen is not null && GetWidenedPathGeometry(pen, tolerance, type).FillContains(hitPoint);

    /// <summary>Classifies an intersection with the stroke.</summary>
    /// <param name="pen">The stroke pen.</param>
    /// <param name="geometry">The tested fill.</param>
    /// <returns>The intersection classification.</returns>
    public IntersectionDetail StrokeContainsWithDetail(Pen pen, Geometry geometry) => StrokeContainsWithDetail(pen, geometry, StandardFlatteningTolerance, ToleranceType.Absolute);

    /// <summary>Classifies an intersection with the stroke.</summary>
    /// <param name="pen">The stroke pen.</param>
    /// <param name="geometry">The tested fill.</param>
    /// <param name="tolerance">The flattening tolerance.</param>
    /// <param name="type">The tolerance interpretation.</param>
    /// <returns>The intersection classification.</returns>
    public IntersectionDetail StrokeContainsWithDetail(Pen pen, Geometry geometry, double tolerance, ToleranceType type) =>
        GetWidenedPathGeometry(pen, tolerance, type).FillContainsWithDetail(geometry, tolerance, type);

    /// <summary>Computes bounds including a stroke.</summary>
    /// <param name="pen">The stroke pen.</param>
    /// <returns>The rendered bounds.</returns>
    public Rect GetRenderBounds(Pen pen) => GetRenderBounds(pen, StandardFlatteningTolerance, ToleranceType.Absolute);

    /// <summary>Computes bounds including a stroke.</summary>
    /// <param name="pen">The stroke pen.</param>
    /// <param name="tolerance">The flattening tolerance.</param>
    /// <param name="type">The tolerance interpretation.</param>
    /// <returns>The rendered bounds.</returns>
    public virtual Rect GetRenderBounds(Pen pen, double tolerance, ToleranceType type)
    {
        var bounds = Bounds;
        if (pen?.Brush is null || pen.Thickness == 0)
        {
            return bounds;
        }

        if (this is RectangleGeometry or EllipseGeometry && Transform?.Value.IsIdentity != false)
        {
            const double DiameterScale = 2;
            var radius = Math.Abs(pen.Thickness) / DiameterScale;
            return Rect.Inflate(bounds, radius, radius);
        }

        return Rect.Union(bounds, GetWidenedPathGeometry(pen, tolerance, type).Bounds);
    }

    /// <summary>Approximates curves with line segments.</summary>
    /// <returns>The flattened path.</returns>
    public PathGeometry GetFlattenedPathGeometry() => GetFlattenedPathGeometry(StandardFlatteningTolerance, ToleranceType.Absolute);

    /// <summary>Approximates curves with line segments.</summary>
    /// <param name="tolerance">The flattening tolerance.</param>
    /// <param name="type">The tolerance interpretation.</param>
    /// <returns>The flattened path.</returns>
    public virtual PathGeometry GetFlattenedPathGeometry(double tolerance, ToleranceType type)
    {
        ReadPreamble();
        return GeometryAlgorithms.Flatten(this, tolerance, type);
    }

    /// <summary>Converts the stroke into a filled path.</summary>
    /// <param name="pen">The stroke pen.</param>
    /// <returns>The stroke outline.</returns>
    public PathGeometry GetWidenedPathGeometry(Pen pen) => GetWidenedPathGeometry(pen, StandardFlatteningTolerance, ToleranceType.Absolute);

    /// <summary>Converts the stroke into a filled path.</summary>
    /// <param name="pen">The stroke pen.</param>
    /// <param name="tolerance">The flattening tolerance.</param>
    /// <param name="type">The tolerance interpretation.</param>
    /// <returns>The stroke outline.</returns>
    public virtual PathGeometry GetWidenedPathGeometry(Pen pen, double tolerance, ToleranceType type) => GeometryAlgorithms.Widen(GetFlattenedPathGeometry(tolerance, type), pen);

    /// <summary>Removes redundant interior boundaries.</summary>
    /// <returns>The fill outline.</returns>
    public PathGeometry GetOutlinedPathGeometry() => GetOutlinedPathGeometry(StandardFlatteningTolerance, ToleranceType.Absolute);

    /// <summary>Removes redundant interior boundaries.</summary>
    /// <param name="tolerance">The flattening tolerance.</param>
    /// <param name="type">The tolerance interpretation.</param>
    /// <returns>The fill outline.</returns>
    public virtual PathGeometry GetOutlinedPathGeometry(double tolerance, ToleranceType type) => GeometryAlgorithms.Outline(GetFlattenedPathGeometry(tolerance, type));

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new Geometry Clone() => (Geometry)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new Geometry CloneCurrentValue() => (Geometry)base.CloneCurrentValue();

    /// <inheritdoc/>
    public override string ToString() => ToString(CultureInfo.CurrentCulture);

    /// <summary>Formats the geometry as path markup.</summary>
    /// <param name="provider">The numeric culture.</param>
    /// <returns>The path markup.</returns>
    public string ToString(IFormatProvider? provider) => GeometryAlgorithms.Format(GetSerializationPath(), null, provider);

    /// <summary>Calculates bounds for geometries using the default public accessor.</summary>
    /// <returns>The bounds of the geometry.</returns>
    internal virtual Rect CalculateBounds() => GeometryAlgorithms.Bounds(GetFlattenedPathGeometry());

    /// <summary>Tests a point against the fill exactly as its flattened contour would, when the geometry can do so without flattening.</summary>
    /// <param name="hitPoint">The point.</param>
    /// <param name="contains">Receives whether the fill contains the point.</param>
    /// <returns>Whether the point was tested; when false, the caller tests the flattened contour.</returns>
    internal virtual bool TryFillContainsWithoutFlattening(Point hitPoint, out bool contains)
    {
        contains = false;
        return false;
    }

    /// <summary>Determines whether this geometry permits scalar path serialization.</summary>
    /// <returns>Whether the figure, stroke, and transform policies allow path text.</returns>
    internal bool CanSerializeToString()
    {
        if (this is not StreamGeometry || ShouldSerializeTransform())
        {
            return false;
        }

        foreach (var figure in GetSerializationPath().Figures)
        {
            if (!figure.IsFilled)
            {
                return false;
            }

            foreach (var segment in figure.Segments)
            {
                if (!segment.IsStroked)
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>Creates the shared immutable identity transform.</summary>
    /// <returns>The identity transform.</returns>
    private static Transform CreateIdentity()
    {
        var value = Media.Transform.Identity;
        value.Freeze();
        return value;
    }

    /// <summary>Creates the shared empty geometry.</summary>
    /// <returns>The frozen empty path.</returns>
    private static StreamGeometry CreateEmpty()
    {
        var value = new StreamGeometry();
        value.Freeze();
        return value;
    }

    /// <inheritdoc/>
    string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => GeometryAlgorithms.Format(GetSerializationPath(), format, formatProvider);

    /// <summary>Gets path data while retaining curve commands for scalar serialization.</summary>
    /// <returns>The serializable path representation.</returns>
    private PathGeometry GetSerializationPath() => this switch
    {
        PathGeometry path => path,
        StreamGeometry stream => stream.GetPathGeometry(),
        _ => GetFlattenedPathGeometry(),
    };
}
