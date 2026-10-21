// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Describes how a geometry is stroked.</summary>
public sealed class Pen : Animatable
{
    /// <summary>Identifies the brush dependency property.</summary>
    public static readonly DependencyProperty BrushProperty = DependencyProperty.Register(nameof(Brush), typeof(Brush), typeof(Pen), new((object?)null));

    /// <summary>Identifies the thickness dependency property.</summary>
    public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register(nameof(Thickness), typeof(double), typeof(Pen), new(1.0));

    /// <summary>Identifies the start line cap dependency property.</summary>
    public static readonly DependencyProperty StartLineCapProperty = DependencyProperty.Register(nameof(StartLineCap), typeof(PenLineCap), typeof(Pen), new(PenLineCap.Flat), IsValidPenLineCap);

    /// <summary>Identifies the end line cap dependency property.</summary>
    public static readonly DependencyProperty EndLineCapProperty = DependencyProperty.Register(nameof(EndLineCap), typeof(PenLineCap), typeof(Pen), new(PenLineCap.Flat), IsValidPenLineCap);

    /// <summary>Identifies the dash cap dependency property.</summary>
    public static readonly DependencyProperty DashCapProperty = DependencyProperty.Register(nameof(DashCap), typeof(PenLineCap), typeof(Pen), new(PenLineCap.Square), IsValidPenLineCap);

    /// <summary>Identifies the line join dependency property.</summary>
    public static readonly DependencyProperty LineJoinProperty = DependencyProperty.Register(nameof(LineJoin), typeof(PenLineJoin), typeof(Pen), new(PenLineJoin.Miter), IsValidPenLineJoin);

    /// <summary>Identifies the miter limit dependency property.</summary>
    public static readonly DependencyProperty MiterLimitProperty = DependencyProperty.Register(nameof(MiterLimit), typeof(double), typeof(Pen), new(10.0));

    /// <summary>Identifies the dash style dependency property.</summary>
    public static readonly DependencyProperty DashStyleProperty = DependencyProperty.Register(nameof(DashStyle), typeof(DashStyle), typeof(Pen), new(DashStyles.Solid));

    /// <summary>Initializes a new instance of the <see cref="Pen"/> class.</summary>
    public Pen()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Pen"/> class using the specified brush and thickness.</summary>
    /// <param name="brush">The brush for this pen.</param>
    /// <param name="thickness">The thickness of this pen.</param>
    public Pen(Brush? brush, double thickness)
    {
        Brush = brush;
        Thickness = thickness;
    }

    /// <summary>Gets or sets the brush used to paint the stroke.</summary>
    public Brush? Brush
    {
        get => (Brush?)GetValue(BrushProperty);
        set => SetValue(BrushProperty, value);
    }

    /// <summary>Gets or sets the thickness of the stroke.</summary>
    public double Thickness
    {
        get => (double)GetValue(ThicknessProperty)!;
        set => SetValue(ThicknessProperty, value);
    }

    /// <summary>Gets or sets the cap applied to the start of the stroke.</summary>
    public PenLineCap StartLineCap
    {
        get => (PenLineCap)GetValue(StartLineCapProperty)!;
        set => SetValue(StartLineCapProperty, value);
    }

    /// <summary>Gets or sets the cap applied to the end of the stroke.</summary>
    public PenLineCap EndLineCap
    {
        get => (PenLineCap)GetValue(EndLineCapProperty)!;
        set => SetValue(EndLineCapProperty, value);
    }

    /// <summary>Gets or sets the cap applied to each dash.</summary>
    public PenLineCap DashCap
    {
        get => (PenLineCap)GetValue(DashCapProperty)!;
        set => SetValue(DashCapProperty, value);
    }

    /// <summary>Gets or sets the join applied where two strokes meet.</summary>
    public PenLineJoin LineJoin
    {
        get => (PenLineJoin)GetValue(LineJoinProperty)!;
        set => SetValue(LineJoinProperty, value);
    }

    /// <summary>Gets or sets the maximum ratio of miter length to stroke thickness.</summary>
    public double MiterLimit
    {
        get => (double)GetValue(MiterLimitProperty)!;
        set => SetValue(MiterLimitProperty, value);
    }

    /// <summary>Gets or sets the dash pattern for the stroke.</summary>
    public DashStyle DashStyle
    {
        get => (DashStyle)GetValue(DashStyleProperty)!;
        set => SetValue(DashStyleProperty, value);
    }

    /// <summary>Creates a mutable deep copy of this pen.</summary>
    /// <returns>The mutable copy.</returns>
    public new Pen Clone() => (Pen)base.Clone();

    /// <summary>Creates a mutable deep copy of the current effective values of this pen.</summary>
    /// <returns>The mutable current-value copy.</returns>
    public new Pen CloneCurrentValue() => (Pen)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new Pen();

    /// <summary>Validates the canonical line cap enumeration.</summary>
    /// <param name="value">The proposed value.</param>
    /// <returns>Whether the value names a line cap.</returns>
    private static bool IsValidPenLineCap(object? value) => value is PenLineCap.Flat or PenLineCap.Square or PenLineCap.Round or PenLineCap.Triangle;

    /// <summary>Validates the canonical join enumeration.</summary>
    /// <param name="value">The proposed value.</param>
    /// <returns>Whether the value names a line join.</returns>
    private static bool IsValidPenLineJoin(object? value) => value is PenLineJoin.Miter or PenLineJoin.Bevel or PenLineJoin.Round;
}
