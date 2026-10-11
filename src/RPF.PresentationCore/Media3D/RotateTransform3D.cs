// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Applies a rotation around a center.</summary>
public sealed class RotateTransform3D : AffineTransform3D
{
    /// <summary>Identifies the Rotation dependency property.</summary>
    public static readonly DependencyProperty RotationProperty = DependencyProperty.Register(
        nameof(Rotation),
        typeof(Rotation3D),
        typeof(RotateTransform3D),
        new(Rotation3D.Identity));

    /// <summary>Identifies the CenterX dependency property.</summary>
    public static readonly DependencyProperty CenterXProperty = DependencyProperty.Register(
        nameof(CenterX),
        typeof(double),
        typeof(RotateTransform3D),
        new(0.0));

    /// <summary>Identifies the CenterY dependency property.</summary>
    public static readonly DependencyProperty CenterYProperty = DependencyProperty.Register(
        nameof(CenterY),
        typeof(double),
        typeof(RotateTransform3D),
        new(0.0));

    /// <summary>Identifies the CenterZ dependency property.</summary>
    public static readonly DependencyProperty CenterZProperty = DependencyProperty.Register(
        nameof(CenterZ),
        typeof(double),
        typeof(RotateTransform3D),
        new(0.0));

    /// <summary>Initializes a new instance of the <see cref="RotateTransform3D"/> class.</summary>
    public RotateTransform3D()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RotateTransform3D"/> class.</summary>
    /// <param name="rotation">The shared rotation resource.</param>
    public RotateTransform3D(Rotation3D rotation) => Rotation = rotation;

    /// <summary>Initializes a new instance of the <see cref="RotateTransform3D"/> class.</summary>
    /// <param name="rotation">The shared rotation resource.</param>
    /// <param name="center">The rotation or scaling center.</param>
    public RotateTransform3D(Rotation3D rotation, Point3D center)
        : this(rotation, center.X, center.Y, center.Z)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RotateTransform3D"/> class.</summary>
    /// <param name="rotation">The shared rotation resource.</param>
    /// <param name="centerX">The center x value.</param>
    /// <param name="centerY">The center y value.</param>
    /// <param name="centerZ">The center z value.</param>
    public RotateTransform3D(Rotation3D rotation, double centerX, double centerY, double centerZ)
    {
        Rotation = rotation;
        CenterX = centerX;
        CenterY = centerY;
        CenterZ = centerZ;
    }

    /// <summary>Gets or sets the Rotation value.</summary>
    public Rotation3D Rotation
    {
        get => (Rotation3D)GetValue(RotationProperty)!;
        set => SetValue(RotationProperty, value);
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
            if (Rotation is { } rotation)
            {
                matrix.RotateAt(rotation.InternalQuaternion, new(CenterX, CenterY, CenterZ));
            }

            return matrix;
        }
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new RotateTransform3D Clone() => (RotateTransform3D)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new RotateTransform3D CloneCurrentValue() => (RotateTransform3D)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new RotateTransform3D();
}
