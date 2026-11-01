// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes a mouse button transition.</summary>
public class MouseButtonEventArgs : MouseEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="MouseButtonEventArgs"/> class.</summary>
    /// <param name="mouse">The mouse that produced the transition.</param>
    /// <param name="timestamp">The platform input timestamp.</param>
    /// <param name="button">The button that changed.</param>
    public MouseButtonEventArgs(MouseDevice mouse, int timestamp, MouseButton button)
        : this(mouse, timestamp, button, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MouseButtonEventArgs"/> class.</summary>
    /// <param name="mouse">The mouse that produced the transition.</param>
    /// <param name="timestamp">The platform input timestamp.</param>
    /// <param name="button">The button that changed.</param>
    /// <param name="stylusDevice">The stylus that produced the transition, when the transition came from a stylus.</param>
    public MouseButtonEventArgs(MouseDevice mouse, int timestamp, MouseButton button, StylusDevice stylusDevice)
        : base(mouse, timestamp, stylusDevice)
    {
        ChangedButton = button;
        ButtonState = mouse.ButtonStateOf(button);
    }

    /// <summary>Gets the state of the changed button when the transition occurred.</summary>
    public MouseButtonState ButtonState { get; }

    /// <summary>Gets the button that changed.</summary>
    public MouseButton ChangedButton { get; }

    /// <summary>Gets the number of consecutive clicks, which is one until click counting is tracked.</summary>
    public int ClickCount { get; internal set; }

    /// <summary>Invokes a <see cref="MouseButtonEventHandler"/> with this event data.</summary>
    /// <param name="genericHandler">The handler to invoke, which must be a <see cref="MouseButtonEventHandler"/>.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (MouseButtonEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

/// <summary>Represents a method that handles a mouse button transition.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The mouse button event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical public WPF MouseButtonEventHandler delegate name.")]
public delegate void MouseButtonEventHandler(object sender, MouseButtonEventArgs e);

#nullable restore annotations
