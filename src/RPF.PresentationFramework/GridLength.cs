// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Represents a fixed, automatic, or proportional grid length.</summary>
public readonly struct GridLength : IEquatable<GridLength>
{
    /// <summary>The encoded sizing mode, including the default fixed length.</summary>
    private readonly int _unitType;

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
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        if (!double.IsFinite(value))
        {
            throw new ArgumentException("The length must be finite.", nameof(value));
        }

        if (type is < GridUnitType.Auto or > GridUnitType.Star)
        {
            throw new ArgumentException("Unknown grid unit type.", nameof(type));
        }

        Value = type == GridUnitType.Auto ? 1 : value;
        _unitType = (int)type + 1;
    }

    /// <summary>Gets an automatic grid length.</summary>
    public static GridLength Auto => new(1, GridUnitType.Auto);

    /// <summary>Gets the length or proportional weight.</summary>
    public double Value { get; }

    /// <summary>Gets the sizing mode.</summary>
    public GridUnitType GridUnitType => _unitType == 0 ? GridUnitType.Pixel : (GridUnitType)(_unitType - 1);

    /// <summary>Gets whether the length is fixed.</summary>
    public bool IsAbsolute => GridUnitType == GridUnitType.Pixel;

    /// <summary>Gets whether the length is automatic.</summary>
    public bool IsAuto => GridUnitType == GridUnitType.Auto;

    /// <summary>Gets whether the length is proportional.</summary>
    public bool IsStar => GridUnitType == GridUnitType.Star;

    /// <summary>Compares grid lengths.</summary>
    /// <param name="left">The first length.</param>
    /// <param name="right">The second length.</param>
    /// <returns>Whether the lengths are equal.</returns>
    public static bool operator ==(GridLength left, GridLength right) => left.Equals(right);

    /// <summary>Compares grid lengths.</summary>
    /// <param name="left">The first length.</param>
    /// <param name="right">The second length.</param>
    /// <returns>Whether the lengths differ.</returns>
    public static bool operator !=(GridLength left, GridLength right) => !left.Equals(right);

    /// <inheritdoc/>
    public bool Equals(GridLength other) =>
        (BitConverter.DoubleToInt64Bits(Value) & long.MaxValue) == (BitConverter.DoubleToInt64Bits(other.Value) & long.MaxValue) &&
        GridUnitType == other.GridUnitType;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is GridLength other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Value, GridUnitType);

    /// <inheritdoc/>
    public override string ToString() => IsAuto ? "Auto" : Value.ToString(Globalization.CultureInfo.InvariantCulture) + (IsStar ? "*" : string.Empty);
}
