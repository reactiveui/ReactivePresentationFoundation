// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Media;

/// <summary>Transforms points by an arbitrary affine matrix.</summary>
public sealed class MatrixTransform : Transform
{
    /// <summary>Identifies the Matrix dependency property.</summary>
    public static readonly DependencyProperty MatrixProperty = DependencyProperty.Register(
        nameof(Matrix),
        typeof(Matrix),
        typeof(MatrixTransform),
        new(Matrix.Identity));

    /// <summary>Initializes a new instance of the <see cref="MatrixTransform"/> class with the identity matrix.</summary>
    public MatrixTransform()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MatrixTransform"/> class from its six coefficients.</summary>
    /// <param name="m11">The first diagonal coefficient.</param>
    /// <param name="m12">The first off-diagonal coefficient.</param>
    /// <param name="m21">The second off-diagonal coefficient.</param>
    /// <param name="m22">The second diagonal coefficient.</param>
    /// <param name="offsetX">The horizontal offset.</param>
    /// <param name="offsetY">The vertical offset.</param>
    public MatrixTransform(double m11, double m12, double m21, double m22, double offsetX, double offsetY)
        => Matrix = new(m11, m12, m21, m22, offsetX, offsetY);

    /// <summary>Initializes a new instance of the <see cref="MatrixTransform"/> class from a matrix.</summary>
    /// <param name="matrix">The matrix.</param>
    public MatrixTransform(Matrix matrix) => Matrix = matrix;

    /// <summary>Gets or sets the matrix applied by this transformation.</summary>
    public Matrix Matrix { get => (Matrix)GetValue(MatrixProperty)!; set => SetValue(MatrixProperty, value); }

    /// <summary>Gets the matrix that represents this transformation.</summary>
    public override Matrix Value => Matrix;

    /// <inheritdoc/>
    internal override bool IsIdentity => Matrix.IsIdentity && CanFreeze;

    /// <summary>Creates a mutable deep copy of this transformation with base values.</summary>
    /// <returns>The independent copy.</returns>
    public new MatrixTransform Clone() => (MatrixTransform)base.Clone();

    /// <summary>Creates a mutable deep copy of this transformation with current values.</summary>
    /// <returns>The independent copy.</returns>
    public new MatrixTransform CloneCurrentValue() => (MatrixTransform)base.CloneCurrentValue();

    /// <inheritdoc/>
    internal override bool CanSerializeToString() => CanFreeze;

#nullable enable annotations

    /// <inheritdoc/>
    internal override string ConvertToString(string? format, IFormatProvider? provider) =>
        CanSerializeToString() ? ((IFormattable)Matrix).ToString(format, provider) : base.ConvertToString(format, provider);

#nullable disable annotations

    /// <summary>Creates a new empty instance of this transformation.</summary>
    /// <returns>The new instance.</returns>
    protected override Freezable CreateInstanceCore() => new MatrixTransform();
}
