// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Describes a physical keyboard transition.</summary>
public class KeyEventArgs : KeyboardEventArgs
{
    /// <summary>Stores the key as reported by the keyboard.</summary>
    private readonly Key _realKey;

    /// <summary>Stores the presentation source that received the input.</summary>
    private readonly PresentationSource? _inputSource;

    /// <summary>Stores how the key is reported through <see cref="Key"/>.</summary>
    private Key _reportedMarker;

    /// <summary>Stores whether the press repeats.</summary>
    private bool _isRepeat;

    /// <summary>Initializes a new instance of the <see cref="KeyEventArgs"/> class.</summary>
    /// <param name="keyboard">The keyboard that produced the input.</param>
    /// <param name="inputSource">The presentation source that received the input.</param>
    /// <param name="timestamp">The platform input timestamp.</param>
    /// <param name="key">The key.</param>
    public KeyEventArgs(KeyboardDevice keyboard, PresentationSource inputSource, int timestamp, Key key)
        : base(keyboard, timestamp)
    {
        ArgumentNullException.ThrowIfNull(inputSource);
        if (key == Key.None)
        {
            throw new ArgumentException("The key must not be None.", nameof(key));
        }

        _inputSource = inputSource;
        _realKey = key;
        Modifiers = Keyboard.Modifiers;
    }

    /// <summary>Initializes a new instance of the <see cref="KeyEventArgs"/> class.</summary>
    /// <param name="key">The physical key.</param>
    /// <param name="modifiers">The held modifiers.</param>
    /// <param name="isRepeat">Whether the key press repeats.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2309:Optional parameters", Justification = "Convenience constructor kept for existing RPF callers across assemblies.")]
    public KeyEventArgs(Key key, ModifierKeys modifiers = ModifierKeys.None, bool isRepeat = false)
        : base(Keyboard.PrimaryDevice, Environment.TickCount)
    {
        _realKey = key;
        Modifiers = modifiers;
        _isRepeat = isRepeat;
    }

    /// <summary>Gets the presentation source that received the input.</summary>
    public PresentationSource? InputSource => _inputSource;

    /// <summary>Gets the key, or the marker key when the input was a system, IME-processed or dead-character key.</summary>
    public Key Key => _reportedMarker == Key.None ? _realKey : _reportedMarker;

    /// <summary>Gets the key that the input method processed.</summary>
    public Key ImeProcessedKey => _reportedMarker == Key.ImeProcessed ? _realKey : Key.None;

    /// <summary>Gets the key that was pressed together with Alt.</summary>
    public Key SystemKey => _reportedMarker == Key.System ? _realKey : Key.None;

    /// <summary>Gets the key that was consumed to build a dead character.</summary>
    public Key DeadCharProcessedKey => _reportedMarker == Key.DeadCharProcessed ? _realKey : Key.None;

    /// <summary>Gets the state of the key.</summary>
    public KeyStates KeyStates => KeyboardDevice.GetKeyStates(_realKey);

    /// <summary>Gets the held modifiers.</summary>
    public ModifierKeys Modifiers { get; }

    /// <summary>Gets whether this is a repeated press.</summary>
    public bool IsRepeat => _isRepeat;

    /// <summary>Gets whether the key is down.</summary>
    public bool IsDown => (KeyStates & KeyStates.Down) == KeyStates.Down;

    /// <summary>Gets whether the key is up.</summary>
    public bool IsUp => (KeyStates & KeyStates.Down) != KeyStates.Down;

    /// <summary>Gets whether the key is toggled.</summary>
    public bool IsToggled => (KeyStates & KeyStates.Toggled) == KeyStates.Toggled;

    /// <summary>Gets the key as the keyboard reported it, before it was reported as a system, input method or dead character key.</summary>
    internal Key RealKey => _realKey;

    /// <summary>Marks the input as an ordinary key.</summary>
    internal void MarkNormal() => _reportedMarker = Key.None;

    /// <summary>Marks the input as a system key.</summary>
    internal void MarkSystem() => _reportedMarker = Key.System;

    /// <summary>Marks the input as processed by the input method.</summary>
    internal void MarkImeProcessed() => _reportedMarker = Key.ImeProcessed;

    /// <summary>Marks the input as consumed by a dead character.</summary>
    internal void MarkDeadCharProcessed() => _reportedMarker = Key.DeadCharProcessed;

    /// <summary>Changes the repeat state.</summary>
    /// <param name="repeat">Whether the key press repeats.</param>
    internal void SetRepeat(bool repeat) => _isRepeat = repeat;

    /// <summary>Invokes a <see cref="KeyEventHandler"/> with this event data.</summary>
    /// <param name="genericHandler">The handler to invoke, which must be a <see cref="KeyEventHandler"/>.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (KeyEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}
