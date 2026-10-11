// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 StylusPointProperties.cs:
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows.Input;

#nullable disable

/// <summary>Provides the standard stylus point property identifiers and button classifications.</summary>
public static class StylusPointProperties
{
    /// <summary>Identifies the x-coordinate in tablet coordinate space.</summary>
    public static readonly StylusPointProperty X = new(StylusPointPropertyIds.X, false);

    /// <summary>Identifies the y-coordinate in tablet coordinate space.</summary>
    public static readonly StylusPointProperty Y = new(StylusPointPropertyIds.Y, false);

    /// <summary>Identifies the distance of the pen tip from the tablet surface.</summary>
    public static readonly StylusPointProperty Z = new(StylusPointPropertyIds.Z, false);

    /// <summary>Identifies the width of contact on the tablet surface.</summary>
    public static readonly StylusPointProperty Width = new(StylusPointPropertyIds.Width, false);

    /// <summary>Identifies the height of contact on the tablet surface.</summary>
    public static readonly StylusPointProperty Height = new(StylusPointPropertyIds.Height, false);

    /// <summary>Identifies the system touch property.</summary>
    public static readonly StylusPointProperty SystemTouch = new(StylusPointPropertyIds.SystemTouch, false);

    /// <summary>Identifies the current pen pointer status.</summary>
    public static readonly StylusPointProperty PacketStatus = new(StylusPointPropertyIds.PacketStatus, false);

    /// <summary>Identifies the packet serial number.</summary>
    public static readonly StylusPointProperty SerialNumber = new(StylusPointPropertyIds.SerialNumber, false);

    /// <summary>Identifies downward pressure of the pen tip.</summary>
    public static readonly StylusPointProperty NormalPressure = new(StylusPointPropertyIds.NormalPressure, false);

    /// <summary>Identifies diagonal pressure of the pen tip.</summary>
    public static readonly StylusPointProperty TangentPressure = new(StylusPointPropertyIds.TangentPressure, false);

    /// <summary>Identifies pressure on a pressure sensitive button.</summary>
    public static readonly StylusPointProperty ButtonPressure = new(StylusPointPropertyIds.ButtonPressure, false);

    /// <summary>Identifies the x-tilt orientation of the pen.</summary>
    public static readonly StylusPointProperty XTiltOrientation = new(StylusPointPropertyIds.XTiltOrientation, false);

    /// <summary>Identifies the y-tilt orientation of the pen.</summary>
    public static readonly StylusPointProperty YTiltOrientation = new(StylusPointPropertyIds.YTiltOrientation, false);

    /// <summary>Identifies clockwise rotation of the pen about the z-axis.</summary>
    public static readonly StylusPointProperty AzimuthOrientation = new(StylusPointPropertyIds.AzimuthOrientation, false);

    /// <summary>Identifies the angle between the pen axis and tablet surface.</summary>
    public static readonly StylusPointProperty AltitudeOrientation = new(StylusPointPropertyIds.AltitudeOrientation, false);

    /// <summary>Identifies clockwise rotation of the pen about its own axis.</summary>
    public static readonly StylusPointProperty TwistOrientation = new(StylusPointPropertyIds.TwistOrientation, false);

    /// <summary>Identifies pitch rotation reported by a three-dimensional digitizer.</summary>
    public static readonly StylusPointProperty PitchRotation = new(StylusPointPropertyIds.PitchRotation, false);

    /// <summary>Identifies roll rotation reported by a three-dimensional digitizer.</summary>
    public static readonly StylusPointProperty RollRotation = new(StylusPointPropertyIds.RollRotation, false);

    /// <summary>Identifies yaw rotation reported by a three-dimensional digitizer.</summary>
    public static readonly StylusPointProperty YawRotation = new(StylusPointPropertyIds.YawRotation, false);

    /// <summary>Identifies the stylus tip button.</summary>
    public static readonly StylusPointProperty TipButton = new(StylusPointPropertyIds.TipButton, true);

    /// <summary>Identifies the stylus barrel button.</summary>
    public static readonly StylusPointProperty BarrelButton = new(StylusPointPropertyIds.BarrelButton, true);

    /// <summary>Identifies the secondary stylus tip button.</summary>
    public static readonly StylusPointProperty SecondaryTipButton = new(StylusPointPropertyIds.SecondaryTipButton, true);
}
