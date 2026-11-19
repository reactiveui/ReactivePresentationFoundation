// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Converts pointer positions between element-local and window coordinates.</summary>
internal static class MouseGeometry
{
    /// <summary>Lists an element and its visual ancestors, deepest first.</summary>
    /// <param name="element">The element to start from, or null.</param>
    /// <returns>The chain of elements.</returns>
    internal static List<UIElement> VisualChain(UIElement element)
    {
        var chain = new List<UIElement>();
        for (Visual current = element; current is not null; current = current.ParentVisual)
        {
            if (current is UIElement ancestor)
            {
                chain.Add(ancestor);
            }
        }

        return chain;
    }

    /// <summary>
    /// Lists an element and the elements above it, deepest first, continuing with the parent an element reports itself where
    /// the visual tree ends. That is how the chain of an element inside a popup reaches the popup and the elements above it.
    /// </summary>
    /// <param name="element">The element to start from.</param>
    /// <returns>The chain of elements.</returns>
    internal static List<UIElement> InputChain(UIElement element)
    {
        var chain = new List<UIElement>();
        Visual current = element;
        while (current is not null)
        {
            var ancestor = current as UIElement;
            if (ancestor is not null)
            {
                chain.Add(ancestor);
            }

            current = current.ParentVisual ?? ancestor?.GetUIParentCore() as Visual;
        }

        return chain;
    }

    /// <summary>Converts an element-local position to window coordinates.</summary>
    /// <param name="source">The element that the position is local to.</param>
    /// <param name="localPosition">The element-local position.</param>
    /// <returns>The window-local position.</returns>
    internal static Point ToRoot(Visual source, Point localPosition)
    {
        var position = localPosition;
        var current = source;
        while (current.ParentVisual is not null)
        {
            if (current.LocalTransform is { } transform)
            {
                position = transform.Transform(position);
            }

            position = new(position.X + current.Bounds.X, position.Y + current.Bounds.Y);
            current = current.ParentVisual;
        }

        return position;
    }

    /// <summary>Converts an element-local position into the coordinates of another element.</summary>
    /// <param name="source">The element that the position is local to.</param>
    /// <param name="localPosition">The element-local position.</param>
    /// <param name="relativeTo">The element to convert to.</param>
    /// <returns>The position relative to the target element.</returns>
    internal static Point Transform(Visual source, Point localPosition, IInputElement relativeTo) => FromRoot(ToRoot(source, localPosition), relativeTo);

    /// <summary>Converts window coordinates into the coordinates of an element.</summary>
    /// <param name="root">The window-local position.</param>
    /// <param name="relativeTo">The element to convert to.</param>
    /// <returns>The element-local position.</returns>
    internal static Point FromRoot(Point root, IInputElement relativeTo)
    {
        var target = relativeTo as Visual ?? throw new ArgumentException("The element must be a visual element.", nameof(relativeTo));
        var matrix = Matrix.Identity;
        for (var current = target; current.ParentVisual is not null; current = current.ParentVisual)
        {
            if (current.LocalTransform is { } transform)
            {
                matrix *= transform.Value;
            }

            matrix.Translate(current.Bounds.X, current.Bounds.Y);
        }

        if (!matrix.HasInverse)
        {
            return default;
        }

        matrix.Invert();
        return matrix.Transform(root);
    }
}

#nullable restore annotations
