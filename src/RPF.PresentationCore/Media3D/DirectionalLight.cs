// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Defines illumination from a direction.</summary>
public sealed class DirectionalLight : Light
{
    /// <summary>Identifies the Direction dependency property.</summary>
    public static readonly DependencyProperty DirectionProperty = DependencyProperty.Register(
        nameof(Direction),
        typeof(Vector3D),
        typeof(DirectionalLight),
        new(new Vector3D(0, 0, -1)));

    /// <summary>Initializes a new instance of the <see cref="DirectionalLight"/> class.</summary>
    public DirectionalLight()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DirectionalLight"/> class.</summary>
    /// <param name="color">The light or material color.</param>
    /// <param name="direction">The world-space light direction.</param>
    public DirectionalLight(Color color, Vector3D direction)
    {
        Color = color;
        Direction = direction;
    }

    /// <summary>Gets or sets the Direction value.</summary>
    public Vector3D Direction
    {
        get => (Vector3D)GetValue(DirectionProperty)!;
        set => SetValue(DirectionProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new DirectionalLight Clone() => (DirectionalLight)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new DirectionalLight CloneCurrentValue() => (DirectionalLight)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new DirectionalLight();
}
