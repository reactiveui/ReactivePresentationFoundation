// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 StylusPointPropertyInfo.cs:
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Input;

#nullable disable

/// <summary>Describes the range, unit and resolution of a stylus point property.</summary>
public class StylusPointPropertyInfo : StylusPointProperty
{
    /// <summary>The minimum property value.</summary>
    private readonly int _min;

    /// <summary>The maximum property value.</summary>
    private readonly int _max;

    /// <summary>The property unit.</summary>
    private readonly StylusPointPropertyUnit _unit;

    /// <summary>The property resolution.</summary>
    private float _resolution;

    /// <summary>Initializes a new instance of the <see cref="StylusPointPropertyInfo"/> class with default metrics.</summary>
    /// <param name="stylusPointProperty">The property whose default metrics are used.</param>
    public StylusPointPropertyInfo(StylusPointProperty stylusPointProperty)
        : base(stylusPointProperty)
    {
        var info = StylusPointPropertyInfoDefaults.GetStylusPointPropertyInfoDefault(stylusPointProperty);
        _min = info.Minimum;
        _max = info.Maximum;
        _resolution = info.Resolution;
        _unit = info.Unit;
    }

    /// <summary>Initializes a new instance of the <see cref="StylusPointPropertyInfo"/> class with explicit metrics.</summary>
    /// <param name="stylusPointProperty">The property whose identity and button classification are copied.</param>
    /// <param name="minimum">The minimum property value.</param>
    /// <param name="maximum">The maximum property value.</param>
    /// <param name="unit">The property unit.</param>
    /// <param name="resolution">The property resolution.</param>
    public StylusPointPropertyInfo(StylusPointProperty stylusPointProperty, int minimum, int maximum, StylusPointPropertyUnit unit, float resolution)
        : base(stylusPointProperty)
    {
        if (!StylusPointPropertyUnitHelper.IsDefined(unit))
        {
            throw new InvalidEnumArgumentException(nameof(unit), (int)unit, typeof(StylusPointPropertyUnit));
        }

        if (maximum < minimum)
        {
            throw new ArgumentException("'{0}' must be greater than or equal to '{1}'.", nameof(maximum));
        }

        if (resolution < 0.0F)
        {
            throw new ArgumentException("Resolution must be at least 0.0f.", nameof(resolution));
        }

        _min = minimum;
        _max = maximum;
        _resolution = resolution;
        _unit = unit;
    }

    /// <summary>Gets the minimum property value.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessor preserves canonical metadata without CompilerGeneratedAttribute.")]
    public int Minimum => _min;

    /// <summary>Gets the maximum property value.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessor preserves canonical metadata without CompilerGeneratedAttribute.")]
    public int Maximum => _max;

    /// <summary>Gets the property resolution.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without CompilerGeneratedAttribute.")]
    public float Resolution
    {
        get => _resolution;
        internal set => _resolution = value;
    }

    /// <summary>Gets the property unit.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessor preserves canonical metadata without CompilerGeneratedAttribute.")]
    public StylusPointPropertyUnit Unit => _unit;

    /// <summary>Determines compatibility from property identity and button classification without comparing metrics.</summary>
    /// <param name="stylusPointPropertyInfo1">The first property metadata.</param>
    /// <param name="stylusPointPropertyInfo2">The second property metadata.</param>
    /// <returns>Whether both properties have the same identifier and button classification.</returns>
    internal static bool AreCompatible(StylusPointPropertyInfo stylusPointPropertyInfo1, StylusPointPropertyInfo stylusPointPropertyInfo2)
    {
        if (stylusPointPropertyInfo1 is null || stylusPointPropertyInfo2 is null)
        {
            throw new ArgumentNullException("stylusPointPropertyInfo");
        }

        Debug.Assert(
            stylusPointPropertyInfo1.Id != StylusPointPropertyIds.X &&
            stylusPointPropertyInfo1.Id != StylusPointPropertyIds.Y &&
            stylusPointPropertyInfo2.Id != StylusPointPropertyIds.X &&
            stylusPointPropertyInfo2.Id != StylusPointPropertyIds.Y,
            "Why are you checking X, Y for compatibility?  They're always compatible");
        return stylusPointPropertyInfo1.Id == stylusPointPropertyInfo2.Id &&
            stylusPointPropertyInfo1.IsButton == stylusPointPropertyInfo2.IsButton;
    }
}
