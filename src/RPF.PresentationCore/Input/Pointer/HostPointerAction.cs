// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Input;

/// <summary>Identifies what happened to a pen or touch contact in a host pointer report. This type is an RPF addition that has no WPF counterpart.</summary>
public enum HostPointerAction
{
    /// <summary>The contact or the pen in the air moved, or its pressure, tilt or buttons changed.</summary>
    Move = 0,

    /// <summary>The contact touched the surface.</summary>
    Down = 1,

    /// <summary>The contact left the surface.</summary>
    Up = 2,

    /// <summary>The contact was cancelled by the system and must not complete as a tap or a click.</summary>
    Cancel = 3,

    /// <summary>The pen came into the range of the tablet.</summary>
    ProximityIn = 4,

    /// <summary>The pen left the range of the tablet.</summary>
    ProximityOut = 5,
}
