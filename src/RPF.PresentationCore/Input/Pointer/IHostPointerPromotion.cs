// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Input;

namespace RPF.Presentation.Input;

/// <summary>Receives the mouse input that a pen or touch contact is promoted to when no handler handled it. This type is an RPF addition that has no WPF counterpart.</summary>
public interface IHostPointerPromotion
{
    /// <summary>Moves the mouse pointer.</summary>
    /// <param name="position">The position relative to the root element.</param>
    void MouseMove(Point position);

    /// <summary>Presses a mouse button: the left button for a pen tip or a finger, and the right button for a pen whose barrel button was held when it touched.</summary>
    /// <param name="position">The position relative to the root element.</param>
    /// <param name="button">The button that is pressed.</param>
    void MouseDown(Point position, MouseButton button);

    /// <summary>Releases the mouse button that <see cref="MouseDown(Point, MouseButton)"/> pressed.</summary>
    /// <param name="position">The position relative to the root element.</param>
    /// <param name="button">The button that is released.</param>
    void MouseUp(Point position, MouseButton button);

    /// <summary>Cancels the mouse gesture that was in progress.</summary>
    void MouseCancel();

    /// <summary>Reports that the mouse pointer left the window, which is how a pen that leaves the range of the tablet ends the hover.</summary>
    void MouseLeave();
}
