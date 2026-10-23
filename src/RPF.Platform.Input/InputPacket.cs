// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Input;

/// <summary>One ordered input event in the host's fixed packet shape.</summary>
internal record struct InputPacket
{
    /// <summary>The category value for keyboard events.</summary>
    internal const uint KeyboardCategory = 1;

    /// <summary>The category value for pointer events.</summary>
    internal const uint PointerCategory = 2;

    /// <summary>The category value for wheel events.</summary>
    internal const uint WheelCategory = 3;

    /// <summary>The keyboard kind for a key press.</summary>
    internal const uint KeyPressed = 1;

    /// <summary>The keyboard kind for a key release.</summary>
    internal const uint KeyReleased = 2;

    /// <summary>The keyboard kind for committed text.</summary>
    internal const uint TextCommitted = 3;

    /// <summary>The pointer kind for motion.</summary>
    internal const uint PointerMoved = 3;

    /// <summary>The pointer kind for a button press.</summary>
    internal const uint PointerPressed = 4;

    /// <summary>The pointer kind for a button release.</summary>
    internal const uint PointerReleased = 5;

    /// <summary>The pointer kind for leaving the window.</summary>
    internal const uint PointerExited = 6;

    /// <summary>The pointer kind for a cancelled gesture.</summary>
    internal const uint PointerCanceled = 7;

    /// <summary>Gets or sets the keyboard, pointer or wheel category.</summary>
    internal uint Category { get; set; }

    /// <summary>Gets or sets the category-specific kind.</summary>
    internal uint Kind { get; set; }

    /// <summary>Gets or sets the portable key code.</summary>
    internal uint Key { get; set; }

    /// <summary>Gets or sets the committed Unicode scalar.</summary>
    internal uint Scalar { get; set; }

    /// <summary>Gets or sets the held modifier flags.</summary>
    internal uint Modifiers { get; set; }

    /// <summary>Gets or sets one when a key press is an auto-repeat.</summary>
    internal uint Repeat { get; set; }

    /// <summary>Gets or sets the pointer x position in buffer pixels.</summary>
    internal float X { get; set; }

    /// <summary>Gets or sets the pointer y position in buffer pixels.</summary>
    internal float Y { get; set; }

    /// <summary>Gets or sets the pointer button identity.</summary>
    internal uint Button { get; set; }

    /// <summary>Gets or sets the horizontal wheel delta.</summary>
    internal int Horizontal { get; set; }

    /// <summary>Gets or sets the vertical wheel delta.</summary>
    internal int Vertical { get; set; }
}
