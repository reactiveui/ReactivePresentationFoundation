// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Provides keyboard focus and modifier state.</summary>
public abstract class KeyboardDevice : InputDevice
{
    /// <summary>Initializes a new instance of the <see cref="KeyboardDevice"/> class.</summary>
    /// <param name="inputManager">The input manager that owns the device.</param>
    protected KeyboardDevice(InputManager inputManager)
    {
        ArgumentNullException.ThrowIfNull(inputManager);
    }

    /// <summary>Gets the presentation source that hosts the focused element.</summary>
    public override PresentationSource? ActiveSource
    {
        get
        {
            VerifyAccess();
            return FocusedElement is Media.Visual visual ? PresentationSource.FromVisual(visual) : null;
        }
    }

    /// <summary>Gets the element that receives input from this device.</summary>
    public override IInputElement? Target => FocusedElement;

    /// <summary>Gets or sets the default mode for restoring focus.</summary>
    public RestoreFocusMode DefaultRestoreFocusMode { get; set; }

    /// <summary>Gets the element with keyboard focus.</summary>
    public IInputElement? FocusedElement
    {
        get
        {
            VerifyAccess();
            return Keyboard.FocusedElement;
        }
    }

    /// <summary>Gets the modifiers observed during the most recent keyboard input.</summary>
    public ModifierKeys Modifiers
    {
        get
        {
            VerifyAccess();
            return Keyboard.Modifiers;
        }
    }

    /// <summary>Clears keyboard focus.</summary>
    public void ClearFocus()
    {
        VerifyAccess();
        _ = Keyboard.Focus(null!);
    }

    /// <summary>Moves keyboard focus to an element.</summary>
    /// <param name="element">The element to focus.</param>
    /// <returns>The element that has focus afterwards.</returns>
    public IInputElement? Focus(IInputElement? element)
    {
        VerifyAccess();
        return Keyboard.Focus(element!);
    }

    /// <summary>Gets whether a key is down.</summary>
    /// <param name="key">The key to test.</param>
    /// <returns><see langword="true"/> when the key is down.</returns>
    public bool IsKeyDown(Key key) => (GetKeyStates(key) & KeyStates.Down) == KeyStates.Down;

    /// <summary>Gets whether a key is up.</summary>
    /// <param name="key">The key to test.</param>
    /// <returns><see langword="true"/> when the key is up.</returns>
    public bool IsKeyUp(Key key) => !IsKeyDown(key);

    /// <summary>Gets whether a key is toggled.</summary>
    /// <param name="key">The key to test.</param>
    /// <returns><see langword="true"/> when the key is toggled.</returns>
    public bool IsKeyToggled(Key key) => (GetKeyStates(key) & KeyStates.Toggled) == KeyStates.Toggled;

    /// <summary>Gets the state of a key.</summary>
    /// <param name="key">The key to query.</param>
    /// <returns>The key state.</returns>
    /// <exception cref="ComponentModel.InvalidEnumArgumentException"><paramref name="key"/> is not a valid key.</exception>
    public KeyStates GetKeyStates(Key key)
    {
        if (key is < Key.None or > Key.OemClear)
        {
            throw new ComponentModel.InvalidEnumArgumentException(nameof(key), (int)key, typeof(Key));
        }

        return GetKeyStatesFromSystem(key);
    }

    /// <summary>Reads the state of a key from the platform.</summary>
    /// <param name="key">The key to query.</param>
    /// <returns>The key state.</returns>
    protected abstract KeyStates GetKeyStatesFromSystem(Key key);
}
