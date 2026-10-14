// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Illuminates the scene uniformly.</summary>
public sealed class AmbientLight : Light
{
    /// <summary>Initializes a new instance of the <see cref="AmbientLight"/> class.</summary>
    public AmbientLight()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AmbientLight"/> class.</summary>
    /// <param name="color">The light or material color.</param>
    public AmbientLight(Color color) => Color = color;

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new AmbientLight Clone() => (AmbientLight)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new AmbientLight CloneCurrentValue() => (AmbientLight)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new AmbientLight();
}
