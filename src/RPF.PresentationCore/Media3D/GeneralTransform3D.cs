// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media.Animation;

namespace System.Windows.Media.Media3D;

/// <summary>Transforms three-dimensional points and axis-aligned bounds.</summary>
public abstract class GeneralTransform3D : Animatable, IFormattable
{
    /// <summary>Initializes a new instance of the <see cref="GeneralTransform3D"/> class.</summary>
    internal GeneralTransform3D()
    {
    }

    /// <summary>Gets the inverse transform, or null when it is singular.</summary>
    public abstract GeneralTransform3D? Inverse
    {
        get;
    }

    /// <summary>Attempts to transform a point.</summary>
    /// <param name="inPoint">The source point.</param>
    /// <param name="result">The transformed point when the transformation succeeds.</param>
    /// <returns>Whether preparation or transformation succeeded.</returns>
    public abstract bool TryTransform(Point3D inPoint, out Point3D result);

    /// <summary>Transforms a point, throwing when the transform cannot be evaluated.</summary>
    /// <param name="point">The point to transform.</param>
    /// <returns>The computed value.</returns>
    public Point3D Transform(Point3D point)
    {
        if (!TryTransform(point, out var result))
        {
            throw new InvalidOperationException("The point cannot be transformed.");
        }

        return result;
    }

    /// <summary>Transforms an axis-aligned bounding box.</summary>
    /// <param name="rect">The source bounds.</param>
    /// <returns>The computed value.</returns>
    public abstract Rect3D TransformBounds(Rect3D rect);

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new GeneralTransform3D Clone() => (GeneralTransform3D)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new GeneralTransform3D CloneCurrentValue() => (GeneralTransform3D)base.CloneCurrentValue();

    /// <inheritdoc/>
    public override string ToString() => ToString(System.Globalization.CultureInfo.CurrentCulture);

    /// <summary>Formats the transform with the specified culture.</summary>
    /// <param name="provider">The formatting provider.</param>
    /// <returns>The computed value.</returns>
    public string ToString(IFormatProvider? provider) => ConvertToString(null, provider);

    /// <summary>Formats the current resource after verifying read access.</summary>
    /// <param name="format">The numeric format string.</param>
    /// <param name="provider">The formatting provider.</param>
    /// <returns>The computed value.</returns>
    internal virtual string ConvertToString(string? format, IFormatProvider? provider)
    {
        ReadPreamble();
        return GetType().FullName!;
    }

    /// <inheritdoc/>
    string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => ConvertToString(format, formatProvider);
}
