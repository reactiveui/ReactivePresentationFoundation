// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
namespace System.Windows;

/// <summary>Represents a fixed, automatic, or proportional grid length.</summary>
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Compatibility", "PSH1014", Justification = "The canonical public struct has no IsReadOnlyAttribute.")]
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Compatibility", "SST1460", Justification = "Canonical public members have no IsReadOnlyAttribute.")]
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Compatibility", "CA1725", Justification = "Preserve canonical public parameter names.")]
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Compatibility", "SST1305", Justification = "Preserve canonical public parameter names.")]
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Compatibility", "SST1318", Justification = "Preserve canonical public parameter names.")]
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Compatibility", "SST1473", Justification = "GridLength equality and unit-weight formatting require exact numeric comparison.")]
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Compatibility", "SST2202", Justification = "Preserve the automatic-length value factory.")]
[TypeConverter(typeof(GridLengthConverter))]
public struct GridLength : IEquatable<GridLength>
{
    /// <summary>The exclusive distance from one used to format a unit star weight.</summary>
    private const double OneTolerance = 2.2204460492503131e-15;

    /// <summary>The finite value, normalized to zero for automatic lengths.</summary>
    private readonly double _value;

    /// <summary>The sizing mode; zero initializes an automatic length.</summary>
    private readonly GridUnitType _unitType;

    /// <summary>Initializes a new instance of the <see cref="GridLength"/> struct.</summary>
    /// <param name="pixels">The fixed length.</param>
    public GridLength(double pixels)
        : this(pixels, GridUnitType.Pixel)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GridLength"/> struct.</summary>
    /// <param name="value">The length or proportional weight.</param>
    /// <param name="type">The sizing mode.</param>
    public GridLength(double value, GridUnitType type)
    {
        if (double.IsNaN(value))
        {
            throw new ArgumentException("'value' parameter cannot be NaN.");
        }

        if (double.IsInfinity(value))
        {
            throw new ArgumentException("'value' parameter cannot be Infinity.");
        }

        if (type is < GridUnitType.Auto or > GridUnitType.Star)
        {
            throw new ArgumentException("'type' parameter is not valid. Valid values are GridUnitType.Auto, GridUnitType.Pixel, or GridUnitType.Star.");
        }

        _value = type == GridUnitType.Auto ? 0D : value;
        _unitType = type;
    }

    /// <summary>Gets an automatic grid length.</summary>
    public static GridLength Auto => new(1D, GridUnitType.Auto);

    /// <summary>Gets the length or proportional weight.</summary>
    public double Value => IsAuto ? 1D : _value;

    /// <summary>Gets the sizing mode.</summary>
    public GridUnitType GridUnitType => _unitType;

    /// <summary>Gets whether the length is fixed.</summary>
    public bool IsAbsolute => _unitType == GridUnitType.Pixel;

    /// <summary>Gets whether the length is automatic.</summary>
    public bool IsAuto => _unitType == GridUnitType.Auto;

    /// <summary>Gets whether the length is proportional.</summary>
    public bool IsStar => _unitType == GridUnitType.Star;

    /// <summary>Compares grid lengths.</summary>
    /// <param name="gl1">The first length.</param>
    /// <param name="gl2">The second length.</param>
    /// <returns>Whether the lengths are equal.</returns>
    public static bool operator ==(GridLength gl1, GridLength gl2) => gl1.Equals(gl2);

    /// <summary>Compares grid lengths.</summary>
    /// <param name="gl1">The first length.</param>
    /// <param name="gl2">The second length.</param>
    /// <returns>Whether the lengths differ.</returns>
    public static bool operator !=(GridLength gl1, GridLength gl2) => !gl1.Equals(gl2);

    /// <summary>Determines whether another length has the same value and sizing mode.</summary>
    /// <param name="gridLength">The length to compare.</param>
    /// <returns>Whether the lengths are equal.</returns>
    public bool Equals(GridLength gridLength) => Value == gridLength.Value && _unitType == gridLength._unitType;

    /// <summary>Determines whether an object represents the same length.</summary>
    /// <param name="oCompare">The object to compare.</param>
    /// <returns>Whether the object represents the same length.</returns>
    public override bool Equals(object oCompare) => oCompare is GridLength gridLength && Equals(gridLength);

    /// <inheritdoc/>
    public override int GetHashCode() => unchecked((int)_value + (int)_unitType);

    /// <inheritdoc/>
    public override string ToString()
    {
        if (IsAuto)
        {
            return "Auto";
        }

        if (IsStar && Math.Abs(Value - 1D) < OneTolerance)
        {
            return "*";
        }

        return Value.ToString(Globalization.CultureInfo.InvariantCulture) + (IsStar ? "*" : string.Empty);
    }
}
