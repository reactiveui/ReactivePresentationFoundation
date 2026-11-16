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
    /// ancestor of it, such as the scroll bar around a page button, reports <see cref="IsMouseOver"/>. A captured pointer stays
    /// on this element.
    /// </remarks>
    internal void RaiseMouseMoveFromDirectlyOver(Point position)
    {
        if (Input.Mouse.Captured is not null || VisualChildren.Count == 0)
        {
            RaiseMouseMove(position);
            return;
        }

        for (var current = InputHitTest(position) as DependencyObject; current is not null && !ReferenceEquals(current, this); current = Media.VisualTreeHelper.GetParent(current))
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
