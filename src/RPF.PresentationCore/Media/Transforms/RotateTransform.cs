// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Media;

/// <summary>Rotates points about a center point by an angle in degrees.</summary>
public sealed class RotateTransform : Transform
{
    /// <summary>Identifies the Angle dependency property.</summary>
    public static readonly DependencyProperty AngleProperty = DependencyProperty.Register(
        nameof(Angle),
        typeof(double),
        typeof(RotateTransform),
        new(0D));

    /// <summary>Identifies the CenterX dependency property.</summary>
    public static readonly DependencyProperty CenterXProperty = DependencyProperty.Register(
        nameof(CenterX),
        typeof(double),
        typeof(RotateTransform),
        new(0D));

    /// <summary>Identifies the CenterY dependency property.</summary>
    public static readonly DependencyProperty CenterYProperty = DependencyProperty.Register(
        nameof(CenterY),
        typeof(double),
        typeof(RotateTransform),
        new(0D));

    /// <summary>Initializes a new instance of the <see cref="RotateTransform"/> class with no rotation.</summary>
    public RotateTransform()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RotateTransform"/> class with an angle about the origin.</summary>
    /// <param name="angle">The angle in degrees.</param>
    public RotateTransform(double angle) => Angle = angle;

    /// <summary>Initializes a new instance of the <see cref="RotateTransform"/> class with an angle about a center.</summary>
    /// <param name="angle">The angle in degrees.</param>
    /// <param name="centerX">The horizontal center of rotation.</param>
    /// <param name="centerY">The vertical center of rotation.</param>
    public RotateTransform(double angle, double centerX, double centerY)
    {
        Angle = angle;
        CenterX = centerX;
        CenterY = centerY;
    }

    /// <summary>Gets or sets the rotation angle in degrees.</summary>
    public double Angle { get => (double)GetValue(AngleProperty)!; set => SetValue(AngleProperty, value); }

    /// <summary>Gets or sets the horizontal center of rotation.</summary>
    public double CenterX { get => (double)GetValue(CenterXProperty)!; set => SetValue(CenterXProperty, value); }

    /// <summary>Gets or sets the vertical center of rotation.</summary>
    public double CenterY { get => (double)GetValue(CenterYProperty)!; set => SetValue(CenterYProperty, value); }

    /// <summary>Gets the matrix that represents this rotation.</summary>
    public override Matrix Value
    {
        get
        {
            var matrix = Matrix.Identity;
            matrix.RotateAt(Angle, CenterX, CenterY);
            return matrix;
        }
    }

    /// <inheritdoc/>
    internal override bool IsIdentity => Angle == 0 && CanFreeze;

    /// <summary>Creates a mutable deep copy of this transformation with base values.</summary>
    /// <returns>The independent copy.</returns>
    public new RotateTransform Clone() => (RotateTransform)base.Clone();

    /// <summary>Creates a mutable deep copy of this transformation with current values.</summary>
    /// <returns>The independent copy.</returns>
    public new RotateTransform CloneCurrentValue() => (RotateTransform)base.CloneCurrentValue();

    /// <summary>Creates a new empty instance of this transformation.</summary>
    /// <returns>The new instance.</returns>
    protected override Freezable CreateInstanceCore() => new RotateTransform();
}
