// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides the base for affine transformations that are described by a matrix.</summary>
[System.ComponentModel.TypeConverter(typeof(TransformConverter))]
[System.Windows.Markup.ValueSerializer(typeof(Converters.TransformValueSerializer))]
public abstract class Transform : GeneralTransform
{
    /// <summary>Initializes a new instance of the <see cref="Transform"/> class.</summary>
    internal Transform()
    {
    }

    /// <summary>Gets a transformation that leaves points unchanged.</summary>
    public static Transform Identity { get; } = CreateIdentity();

    /// <summary>Gets the matrix that represents this transformation.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Naming",
        "CA1721",
        Justification = "The canonical WPF contract requires the Transform.Value property name.")]
    public abstract Matrix Value { get; }

    /// <summary>Gets the inverse of this transformation, or null when the matrix is singular.</summary>
    public override GeneralTransform? Inverse
    {
        get
        {
            var inverse = Value;
            if (!inverse.HasInverse)
            {
                return null;
            }

            inverse.Invert();
            return new MatrixTransform(inverse);
        }
    }

    /// <summary>Gets whether this transform is certainly identity, including animation and child-transform state.</summary>
    /// <remarks>A current identity matrix alone cannot prove that a transform may be omitted from serialization.</remarks>
    internal abstract bool IsIdentity { get; }

    /// <summary>Parses a matrix description into a transformation.</summary>
    /// <param name="source">The matrix description.</param>
    /// <returns>The parsed transformation.</returns>
    public static Transform Parse(string source) => new MatrixTransform(Matrix.Parse(source));

    /// <summary>Transforms the bounds of a rectangle by transforming its four corners.</summary>
    /// <param name="rect">The rectangle to transform.</param>
    /// <returns>The bounds of the transformed rectangle.</returns>
    public override Rect TransformBounds(Rect rect)
    {
        var topLeft = Value.Transform(rect.TopLeft);
        var topRight = Value.Transform(rect.TopRight);
        var bottomLeft = Value.Transform(rect.BottomLeft);
        var bottomRight = Value.Transform(rect.BottomRight);
        var minX = Math.Min(Math.Min(topLeft.X, topRight.X), Math.Min(bottomLeft.X, bottomRight.X));
        var minY = Math.Min(Math.Min(topLeft.Y, topRight.Y), Math.Min(bottomLeft.Y, bottomRight.Y));
        var maxX = Math.Max(Math.Max(topLeft.X, topRight.X), Math.Max(bottomLeft.X, bottomRight.X));
        var maxY = Math.Max(Math.Max(topLeft.Y, topRight.Y), Math.Max(bottomLeft.Y, bottomRight.Y));
        return new(minX, minY, maxX - minX, maxY - minY);
    }

    /// <summary>Transforms a point by the matrix of this transformation.</summary>
    /// <param name="inPoint">The input point.</param>
    /// <param name="result">The transformed point.</param>
    /// <returns>True when the point was transformed.</returns>
    public override bool TryTransform(Point inPoint, out Point result)
    {
        result = Value.Transform(inPoint);
        return true;
    }

    /// <summary>Creates a mutable deep copy of this transformation with base values.</summary>
    /// <returns>The independent copy.</returns>
    public new Transform Clone() => (Transform)base.Clone();

    /// <summary>Creates a mutable deep copy of this transformation with current values.</summary>
    /// <returns>The independent copy.</returns>
    public new Transform CloneCurrentValue() => (Transform)base.CloneCurrentValue();

    /// <summary>Gets whether markup preserves the complete transformation.</summary>
    /// <returns>Whether the transformation supports matrix markup.</returns>
    internal virtual bool CanSerializeToString() => false;

    /// <summary>Creates the shareable identity without allocating on each read.</summary>
    /// <returns>The frozen identity transform.</returns>
    private static MatrixTransform CreateIdentity()
    {
        var identity = new MatrixTransform(Matrix.Identity);
        identity.Freeze();
        return identity;
    }
}
