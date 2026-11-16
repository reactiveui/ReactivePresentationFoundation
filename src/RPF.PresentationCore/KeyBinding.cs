// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Input;

/// <summary>Associates a key gesture with a command.</summary>
public class KeyBinding : InputBinding
{
    /// <summary>Identifies the gesture key.</summary>
    public static readonly DependencyProperty KeyProperty = DependencyProperty.Register(
        nameof(Key),
        typeof(Key),
        typeof(KeyBinding),
        new(Key.None, static (owner, _) => ((KeyBinding)owner).RefreshGesture()),
        static value => value is Key key && Enum.IsDefined(key));

    /// <summary>Identifies the gesture modifiers.</summary>
    public static readonly DependencyProperty ModifiersProperty = DependencyProperty.Register(
        nameof(Modifiers),
        typeof(ModifierKeys),
        typeof(KeyBinding),
        new(ModifierKeys.None, static (owner, _) => ((KeyBinding)owner).RefreshGesture()),
        static value => value is ModifierKeys modifiers && (modifiers & ~(ModifierKeys.Alt | ModifierKeys.Control | ModifierKeys.Shift | ModifierKeys.Windows)) == 0);

    /// <summary>Prevents property synchronization from recursively replacing the gesture.</summary>
    private bool _synchronizing;

    /// <summary>Initializes a new instance of the <see cref="KeyBinding"/> class.</summary>
    public KeyBinding()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="KeyBinding"/> class.</summary>
    /// <param name="command">The command to execute.</param>
    /// <param name="gesture">The gesture that invokes the command.</param>
    public KeyBinding(ICommand command, KeyGesture gesture)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(gesture);
        Command = command;
        ApplyGesture(gesture);
    }

    /// <summary>Initializes a new instance of the <see cref="KeyBinding"/> class.</summary>
    /// <param name="command">The command to execute.</param>
    /// <param name="key">The key that invokes the command.</param>
    /// <param name="modifiers">The required modifiers.</param>
    public KeyBinding(ICommand command, Key key, ModifierKeys modifiers)
        : this(command, new KeyGesture(key, modifiers))
    {
    }

    /// <summary>Gets or sets the key gesture.</summary>
    [TypeConverter(typeof(KeyGestureConverter))]
    [ValueSerializer(typeof(KeyGestureValueSerializer))]
    public override InputGesture? Gesture
    {
        get => base.Gesture;
        set
        {
            if (value is not null and not KeyGesture)
            {
                throw new ArgumentException("A KeyBinding requires a KeyGesture.", nameof(value));
            }

            ApplyGesture((KeyGesture?)value);
        }
    }

    /// <summary>Gets or sets the physical key.</summary>
    public Key Key { get => (Key)GetValue(KeyProperty)!; set => SetValue(KeyProperty, value); }

    /// <summary>Gets or sets the exact modifier combination.</summary>
    public ModifierKeys Modifiers { get => (ModifierKeys)GetValue(ModifiersProperty)!; set => SetValue(ModifiersProperty, value); }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new KeyBinding();

    /// <summary>Stores a gesture and synchronizes its dependency-property projections.</summary>
    /// <param name="gesture">The gesture, or null to clear both projections.</param>
    private void ApplyGesture(KeyGesture? gesture)
    {
        base.Gesture = gesture;
        if (_synchronizing)
        {
            return;
        }

        _synchronizing = true;
        try
        {
            SetValue(KeyProperty, gesture?.Key ?? Key.None);
            SetValue(ModifiersProperty, gesture?.Modifiers ?? ModifierKeys.None);
        }
        finally
        {
            _synchronizing = false;
        }
    }

    /// <summary>Synchronizes the immutable gesture after either dependency property changes.</summary>
    private void RefreshGesture()
    {
        if (_synchronizing)
        {
            return;
        }

        _synchronizing = true;
        try
        {
            base.Gesture = Key == Key.None ? null : new KeyGesture(Key, Modifiers, string.Empty, validate: false);
        }
        finally
        {
            _synchronizing = false;
        }
    }
}
