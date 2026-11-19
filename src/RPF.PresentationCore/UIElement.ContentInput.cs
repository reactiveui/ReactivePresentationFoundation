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
    /// The route of the pointer, as WPF's mouse device finds it: the element or content element that captured the mouse, or else the deepest
    /// enabled element or content element under the pointer when it is inside this element, and this element otherwise.
    /// </returns>
    internal PointerRoute ResolvePointerRoute(Point position)
    {
        var captured = Input.Mouse.Captured;
        if (captured is ContentElement capturedContent)
        {
            return RouteToCapturedContent(capturedContent, position);
        }

        if (captured is UIElement capturedElement && !ReferenceEquals(capturedElement, this) && IsAncestorOf(capturedElement))
        {
            return RouteToCapturedElement(capturedElement, position);
        }

        if (captured is not null || (VisualChildren.Count == 0 && this is not IContentHost))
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
        if (Input.Mouse.Captured is not null || Input.MouseGeometry.TopVisual(this) is not UIElement top || top.InputHitTest(position) is not ContentElement content)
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

    /// <summary>Makes the route of a pointer while a content element holds the mouse: the events go to it, and the pointer is over it only while it is inside it.</summary>
    /// <param name="captured">The content element that captured the mouse.</param>
    /// <param name="position">The pointer position, relative to this element.</param>
    /// <returns>The route.</returns>
    private PointerRoute RouteToCapturedContent(ContentElement captured, Point position)
    {
        var over = InputHitTest(position) is ContentElement hit && Input.MouseGeometry.IsWithin(hit, captured) ? hit : null;
        return RouteToContent(captured, over, position);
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

    /// <summary>Makes the route of a pointer while an element below this one holds the mouse: the events go to it, and the pointer is over it only while it is inside it.</summary>
    /// <param name="captured">The element that captured the mouse.</param>
    /// <param name="position">The pointer position, relative to this element.</param>
    /// <returns>The route.</returns>
    private PointerRoute RouteToCapturedElement(UIElement captured, Point position)
    {
        var over = InputHitTest(position) is DependencyObject hit && captured.IsAncestorOf(hit) ? captured : null;
        return new(captured, over, captured, TranslatePoint(position, captured));
    }

    /// <summary>Names the element that receives pointer events, the element the pointer is over, and the position of the pointer.</summary>
    /// <param name="Target">The element the events are raised on.</param>
    /// <param name="Over">The element the pointer is directly over, or null when it is over none.</param>
    /// <param name="Host">The visual element the position is relative to.</param>
    /// <param name="HostPosition">The pointer position, relative to the host.</param>
    internal readonly record struct PointerRoute(IInputElement Target, IInputElement? Over, UIElement Host, Point HostPosition);
}
