// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media.Animation;

namespace System.Windows.Media.Media3D;

/// <summary>Defines shareable three-dimensional geometric content.</summary>
public abstract class Geometry3D : Animatable
{
    /// <summary>Initializes a new instance of the <see cref="Geometry3D"/> class.</summary>
    internal Geometry3D()
    {
    }

    /// <summary>Gets the axis-aligned bounds of the geometric content.</summary>
    public abstract Rect3D Bounds
    {
        get;
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new Geometry3D Clone() => (Geometry3D)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new Geometry3D CloneCurrentValue() => (Geometry3D)base.CloneCurrentValue();
}
