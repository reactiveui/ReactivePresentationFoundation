// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 StylusPoint.cs:
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Input;

#nullable disable

/// <summary>Represents a single sampling point from a stylus input device.</summary>
public struct StylusPoint : IEquatable<StylusPoint>
{
    /// <summary>The default pressure factor.</summary>
    internal const float DefaultPressure = 0.5F;

    /// <summary>The horizontal coordinate.</summary>
    private double _x;

    /// <summary>The vertical coordinate.</summary>
    private double _y;

    /// <summary>The untruncated pressure factor.</summary>
    private float _pressureFactor;

    /// <summary>The non-coordinate packet data, with buttons packed in the final integer.</summary>
    private int[] _additionalValues;

    /// <summary>The point's property description.</summary>
    private StylusPointDescription _stylusPointDescription;

    /// <summary>The largest supported X or Y value.</summary>
    [SuppressMessage("Style", "SST1202", Justification = "Preserve canonical field and metadata order.")]
    public static readonly double MaxXY = 81164736.28346430D;

    /// <summary>The smallest supported X or Y value.</summary>
    public static readonly double MinXY = -81164736.32125960D;

    /// <summary>Initializes a new instance of the <see cref="StylusPoint"/> class with the default pressure.</summary>
    /// <param name="x">The horizontal coordinate.</param>
    /// <param name="y">The vertical coordinate.</param>
    public StylusPoint(double x, double y)
        : this(x, y, DefaultPressure, null, null, validateAdditionalData: false, validatePressureFactor: false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="StylusPoint"/> class with an explicit pressure factor.</summary>
    /// <param name="x">The horizontal coordinate.</param>
    /// <param name="y">The vertical coordinate.</param>
    /// <param name="pressureFactor">The pressure factor.</param>
    public StylusPoint(double x, double y, float pressureFactor)
        : this(x, y, pressureFactor, null, null, validateAdditionalData: false, validatePressureFactor: true)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="StylusPoint"/> class with a description and additional values.</summary>
    /// <param name="x">The horizontal coordinate.</param>
    /// <param name="y">The vertical coordinate.</param>
    /// <param name="pressureFactor">The pressure factor.</param>
    /// <param name="stylusPointDescription">The property description.</param>
    /// <param name="additionalValues">The values after X, Y, and normal pressure.</param>
    public StylusPoint(
        double x,
        double y,
        float pressureFactor,
        StylusPointDescription stylusPointDescription,
        int[] additionalValues)
        : this(x, y, pressureFactor, stylusPointDescription, additionalValues, validateAdditionalData: true, validatePressureFactor: true)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="StylusPoint"/> class for trusted internal paths.</summary>
    /// <param name="x">The horizontal coordinate.</param>
    /// <param name="y">The vertical coordinate.</param>
    /// <param name="pressureFactor">The pressure factor.</param>
    /// <param name="stylusPointDescription">The property description.</param>
    /// <param name="additionalValues">The additional property values.</param>
    /// <param name="validateAdditionalData">Whether to validate and pack additional values.</param>
    /// <param name="validatePressureFactor">Whether to validate the pressure factor.</param>
    [SuppressMessage("Maintainability", "SST1442", Justification = "Preserve the canonical constructor validation order and branches.")]
    [SuppressMessage("Reliability", "SST1473", Justification = "Preserve WPF's observed NaN acceptance behavior.")]
    [SuppressMessage("Style", "SST1486", Justification = "Repeated literal preserves the exact canonical exception messages without adding a field.")]
    internal StylusPoint(
        double x,
        double y,
        float pressureFactor,
        StylusPointDescription stylusPointDescription,
        int[] additionalValues,
        bool validateAdditionalData,
        bool validatePressureFactor)
    {
        if (double.IsNaN(x))
        {
            throw new ArgumentOutOfRangeException(nameof(x), "Value cannot be Double.NaN.");
        }

        if (double.IsNaN(y))
        {
            throw new ArgumentOutOfRangeException(nameof(y), "Value cannot be Double.NaN.");
        }

        if (validatePressureFactor && (pressureFactor == float.NaN || pressureFactor < 0.0F || pressureFactor > 1.0F))
        {
            throw new ArgumentOutOfRangeException(nameof(pressureFactor), "Pressure must be a value between 0 and 1.");
        }

        _x = GetClampedXYValue(x);
        _y = GetClampedXYValue(y);
        _stylusPointDescription = stylusPointDescription;
        _additionalValues = additionalValues;
        _pressureFactor = pressureFactor;
        if (!validateAdditionalData)
        {
            return;
        }

        ArgumentNullException.ThrowIfNull(stylusPointDescription);
        if (stylusPointDescription.PropertyCount > StylusPointDescription.RequiredCountOfProperties)
        {
            ArgumentNullException.ThrowIfNull(additionalValues);
        }

        if (additionalValues is null)
        {
            return;
        }

        var properties = stylusPointDescription.GetStylusPointProperties();
        var expectedAdditionalValues = properties.Count - StylusPointDescription.RequiredCountOfProperties;
        if (additionalValues.Length != expectedAdditionalValues)
        {
            throw new ArgumentException(
                "The additional data passed in does not match what is expected based on the StylusPointDescription.",
                nameof(additionalValues));
        }

        _additionalValues = new int[stylusPointDescription.GetExpectedAdditionalDataCount()];
        for (var propertyIndex = StylusPointDescription.RequiredCountOfProperties; propertyIndex < properties.Count; propertyIndex++)
        {
            SetPropertyValue(
                properties[propertyIndex],
                additionalValues[propertyIndex - StylusPointDescription.RequiredCountOfProperties],
                copyBeforeWrite: false);
        }
    }

    /// <summary>Gets or sets the horizontal coordinate.</summary>
    public double X
    {
        get => _x;
        set
        {
            if (double.IsNaN(value))
            {
                throw new ArgumentOutOfRangeException(nameof(X), "Value cannot be Double.NaN.");
            }

            _x = GetClampedXYValue(value);
        }
    }

    /// <summary>Gets or sets the vertical coordinate.</summary>
    public double Y
    {
        get => _y;
        set
        {
            if (double.IsNaN(value))
            {
                throw new ArgumentOutOfRangeException(nameof(Y), "Value cannot be Double.NaN.");
            }

            _y = GetClampedXYValue(value);
        }
    }

    /// <summary>Gets or sets the pressure factor.</summary>
    public float PressureFactor
    {
        [SuppressMessage("Style", "SST1197", Justification = "Preserve canonical ordered pressure clamping and NaN behavior.")]
        get
        {
            if (_pressureFactor > 1.0F)
            {
                return 1.0F;
            }

            if (_pressureFactor < 0.0F)
            {
                return 0.0F;
            }

            return _pressureFactor;
        }

        set
        {
            if (value < 0.0F || value > 1.0F)
            {
                throw new ArgumentOutOfRangeException(nameof(PressureFactor), "Pressure must be a value between 0 and 1.");
            }

            _pressureFactor = value;
        }
    }

    /// <summary>Gets the properties contained by the point.</summary>
    public StylusPointDescription Description
    {
        get
        {
            _stylusPointDescription ??= new StylusPointDescription();
            return _stylusPointDescription;
        }

        internal set
        {
            Debug.Assert(value is not null && StylusPointDescription.AreCompatible(value, Description), "Incompatible description");
            _stylusPointDescription = value;
        }
    }

    /// <summary>Gets a value indicating whether the point has the default pressure.</summary>
    [SuppressMessage("Performance", "SST1460", Justification = "Preserve canonical method metadata without IsReadOnlyAttribute.")]
    [SuppressMessage("Reliability", "SST1473", Justification = "Canonical equality intentionally compares the exact stored pressure.")]
    internal bool HasDefaultPressure => _pressureFactor == DefaultPressure;

    /// <summary>Determines whether the point contains a property.</summary>
    /// <param name="stylusPointProperty">The property to locate.</param>
    /// <returns>Whether the property is present.</returns>
    public bool HasProperty(StylusPointProperty stylusPointProperty) => Description.HasProperty(stylusPointProperty);

    /// <summary>Gets a property value.</summary>
    /// <param name="stylusPointProperty">The property to read.</param>
    /// <returns>The integer property value.</returns>
    public int GetPropertyValue(StylusPointProperty stylusPointProperty)
    {
        ArgumentNullException.ThrowIfNull(stylusPointProperty);
        if (stylusPointProperty.Id == StylusPointPropertyIds.X)
        {
            return (int)_x;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.Y)
        {
            return (int)_y;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.NormalPressure)
        {
            var info = Description.GetPropertyInfo(StylusPointProperties.NormalPressure);
            return (int)(_pressureFactor * info.Maximum);
        }

        var propertyIndex = Description.GetPropertyIndex(stylusPointProperty.Id);
        if (propertyIndex == -1)
        {
            throw new ArgumentException(
                "The StylusPoint does not support the specified StylusPointProperty.",
                nameof(stylusPointProperty));
        }

        if (!stylusPointProperty.IsButton)
        {
            return _additionalValues[propertyIndex - StylusPointDescription.RequiredCountOfProperties];
        }

        var buttonData = _additionalValues[_additionalValues.Length - 1];
        var bit = 1 << Description.GetButtonBitPosition(stylusPointProperty);
        return (buttonData & bit) == 0 ? 0 : 1;
    }

    /// <summary>Sets a supported property value.</summary>
    /// <param name="stylusPointProperty">The property to set.</param>
    /// <param name="value">The integer value.</param>
    public void SetPropertyValue(StylusPointProperty stylusPointProperty, int value) =>
        SetPropertyValue(stylusPointProperty, value, copyBeforeWrite: true);

    /// <summary>Sets a supported property value and optionally copies additional data.</summary>
    /// <param name="stylusPointProperty">The property to set.</param>
    /// <param name="value">The integer value.</param>
    /// <param name="copyBeforeWrite">Whether to copy additional data before mutation.</param>
    [SuppressMessage("Maintainability", "SST1442", Justification = "Preserve the canonical property dispatch and validation branches.")]
    internal void SetPropertyValue(StylusPointProperty stylusPointProperty, int value, bool copyBeforeWrite)
    {
        ArgumentNullException.ThrowIfNull(stylusPointProperty);
        if (stylusPointProperty.Id == StylusPointPropertyIds.X)
        {
            _x = GetClampedXYValue(value);
            return;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.Y)
        {
            _y = GetClampedXYValue(value);
            return;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.NormalPressure)
        {
            var info = Description.GetPropertyInfo(StylusPointProperties.NormalPressure);
            _pressureFactor = info.Maximum == 0
                ? 0.0F
                : Convert.ToSingle(info.Minimum + value) / Convert.ToSingle(info.Maximum);
            return;
        }

        var propertyIndex = Description.GetPropertyIndex(stylusPointProperty.Id);
        if (propertyIndex == -1)
        {
            throw new ArgumentException(
                "The StylusPoint does not support the specified StylusPointProperty.",
                "propertyId");
        }

        if (stylusPointProperty.IsButton)
        {
            if (value is < 0 or > 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    "StylusPointPropertyInfos that are buttons must have a minimum of 0 and a maximum of 1.");
            }

            if (copyBeforeWrite)
            {
                CopyAdditionalData();
            }

            var lastIndex = _additionalValues.Length - 1;
            var buttonData = _additionalValues[lastIndex];
            var bit = 1 << Description.GetButtonBitPosition(stylusPointProperty);
            buttonData = value == 0 ? buttonData & ~bit : buttonData | bit;
            _additionalValues[lastIndex] = buttonData;
            return;
        }

        if (copyBeforeWrite)
        {
            CopyAdditionalData();
        }

        _additionalValues[propertyIndex - StylusPointDescription.RequiredCountOfProperties] = value;
    }

