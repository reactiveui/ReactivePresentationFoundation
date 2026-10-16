// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Defines the canonical SystemGesture input values.</summary>
public enum SystemGesture
{
    /// <summary>Identifies None.</summary>
    None = 0,

    /// <summary>Identifies Tap.</summary>
    Tap = 16,

    /// <summary>Identifies RightTap.</summary>
    RightTap = 18,

    /// <summary>Identifies Drag.</summary>
    Drag = 19,

    /// <summary>Identifies RightDrag.</summary>
    RightDrag = 20,

    /// <summary>Identifies HoldEnter.</summary>
    HoldEnter = 21,

    /// <summary>Identifies HoldLeave.</summary>
    HoldLeave = 22,

    /// <summary>Identifies HoverEnter.</summary>
    HoverEnter = 23,

    /// <summary>Identifies HoverLeave.</summary>
    HoverLeave = 24,

    /// <summary>Identifies Flick.</summary>
    Flick = 31,

    /// <summary>Identifies TwoFingerTap.</summary>
    TwoFingerTap = 4_352,
}
