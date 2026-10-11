// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;

#nullable disable annotations

namespace System.Windows.Media;

/// <summary>Represents a connected sequence of path segments.</summary>
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
[ContentProperty(nameof(Segments))]
public sealed class PathFigure : Animatable, IFormattable
{
    /// <summary>Identifies the StartPoint dependency property.</summary>
    public static readonly DependencyProperty StartPointProperty = DependencyProperty.Register(
        nameof(StartPoint),
        typeof(Point),
        typeof(PathFigure),
        new(default(Point)));

    /// <summary>Identifies the Segments dependency property.</summary>
    public static readonly DependencyProperty SegmentsProperty = DependencyProperty.Register(
        nameof(Segments),
        typeof(PathSegmentCollection),
        typeof(PathFigure),
        PropertyMetadata.CreateFreezableDefault(CreateDefaultSegments()));

    /// <summary>Identifies the IsClosed dependency property.</summary>
    public static readonly DependencyProperty IsClosedProperty = DependencyProperty.Register(
        nameof(IsClosed),
        typeof(bool),
        typeof(PathFigure),
        new(false));

    /// <summary>Identifies the IsFilled dependency property.</summary>
    public static readonly DependencyProperty IsFilledProperty = DependencyProperty.Register(
        nameof(IsFilled),
        typeof(bool),
        typeof(PathFigure),
        new(true));

    /// <summary>The minimum point count of a cubic segment.</summary>
    private const int CubicPointCount = 3;

    /// <summary>The minimum point count of a quadratic segment.</summary>
    private const int QuadraticPointCount = 2;

    /// <summary>Initializes a new instance of the <see cref="PathFigure"/> class.</summary>
    public PathFigure()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PathFigure"/> class.</summary>
    /// <param name="start">The start point.</param>
    /// <param name="segments">The path segments.</param>
    /// <param name="closed">Whether the figure is closed.</param>
    public PathFigure(Point start, IEnumerable<PathSegment> segments, bool closed)
        : this()
    {
        ArgumentNullException.ThrowIfNull(segments);
        StartPoint = start;
        foreach (var segment in segments)
        {
            Segments.Add(segment);
        }

        IsClosed = closed;
    }

    /// <summary>Gets or sets the figure's starting point.</summary>
    public Point StartPoint
    {
        get => (Point)GetValue(StartPointProperty)!;
        set => SetValue(StartPointProperty, value);
    }

    /// <summary>Gets or sets the figure's path segments.</summary>
    public PathSegmentCollection Segments
    {
        get => (PathSegmentCollection)GetValue(SegmentsProperty)!;
        set => SetValue(SegmentsProperty, value);
    }

    /// <summary>Gets or sets whether the figure is closed.</summary>
    public bool IsClosed
    {
        get => (bool)GetValue(IsClosedProperty)!;
        set => SetValue(IsClosedProperty, value);
    }

    /// <summary>Gets or sets whether the figure contributes to the filled area.</summary>
    public bool IsFilled
    {
        get => (bool)GetValue(IsFilledProperty)!;
        set => SetValue(IsFilledProperty, value);
    }

    /// <summary>Creates an independent mutable copy.</summary>
    /// <returns>The copy.</returns>
    public new PathFigure Clone() => (PathFigure)base.Clone();

    /// <summary>Copies current property values.</summary>
    /// <returns>The copy.</returns>
    public new PathFigure CloneCurrentValue() => (PathFigure)base.CloneCurrentValue();

    /// <summary>Approximates the figure using straight line segments.</summary>
    /// <returns>An independent figure containing line segments.</returns>
    public PathFigure GetFlattenedPathFigure() => GetFlattenedPathFigure(Geometry.StandardFlatteningTolerance, ToleranceType.Absolute);

    /// <summary>Approximates the figure using straight line segments at the specified tolerance.</summary>
    /// <param name="tolerance">The maximum approximation error.</param>
    /// <param name="type">Whether the tolerance is absolute or relative.</param>
    /// <returns>An independent figure containing line segments.</returns>
    public PathFigure GetFlattenedPathFigure(double tolerance, ToleranceType type)
    {
        ReadPreamble();
        var figures = GeometryAlgorithms.Flatten(new PathGeometry([CloneCurrentValue()]), tolerance, type).Figures;
        return figures.Count switch
        {
            0 => new(),
            1 => figures[0],
            _ => throw new InvalidOperationException("Flattening a path figure returned more than one figure."),
        };
    }

    /// <summary>Determines whether this figure contains curved segments.</summary>
    /// <returns>Whether at least one segment may be curved.</returns>
    public bool MayHaveCurves()
    {
        ReadPreamble();
        PathSegmentCollection segments = Segments;
        if (segments is null)
        {
            return false;
        }

        foreach (var segment in segments)
        {
            if (segment switch
            {
                LineSegment or PolyLineSegment => false,
                PolyBezierSegment cubic => cubic.Points is { Count: >= CubicPointCount },
                PolyQuadraticBezierSegment quadratic => quadratic.Points is { Count: >= QuadraticPointCount },
                _ => true,
            })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Formats the figure using the current culture.</summary>
    /// <returns>The path markup.</returns>
    public override string ToString() => ToString(CultureInfo.CurrentCulture);

    /// <summary>Formats the figure using the specified culture.</summary>
    /// <param name="provider">The numeric format provider.</param>
    /// <returns>The path markup.</returns>
    public string ToString(IFormatProvider provider) => ((IFormattable)this).ToString(null, provider);

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "WPF names this explicit IFormattable implementation parameter provider.")]
    string IFormattable.ToString(string format, IFormatProvider provider) => ConvertToString(format, provider);

