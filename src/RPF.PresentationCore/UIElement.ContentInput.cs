// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Finds the content element of a text host that a pointer event is for, as the mouse device of WPF does.</summary>
public partial class UIElement
{
    /// <summary>Finds who receives the events of a pointer at a position, and what the pointer is directly over.</summary>
    /// <param name="position">The pointer position, relative to this element.</param>
    /// <returns>
    /// The route of the pointer, as WPF's mouse device finds it: the route the mouse capture gives while an element holds the capture, or else the deepest
    /// enabled element or content element under the pointer when it is inside this element, and this element otherwise.
    /// </returns>
    internal PointerRoute ResolvePointerRoute(Point position)
    {
        if (Input.Mouse.Captured is not null)
        {
            return RouteToCapture(position);
        }

        if (VisualChildren.Count == 0 && this is not IContentHost)
        {
            return new(this, this, this, position);
        }

        var hit = InputHitTest(position);
        return hit is ContentElement content ? RouteToContent(content, content, position) : RouteToElement(hit, position);
    }

    /// <summary>Finds the element a wheel turn is for: the content element under the pointer when it is inside this element, and this element otherwise.</summary>
    /// <param name="position">The pointer position in the coordinates of the top of the visual tree.</param>
    /// <returns>The element that receives the wheel events.</returns>
    internal IInputElement ResolveWheelSource(Point position)
    {
        if (Input.MouseGeometry.TopVisual(this) is not UIElement top)
        {
            return this;
        }

        if (Input.Mouse.Captured is not null)
        {
            return Input.Mouse.PrimaryDevice.ResolveCapturedOver(top, position, out _);
        }

        if (top.InputHitTest(position) is not ContentElement content)
        {
            return this;
        }

        var host = Input.MouseGeometry.ContentHost(content);
        for (Media.Visual? current = host; current is not null; current = current.ParentVisual)
        {
            if (ReferenceEquals(current, this))
            {
                return content;
            }
        }

        return this;
    }

    /// <summary>Checks whether pointer input on this element belongs to the mouse capture: there is none, this element holds it, or sub tree capture holds an element above this one.</summary>
    /// <returns>Whether this element may take focus and start a gesture from a press.</returns>
    internal bool IsWithinCaptureScope()
    {
        var mouse = Input.Mouse.PrimaryDevice;
        var captured = mouse.Captured;
        if (captured is null || ReferenceEquals(captured, this))
        {
            return true;
        }

        return mouse.CaptureMode == Input.CaptureMode.SubTree && Input.MouseDevice.IsInputDescendantOrSelf(captured, this);
    }

    /// <summary>Tells the mouse device that the visual tree changed, so that it leaves content that is no longer in the tree it was found in.</summary>
    private static void NotifyContentHoverOfTreeChange()
    {
        var mouse = Input.Mouse.PrimaryDevice;
        if (!mouse.IsOverContent)
        {
            return;
        }

        mouse.ContentTreeChanged();
    }

    /// <summary>Raises the press of the left button and starts the gesture of this element, unless the mouse capture keeps the input to itself.</summary>
    /// <param name="position">The element-local position.</param>
    private void PressLeftButton(Point position)
    {
        if (!IsWithinCaptureScope())
        {
            // As in WPF, input goes to the capture alone: an element outside its scope neither takes focus nor starts a gesture.
            RaiseButtonTransition(Input.MouseButton.Left, position, true);
            return;
        }

        _ = Focus();
        RaiseButtonTransition(Input.MouseButton.Left, position, true);
        OnPointerPressed(position);
    }

    /// <summary>Makes the route of a pointer while an element holds the mouse capture: the events go to the capture element, or inside its sub tree with sub tree capture.</summary>
    /// <param name="position">The pointer position, relative to this element.</param>
    /// <returns>The route, which names this element as its host, so that the position is relative to the element that received the input.</returns>
    private PointerRoute RouteToCapture(Point position)
    {
        var mouse = Input.Mouse.PrimaryDevice;
        if (Input.MouseGeometry.TopVisual(this) is not UIElement top)
        {
            return new(this, this, this, position);
        }

        var over = mouse.ResolveCapturedOver(top, Input.MouseGeometry.ToRoot(this, position), out var physicallyOver);

        // An element that was never arranged cannot be hit, so the input that is dispatched to the capture element itself is over it.
        physicallyOver |= ReferenceEquals(over, this) && RenderSize is { Width: 0, Height: 0 };
        return new(over, over, this, position, physicallyOver);
    }

    /// <summary>Makes a route for a content element that is the target of the events.</summary>
    /// <param name="target">The content element that receives the events.</param>
    /// <param name="over">The content element the pointer is over, or null when it is over none.</param>
    /// <param name="position">The pointer position, relative to this element.</param>
    /// <returns>The route.</returns>
    private PointerRoute RouteToContent(ContentElement target, ContentElement? over, Point position)
    {
        var host = Input.MouseGeometry.ContentHost(target) ?? this;
        return new(target, over, host, ReferenceEquals(host, this) ? position : TranslatePoint(position, host));
    }

    /// <summary>Makes a route for the deepest enabled element at or above a hit element that is inside this element.</summary>
    /// <param name="hit">The element the input hit test found, or null.</param>
    /// <param name="position">The pointer position, relative to this element.</param>
    /// <returns>The route; it names this element when no element below it is enabled and under the pointer.</returns>
    private PointerRoute RouteToElement(IInputElement? hit, Point position)
    {
        for (var current = hit as DependencyObject; current is not null && !ReferenceEquals(current, this); current = Media.VisualTreeHelper.GetParent(current))
        {
            if (current is UIElement { IsEnabled: true } element)
            {
                return new(element, element, element, TranslatePoint(position, element));
            }
        }

        return new(this, this, this, position);
    }

    /// <summary>Names the element that receives pointer events, the element the pointer is over, and the position of the pointer.</summary>
    /// <param name="Target">The element the events are raised on.</param>
    /// <param name="Over">The element the pointer is directly over, or null when it is over none.</param>
    /// <param name="Host">The visual element the position is relative to.</param>
    /// <param name="HostPosition">The pointer position, relative to the host.</param>
    /// <param name="PhysicallyOver">Whether the pointer is physically over the target, which is false when a mouse capture redirects the events to the capture element.</param>
    internal readonly record struct PointerRoute(IInputElement Target, IInputElement? Over, UIElement Host, Point HostPosition, bool PhysicallyOver = true);
}
