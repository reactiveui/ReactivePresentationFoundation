// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>
/// The system gesture features of a pen or touch contact that an element leaves on, which are the values of the inherited <c>Stylus</c> properties
/// <c>IsPressAndHoldEnabled</c>, <c>IsFlicksEnabled</c>, <c>IsTapFeedbackEnabled</c> and <c>IsTouchFeedbackEnabled</c> of the element under the contact.
/// </summary>
[Flags]
internal enum NativeSystemGestureOptions
{
    /// <summary>No feature is on.</summary>
    None = 0,

    /// <summary>The press and hold gesture, which the system turns into a right click, is on.</summary>
    PressAndHold = 1,

    /// <summary>Flicks, which the system turns into scrolling or navigation keys, are on.</summary>
    Flicks = PressAndHold << 1,

    /// <summary>The visual feedback of a tap of a pen is on.</summary>
    TapFeedback = Flicks << 1,

    /// <summary>The visual feedback of a touch is on.</summary>
    TouchFeedback = TapFeedback << 1,

    /// <summary>Every feature is on.</summary>
    All = PressAndHold | Flicks | TapFeedback | TouchFeedback,
}
