// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Sends the presses and releases of the mouse buttons other than the primary one to the element that holds the mouse capture.</summary>
public partial class UIElement
{
    /// <summary>Checks whether the element that holds the mouse capture belongs to the visual tree of an element.</summary>
    /// <param name="top">The top of the visual tree.</param>
    /// <param name="captured">The element that holds the capture.</param>
    /// <returns>Whether the captured element is in the tree, or is this element.</returns>
    private static bool HoldsCapture(UIElement top, IInputElement captured)
    {
        var host = captured is ContentElement content ? Input.MouseGeometry.ContentHost(content) : captured as UIElement;
        return host is not null && (ReferenceEquals(host, top) || top.IsAncestorOf(host));
    }

    /// <summary>
    /// Raises the press or release of a button on the element that holds the mouse capture, as WPF sends the input of every button to it. With sub tree capture the
    /// input stays with an element inside the captured sub tree.
    /// </summary>
    /// <param name="button">The button that changed.</param>
    /// <param name="position">The position relative to this element.</param>
    /// <param name="pressed">Whether the button is now down.</param>
    /// <returns>Whether the input was sent to the captured element, so that this element does not receive it.</returns>
    private bool TryRaiseButtonOnCapturedElement(Input.MouseButton button, Point position, bool pressed)
    {
        if (Input.Mouse.Captured is not { } captured || ReferenceEquals(captured, this))
        {
            return false;
        }

        if (captured is UIElement element && Input.Mouse.PrimaryDevice.CaptureMode == Input.CaptureMode.SubTree && element.IsAncestorOf(this))
        {
            return false;
        }

        if (Input.MouseGeometry.TopVisual(this) is not UIElement top || !HoldsCapture(top, captured))
        {
            return false;
        }

        top.RaiseButtonTransition(button, ReferenceEquals(top, this) ? position : TranslatePoint(position, top), pressed);
        return true;
    }
}
