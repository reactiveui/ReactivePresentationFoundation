// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Scales coordinates around a center.</summary>
public sealed class ScaleTransform3D : AffineTransform3D
{
    /// <summary>Identifies the ScaleX dependency property.</summary>
    public static readonly DependencyProperty ScaleXProperty = DependencyProperty.Register(
        nameof(ScaleX),
        typeof(double),
        typeof(ScaleTransform3D),
        new(1.0));

    /// <summary>Identifies the ScaleY dependency property.</summary>
    public static readonly DependencyProperty ScaleYProperty = DependencyProperty.Register(
        nameof(ScaleY),
        typeof(double),
        typeof(ScaleTransform3D),
        new(1.0));

    /// <summary>Identifies the ScaleZ dependency property.</summary>
    public static readonly DependencyProperty ScaleZProperty = DependencyProperty.Register(
        nameof(ScaleZ),
        typeof(double),
        typeof(ScaleTransform3D),
        new(1.0));

    /// <summary>Identifies the CenterX dependency property.</summary>
    public static readonly DependencyProperty CenterXProperty = DependencyProperty.Register(
        nameof(CenterX),
        typeof(double),
        typeof(ScaleTransform3D),
        new(0.0));

    /// <summary>Identifies the CenterY dependency property.</summary>
    public static readonly DependencyProperty CenterYProperty = DependencyProperty.Register(
        nameof(CenterY),
        typeof(double),
        typeof(ScaleTransform3D),
        new(0.0));

    /// <summary>Identifies the CenterZ dependency property.</summary>
    public static readonly DependencyProperty CenterZProperty = DependencyProperty.Register(
        nameof(CenterZ),
        typeof(double),
        typeof(ScaleTransform3D),
        new(0.0));

    /// <summary>Initializes a new instance of the <see cref="ScaleTransform3D"/> class.</summary>
    public ScaleTransform3D()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ScaleTransform3D"/> class.</summary>
    /// <param name="scaleX">The scale x value.</param>
    /// <param name="scaleY">The scale y value.</param>
    /// <param name="scaleZ">The scale z value.</param>
    public ScaleTransform3D(double scaleX, double scaleY, double scaleZ)
        : this(scaleX, scaleY, scaleZ, 0, 0, 0)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ScaleTransform3D"/> class.</summary>
    /// <param name="scaleX">The scale x value.</param>
    /// <param name="scaleY">The scale y value.</param>
    /// <param name="scaleZ">The scale z value.</param>
    /// <param name="centerX">The center x value.</param>
    /// <param name="centerY">The center y value.</param>
    /// <param name="centerZ">The center z value.</param>
    public ScaleTransform3D(double scaleX, double scaleY, double scaleZ, double centerX, double centerY, double centerZ)
    {
        ScaleX = scaleX;
        ScaleY = scaleY;
        ScaleZ = scaleZ;
        CenterX = centerX;
        CenterY = centerY;
        CenterZ = centerZ;
    }

    /// <summary>Initializes a new instance of the <see cref="ScaleTransform3D"/> class.</summary>
    /// <param name="scale">The component scaling factors.</param>
    public ScaleTransform3D(Vector3D scale)
        : this(scale.X, scale.Y, scale.Z)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ScaleTransform3D"/> class.</summary>
    /// <param name="scale">The component scaling factors.</param>
    /// <param name="center">The rotation or scaling center.</param>
    public ScaleTransform3D(Vector3D scale, Point3D center)
        : this(scale.X, scale.Y, scale.Z, center.X, center.Y, center.Z)
    {
    }

    /// <summary>Gets or sets the ScaleX value.</summary>
    public double ScaleX
    {
        get => (double)GetValue(ScaleXProperty)!;
        set => SetValue(ScaleXProperty, value);
    }

    /// <summary>Gets or sets the ScaleY value.</summary>
    public double ScaleY
    {
        get => (double)GetValue(ScaleYProperty)!;
        set => SetValue(ScaleYProperty, value);
    }

    /// <summary>Gets or sets the ScaleZ value.</summary>
    public double ScaleZ
    {
        get => (double)GetValue(ScaleZProperty)!;
        set => SetValue(ScaleZProperty, value);
    }

    /// <summary>Gets or sets the CenterX value.</summary>
    public double CenterX
    {
        get => (double)GetValue(CenterXProperty)!;
        set => SetValue(CenterXProperty, value);
    }

    /// <summary>Gets or sets the CenterY value.</summary>
    public double CenterY
    {
        get => (double)GetValue(CenterYProperty)!;
        set => SetValue(CenterYProperty, value);
    }

    /// <summary>Gets or sets the CenterZ value.</summary>
    public double CenterZ
    {
        get => (double)GetValue(CenterZProperty)!;
        set => SetValue(CenterZProperty, value);
    }

    /// <inheritdoc/>
    public override Matrix3D Value
    {
        get
        {
            var matrix = Matrix3D.Identity;
            matrix.ScaleAt(new(ScaleX, ScaleY, ScaleZ), new(CenterX, CenterY, CenterZ));
            return matrix;
        }
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new ScaleTransform3D Clone() => (ScaleTransform3D)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new ScaleTransform3D CloneCurrentValue() => (ScaleTransform3D)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new ScaleTransform3D();
}
