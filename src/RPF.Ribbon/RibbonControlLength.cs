// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

#nullable disable
namespace System.Windows.Controls.Ribbon;

/// <summary>Represents an automatic, pixel, item, or proportional Ribbon control length.</summary>
[SuppressMessage("Compatibility", "PSH1014", Justification = "The canonical public struct has no IsReadOnlyAttribute.")]
[SuppressMessage("Compatibility", "SST1460", Justification = "Canonical public members have no IsReadOnlyAttribute.")]
[SuppressMessage("Compatibility", "SST1305", Justification = "Preserve canonical public parameter names.")]
[SuppressMessage("Compatibility", "SST1473", Justification = "Canonical length equality compares exact values.")]
[SuppressMessage("Compatibility", "SST2202", Justification = "Preserve the automatic-length value factory.")]
[TypeConverter(typeof(RibbonControlLengthConverter))]
public struct RibbonControlLength : IEquatable<RibbonControlLength>
{
    /// <summary>The name of the value parameter in the messages of the constructor.</summary>
    private const string ValueParameterName = "value";

    /// <summary>The name of the type parameter in the messages of the constructor.</summary>
    private const string TypeParameterName = "type";

    /// <summary>The stored length, normalized to zero for automatic sizing.</summary>
    private readonly double _unitValue;

    /// <summary>The sizing unit.</summary>
    private readonly RibbonControlLengthUnitType _unitType;

    /// <summary>Initializes a new instance of the <see cref="RibbonControlLength"/> struct.</summary>
    /// <param name="pixels">The pixel length.</param>
    public RibbonControlLength(double pixels)
        : this(pixels, RibbonControlLengthUnitType.Pixel)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RibbonControlLength"/> struct.</summary>
    /// <param name="value">The length or proportional weight.</param>
    /// <param name="type">The sizing unit.</param>
    public RibbonControlLength(double value, RibbonControlLengthUnitType type)
    {
        if (double.IsNaN(value))
        {
            throw new ArgumentException(string.Format(CultureInfo.CurrentCulture, RibbonStrings.InvalidCtorParameterNoNaN, ValueParameterName));
        }

        if (type == RibbonControlLengthUnitType.Star && double.IsInfinity(value))
        {
            throw new ArgumentException(string.Format(CultureInfo.CurrentCulture, RibbonStrings.InvalidCtorParameterNoInfinityForStarSize, ValueParameterName));
        }

        if (type is < RibbonControlLengthUnitType.Auto or > RibbonControlLengthUnitType.Star)
        {
            throw new ArgumentException(string.Format(CultureInfo.CurrentCulture, RibbonStrings.InvalidCtorParameterUnknownRibbonControlLengthUnitType, TypeParameterName));
        }

        _unitValue = type == RibbonControlLengthUnitType.Auto ? 0D : value;
        _unitType = type;
    }

    /// <summary>Gets an automatic Ribbon control length.</summary>
    public static RibbonControlLength Auto => new(1D, RibbonControlLengthUnitType.Auto);

    /// <summary>Gets whether the length uses pixel or item units.</summary>
    public bool IsAbsolute => _unitType is RibbonControlLengthUnitType.Pixel or RibbonControlLengthUnitType.Item;

    /// <summary>Gets whether the length uses automatic sizing.</summary>
    public bool IsAuto => _unitType == RibbonControlLengthUnitType.Auto;

    /// <summary>Gets whether the length uses proportional sizing.</summary>
    public bool IsStar => _unitType == RibbonControlLengthUnitType.Star;

    /// <summary>Gets the length or proportional weight, or one for automatic sizing.</summary>
    public double Value => _unitType == RibbonControlLengthUnitType.Auto ? 1D : _unitValue;

    /// <summary>Gets the sizing unit.</summary>
    public RibbonControlLengthUnitType RibbonControlLengthUnitType => _unitType;

    /// <summary>Compares two Ribbon control lengths.</summary>
    /// <param name="length1">The first length.</param>
    /// <param name="length2">The second length.</param>
    /// <returns>Whether the lengths have the same unit and value.</returns>
    public static bool operator ==(RibbonControlLength length1, RibbonControlLength length2) =>
        length1.RibbonControlLengthUnitType == length2.RibbonControlLengthUnitType && length1.Value == length2.Value;

    /// <summary>Compares two Ribbon control lengths.</summary>
    /// <param name="length1">The first length.</param>
    /// <param name="length2">The second length.</param>
    /// <returns>Whether the lengths have different units or values.</returns>
    public static bool operator !=(RibbonControlLength length1, RibbonControlLength length2) =>
        length1.RibbonControlLengthUnitType != length2.RibbonControlLengthUnitType || length1.Value != length2.Value;

    /// <summary>Determines whether an object represents the same length.</summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns>Whether the object represents the same length.</returns>
    public override bool Equals(object obj) => obj is RibbonControlLength length && this == length;

    /// <summary>Determines whether another length has the same unit and value.</summary>
    /// <param name="other">The length to compare.</param>
    /// <returns>Whether the lengths have the same unit and value.</returns>
    public bool Equals(RibbonControlLength other) => this == other;

    /// <inheritdoc/>
    public override int GetHashCode() => unchecked((int)_unitValue + (int)_unitType);

    /// <inheritdoc/>
    public override string ToString() => RibbonControlLengthConverter.Format(this, CultureInfo.InvariantCulture);
}
