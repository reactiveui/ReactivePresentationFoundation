// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Generated/TreeHelper.cs.
using System.Windows;
using System.Windows.Media;

namespace Microsoft.Windows.Controls;

#nullable disable annotations

/// <summary>Walks the visual and the logical tree for the ribbon controls.</summary>
internal static class TreeHelper
{
    /// <summary>Gets the parent of an element: its visual parent, else its logical parent. A content element has a logical parent only.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The parent, or null.</returns>
    internal static DependencyObject GetParent(DependencyObject element)
    {
        var parent = element is ContentElement ? null : VisualTreeHelper.GetParent(element);
        return parent ?? LogicalTreeHelper.GetParent(element);
    }

    /// <summary>Finds the nearest element of a type among the templated parents of an element.</summary>
    /// <typeparam name="T">The type to find.</typeparam>
    /// <param name="element">The element.</param>
    /// <returns>The templated ancestor, or null.</returns>
    internal static T FindTemplatedAncestor<T>(FrameworkElement element)
        where T : FrameworkElement
    {
        while (element is not null)
        {
            element = element.TemplatedParent as FrameworkElement;
            if (element is T typed)
            {
                return typed;
            }
        }

        return null;
    }

    /// <summary>Finds the nearest visual ancestor of a type. The element itself may be a content element, whose logical parent starts the walk.</summary>
    /// <typeparam name="T">The type to find.</typeparam>
    /// <param name="element">The element.</param>
    /// <returns>The ancestor, or null.</returns>
    internal static T FindVisualAncestor<T>(DependencyObject element)
        where T : DependencyObject =>
        FindVisualAncestor(element, static candidate => candidate is T) as T;

    /// <summary>Finds the nearest visual ancestor a predicate accepts. The element itself may be a content element, whose logical parent starts the walk.</summary>
    /// <param name="element">The element.</param>
    /// <param name="predicate">The predicate.</param>
    /// <returns>The ancestor, or null.</returns>
    internal static DependencyObject FindVisualAncestor(DependencyObject element, Predicate<DependencyObject> predicate)
    {
        var includeContentElements = true;
        while (element is not null)
        {
            element = GetVisualParent(element, includeContentElements);
            if (element is not null && predicate(element))
            {
                return element;
            }

            includeContentElements = false;
        }

        return null;
    }

    /// <summary>Finds the nearest logical ancestor of a type.</summary>
    /// <typeparam name="T">The type to find.</typeparam>
    /// <param name="element">The element.</param>
    /// <returns>The ancestor, or null.</returns>
    internal static T FindLogicalAncestor<T>(DependencyObject element)
        where T : DependencyObject
    {
        while (element is not null)
        {
            element = LogicalTreeHelper.GetParent(element);
            if (element is T typed)
            {
                return typed;
            }
        }

        return null;
    }

    /// <summary>Finds the nearest ancestor a predicate accepts, through visual parents and, where there is none, logical parents.</summary>
    /// <param name="element">The element.</param>
    /// <param name="predicate">The predicate.</param>
    /// <returns>The ancestor, or null.</returns>
    internal static DependencyObject FindAncestor(DependencyObject element, Predicate<DependencyObject> predicate)
    {
        while (element is not null)
        {
            element = GetParent(element);
            if (element is not null && predicate(element))
            {
                return element;
            }
        }

        return null;
    }

    /// <summary>Finds the root of the tree of an element, through visual parents and, where there is none, logical parents.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The root; null for no element.</returns>
    internal static DependencyObject FindRoot(DependencyObject element)
    {
        while (element is not null)
        {
            if (GetParent(element) is not { } parent)
            {
                return element;
            }

            element = parent;
        }

        return null;
    }

    /// <summary>Finds the root of the visual tree of an element. The element itself may be a content element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The root; null for no element.</returns>
    internal static DependencyObject FindVisualRoot(DependencyObject element)
    {
        var includeContentElements = true;
        while (element is not null)
        {
            if (GetVisualParent(element, includeContentElements) is not { } parent)
            {
                return element;
            }

            element = parent;
            includeContentElements = false;
        }

        return null;
    }

    /// <summary>Asks every element from a start up to its nearest ancestor of a type to measure again.</summary>
    /// <typeparam name="TPathEnd">The type that ends the path.</typeparam>
    /// <param name="pathStart">The first element.</param>
    /// <param name="includePathEnd">Whether the element that ends the path measures again too.</param>
    internal static void InvalidateMeasureForVisualAncestorPath<TPathEnd>(DependencyObject pathStart, bool includePathEnd = true)
        where TPathEnd : DependencyObject
    {
        var includeContentElements = true;
        while (pathStart is not null)
        {
            var isEnd = pathStart is TPathEnd;
            if (!includePathEnd && isEnd)
            {
                return;
            }

            (pathStart as UIElement)?.InvalidateMeasure();
            if (isEnd)
            {
                return;
            }

            pathStart = GetVisualParent(pathStart, includeContentElements);
            includeContentElements = false;
        }
    }

    /// <summary>Asks every element from a start up to the first one a predicate accepts to measure again, that one included.</summary>
    /// <param name="pathStart">The first element.</param>
    /// <param name="predicate">The predicate that ends the path.</param>
    internal static void InvalidateMeasureForVisualAncestorPath(DependencyObject pathStart, Predicate<DependencyObject> predicate)
    {
        var includeContentElements = true;
        while (pathStart is not null)
        {
            (pathStart as UIElement)?.InvalidateMeasure();
            if (predicate(pathStart))
            {
                return;
            }

            pathStart = GetVisualParent(pathStart, includeContentElements);
            includeContentElements = false;
        }
    }

    /// <summary>Determines whether an element is another element or one of its visual ancestors.</summary>
    /// <param name="ancestor">The possible ancestor.</param>
    /// <param name="descendant">The element whose ancestors are searched; it may be a content element.</param>
    /// <returns>Whether the first element is the second or above it; false when either is null.</returns>
    internal static bool IsVisualAncestorOf(DependencyObject ancestor, DependencyObject descendant)
    {
        if (ancestor is null)
        {
            return false;
        }

        var includeContentElements = true;
        while (descendant is not null)
        {
            if (ReferenceEquals(descendant, ancestor))
            {
                return true;
            }

            descendant = GetVisualParent(descendant, includeContentElements);
            includeContentElements = false;
        }

        return false;
    }

    /// <summary>Gets the visual parent of an element, or the logical parent of a content element when those count.</summary>
    /// <param name="element">The element.</param>
    /// <param name="includeContentElements">Whether a content element is followed to its logical parent.</param>
    /// <returns>The parent, or null.</returns>
    private static DependencyObject GetVisualParent(DependencyObject element, bool includeContentElements) =>
        includeContentElements && element is ContentElement content ? LogicalTreeHelper.GetParent(content) : VisualTreeHelper.GetParent(element);
}
