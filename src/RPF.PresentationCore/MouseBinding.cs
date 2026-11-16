// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Associates a mouse gesture with a command.</summary>
public class MouseBinding : InputBinding
{
    /// <summary>Identifies the mouse action of the gesture.</summary>
    public static readonly DependencyProperty MouseActionProperty = DependencyProperty.Register(
        nameof(MouseAction),
        typeof(MouseAction),
        typeof(MouseBinding),
        new(MouseAction.None, static (owner, _) => ((MouseBinding)owner).RefreshGesture()),
        static value => value is MouseAction action && Enum.IsDefined(action));

    /// <summary>Prevents property synchronization from recursively replacing the gesture.</summary>
    private bool _synchronizing;

    /// <summary>Initializes a new instance of the <see cref="MouseBinding"/> class.</summary>
    public MouseBinding()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MouseBinding"/> class.</summary>
    /// <param name="command">The command to execute.</param>
    /// <param name="gesture">The gesture that invokes the command.</param>
    public MouseBinding(ICommand command, MouseGesture gesture)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(gesture);
        Command = command;
        ApplyGesture(gesture);
    }

    /// <summary>Gets or sets the mouse gesture.</summary>
    [TypeConverter(typeof(MouseGestureConverter))]
    [ValueSerializer(typeof(MouseGestureValueSerializer))]
    public override InputGesture Gesture
    {
        get => base.Gesture;
        set
        {
            if (value is not null and not MouseGesture)
            {
                throw new ArgumentException("A MouseBinding requires a MouseGesture.", nameof(value));
            }

            ApplyGesture((MouseGesture)value);
        }
    }

    /// <summary>Gets or sets the mouse action of the gesture.</summary>
    public MouseAction MouseAction
    {
        get => (MouseAction)GetValue(MouseActionProperty);
        set => SetValue(MouseActionProperty, value);
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new MouseBinding();

    /// <summary>Stores a gesture and synchronizes its dependency-property projection.</summary>
    /// <param name="gesture">The gesture, or null to clear the projection.</param>
    private void ApplyGesture(MouseGesture gesture)
    {
        base.Gesture = gesture;
        if (_synchronizing)
        {
            return;
        }

        _synchronizing = true;
        try
        {
            SetValue(MouseActionProperty, gesture?.MouseAction ?? MouseAction.None);
        }
        finally
        {
            _synchronizing = false;
        }
    }

    /// <summary>Synchronizes the gesture after the mouse action changes, keeping the gesture modifiers.</summary>
    private void RefreshGesture()
    {
        if (_synchronizing)
        {
            return;
        }

        _synchronizing = true;
        try
        {
            var modifiers = (base.Gesture as MouseGesture)?.Modifiers ?? ModifierKeys.None;
            base.Gesture = MouseAction == MouseAction.None ? null : new MouseGesture(MouseAction, modifiers);
        }
        finally
        {
            _synchronizing = false;
        }
    }
}

#nullable restore annotations