    /// <summary>Formats the original segment commands without approximating curves.</summary>
    /// <param name="format">The numeric format.</param>
    /// <param name="provider">The numeric format provider.</param>
    /// <returns>The path markup.</returns>
#nullable enable annotations
    internal string ConvertToString(string? format, IFormatProvider? provider)
    {
        ReadPreamble();
        var separator = NumberFormatInfo.GetInstance(provider).NumberDecimalSeparator == "," ? ";" : ",";
        var text = new StringBuilder("M");
        AppendPoint(text, StartPoint, format, provider, separator);
        PathSegmentCollection segments = Segments;
        if (segments is not null)
        {
            foreach (var segment in segments)
            {
                AppendSegment(text, segment, format, provider, separator);
            }
        }

        if (IsClosed)
        {
            _ = text.Append('z');
        }

        return text.ToString();
    }

#nullable disable annotations
    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new PathFigure();

    /// <summary>Creates the frozen prototype used for per-figure default segments.</summary>
    /// <returns>The immutable empty segment collection.</returns>
#nullable enable annotations
    private static PathSegmentCollection CreateDefaultSegments()
    {
        var segments = new PathSegmentCollection();
        segments.Freeze();
        return segments;
    }

    /// <summary>Appends a segment using its corresponding path command.</summary>
    /// <param name="text">The destination.</param>
    /// <param name="segment">The segment to format.</param>
    /// <param name="format">The numeric format.</param>
    /// <param name="provider">The numeric format provider.</param>
    /// <param name="separator">The coordinate separator.</param>
    private static void AppendSegment(StringBuilder text, PathSegment segment, string? format, IFormatProvider? provider, string separator)
    {
        if (segment is ArcSegment arc)
        {
            AppendArc(text, arc, format, provider, separator);
            return;
        }

        (char Command, IEnumerable<Point>? Points, bool EmitEmpty) data = segment switch
        {
            LineSegment line => ('L', [line.Point], false),
            BezierSegment curve => ('C', [curve.Point1, curve.Point2, curve.Point3], false),
            QuadraticBezierSegment curve => ('Q', [curve.Point1, curve.Point2], false),
            PolyLineSegment poly => ('L', poly.Points, false),
            PolyBezierSegment poly => ('C', poly.Points, true),
            PolyQuadraticBezierSegment poly => ('Q', poly.Points, true),
            _ => ('\0', null, false),
        };
        if (data.Command == '\0' || data.Points is null || (!data.EmitEmpty && data.Points.TryGetNonEnumeratedCount(out var count) && count == 0))
        {
            return;
        }

        _ = text.Append(data.Command);
        AppendPoints(text, data.Points, format, provider, separator);
    }

    /// <summary>Appends the radii, rotation, flags and endpoint of an elliptical arc.</summary>
    /// <param name="text">The destination.</param>
    /// <param name="arc">The arc to format.</param>
    /// <param name="format">The numeric format.</param>
    /// <param name="provider">The numeric format provider.</param>
    /// <param name="separator">The coordinate separator.</param>
    private static void AppendArc(StringBuilder text, ArcSegment arc, string? format, IFormatProvider? provider, string separator)
    {
        _ = text.Append('A');
        AppendPoint(text, new(arc.Size.Width, arc.Size.Height), format, provider, separator);
        _ = text.Append(' ').Append(arc.RotationAngle.ToString(format, provider)).Append(' ')
            .Append(arc.IsLargeArc ? '1' : '0').Append(' ')
            .Append(arc.SweepDirection == SweepDirection.Clockwise ? '1' : '0').Append(' ');
        AppendPoint(text, arc.Point, format, provider, separator);
    }

    /// <summary>Appends a sequence of coordinate pairs.</summary>
    /// <param name="text">The destination.</param>
    /// <param name="points">The coordinates.</param>
    /// <param name="format">The numeric format.</param>
    /// <param name="provider">The numeric format provider.</param>
    /// <param name="separator">The coordinate separator.</param>
    private static void AppendPoints(StringBuilder text, IEnumerable<Point> points, string? format, IFormatProvider? provider, string separator)
    {
        var first = true;
        foreach (var point in points)
        {
            if (!first)
            {
                _ = text.Append(' ');
            }

            AppendPoint(text, point, format, provider, separator);
            first = false;
        }
    }

    /// <summary>Appends a coordinate pair.</summary>
    /// <param name="text">The destination.</param>
    /// <param name="point">The coordinates.</param>
    /// <param name="format">The numeric format.</param>
    /// <param name="provider">The numeric format provider.</param>
    /// <param name="separator">The coordinate separator.</param>
    private static void AppendPoint(StringBuilder text, Point point, string? format, IFormatProvider? provider, string separator) =>
        _ = text.Append(point.X.ToString(format, provider)).Append(separator).Append(point.Y.ToString(format, provider));
#nullable disable annotations
}
