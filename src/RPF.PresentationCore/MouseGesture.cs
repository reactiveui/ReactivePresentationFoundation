// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes a mouse action with the modifiers that must be held when it occurs.</summary>
[TypeConverter(typeof(MouseGestureConverter))]
[ValueSerializer(typeof(MouseGestureValueSerializer))]
public class MouseGesture : InputGesture
{
    /// <summary>The click count of a single click.</summary>
    private const int SingleClickCount = 1;

    /// <summary>The click count of a double click.</summary>
    private const int DoubleClickCount = 2;

    /// <summary>Initializes a new instance of the <see cref="MouseGesture"/> class with no action.</summary>
    public MouseGesture()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MouseGesture"/> class.</summary>
    /// <param name="mouseAction">The mouse action.</param>
    public MouseGesture(MouseAction mouseAction)
    {
        MouseAction = mouseAction;
    }

    /// <summary>Initializes a new instance of the <see cref="MouseGesture"/> class.</summary>
    /// <param name="mouseAction">The mouse action.</param>
    /// <param name="modifiers">The modifiers that must be held.</param>
    public MouseGesture(MouseAction mouseAction, ModifierKeys modifiers)
    {
        MouseAction = mouseAction;
        Modifiers = modifiers;
    }

    /// <summary>Gets or sets the mouse action.</summary>
    public MouseAction MouseAction
    {
        get;
        set
        {
            if (!Enum.IsDefined(value))
            {
                throw new InvalidEnumArgumentException(nameof(value), (int)value, typeof(MouseAction));
            }

            field = value;
        }
    }

    /// <summary>Gets or sets the modifiers that must be held.</summary>
    public ModifierKeys Modifiers { get; set; }

    /// <summary>Reports whether an input event matches this gesture.</summary>
    /// <param name="targetElement">The element that received the input.</param>
    /// <param name="inputEventArgs">The input event data.</param>
    /// <returns>Whether the event matches the gesture.</returns>
    public override bool Matches(object targetElement, InputEventArgs inputEventArgs)
    {
        ArgumentNullException.ThrowIfNull(targetElement);
        ArgumentNullException.ThrowIfNull(inputEventArgs);
        if (MouseAction == MouseAction.None || inputEventArgs is not MouseButtonEventArgs button)
        {
            return false;
        }

        var expectedButton = ExpectedButton(MouseAction);
        var expectedClicks = IsDoubleClick(MouseAction) ? DoubleClickCount : SingleClickCount;
        return button.ChangedButton == expectedButton
            && button.ButtonState == MouseButtonState.Pressed
            && button.ClickCount == expectedClicks
            && Keyboard.Modifiers == Modifiers;
    }

    /// <summary>Maps a click action to the button that performs it.</summary>
    /// <param name="action">The click action.</param>
    /// <returns>The button.</returns>
    private static MouseButton ExpectedButton(MouseAction action) => action switch
    {
        MouseAction.LeftClick or MouseAction.LeftDoubleClick => MouseButton.Left,
        MouseAction.RightClick or MouseAction.RightDoubleClick => MouseButton.Right,
        _ => MouseButton.Middle,
    };

    /// <summary>Reports whether a click action is a double click.</summary>
    /// <param name="action">The click action.</param>
    /// <returns>Whether the action is a double click.</returns>
    private static bool IsDoubleClick(MouseAction action) =>
        action is MouseAction.LeftDoubleClick or MouseAction.RightDoubleClick or MouseAction.MiddleDoubleClick;
}

#nullable restore annotations
