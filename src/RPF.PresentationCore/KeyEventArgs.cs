// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Describes a physical keyboard transition.</summary>
/// <param name="key">The physical key.</param>
/// <param name="modifiers">The held modifiers.</param>
/// <param name="isRepeat">Whether the key press repeats.</param>
public class KeyEventArgs(Key key, ModifierKeys modifiers = ModifierKeys.None, bool isRepeat = false)
    : KeyboardEventArgs(Keyboard.PrimaryDevice, Environment.TickCount)
{
    /// <summary>Gets the physical key.</summary>
    public Key Key { get; } = key;

    /// <summary>Gets the held modifiers.</summary>
    public ModifierKeys Modifiers { get; } = modifiers;

    /// <summary>Gets whether this is a repeated press.</summary>
    public bool IsRepeat { get; } = isRepeat;
}
