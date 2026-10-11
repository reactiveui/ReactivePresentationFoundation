// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from validation/COHORTS.md (cohort DataGridLengthParityV239); license: third-party/dotnet-wpf/LICENSE.TXT.
// See validation/COHORTS.md (cohort DataGridLengthParityV239) and third-party/dotnet-wpf/LICENSE.TXT.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

#nullable disable annotations
namespace System.Windows.Controls;

/// <summary>Represents a fixed, automatic, content-based, or proportional data grid length.</summary>
[TypeConverter(typeof(DataGridLengthConverter))]
[SuppressMessage("Style", "PSH1014", Justification = "Preserve the canonical WPF mutable struct metadata without IsReadOnlyAttribute.")]
public struct DataGridLength : IEquatable<DataGridLength>
{
    /// <summary>The canonical invalid measurement message.</summary>
    private const string InvalidMeasurementMessage = "Value should not be infinity.";

    /// <summary>The value reported for automatic lengths.</summary>
    private const double AutoValue = 1D;

    /// <summary>The shared automatic length.</summary>
    [SuppressMessage("Style", "SST1456", Justification = "Preserve canonical shared readonly fields without changing the mutable public struct metadata.")]
    private static readonly DataGridLength _auto = new(AutoValue, DataGridLengthUnitType.Auto, 0D, 0D);

    /// <summary>The shared cell-based length.</summary>
    [SuppressMessage("Style", "SST1456", Justification = "Preserve canonical shared readonly fields without changing the mutable public struct metadata.")]
    private static readonly DataGridLength _sizeToCells = new(AutoValue, DataGridLengthUnitType.SizeToCells, 0D, 0D);

    /// <summary>The shared header-based length.</summary>
    [SuppressMessage("Style", "SST1456", Justification = "Preserve canonical shared readonly fields without changing the mutable public struct metadata.")]
    private static readonly DataGridLength _sizeToHeader = new(AutoValue, DataGridLengthUnitType.SizeToHeader, 0D, 0D);

    /// <summary>The stored value or proportional weight.</summary>
    private readonly double _unitValue;

    /// <summary>The sizing mode.</summary>
    private readonly DataGridLengthUnitType _unitType;

    /// <summary>The desired length.</summary>
    private readonly double _desiredValue;

    /// <summary>The displayed length.</summary>
    private readonly double _displayValue;

