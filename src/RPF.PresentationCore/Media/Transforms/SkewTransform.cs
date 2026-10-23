// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Media;

/// <summary>Skews points about a center point by angles in degrees.</summary>
public sealed class SkewTransform : Transform
{
    /// <summary>Identifies the AngleX dependency property.</summary>
    public static readonly DependencyProperty AngleXProperty = DependencyProperty.Register(
        nameof(AngleX),
        typeof(double),
        typeof(SkewTransform),
        new(0D));

    /// <summary>Identifies the AngleY dependency property.</summary>
    public static readonly DependencyProperty AngleYProperty = DependencyProperty.Register(
        nameof(AngleY),
        typeof(double),
        typeof(SkewTransform),
        new(0D));

    /// <summary>Identifies the CenterX dependency property.</summary>
    public static readonly DependencyProperty CenterXProperty = DependencyProperty.Register(
        nameof(CenterX),
        typeof(double),
        typeof(SkewTransform),
        new(0D));

    /// <summary>Identifies the CenterY dependency property.</summary>
    public static readonly DependencyProperty CenterYProperty = DependencyProperty.Register(
        nameof(CenterY),
        typeof(double),
        typeof(SkewTransform),
        new(0D));

    /// <summary>Initializes a new instance of the <see cref="SkewTransform"/> class with no skew.</summary>
    public SkewTransform()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SkewTransform"/> class with skew angles about the origin.</summary>
    /// <param name="angleX">The horizontal skew angle in degrees.</param>
    /// <param name="angleY">The vertical skew angle in degrees.</param>
    public SkewTransform(double angleX, double angleY)
    {
        AngleX = angleX;
        AngleY = angleY;
    }

    /// <summary>Initializes a new instance of the <see cref="SkewTransform"/> class with skew angles about a center.</summary>
    /// <param name="angleX">The horizontal skew angle in degrees.</param>
    /// <param name="angleY">The vertical skew angle in degrees.</param>
    /// <param name="centerX">The horizontal center of skewing.</param>
    /// <param name="centerY">The vertical center of skewing.</param>
    public SkewTransform(double angleX, double angleY, double centerX, double centerY)
    {
        AngleX = angleX;
        AngleY = angleY;
        CenterX = centerX;
        CenterY = centerY;
    }

    /// <summary>Gets or sets the horizontal skew angle in degrees.</summary>
    public double AngleX { get => (double)GetValue(AngleXProperty)!; set => SetValue(AngleXProperty, value); }

    /// <summary>Gets or sets the vertical skew angle in degrees.</summary>
    public double AngleY { get => (double)GetValue(AngleYProperty)!; set => SetValue(AngleYProperty, value); }

    /// <summary>Gets or sets the horizontal center of skewing.</summary>
    public double CenterX { get => (double)GetValue(CenterXProperty)!; set => SetValue(CenterXProperty, value); }

    /// <summary>Gets or sets the vertical center of skewing.</summary>
    public double CenterY { get => (double)GetValue(CenterYProperty)!; set => SetValue(CenterYProperty, value); }

    /// <summary>Gets the matrix that represents this skew.</summary>
    public override Matrix Value
    {
        get
        {
            ReadPreamble();
            var matrix = Matrix.Identity;
            var angleX = AngleX;
            var angleY = AngleY;
            var centerX = CenterX;
            var centerY = CenterY;
            var hasCenter = centerX != 0 || centerY != 0;
            if (hasCenter)
            {
                matrix.Translate(-centerX, -centerY);
            }

            matrix.Skew(angleX, angleY);
            if (hasCenter)
            {
                matrix.Translate(centerX, centerY);
            }

            return matrix;
        }
    }

    /// <inheritdoc/>
    internal override bool IsIdentity => AngleX == 0 && AngleY == 0 && CanFreeze;

    /// <summary>Creates a mutable deep copy of this transformation with base values.</summary>
    /// <returns>The independent copy.</returns>
    public new SkewTransform Clone() => (SkewTransform)base.Clone();

    /// <summary>Creates a mutable deep copy of this transformation with current values.</summary>
    /// <returns>The independent copy.</returns>
    public new SkewTransform CloneCurrentValue() => (SkewTransform)base.CloneCurrentValue();

    /// <summary>Creates a new empty instance of this transformation.</summary>
    /// <returns>The new instance.</returns>
    protected override Freezable CreateInstanceCore() => new SkewTransform();
}
