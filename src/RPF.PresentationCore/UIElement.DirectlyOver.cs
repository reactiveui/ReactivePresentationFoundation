// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Finds the element a pointer that moves over this element is directly over, as WPF's mouse device does.</summary>
public partial class UIElement
{
    /// <summary>Raises the mouse move events from the element the pointer is directly over.</summary>
    /// <param name="position">The pointer position, relative to this element.</param>
    /// <remarks>
    /// As in WPF, the element under an uncaptured pointer is the deepest enabled element that the input hit test finds, so every
    /// ancestor of it, such as the scroll bar around a page button, reports <see cref="IsMouseOver"/>. When that element is a content
    /// element of a text host the events are raised on it. A captured pointer stays on this element, or on the content element that
    /// captured the mouse.
    /// </remarks>
    internal void RaiseMouseMoveFromDirectlyOver(Point position)
    {
        if (Input.Mouse.Captured is ContentElement)
        {
            RaiseMouseMove(ResolvePointerRoute(position));
            return;
        }

        if (Input.Mouse.Captured is not null || (VisualChildren.Count == 0 && this is not IContentHost))
        {
            RaiseMouseMove(position);
            return;
        }

        var hit = InputHitTest(position);
        if (hit is ContentElement)
        {
            RaiseMouseMove(ResolvePointerRoute(position));
            return;
        }

        for (var current = hit as DependencyObject; current is not null && !ReferenceEquals(current, this); current = Media.VisualTreeHelper.GetParent(current))
        {
            if (current is UIElement { IsEnabled: true } element)
            {
                element.RaiseMouseMove(TranslatePoint(position, element));
                return;
            }
        }

        RaiseMouseMove(position);
    }
}
