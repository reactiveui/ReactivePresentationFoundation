// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Transforms coordinates using a three-dimensional matrix.</summary>
public sealed class MatrixTransform3D : Transform3D
{
    /// <summary>Identifies the Matrix dependency property.</summary>
    public static readonly DependencyProperty MatrixProperty = DependencyProperty.Register(
        nameof(Matrix),
        typeof(Matrix3D),
        typeof(MatrixTransform3D),
        new(Matrix3D.Identity));

    /// <summary>Initializes a new instance of the <see cref="MatrixTransform3D"/> class.</summary>
    public MatrixTransform3D()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MatrixTransform3D"/> class.</summary>
    /// <param name="matrix">The transformation matrix.</param>
    public MatrixTransform3D(Matrix3D matrix) => Matrix = matrix;

    /// <summary>Gets or sets the Matrix value.</summary>
    public Matrix3D Matrix
    {
        get => (Matrix3D)GetValue(MatrixProperty)!;
        set => SetValue(MatrixProperty, value);
    }

    /// <inheritdoc/>
    public override bool IsAffine => Matrix.IsAffine;

    /// <inheritdoc/>
    public override Matrix3D Value => Matrix;

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new MatrixTransform3D Clone() => (MatrixTransform3D)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new MatrixTransform3D CloneCurrentValue() => (MatrixTransform3D)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new MatrixTransform3D();
}