    /// <summary>Initializes a new instance of the <see cref="DataGridLength"/> struct.</summary>
    /// <param name="pixels">The length in device independent pixels.</param>
    public DataGridLength(double pixels)
        : this(pixels, DataGridLengthUnitType.Pixel)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DataGridLength"/> struct.</summary>
    /// <param name="value">The length or proportional weight.</param>
    /// <param name="type">The sizing mode.</param>
    public DataGridLength(double value, DataGridLengthUnitType type)
        : this(value, type, type == DataGridLengthUnitType.Pixel ? value : double.NaN, type == DataGridLengthUnitType.Pixel ? value : double.NaN)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DataGridLength"/> struct.</summary>
    /// <param name="value">The length or proportional weight.</param>
    /// <param name="type">The sizing mode.</param>
    /// <param name="desiredValue">The desired length.</param>
    /// <param name="displayValue">The displayed length.</param>
    public DataGridLength(double value, DataGridLengthUnitType type, double desiredValue, double displayValue)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            throw new ArgumentException(InvalidMeasurementMessage, nameof(value));
        }

        if (type is < DataGridLengthUnitType.Auto or > DataGridLengthUnitType.Star)
        {
            throw new ArgumentException("Invalid type.", nameof(type));
        }

        if (double.IsInfinity(desiredValue))
        {
            throw new ArgumentException(InvalidMeasurementMessage, nameof(desiredValue));
        }

        if (double.IsInfinity(displayValue))
        {
            throw new ArgumentException(InvalidMeasurementMessage, nameof(displayValue));
        }

        _unitValue = type == DataGridLengthUnitType.Auto ? AutoValue : value;
        _unitType = type;
        _desiredValue = desiredValue;
        _displayValue = displayValue;
    }

    /// <summary>Gets an automatic length.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Preserve canonical explicit getter metadata without a compiler-generated auto-property accessor.")]
    public static DataGridLength Auto { get => _auto; }

    /// <summary>Gets a length based on cell contents.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Preserve canonical explicit getter metadata without a compiler-generated auto-property accessor.")]
    public static DataGridLength SizeToCells { get => _sizeToCells; }

    /// <summary>Gets a length based on header contents.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Preserve canonical explicit getter metadata without a compiler-generated auto-property accessor.")]
    public static DataGridLength SizeToHeader { get => _sizeToHeader; }

    /// <summary>Gets whether the length is fixed.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve the canonical WPF getter metadata without IsReadOnlyAttribute.")]
    public bool IsAbsolute { get => _unitType == DataGridLengthUnitType.Pixel; }

    /// <summary>Gets whether the length is automatic.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve the canonical WPF getter metadata without IsReadOnlyAttribute.")]
    public bool IsAuto { get => _unitType == DataGridLengthUnitType.Auto; }

    /// <summary>Gets whether the length is proportional.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve the canonical WPF getter metadata without IsReadOnlyAttribute.")]
    public bool IsStar { get => _unitType == DataGridLengthUnitType.Star; }

    /// <summary>Gets whether the length is based on cell contents.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve the canonical WPF getter metadata without IsReadOnlyAttribute.")]
    public bool IsSizeToCells { get => _unitType == DataGridLengthUnitType.SizeToCells; }

    /// <summary>Gets whether the length is based on header contents.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve the canonical WPF getter metadata without IsReadOnlyAttribute.")]
    public bool IsSizeToHeader { get => _unitType == DataGridLengthUnitType.SizeToHeader; }

    /// <summary>Gets the length or proportional weight.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve the canonical WPF getter metadata without IsReadOnlyAttribute.")]
    public double Value { get => _unitType == DataGridLengthUnitType.Auto ? AutoValue : _unitValue; }

    /// <summary>Gets the sizing mode.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve the canonical WPF getter metadata without IsReadOnlyAttribute.")]
    public DataGridLengthUnitType UnitType { get => _unitType; }

    /// <summary>Gets the desired length.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve the canonical WPF getter metadata without IsReadOnlyAttribute.")]
    public double DesiredValue { get => _desiredValue; }

    /// <summary>Gets the displayed length.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve the canonical WPF getter metadata without IsReadOnlyAttribute.")]
    public double DisplayValue { get => _displayValue; }

    /// <summary>Compares two lengths for equality.</summary>
    /// <param name="gl1">The first length.</param>
    /// <param name="gl2">The second length.</param>
    /// <returns>Whether all length components match.</returns>
    [SuppressMessage("Style", "SST1473", Justification = "Canonical WPF equality compares double values exactly; a tolerance changes observable equality.")]
    public static bool operator ==(DataGridLength gl1, DataGridLength gl2) =>
        gl1.UnitType == gl2.UnitType && gl1.Value == gl2.Value &&
        EqualMeasurement(gl1.DesiredValue, gl2.DesiredValue) && EqualMeasurement(gl1.DisplayValue, gl2.DisplayValue);

    /// <summary>Compares two lengths for inequality.</summary>
    /// <param name="gl1">The first length.</param>
    /// <param name="gl2">The second length.</param>
    /// <returns>Whether any length component differs.</returns>
    [SuppressMessage("Style", "SST1172", Justification = "Negating equality preserves canonical behavior; rewriting this expression to inequality recursively calls this operator.")]
    public static bool operator !=(DataGridLength gl1, DataGridLength gl2) => !(gl1 == gl2);

    /// <summary>Converts a pixel value to a length.</summary>
    /// <param name="value">The length in pixels.</param>
    /// <returns>The corresponding fixed length.</returns>
    [SuppressMessage("Usage", "CA2225", Justification = "Preserve the canonical WPF public API, which exposes this conversion without an alternate named method.")]
    public static implicit operator DataGridLength(double value) => new(value);

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve the canonical WPF method metadata without IsReadOnlyAttribute.")]
    public override bool Equals(object obj) => obj is DataGridLength length && this == length;

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve the canonical WPF method metadata without IsReadOnlyAttribute.")]
    public bool Equals(DataGridLength other) => this == other;

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve the canonical WPF method metadata without IsReadOnlyAttribute.")]
    public override int GetHashCode() => unchecked((int)_unitValue + (int)_unitType + (int)_desiredValue + (int)_displayValue);

    /// <inheritdoc/>
    public override string ToString() => DataGridLengthConverter.ConvertToString(this, CultureInfo.InvariantCulture);

    /// <summary>Compares measurements, treating two unspecified measurements as equal.</summary>
    /// <param name="first">The first measurement.</param>
    /// <param name="second">The second measurement.</param>
    /// <returns>Whether the measurements match.</returns>
    [SuppressMessage("Style", "SST1473", Justification = "Canonical WPF measurement equality requires exact double comparison with explicit NaN equivalence.")]
    private static bool EqualMeasurement(double first, double second) => first == second || (double.IsNaN(first) && double.IsNaN(second));
}
#nullable restore annotations
