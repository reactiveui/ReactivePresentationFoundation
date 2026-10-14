// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <summary>Specifies keyboard modifiers pressed during an input event.</summary>
[Flags]
public enum ServoKeyModifiers
{
    /// <summary>No modifiers are pressed.</summary>
    None = 0,

    /// <summary>The Shift modifier is pressed.</summary>
    Shift = 1,

    /// <summary>The Control modifier is pressed.</summary>
    Control = 2,

    /// <summary>The Alt modifier is pressed.</summary>
    Alt = 4,

    /// <summary>The Meta modifier is pressed.</summary>
    Meta = 8,
}
