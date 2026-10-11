// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Shapes;

/// <summary>Draws a open sequence of connected straight lines.</summary>
[System.Windows.Markup.ContentProperty(nameof(Points))]
public sealed class Polyline : Shape
{
    /// <summary>Identifies the Points dependency property.</summary>
    public static readonly DependencyProperty PointsProperty = DependencyProperty.Register(
        nameof(Points),
        typeof(PointCollection),
        typeof(Polyline),
        CreatePointsMetadata());

    /// <summary>Identifies the FillRule dependency property.</summary>
    public static readonly DependencyProperty FillRuleProperty = DependencyProperty.Register(
        nameof(FillRule),
        typeof(FillRule),
        typeof(Polyline),
        new FrameworkPropertyMetadata(FillRule.EvenOdd, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
        static value => value is FillRule.EvenOdd or FillRule.Nonzero);

    /// <summary>Gets or sets the vertices of the connected lines.</summary>
    [SuppressMessage("Design", "SST2305", Justification = "Retains the pinned WPF Polyline property type.")]
    public PointCollection Points
    {
        get => (PointCollection)GetValue(PointsProperty)!;
        set => SetValue(PointsProperty, value);
    }

    /// <summary>Gets or sets the rule used to determine the filled interior.</summary>
    public FillRule FillRule
    {
        get => (FillRule)GetValue(FillRuleProperty)!;
        set => SetValue(FillRuleProperty, value);
    }

    /// <summary>Gets whether there are vertices to draw.</summary>
    /// <returns>True when at least one vertex is present.</returns>
    internal override bool HasGeometry => Points is { Count: > 0 };

    /// <summary>Gets the connected line geometry defined by the current vertices.</summary>
    protected override Geometry DefiningGeometry
    {
        get
        {
            var geometry = new PathGeometry { FillRule = FillRule };
            var points = Points;
            if (points is null || points.Count == 0)
            {
                return geometry;
            }

            var figure = new PathFigure { StartPoint = points[0], IsClosed = false };
            geometry.Figures.Add(figure);
            if (points.Count == 1)
            {
                return geometry;
            }

            figure.Segments.Add(CreateSegment(points));
            return geometry;
        }
    }

    /// <summary>Copies the vertices following the figure start into a segment.</summary>
    /// <param name="points">The current vertices.</param>
    /// <returns>The connected line segment.</returns>
    private static PolyLineSegment CreateSegment(PointCollection points)
    {
        var segment = new PolyLineSegment();
        for (var index = 1; index < points.Count; index++)
        {
            segment.Points.Add(points[index]);
        }

        return segment;
    }

    /// <summary>Creates layout metadata with an owned mutable default collection.</summary>
    /// <returns>The metadata containing the frozen collection prototype.</returns>
    private static FrameworkPropertyMetadata CreatePointsMetadata()
    {
        var points = new PointCollection();
        points.Freeze();
        var metadata = new FrameworkPropertyMetadata
        {
            AffectsMeasure = true,
            AffectsRender = true,
        };
        metadata.SetDefaultFrom(PropertyMetadata.CreateFreezableDefault(points));
        return metadata;
    }
}
