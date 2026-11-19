// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Converts pointer positions between element-local and window coordinates.</summary>
internal static class MouseGeometry
{
    /// <summary>The most content elements that are followed up from a content element, which stops a cycle.</summary>
    private const int MaxContentDepth = 4096;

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
    /// Lists the elements the pointer is over when it is over an element: a content element and the content parents above it, then the
    /// visual elements above the first visual element, deepest first.
    /// </summary>
    /// <param name="element">The element under the pointer, or null.</param>
    /// <returns>The chain of elements, empty when there is no element.</returns>
    internal static List<DependencyObject> HoverChain(IInputElement element)
    {
        var chain = new List<DependencyObject>();
        var current = element as DependencyObject;
        while (current is ContentElement content && !chain.Contains(content))
        {
            chain.Add(content);
            current = content.InputParent;
        }

        if (current is not UIElement visual)
        {
            return chain;
        }

        for (Visual ancestor = visual; ancestor is not null; ancestor = ancestor.ParentVisual)
        {
            if (ancestor is UIElement item)
            {
                chain.Add(item);
            }
        }

        return chain;
    }

    /// <summary>Finds the visual element a content element belongs to, which is the first visual element above it on the route of input events.</summary>
    /// <param name="content">The content element.</param>
    /// <returns>The host, or null when the content is not in a visual tree.</returns>
    internal static UIElement ContentHost(ContentElement content)
    {
        var current = content.InputParent;
        for (var depth = 0; current is ContentElement parent && depth < MaxContentDepth; depth++)
        {
            current = parent.InputParent;
        }

        return current as UIElement;
    }

    /// <summary>Finds the top of the visual tree an element belongs to.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The visual that has no parent.</returns>
    internal static Visual TopVisual(Visual element)
    {
        var current = element;
        while (current.ParentVisual is { } parent)
        {
            current = parent;
        }

        return current;
    }

    /// <summary>Checks whether a content element is a content element, or inside a content element, that is given.</summary>
    /// <param name="content">The content element.</param>
    /// <param name="ancestor">The element that may contain it.</param>
    /// <returns>Whether the content is the ancestor or inside it.</returns>
    internal static bool IsWithin(ContentElement content, ContentElement ancestor)
    {
        var current = content;
        for (var depth = 0; current is not null && depth < MaxContentDepth; depth++)
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }

            current = current.InputParent as ContentElement;
        }

        return false;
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
