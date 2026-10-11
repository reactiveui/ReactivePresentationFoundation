// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Provides data for WPF-compatible keyboard-focus routed events.</summary>
public class KeyboardFocusChangedEventArgs : KeyboardEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="KeyboardFocusChangedEventArgs"/> class.</summary>
    /// <param name="keyboard">The keyboard device that initiated the transition.</param>
    /// <param name="timestamp">The input timestamp.</param>
    /// <param name="oldFocus">The previous focus target.</param>
    /// <param name="newFocus">The new focus target.</param>
    public KeyboardFocusChangedEventArgs(KeyboardDevice keyboard, int timestamp, IInputElement? oldFocus, IInputElement? newFocus)
        : base(keyboard, timestamp)
    {
        OldFocus = oldFocus;
        NewFocus = newFocus;
    }

    /// <summary>Gets the element that previously had keyboard focus.</summary>
    public IInputElement? OldFocus { get; }

    /// <summary>Gets the element that keyboard focus moved to.</summary>
    public IInputElement? NewFocus { get; }

    /// <summary>Invokes a <see cref="KeyboardFocusChangedEventHandler"/> with this event data.</summary>
    /// <param name="genericHandler">The handler to invoke, which must be a <see cref="KeyboardFocusChangedEventHandler"/>.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (KeyboardFocusChangedEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}
