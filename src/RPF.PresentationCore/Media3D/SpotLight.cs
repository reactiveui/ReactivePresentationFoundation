// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Illuminates a cone from a position and direction.</summary>
public sealed class SpotLight : PointLightBase
{
    /// <summary>Identifies the Direction dependency property.</summary>
    public static readonly DependencyProperty DirectionProperty = DependencyProperty.Register(
        nameof(Direction),
        typeof(Vector3D),
        typeof(SpotLight),
        new(new Vector3D(0, 0, -1)));

    /// <summary>Identifies the OuterConeAngle dependency property.</summary>
    public static readonly DependencyProperty OuterConeAngleProperty = DependencyProperty.Register(
        nameof(OuterConeAngle),
        typeof(double),
        typeof(SpotLight),
        new(90.0));

    /// <summary>Identifies the InnerConeAngle dependency property.</summary>
    public static readonly DependencyProperty InnerConeAngleProperty = DependencyProperty.Register(
        nameof(InnerConeAngle),
        typeof(double),
        typeof(SpotLight),
        new(180.0));

    /// <summary>Initializes a new instance of the <see cref="SpotLight"/> class.</summary>
    public SpotLight()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SpotLight"/> class.</summary>
    /// <param name="color">The light or material color.</param>
    /// <param name="position">The camera or light position.</param>
    /// <param name="direction">The world-space light direction.</param>
    /// <param name="outerConeAngle">The outer cone angle value.</param>
    /// <param name="innerConeAngle">The inner cone angle value.</param>
    public SpotLight(Color color, Point3D position, Vector3D direction, double outerConeAngle, double innerConeAngle)
    {
        Color = color;
        Position = position;
        Direction = direction;
        OuterConeAngle = outerConeAngle;
        InnerConeAngle = innerConeAngle;
    }

    /// <summary>Gets or sets the Direction value.</summary>
    public Vector3D Direction
    {
        get => (Vector3D)GetValue(DirectionProperty)!;
        set => SetValue(DirectionProperty, value);
    }

    /// <summary>Gets or sets the OuterConeAngle value.</summary>
    public double OuterConeAngle
    {
        get => (double)GetValue(OuterConeAngleProperty)!;
        set => SetValue(OuterConeAngleProperty, value);
    }

    /// <summary>Gets or sets the InnerConeAngle value.</summary>
    public double InnerConeAngle
    {
        get => (double)GetValue(InnerConeAngleProperty)!;
        set => SetValue(InnerConeAngleProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new SpotLight Clone() => (SpotLight)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new SpotLight CloneCurrentValue() => (SpotLight)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new SpotLight();
}
