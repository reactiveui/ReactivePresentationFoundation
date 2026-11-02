// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Describes the shape of a stylus tip, which a stroke is drawn with.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "WPF exposes an abstract stylus shape base whose contract is supplied by the framework.")]
public abstract class StylusShape
{
    /// <summary>Initializes a new instance of the <see cref="StylusShape"/> class.</summary>
    /// <param name="width">The width of the shape, which must be finite and greater than zero.</param>
    /// <param name="height">The height of the shape, which must be finite and greater than zero.</param>
    /// <param name="rotation">The rotation of the shape in degrees, which must be finite.</param>
    internal StylusShape(double width, double height, double rotation)
    {
        ValidatePositive(width, nameof(width));
        ValidatePositive(height, nameof(height));
        ValidateFinite(rotation, nameof(rotation));
        Width = width;
        Height = height;
        Rotation = rotation;
    }

    /// <summary>Gets the width of the shape.</summary>
    public double Width { get; }

    /// <summary>Gets the height of the shape.</summary>
    public double Height { get; }

    /// <summary>Gets the rotation of the shape in degrees.</summary>
    public double Rotation { get; }

    /// <summary>Checks that a value is finite and greater than zero.</summary>
    /// <param name="value">The value to check.</param>
    /// <param name="name">The name of the parameter that holds the value.</param>
    private static void ValidatePositive(double value, string name)
    {
        ValidateFinite(value, name);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(value, 0, name);
    }

    /// <summary>Checks that a value is a finite number. NaN compares below every number, so it is rejected by the lower bound.</summary>
    /// <param name="value">The value to check.</param>
    /// <param name="name">The name of the parameter that holds the value.</param>
    private static void ValidateFinite(double value, string name)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(value, double.MinValue, name);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, double.MaxValue, name);
    }
}

#nullable restore annotations
