// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Defines a light position, range and attenuation coefficients.</summary>
public abstract class PointLightBase : Light
{
    /// <summary>Identifies the Position dependency property.</summary>
    public static readonly DependencyProperty PositionProperty = DependencyProperty.Register(
        nameof(Position),
        typeof(Point3D),
        typeof(PointLightBase),
        new(new Point3D(0, 0, 0)));

    /// <summary>Identifies the Range dependency property.</summary>
    public static readonly DependencyProperty RangeProperty = DependencyProperty.Register(
        nameof(Range),
        typeof(double),
        typeof(PointLightBase),
        new(double.PositiveInfinity));

    /// <summary>Identifies the ConstantAttenuation dependency property.</summary>
    public static readonly DependencyProperty ConstantAttenuationProperty = DependencyProperty.Register(
        nameof(ConstantAttenuation),
        typeof(double),
        typeof(PointLightBase),
        new(1.0));

    /// <summary>Identifies the LinearAttenuation dependency property.</summary>
    public static readonly DependencyProperty LinearAttenuationProperty = DependencyProperty.Register(
        nameof(LinearAttenuation),
        typeof(double),
        typeof(PointLightBase),
        new(0.0));

    /// <summary>Identifies the QuadraticAttenuation dependency property.</summary>
    public static readonly DependencyProperty QuadraticAttenuationProperty = DependencyProperty.Register(
        nameof(QuadraticAttenuation),
        typeof(double),
        typeof(PointLightBase),
        new(0.0));

    /// <summary>Initializes a new instance of the <see cref="PointLightBase"/> class.</summary>
    internal PointLightBase()
    {
    }

    /// <summary>Gets or sets the Position value.</summary>
    public Point3D Position
    {
        get => (Point3D)GetValue(PositionProperty)!;
        set => SetValue(PositionProperty, value);
    }

    /// <summary>Gets or sets the Range value.</summary>
    public double Range
    {
        get => (double)GetValue(RangeProperty)!;
        set => SetValue(RangeProperty, value);
    }

    /// <summary>Gets or sets the ConstantAttenuation value.</summary>
    public double ConstantAttenuation
    {
        get => (double)GetValue(ConstantAttenuationProperty)!;
        set => SetValue(ConstantAttenuationProperty, value);
    }

    /// <summary>Gets or sets the LinearAttenuation value.</summary>
    public double LinearAttenuation
    {
        get => (double)GetValue(LinearAttenuationProperty)!;
        set => SetValue(LinearAttenuationProperty, value);
    }

    /// <summary>Gets or sets the QuadraticAttenuation value.</summary>
    public double QuadraticAttenuation
    {
        get => (double)GetValue(QuadraticAttenuationProperty)!;
        set => SetValue(QuadraticAttenuationProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new PointLightBase Clone() => (PointLightBase)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new PointLightBase CloneCurrentValue() => (PointLightBase)base.CloneCurrentValue();
}