    /// <summary>Converts a stylus point to a point.</summary>
    /// <param name="stylusPoint">The stylus point.</param>
    [SuppressMessage("Style", "SST1202", Justification = "Preserve canonical source and metadata order.")]
    public static explicit operator Point(StylusPoint stylusPoint) => new(stylusPoint.X, stylusPoint.Y);

    /// <summary>Converts this value to a point.</summary>
    /// <returns>The coordinate point.</returns>
    [SuppressMessage("Performance", "SST1460", Justification = "Preserve canonical method metadata without IsReadOnlyAttribute.")]
    public Point ToPoint() => new(X, Y);

    /// <summary>Determines whether two points are equal.</summary>
    /// <param name="stylusPoint1">The first point.</param>
    /// <param name="stylusPoint2">The second point.</param>
    /// <returns>Whether the points are equal.</returns>
    [SuppressMessage("Style", "SST1204", Justification = "Preserve canonical source and metadata order.")]
    public static bool operator ==(StylusPoint stylusPoint1, StylusPoint stylusPoint2) => Equals(stylusPoint1, stylusPoint2);

    /// <summary>Determines whether two points differ.</summary>
    /// <param name="stylusPoint1">The first point.</param>
    /// <param name="stylusPoint2">The second point.</param>
    /// <returns>Whether the points differ.</returns>
    public static bool operator !=(StylusPoint stylusPoint1, StylusPoint stylusPoint2) => !Equals(stylusPoint1, stylusPoint2);

