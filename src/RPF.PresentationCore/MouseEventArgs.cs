// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes mouse input and the button states it was observed with.</summary>
public class MouseEventArgs : InputEventArgs
{
    /// <summary>Stores the element that received the pointer when the input occurred.</summary>
    private readonly UIElement _source;

    /// <summary>Stores the element-local pointer position when the input occurred.</summary>
    private readonly Point _localPosition;

    /// <summary>Initializes a new instance of the <see cref="MouseEventArgs"/> class.</summary>
    /// <param name="mouse">The mouse that produced the input.</param>
    /// <param name="timestamp">The platform input timestamp.</param>
    public MouseEventArgs(MouseDevice mouse, int timestamp)
        : this(mouse, timestamp, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MouseEventArgs"/> class.</summary>
    /// <param name="mouse">The mouse that produced the input.</param>
    /// <param name="timestamp">The platform input timestamp.</param>
    /// <param name="stylusDevice">The stylus that produced the input, when the input came from a stylus.</param>
    public MouseEventArgs(MouseDevice mouse, int timestamp, StylusDevice stylusDevice)
        : base(mouse, timestamp)
    {
        MouseDevice = mouse;
        StylusDevice = stylusDevice;
        LeftButton = mouse.LeftButton;
        MiddleButton = mouse.MiddleButton;
        RightButton = mouse.RightButton;
        XButton1 = mouse.XButton1;
        XButton2 = mouse.XButton2;
        _source = mouse.LastSource;
        _localPosition = mouse.LastLocalPosition;
    }

    /// <summary>Gets the left button state when the input occurred.</summary>
    public MouseButtonState LeftButton { get; }

    /// <summary>Gets the middle button state when the input occurred.</summary>
    public MouseButtonState MiddleButton { get; }

    /// <summary>Gets the mouse that produced the input.</summary>
    public MouseDevice MouseDevice { get; }

    /// <summary>Gets the right button state when the input occurred.</summary>
    public MouseButtonState RightButton { get; }

    /// <summary>Gets the stylus that produced the input, or null when the input came from a mouse.</summary>
    public StylusDevice StylusDevice { get; }

    /// <summary>Gets the first extra button state when the input occurred.</summary>
    public MouseButtonState XButton1 { get; }

    /// <summary>Gets the second extra button state when the input occurred.</summary>
    public MouseButtonState XButton2 { get; }

    /// <summary>Gets the pointer position relative to an element.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <returns>The position relative to the element.</returns>
    /// <exception cref="InvalidOperationException">The input did not record a pointer position.</exception>
    public Point GetPosition(IInputElement relativeTo)
    {
        ArgumentNullException.ThrowIfNull(relativeTo);
        if (_source is null)
        {
            throw new InvalidOperationException("The input did not record a pointer position.");
        }

        return MouseGeometry.Transform(_source, _localPosition, relativeTo);
    }

    /// <summary>Invokes a <see cref="MouseEventHandler"/> with this event data.</summary>
    /// <param name="genericHandler">The handler to invoke, which must be a <see cref="MouseEventHandler"/>.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (MouseEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

/// <summary>Represents a method that handles mouse input.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The mouse event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical public WPF MouseEventHandler delegate name.")]
public delegate void MouseEventHandler(object sender, MouseEventArgs e);

#nullable restore annotations
