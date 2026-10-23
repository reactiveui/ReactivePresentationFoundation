// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations
namespace System.Windows.Media;

/// <summary>Describes a complex shape composed of connected figures and segments.</summary>
[System.Windows.Markup.ContentProperty(nameof(Figures))]
public sealed class PathGeometry : Geometry
{
    /// <summary>Identifies the FillRule dependency property.</summary>
    public static readonly DependencyProperty FillRuleProperty = DependencyProperty.Register(
        nameof(FillRule),
        typeof(FillRule),
        typeof(PathGeometry),
        new(FillRule.EvenOdd),
        static value => value is FillRule.EvenOdd or FillRule.Nonzero);

    /// <summary>Identifies the Figures dependency property.</summary>
    public static readonly DependencyProperty FiguresProperty = DependencyProperty.Register(
        nameof(Figures),
        typeof(PathFigureCollection),
        typeof(PathGeometry),
        PropertyMetadata.CreateFreezableDefault(CreateDefaultFigures()));

    /// <summary>Initializes a new instance of the <see cref="PathGeometry"/> class.</summary>
    public PathGeometry()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PathGeometry"/> class.</summary>
    /// <param name="figures">The figures to retain.</param>
    public PathGeometry(IEnumerable<PathFigure> figures)
        : this(figures, FillRule.EvenOdd, Transform.Identity)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PathGeometry"/> class.</summary>
    /// <param name="figures">The figures to retain.</param>
    /// <param name="fillRule">The fill rule.</param>
    /// <param name="transform">The transform applied to the path.</param>
    public PathGeometry(IEnumerable<PathFigure> figures, FillRule fillRule, Transform transform)
    {
        ArgumentNullException.ThrowIfNull(figures);
        Figures = new(figures);
        FillRule = fillRule;
        Transform = transform;
    }

    /// <summary>Gets or sets the fill rule used to determine the interior of this path.</summary>
    public FillRule FillRule
    {
        get => (FillRule)GetValue(FillRuleProperty)!;
        set => SetValue(FillRuleProperty, value);
    }

    /// <summary>Gets or sets the figures that describe this path.</summary>
    public PathFigureCollection Figures
    {
        get => (PathFigureCollection)GetValue(FiguresProperty)!;
        set => SetValue(FiguresProperty, value);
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

    /// <summary>Creates a path geometry with the same shape as the specified geometry.</summary>
    /// <param name="geometry">The source geometry.</param>
    /// <returns>A path geometry representing the source shape, or null for a null source.</returns>
    public static PathGeometry CreateFromGeometry(Geometry geometry)
    {
        return geometry switch
        {
            null => null!,
            PathGeometry path => path.CloneCurrentValue(),
            LineGeometry line => CopyLine(line),
            EllipseGeometry ellipse => EllipsePathConversion.Create(ellipse),
            RectangleGeometry rectangle => RectanglePathConversion.Create(rectangle),
            StreamGeometry stream => CopyStream(stream),
            _ => GeometryAlgorithms.Flatten(geometry, StandardFlatteningTolerance, ToleranceType.Absolute),
        };
    }

    /// <inheritdoc/>
    public override bool IsEmpty()
    {
        ReadPreamble();
        return Figures is null || Figures.Count == 0;
    }

    /// <inheritdoc/>
    public override bool MayHaveCurves()
    {
        ReadPreamble();
        if (Figures is null)
        {
            return false;
        }

        foreach (var figure in Figures)
        {
            if (figure.MayHaveCurves())
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets a point and tangent at a fraction of the path's total length.</summary>
    /// <param name="progress">A fraction of the total path length.</param>
    /// <param name="point">Receives the point at that location.</param>
    /// <param name="tangent">Receives the tangent at that location.</param>
    public void GetPointAtFractionLength(double progress, out Point point, out Point tangent)
    {
        ReadPreamble();
        if (IsEmpty())
        {
            point = default;
            tangent = default;
            return;
        }

        if (!double.IsFinite(progress))
        {
            throw new ArgumentOutOfRangeException(nameof(progress));
        }

        GeometryAlgorithms.GetPointAtFractionLength(this, progress, out point, out tangent);
    }

    /// <summary>Adds a geometry's figures to this path.</summary>
    /// <param name="geometry">The geometry to append.</param>
    public void AddGeometry(Geometry geometry)
    {
        ArgumentNullException.ThrowIfNull(geometry);
        if (geometry.IsEmpty())
        {
            return;
        }

        WritePreamble();
        var path = GeometryAlgorithms.Flatten(geometry, StandardFlatteningTolerance, ToleranceType.Absolute);
        Figures ??= new();
        foreach (var figure in path.Figures)
        {
            Figures.Add(figure.Clone());
        }

        WritePostscript();
    }

    /// <summary>Removes all figures from this path.</summary>
    public void Clear()
    {
        WritePreamble();
        Figures?.Clear();
        WritePostscript();
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent copy.</returns>
    public new PathGeometry Clone() => (PathGeometry)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent copy.</returns>
    public new PathGeometry CloneCurrentValue() => (PathGeometry)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new PathGeometry();

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1181", Justification = "WPF declares OnChanged on PathGeometry; retain its protected API placement.")]
    protected override void OnChanged() => base.OnChanged();

    /// <summary>Creates the frozen prototype used for per-path default figures.</summary>
    /// <returns>The immutable empty figure collection.</returns>
    private static PathFigureCollection CreateDefaultFigures()
    {
        var figures = new PathFigureCollection();
        figures.Freeze();
        return figures;
    }

    /// <summary>Copies a line while preserving its local coordinates and separate transform.</summary>
    /// <param name="line">The source line.</param>
    /// <returns>The independent unclosed path.</returns>
#nullable enable annotations
    private static PathGeometry CopyLine(LineGeometry line)
    {
        PathGeometry path = new();
        path.Figures.Add(new(line.StartPoint, [new LineSegment(line.EndPoint, true)], false));
        Transform? transform = line.Transform;
        if (transform?.Value.IsIdentity == false)
        {
            path.Transform = transform.Clone();
        }

        return path;
    }

    /// <summary>Copies stream figures while retaining curve segment data.</summary>
    /// <param name="stream">The source stream.</param>
    /// <returns>The independent path geometry.</returns>
    private static PathGeometry CopyStream(StreamGeometry stream)
    {
        var path = stream.GetPathGeometry().CloneCurrentValue();
        path.Transform = stream.Transform?.CloneCurrentValue();
        return path;
    }
#nullable disable annotations
}