    /// <summary>Determines whether two points are equal.</summary>
    /// <param name="stylusPoint1">The first point.</param>
    /// <param name="stylusPoint2">The second point.</param>
    /// <returns>Whether the points are equal.</returns>
    [SuppressMessage("Reliability", "SST1473", Justification = "Canonical equality requires exact coordinate and pressure comparisons.")]
    public static bool Equals(StylusPoint stylusPoint1, StylusPoint stylusPoint2)
    {
        if (stylusPoint1._x != stylusPoint2._x ||
            stylusPoint1._y != stylusPoint2._y ||
            stylusPoint1._pressureFactor != stylusPoint2._pressureFactor)
        {
            return false;
        }

        if (stylusPoint1._additionalValues is null && stylusPoint2._additionalValues is null)
        {
            Debug.Assert(
                StylusPointDescription.AreCompatible(stylusPoint1.Description, stylusPoint2.Description),
                "Default descriptions must be compatible");
            return true;
        }

        if (!ReferenceEquals(stylusPoint1.Description, stylusPoint2.Description) &&
            !StylusPointDescription.AreCompatible(stylusPoint1.Description, stylusPoint2.Description))
        {
            return false;
        }

        for (var index = 0; index < stylusPoint1._additionalValues.Length; index++)
        {
            if (stylusPoint1._additionalValues[index] != stylusPoint2._additionalValues[index])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether an object is an equal stylus point.</summary>
    /// <param name="o">The object to compare.</param>
    /// <returns>Whether the object is equal.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserve the canonical public parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Preserve the canonical public parameter name.")]
    public override bool Equals(object o) => o is StylusPoint value && Equals(this, value);

    /// <summary>Determines whether another stylus point is equal.</summary>
    /// <param name="value">The point to compare.</param>
    /// <returns>Whether the point is equal.</returns>
    [SuppressMessage("Style", "SST1318", Justification = "Preserve the canonical public parameter name.")]
    public bool Equals(StylusPoint value) => Equals(this, value);

    /// <summary>Gets the point's hash code.</summary>
    /// <returns>The hash code.</returns>
    [SuppressMessage("Reliability", "SST1482", Justification = "Preserve the canonical hash algorithm for this mutable value type.")]
    public override int GetHashCode()
    {
        var hash = _x.GetHashCode() ^ _y.GetHashCode() ^ _pressureFactor.GetHashCode();
        if (_stylusPointDescription is not null)
        {
            hash ^= _stylusPointDescription.GetHashCode();
        }

        if (_additionalValues is not null)
        {
            for (var index = 0; index < _additionalValues.Length; index++)
            {
                hash ^= _additionalValues[index];
            }
        }

        return hash;
    }

    /// <summary>Gets the internal additional-data array.</summary>
    /// <returns>The internal array.</returns>
    [SuppressMessage("Performance", "SST1460", Justification = "Preserve canonical method metadata without IsReadOnlyAttribute.")]
    internal int[] GetAdditionalData() => _additionalValues;

    /// <summary>Gets the unclamped pressure factor.</summary>
    /// <returns>The stored pressure factor.</returns>
    [SuppressMessage("Performance", "SST1460", Justification = "Preserve canonical method metadata without IsReadOnlyAttribute.")]
    internal float GetUntruncatedPressureFactor() => _pressureFactor;

    /// <summary>Gets packet data with true pressure when present.</summary>
    /// <returns>The packet data.</returns>
    internal int[] GetPacketData()
    {
        var count = StylusPointDescription.RequiredPressureIndex + (_additionalValues?.Length ?? 0);
        if (Description.ContainsTruePressure)
        {
            count++;
        }

        var data = new int[count];
        data[0] = (int)_x;
        data[1] = (int)_y;
        var startIndex = 2;
        if (Description.ContainsTruePressure)
        {
            startIndex = StylusPointDescription.RequiredCountOfProperties;
            data[2] = GetPropertyValue(StylusPointProperties.NormalPressure);
        }

        if (_additionalValues is not null)
        {
            for (var index = 0; index < _additionalValues.Length; index++)
            {
                data[index + startIndex] = _additionalValues[index];
            }
        }

        return data;
    }

    /// <summary>Copies additional data before a public mutation.</summary>
    private void CopyAdditionalData() => _additionalValues = (int[])_additionalValues?.Clone();

    /// <summary>Clamps a coordinate to the supported range.</summary>
    /// <param name="xyValue">The coordinate.</param>
    /// <returns>The clamped coordinate.</returns>
    [SuppressMessage("Style", "SST1197", Justification = "Preserve canonical ordered coordinate clamping.")]
    [SuppressMessage("Style", "SST1204", Justification = "Preserve canonical source and metadata order.")]
    [SuppressMessage("Naming", "SST1305", Justification = "Preserve the canonical private parameter name.")]
    private static double GetClampedXYValue(double xyValue)
    {
        if (xyValue > MaxXY)
        {
            return MaxXY;
        }

        if (xyValue < MinXY)
        {
            return MinXY;
        }

        return xyValue;
    }
}
