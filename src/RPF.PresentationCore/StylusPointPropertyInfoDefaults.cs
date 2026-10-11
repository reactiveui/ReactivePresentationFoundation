// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 StylusPointPropertyInfoDefaults.cs:
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Input;

#nullable disable

/// <summary>Supplies canonical default stylus property metrics and shared fallback instances.</summary>
internal static class StylusPointPropertyInfoDefaults
{
    /// <summary>The default X metrics.</summary>
    internal static readonly StylusPointPropertyInfo X =
        new(StylusPointProperties.X, int.MinValue, int.MaxValue, StylusPointPropertyUnit.Centimeters, 1000.0F);

    /// <summary>The default Y metrics.</summary>
    internal static readonly StylusPointPropertyInfo Y =
        new(StylusPointProperties.Y, int.MinValue, int.MaxValue, StylusPointPropertyUnit.Centimeters, 1000.0F);

    /// <summary>The default Z metrics.</summary>
    internal static readonly StylusPointPropertyInfo Z =
        new(StylusPointProperties.Z, int.MinValue, int.MaxValue, StylusPointPropertyUnit.Centimeters, 1000.0F);

    /// <summary>The default width metrics.</summary>
    internal static readonly StylusPointPropertyInfo Width =
        new(StylusPointProperties.Width, int.MinValue, int.MaxValue, StylusPointPropertyUnit.Centimeters, 1000.0F);

    /// <summary>The default height metrics.</summary>
    internal static readonly StylusPointPropertyInfo Height =
        new(StylusPointProperties.Height, int.MinValue, int.MaxValue, StylusPointPropertyUnit.Centimeters, 1000.0F);

    /// <summary>The default system touch metrics.</summary>
    internal static readonly StylusPointPropertyInfo SystemTouch = new(StylusPointProperties.SystemTouch, 0, 1, StylusPointPropertyUnit.None, 1.0F);

    /// <summary>The default packet status metrics.</summary>
    internal static readonly StylusPointPropertyInfo PacketStatus =
        new(StylusPointProperties.PacketStatus, int.MinValue, int.MaxValue, StylusPointPropertyUnit.None, 1.0F);

    /// <summary>The default serial number metrics.</summary>
    internal static readonly StylusPointPropertyInfo SerialNumber =
        new(StylusPointProperties.SerialNumber, int.MinValue, int.MaxValue, StylusPointPropertyUnit.None, 1.0F);

    /// <summary>The default normal pressure metrics.</summary>
    internal static readonly StylusPointPropertyInfo NormalPressure = new(StylusPointProperties.NormalPressure, 0, 1023, StylusPointPropertyUnit.None, 1.0F);

    /// <summary>The default tangent pressure metrics.</summary>
    internal static readonly StylusPointPropertyInfo TangentPressure = new(StylusPointProperties.TangentPressure, 0, 1023, StylusPointPropertyUnit.None, 1.0F);

    /// <summary>The default button pressure metrics.</summary>
    internal static readonly StylusPointPropertyInfo ButtonPressure = new(StylusPointProperties.ButtonPressure, 0, 1023, StylusPointPropertyUnit.None, 1.0F);

    /// <summary>The default X tilt orientation metrics.</summary>
    internal static readonly StylusPointPropertyInfo XTiltOrientation = new(StylusPointProperties.XTiltOrientation, 0, 3600, StylusPointPropertyUnit.Degrees, 10.0F);

    /// <summary>The default Y tilt orientation metrics.</summary>
    internal static readonly StylusPointPropertyInfo YTiltOrientation = new(StylusPointProperties.YTiltOrientation, 0, 3600, StylusPointPropertyUnit.Degrees, 10.0F);

    /// <summary>The default azimuth orientation metrics.</summary>
    internal static readonly StylusPointPropertyInfo AzimuthOrientation = new(StylusPointProperties.AzimuthOrientation, 0, 3600, StylusPointPropertyUnit.Degrees, 10.0F);

    /// <summary>The default altitude orientation metrics.</summary>
    internal static readonly StylusPointPropertyInfo AltitudeOrientation = new(StylusPointProperties.AltitudeOrientation, -900, 900, StylusPointPropertyUnit.Degrees, 10.0F);

    /// <summary>The default twist orientation metrics.</summary>
    internal static readonly StylusPointPropertyInfo TwistOrientation = new(StylusPointProperties.TwistOrientation, 0, 3600, StylusPointPropertyUnit.Degrees, 10.0F);

