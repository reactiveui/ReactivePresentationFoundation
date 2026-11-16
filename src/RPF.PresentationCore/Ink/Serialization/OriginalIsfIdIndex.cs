// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/ISFTagAndGuidCache.cs.
namespace System.Windows.Ink.Serialization;

/// <summary>Names the positions of the GUIDs that the first version of the format reserves.</summary>
internal enum OriginalIsfIdIndex : uint
{
    /// <summary>The X coordinate.</summary>
    X = 0,

    /// <summary>The Y coordinate.</summary>
    Y = 1,

    /// <summary>The Z coordinate.</summary>
    Z = 2,

    /// <summary>The packet status.</summary>
    PacketStatus = 3,

    /// <summary>The timer tick.</summary>
    TimerTick = 4,

    /// <summary>The serial number.</summary>
    SerialNumber = 5,

    /// <summary>The normal pressure.</summary>
    NormalPressure = 6,

    /// <summary>The tangent pressure.</summary>
    TangentPressure = 7,

    /// <summary>The button pressure.</summary>
    ButtonPressure = 8,

    /// <summary>The tilt around the X axis.</summary>
    XTiltOrientation = 9,

    /// <summary>The tilt around the Y axis.</summary>
    YTiltOrientation = 10,

    /// <summary>The azimuth.</summary>
    AzimuthOrientation = 11,

    /// <summary>The altitude.</summary>
    AltitudeOrientation = 12,

    /// <summary>The twist.</summary>
    TwistOrientation = 13,

    /// <summary>The pitch.</summary>
    PitchRotation = 14,

    /// <summary>The roll.</summary>
    RollRotation = 15,

    /// <summary>The yaw.</summary>
    YawRotation = 16,

    /// <summary>The pen style.</summary>
    PenStyle = 17,

    /// <summary>The color.</summary>
    ColorRef = 18,

    /// <summary>The stylus width.</summary>
    StylusWidth = 19,

    /// <summary>The stylus height.</summary>
    StylusHeight = 20,

    /// <summary>The pen tip.</summary>
    PenTip = 21,

    /// <summary>The drawing flags.</summary>
    DrawingFlags = 22,

    /// <summary>The cursor identifier.</summary>
    CursorId = 23,

    /// <summary>The word alternates.</summary>
    WordAlternates = 24,

    /// <summary>The character alternates.</summary>
    CharAlternates = 25,

    /// <summary>The ink metrics.</summary>
    InkMetrics = 26,

    /// <summary>The guide structure.</summary>
    GuideStructure = 27,

    /// <summary>The time stamp.</summary>
    Timestamp = 28,

    /// <summary>The language.</summary>
    Language = 29,

    /// <summary>The transparency.</summary>
    Transparency = 30,

    /// <summary>The curve fitting error.</summary>
    CurveFittingError = 31,

    /// <summary>The recognition lattice.</summary>
    RecoLattice = 32,

    /// <summary>The cursor down state.</summary>
    CursorDown = 33,

    /// <summary>The secondary tip switch.</summary>
    SecondaryTipSwitch = 34,

    /// <summary>The barrel down state.</summary>
    BarrelDown = 35,

    /// <summary>The tablet pick.</summary>
    TabletPick = 36,

    /// <summary>The raster operation.</summary>
    RasterOperation = 37,
}
