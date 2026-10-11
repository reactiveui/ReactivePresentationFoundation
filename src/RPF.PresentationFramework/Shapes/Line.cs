// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Shapes;

/// <summary>Draws a straight line between two points.</summary>
public sealed class Line : Shape
{
    /// <summary>Identifies the X1 dependency property.</summary>
    public static readonly DependencyProperty X1Property = DependencyProperty.Register(
        nameof(X1),
        typeof(double),
        typeof(Line),
        new FrameworkPropertyMetadata(DefaultCoordinate, CoordinateOptions),
        IsFiniteCoordinate);

    /// <summary>Identifies the X2 dependency property.</summary>
    public static readonly DependencyProperty X2Property = DependencyProperty.Register(
        nameof(X2),
        typeof(double),
        typeof(Line),
        new FrameworkPropertyMetadata(DefaultCoordinate, CoordinateOptions),
        IsFiniteCoordinate);

    /// <summary>Identifies the Y1 dependency property.</summary>
    public static readonly DependencyProperty Y1Property = DependencyProperty.Register(
        nameof(Y1),
        typeof(double),
        typeof(Line),
        new FrameworkPropertyMetadata(DefaultCoordinate, CoordinateOptions),
        IsFiniteCoordinate);

    /// <summary>Identifies the Y2 dependency property.</summary>
    public static readonly DependencyProperty Y2Property = DependencyProperty.Register(
        nameof(Y2),
        typeof(double),
        typeof(Line),
        new FrameworkPropertyMetadata(DefaultCoordinate, CoordinateOptions),
        IsFiniteCoordinate);

    /// <summary>The default coordinate for either endpoint.</summary>
    private const double DefaultCoordinate = 0D;

    /// <summary>The layout and rendering invalidation flags for endpoint changes.</summary>
    private const FrameworkPropertyMetadataOptions CoordinateOptions = FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender;

    /// <summary>Gets or sets the horizontal coordinate of the start point.</summary>
    [System.ComponentModel.TypeConverter(typeof(LengthConverter))]
    public double X1
    {
        get => (double)GetValue(X1Property)!;
        set => SetValue(X1Property, value);
    }

    /// <summary>Gets or sets the horizontal coordinate of the end point.</summary>
    [System.ComponentModel.TypeConverter(typeof(LengthConverter))]
    public double X2
    {
        get => (double)GetValue(X2Property)!;
        set => SetValue(X2Property, value);
    }

    /// <summary>Gets or sets the vertical coordinate of the start point.</summary>
    [System.ComponentModel.TypeConverter(typeof(LengthConverter))]
    public double Y1
    {
        get => (double)GetValue(Y1Property)!;
        set => SetValue(Y1Property, value);
    }

    /// <summary>Gets or sets the vertical coordinate of the end point.</summary>
    [System.ComponentModel.TypeConverter(typeof(LengthConverter))]
    public double Y2
    {
        get => (double)GetValue(Y2Property)!;
        set => SetValue(Y2Property, value);
    }

    /// <summary>Gets the line segment connecting the current endpoints.</summary>
    protected override Geometry DefiningGeometry => new LineGeometry(new(X1, Y1), new(X2, Y2));

    /// <summary>Determines whether an endpoint coordinate is finite.</summary>
    /// <param name="value">The proposed coordinate.</param>
    /// <returns>True when the coordinate is a finite double.</returns>
    private static bool IsFiniteCoordinate(object? value) => value is double coordinate && double.IsFinite(coordinate);
}
