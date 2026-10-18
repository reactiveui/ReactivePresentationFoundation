// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Provides the common keyboard device state for routed input.</summary>
public class KeyboardEventArgs : InputEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="KeyboardEventArgs"/> class.</summary>
    /// <param name="keyboard">The keyboard that produced the input.</param>
    /// <param name="timestamp">The platform input timestamp.</param>
    public KeyboardEventArgs(KeyboardDevice keyboard, int timestamp)
        : base(keyboard, timestamp)
    {
        KeyboardDevice = keyboard;
    }

    /// <summary>Gets the keyboard that produced the input.</summary>
    public KeyboardDevice KeyboardDevice { get; }
}
