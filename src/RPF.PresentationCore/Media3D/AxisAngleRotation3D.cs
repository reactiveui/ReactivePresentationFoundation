// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Rotates around an axis by an angle in degrees.</summary>
public sealed class AxisAngleRotation3D : Rotation3D
{
    /// <summary>Identifies the Axis dependency property.</summary>
    public static readonly DependencyProperty AxisProperty = DependencyProperty.Register(
        nameof(Axis),
        typeof(Vector3D),
        typeof(AxisAngleRotation3D),
        new(new Vector3D(0, 1, 0)));

    /// <summary>Identifies the Angle dependency property.</summary>
    public static readonly DependencyProperty AngleProperty = DependencyProperty.Register(
        nameof(Angle),
        typeof(double),
        typeof(AxisAngleRotation3D),
        new(0.0));

    /// <summary>Initializes a new instance of the <see cref="AxisAngleRotation3D"/> class.</summary>
    public AxisAngleRotation3D()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AxisAngleRotation3D"/> class.</summary>
    /// <param name="axis">The rotation axis.</param>
    /// <param name="angle">The rotation angle in degrees.</param>
    public AxisAngleRotation3D(Vector3D axis, double angle)
    {
        Axis = axis;
        Angle = angle;
    }

    /// <summary>Gets or sets the Axis value.</summary>
    public Vector3D Axis
    {
        get => (Vector3D)GetValue(AxisProperty)!;
        set => SetValue(AxisProperty, value);
    }

    /// <summary>Gets or sets the Angle value.</summary>
    public double Angle
    {
        get => (double)GetValue(AngleProperty)!;
        set => SetValue(AngleProperty, value);
    }

    /// <inheritdoc/>
    internal override Quaternion InternalQuaternion => Axis.LengthSquared == 0 ? Quaternion.Identity : new(Axis, Angle);

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new AxisAngleRotation3D Clone() => (AxisAngleRotation3D)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new AxisAngleRotation3D CloneCurrentValue() => (AxisAngleRotation3D)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new AxisAngleRotation3D();
}
