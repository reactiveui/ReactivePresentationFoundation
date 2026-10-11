// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <summary>Specifies the unit of wheel movement.</summary>
public enum ServoWheelDeltaMode
{
    /// <summary>Movement in pixels.</summary>
    Pixel = 0,

    /// <summary>Movement in lines.</summary>
    Line = 1,

    /// <summary>Movement in pages.</summary>
    Page = 2,
}
