// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Illuminates the scene from a point in every direction.</summary>
public sealed class PointLight : PointLightBase
{
    /// <summary>Initializes a new instance of the <see cref="PointLight"/> class.</summary>
    public PointLight()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PointLight"/> class.</summary>
    /// <param name="color">The light or material color.</param>
    /// <param name="position">The camera or light position.</param>
    public PointLight(Color color, Point3D position)
    {
        Color = color;
        Position = position;
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new PointLight Clone() => (PointLight)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new PointLight CloneCurrentValue() => (PointLight)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new PointLight();
}