    /// <summary>The default pitch rotation metrics.</summary>
    internal static readonly StylusPointPropertyInfo PitchRotation =
        new(StylusPointProperties.PitchRotation, int.MinValue, int.MaxValue, StylusPointPropertyUnit.None, 1.0F);

    /// <summary>The default roll rotation metrics.</summary>
    internal static readonly StylusPointPropertyInfo RollRotation =
        new(StylusPointProperties.RollRotation, int.MinValue, int.MaxValue, StylusPointPropertyUnit.None, 1.0F);

    /// <summary>The default yaw rotation metrics.</summary>
    internal static readonly StylusPointPropertyInfo YawRotation =
        new(StylusPointProperties.YawRotation, int.MinValue, int.MaxValue, StylusPointPropertyUnit.None, 1.0F);

    /// <summary>The default tip button metrics.</summary>
    internal static readonly StylusPointPropertyInfo TipButton = new(StylusPointProperties.TipButton, 0, 1, StylusPointPropertyUnit.None, 1.0F);

    /// <summary>The default barrel button metrics.</summary>
    internal static readonly StylusPointPropertyInfo BarrelButton = new(StylusPointProperties.BarrelButton, 0, 1, StylusPointPropertyUnit.None, 1.0F);

    /// <summary>The default secondary tip button metrics.</summary>
    internal static readonly StylusPointPropertyInfo SecondaryTipButton = new(StylusPointProperties.SecondaryTipButton, 0, 1, StylusPointPropertyUnit.None, 1.0F);

    /// <summary>The shared default metrics for an unknown value property.</summary>
    internal static readonly StylusPointPropertyInfo DefaultValue =
        new(new StylusPointProperty(Guid.NewGuid(), false), int.MinValue, int.MaxValue, StylusPointPropertyUnit.None, 1.0F);

    /// <summary>The shared default metrics for an unknown button property.</summary>
    internal static readonly StylusPointPropertyInfo DefaultButton =
        new(new StylusPointProperty(Guid.NewGuid(), true), 0, 1, StylusPointPropertyUnit.None, 1.0F);

    /// <summary>Returns the canonical shared default metadata for the property identifier or button classification.</summary>
    /// <param name="stylusPointProperty">The property to look up.</param>
    /// <returns>The matching known default or shared unknown-property default.</returns>
    [SuppressMessage("Maintainability", "SST1443", Justification = "The canonical default lookup must compare all 22 identifiers in order before choosing a shared fallback.")]
    [SuppressMessage("Maintainability", "SST1523", Justification = "The canonical default lookup must compare all 22 identifiers in order before choosing a shared fallback.")]
    [SuppressMessage("Maintainability", "SST1442", Justification = "The canonical ordered lookup preserves every known identifier and shared fallback identity.")]
    internal static StylusPointPropertyInfo GetStylusPointPropertyInfoDefault(StylusPointProperty stylusPointProperty)
    {
        if (stylusPointProperty.Id == StylusPointPropertyIds.X)
        {
            return X;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.Y)
        {
            return Y;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.Z)
        {
            return Z;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.Width)
        {
            return Width;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.Height)
        {
            return Height;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.SystemTouch)
        {
            return SystemTouch;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.PacketStatus)
        {
            return PacketStatus;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.SerialNumber)
        {
            return SerialNumber;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.NormalPressure)
        {
            return NormalPressure;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.TangentPressure)
        {
            return TangentPressure;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.ButtonPressure)
        {
            return ButtonPressure;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.XTiltOrientation)
        {
            return XTiltOrientation;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.YTiltOrientation)
        {
            return YTiltOrientation;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.AzimuthOrientation)
        {
            return AzimuthOrientation;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.AltitudeOrientation)
        {
            return AltitudeOrientation;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.TwistOrientation)
        {
            return TwistOrientation;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.PitchRotation)
        {
            return PitchRotation;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.RollRotation)
        {
            return RollRotation;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.YawRotation)
        {
            return YawRotation;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.TipButton)
        {
            return TipButton;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.BarrelButton)
        {
            return BarrelButton;
        }

        if (stylusPointProperty.Id == StylusPointPropertyIds.SecondaryTipButton)
        {
            return SecondaryTipButton;
        }

        return stylusPointProperty.IsButton ? DefaultButton : DefaultValue;
    }
}
