// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Represents a transformation that preserves affine coordinates.</summary>
public abstract class AffineTransform3D : Transform3D
{
    /// <summary>Initializes a new instance of the <see cref="AffineTransform3D"/> class.</summary>
    internal AffineTransform3D()
    {
    }

    /// <inheritdoc/>
    public override bool IsAffine => true;

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new AffineTransform3D Clone() => (AffineTransform3D)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new AffineTransform3D CloneCurrentValue() => (AffineTransform3D)base.CloneCurrentValue();
}
