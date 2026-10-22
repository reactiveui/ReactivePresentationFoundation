// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides the base for transformations that map points and bounds between coordinate spaces.</summary>
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public abstract class GeneralTransform : Animatable, IFormattable
{
    /// <summary>Gets the inverse of this transformation, or null when it cannot be inverted.</summary>
    public abstract GeneralTransform? Inverse { get; }

    /// <summary>Transforms the bounds of a rectangle.</summary>
    /// <param name="rect">The rectangle to transform.</param>
    /// <returns>The bounds of the transformed rectangle.</returns>
    public abstract Rect TransformBounds(Rect rect);

    /// <summary>Attempts to transform a point.</summary>
    /// <param name="inPoint">The input point.</param>
    /// <param name="result">The transformed point when the transformation succeeds.</param>
    /// <returns>True when the point was transformed.</returns>
    public abstract bool TryTransform(Point inPoint, out Point result);

    /// <summary>Creates a string representation of the transformation.</summary>
    /// <returns>The string representation.</returns>
    public override string ToString() => GetType().Name;

    /// <summary>Creates a string representation of the transformation using the supplied format provider.</summary>
    /// <param name="provider">The format provider.</param>
    /// <returns>The string representation.</returns>
    public string ToString(IFormatProvider provider) => GetType().Name;

    /// <summary>Formats the transformation using the supplied culture.</summary>
    /// <param name="format">The requested format.</param>
    /// <param name="formatProvider">The format provider.</param>
    /// <returns>The string representation.</returns>
    string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => ToString(formatProvider!);

    /// <summary>Transforms a point, throwing when the transformation cannot transform it.</summary>
    /// <param name="point">The point to transform.</param>
    /// <returns>The transformed point.</returns>
    public Point Transform(Point point) => TryTransform(point, out var result) ? result : throw new InvalidOperationException();

    /// <summary>Creates a mutable deep copy of this transformation with base values.</summary>
    /// <returns>The independent copy.</returns>
    public new GeneralTransform Clone() => (GeneralTransform)base.Clone();

    /// <summary>Creates a mutable deep copy of this transformation with current values.</summary>
    /// <returns>The independent copy.</returns>
    public new GeneralTransform CloneCurrentValue() => (GeneralTransform)base.CloneCurrentValue();
}
