// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace System.Windows.Media;

/// <summary>Defines shareable two-dimensional geometric content.</summary>
public abstract class Geometry : Animatable
{
    /// <summary>Initializes a new instance of the <see cref="Geometry"/> class.</summary>
    protected Geometry()
    {
    }

    /// <summary>Gets the axis-aligned bounds of the geometry.</summary>
    public abstract Rect Bounds { get; }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new Geometry Clone() => (Geometry)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new Geometry CloneCurrentValue() => (Geometry)base.CloneCurrentValue();
}
