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

    /// <summary>Invokes a <see cref="KeyboardEventHandler"/> with this event data.</summary>
    /// <param name="genericHandler">The handler to invoke, which must be a <see cref="KeyboardEventHandler"/>.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (KeyboardEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

#nullable disable annotations

/// <summary>Represents a method that handles a keyboard input event.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The keyboard event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical public WPF KeyboardEventHandler delegate name.")]
public delegate void KeyboardEventHandler(object sender, KeyboardEventArgs e);

#nullable restore annotations
