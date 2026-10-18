// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Provides data for WPF-compatible keyboard-focus routed events.</summary>
public class KeyboardFocusChangedEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="KeyboardFocusChangedEventArgs"/> class.</summary>
    /// <param name="keyboard">The keyboard device that initiated the transition.</param>
    /// <param name="timestamp">The input timestamp.</param>
    /// <param name="oldFocus">The previous focus target.</param>
    /// <param name="newFocus">The new focus target.</param>
    public KeyboardFocusChangedEventArgs(KeyboardDevice keyboard, int timestamp, IInputElement? oldFocus, IInputElement? newFocus)
    {
        ArgumentNullException.ThrowIfNull(keyboard);
        KeyboardDevice = keyboard;
        Timestamp = timestamp;
        OldFocus = oldFocus;
        NewFocus = newFocus;
    }

    /// <summary>Gets the keyboard device associated with this event.</summary>
    public KeyboardDevice KeyboardDevice { get; }

    /// <summary>Gets the input timestamp.</summary>
    public int Timestamp { get; }

    /// <summary>Gets the element that previously had keyboard focus.</summary>
    public IInputElement? OldFocus { get; }

    /// <summary>Gets the element that keyboard focus moved to.</summary>
    public IInputElement? NewFocus { get; }
}
