// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Represents a matrix-backed three-dimensional transform.</summary>
public abstract class Transform3D : GeneralTransform3D
{
    /// <summary>Initializes a new instance of the <see cref="Transform3D"/> class.</summary>
    internal Transform3D()
    {
    }

    /// <summary>Gets the immutable identity transform.</summary>
    public static Transform3D Identity { get; } = CreateIdentity();

    /// <summary>Gets the matrix represented by this transform.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Naming",
        "CA1721",
        Justification = "The canonical WPF contract requires the Transform3D.Value property name.")]
    public abstract Matrix3D Value
    {
        get;
    }

    /// <summary>Gets whether the transformation preserves affine coordinates.</summary>
    public abstract bool IsAffine
    {
        get;
    }

    /// <inheritdoc/>
    public override GeneralTransform3D? Inverse
    {
        get
        {
            var matrix = Value;
            if (!matrix.HasInverse)
            {
                return null;
            }

            matrix.Invert();
            return new MatrixTransform3D(matrix);
        }
    }

    /// <inheritdoc/>
    public override bool TryTransform(Point3D inPoint, out Point3D result)
    {
        var matrix = Value;
        if (!matrix.IsAffine)
        {
            result = default;
            return false;
        }

        result = matrix.Transform(inPoint);
        return true;
    }

    /// <summary>Transforms a point.</summary>
    /// <param name="point">The point to transform.</param>
    /// <returns>The computed value.</returns>
    public new Point3D Transform(Point3D point) => Value.Transform(point);

    /// <summary>Transforms a homogeneous point.</summary>
    /// <param name="point">The point to transform.</param>
    /// <returns>The computed value.</returns>
    public Point4D Transform(Point4D point) => Value.Transform(point);

    /// <summary>Transforms a direction without applying translation.</summary>
    /// <param name="vector">The direction to transform.</param>
    /// <returns>The computed value.</returns>
    public Vector3D Transform(Vector3D vector) => Value.Transform(vector);

    /// <summary>Transforms each point in place.</summary>
    /// <param name="points">The point array to transform in place.</param>
    public void Transform(Point3D[] points) => Value.Transform(points);

    /// <summary>Transforms each homogeneous point in place.</summary>
    /// <param name="points">The point array to transform in place.</param>
    public void Transform(Point4D[] points) => Value.Transform(points);

    /// <summary>Transforms each direction in place.</summary>
    /// <param name="vectors">The direction array to transform in place.</param>
    public void Transform(Vector3D[] vectors) => Value.Transform(vectors);

    /// <inheritdoc/>
    public override Rect3D TransformBounds(Rect3D rect) => SceneMath.TransformBounds(rect, Value);

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new Transform3D Clone() => (Transform3D)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new Transform3D CloneCurrentValue() => (Transform3D)base.CloneCurrentValue();

    /// <summary>Appends this transform to an existing coordinate projection.</summary>
    /// <param name="matrix">The accumulated transformation matrix.</param>
    internal virtual void AppendForProjection(ref Matrix3D matrix) => matrix.Append(Value);

    /// <inheritdoc/>
    internal override string ConvertToString(string? format, IFormatProvider? provider) => ((IFormattable)Value).ToString(format, provider);

    /// <summary>Creates the shared frozen identity resource.</summary>
    /// <returns>The computed value.</returns>
    private static MatrixTransform3D CreateIdentity()
    {
        var value = new MatrixTransform3D(Matrix3D.Identity);
        value.Freeze();
        return value;
    }
}
