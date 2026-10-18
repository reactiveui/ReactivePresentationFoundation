// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Provides keyboard focus and modifier state.</summary>
public abstract class KeyboardDevice : InputDevice
{
    /// <summary>Gets the element with keyboard focus.</summary>
    public abstract IInputElement? FocusedElement { get; }

    /// <summary>Gets the modifiers observed during the most recent keyboard input.</summary>
    public abstract ModifierKeys Modifiers { get; }
}
