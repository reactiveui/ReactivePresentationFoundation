// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
namespace System.Windows;

/// <summary>Represents the size of a figure relative to a document or in pixels.</summary>
[SuppressMessage("Compatibility", "PSH1014", Justification = "Preserve the canonical mutable public struct metadata.")]
[SuppressMessage("Compatibility", "SST1460", Justification = "Preserve canonical public member metadata.")]
[SuppressMessage("Compatibility", "CA1725", Justification = "Preserve canonical public parameter names.")]
[SuppressMessage("Compatibility", "SST1305", Justification = "Preserve canonical public parameter names.")]
[SuppressMessage("Compatibility", "SST1318", Justification = "Preserve canonical public parameter names.")]
[SuppressMessage("Compatibility", "SST1473", Justification = "Canonical lengths compare numeric values exactly.")]
[TypeConverter("System.Windows.FigureLengthConverter")]
public struct FigureLength : IEquatable<FigureLength>
{
    /// <summary>The maximum size in pixels.</summary>
    private const double MaximumPixels = 1000000D;

    /// <summary>The maximum number of columns.</summary>
    private const double MaximumColumns = 1000D;

    /// <summary>The stored size, zero for automatic lengths.</summary>
    private readonly double _value;

    /// <summary>The reference used for the stored size.</summary>
    private readonly FigureUnitType _unitType;

    /// <summary>Initializes a new instance of the <see cref="FigureLength"/> struct.</summary>
    /// <param name="pixels">The size in device independent pixels.</param>
    public FigureLength(double pixels)
        : this(pixels, FigureUnitType.Pixel)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FigureLength"/> struct.</summary>
    /// <param name="value">The size relative to the specified reference.</param>
    /// <param name="type">The reference for the size.</param>
    public FigureLength(double value, FigureUnitType type)
    {
        if (double.IsNaN(value))
        {
            throw new ArgumentException("'value' parameter cannot be NaN.");
        }

        if (double.IsInfinity(value))
        {
            throw new ArgumentException("'value' parameter cannot be Infinity.");
        }

        if (value < 0)
        {
            throw new ArgumentOutOfRangeException("'value' parameter cannot be negative.");
        }

        if (type is < FigureUnitType.Auto or > FigureUnitType.Page)
        {
            throw new ArgumentException(
                "'type' parameter is not valid. Valid values are FigureUnitType.Auto, FigureUnitType.Pixel, FigureUnitType.Column, FigureUnitType.Content, or FigureUnitType.Page.");
        }

        ValidateUpperBound(value, type);

        _value = type == FigureUnitType.Auto ? 0D : value;
        _unitType = type;
    }

    /// <summary>Gets the reference used for the size.</summary>
    public FigureUnitType FigureUnitType => _unitType;

    /// <summary>Gets whether the size is expressed in pixels.</summary>
    public bool IsAbsolute => _unitType == FigureUnitType.Pixel;

    /// <summary>Gets whether the size is automatic.</summary>
    public bool IsAuto => _unitType == FigureUnitType.Auto;

    /// <summary>Gets whether the size is expressed in columns.</summary>
    public bool IsColumn => _unitType == FigureUnitType.Column;

    /// <summary>Gets whether the size is relative to the content area.</summary>
    public bool IsContent => _unitType == FigureUnitType.Content;

    /// <summary>Gets whether the size is relative to the page.</summary>
    public bool IsPage => _unitType == FigureUnitType.Page;

    /// <summary>Gets the size, or one for automatic lengths.</summary>
    public double Value => IsAuto ? 1D : _value;

    /// <summary>Compares two figure lengths for equality.</summary>
    /// <param name="fl1">The first figure length.</param>
    /// <param name="fl2">The second figure length.</param>
    /// <returns>Whether the figure lengths are equal.</returns>
    public static bool operator ==(FigureLength fl1, FigureLength fl2) => fl1.Equals(fl2);

    /// <summary>Compares two figure lengths for inequality.</summary>
    /// <param name="fl1">The first figure length.</param>
    /// <param name="fl2">The second figure length.</param>
    /// <returns>Whether the figure lengths differ.</returns>
    public static bool operator !=(FigureLength fl1, FigureLength fl2) => !fl1.Equals(fl2);

    /// <summary>Determines whether an object represents the same size and reference.</summary>
    /// <param name="oCompare">The object to compare.</param>
    /// <returns>Whether the object represents the same figure length.</returns>
    public override bool Equals(object oCompare) => oCompare is FigureLength figureLength && Equals(figureLength);

    /// <summary>Determines whether a figure length has the same size and reference.</summary>
    /// <param name="figureLength">The figure length to compare.</param>
    /// <returns>Whether the lengths are equal.</returns>
    public bool Equals(FigureLength figureLength) => Value == figureLength.Value && _unitType == figureLength._unitType;

    /// <inheritdoc/>
    public override int GetHashCode() => unchecked((int)_value + (int)_unitType);

    /// <inheritdoc/>
    public override string ToString() => new FigureLengthConverter().ConvertToInvariantString(this);

    /// <summary>Checks the maximum size for the validated reference.</summary>
    /// <param name="value">The size to check.</param>
    /// <param name="type">The reference for the size.</param>
    private static void ValidateUpperBound(double value, FigureUnitType type)
    {
        if (type == FigureUnitType.Pixel)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaximumPixels);
        }
        else if (type == FigureUnitType.Column)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaximumColumns);
        }
        else if (type is FigureUnitType.Content or FigureUnitType.Page)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 1D);
        }
    }
}
