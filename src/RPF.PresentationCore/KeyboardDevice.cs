// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Provides keyboard focus and modifier state.</summary>
public abstract class KeyboardDevice
{
    /// <summary>The thread that owns this input device.</summary>
    private readonly int _ownerThread = Environment.CurrentManagedThreadId;

    /// <summary>Gets the element with keyboard focus.</summary>
    public abstract IInputElement? FocusedElement { get; }

    /// <summary>Gets the modifiers observed during the most recent keyboard input.</summary>
    public abstract ModifierKeys Modifiers { get; }

    /// <summary>Determines whether the calling thread owns this keyboard device.</summary>
    /// <returns>Whether the calling thread may access the device.</returns>
    public bool CheckAccess() => _ownerThread == Environment.CurrentManagedThreadId;

    /// <summary>Requires access from the keyboard device's owning thread.</summary>
    public void VerifyAccess()
    {
        if (CheckAccess())
        {
            return;
        }

        throw new InvalidOperationException("The calling thread cannot access this keyboard device because another thread owns it.");
    }
}
