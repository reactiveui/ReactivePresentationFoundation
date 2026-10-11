// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/Stylus/Wisp/PenContexts.cs.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Media;

namespace System.Windows.Input.StylusPlugIns;

#nullable disable annotations

/// <summary>
/// Knows the stylus plug-in collections of one thread that hold plug-ins, and finds the one that stylus input goes to: the collection of the
/// captured element or of an ancestor of it, otherwise the collection whose element has bounds that contain the position of the stylus,
/// not the collection of the element that a hit test reaches. A collection is held weakly, so an element that is dropped without removing its plug-ins is collected.
/// </summary>
internal static class StylusPlugInRegistry
{
    /// <summary>The number of registrations after which collected collections are removed.</summary>
    private const int PruneInterval = 32;

    /// <summary>The collections that hold plug-ins, in the order they received their first plug-in.</summary>
    [ThreadStatic]
    private static List<WeakReference<StylusPlugInCollection>> _collections;

    /// <summary>The number of registrations since collected collections were removed.</summary>
    [ThreadStatic]
    private static int _registrations;

    /// <summary>Gets the number of collections that are registered and alive on this thread.</summary>
    internal static int Count => CountAlive(_collections);

    /// <summary>Registers a collection that received its first plug-in.</summary>
    /// <param name="collection">The collection.</param>
    internal static void Register(StylusPlugInCollection collection)
    {
        var list = _collections ??= [];
        _registrations++;
        if (_registrations >= PruneInterval)
        {
            _registrations = 0;
            Prune(list);
        }

        list.Add(new(collection));
    }

    /// <summary>Removes a collection that lost its last plug-in.</summary>
    /// <param name="collection">The collection.</param>
    internal static void Unregister(StylusPlugInCollection collection)
    {
        var list = _collections;
        for (var index = 0; list is not null && index < list.Count; index++)
        {
            if (list[index].TryGetTarget(out var registered) && !ReferenceEquals(registered, collection))
            {
                continue;
            }

            list.RemoveAt(index);
            index--;
        }
    }

    /// <summary>Finds the collection that a stylus at a position goes to when it is not captured.</summary>
    /// <param name="root">The root element that the position is relative to.</param>
    /// <param name="rootPosition">The position relative to the root element.</param>
    /// <returns>The collection of the topmost element with plug-ins whose bounds contain the position, or null.</returns>
    internal static StylusPlugInCollection HitTest(UIElement root, Point rootPosition)
    {
        StylusPlugInCollection best = null;
        var list = _collections;
        for (var index = 0; list is not null && index < list.Count; index++)
        {
            if (!list[index].TryGetTarget(out var collection) || !IsHit(collection.Element, root, rootPosition))
            {
                continue;
            }

            if (best is null || IsAbove(collection.Element, best.Element))
            {
                best = collection;
            }
        }

        return best;
    }

    /// <summary>Finds the collection that a captured stylus goes to.</summary>
    /// <param name="captured">The element that captured the stylus.</param>
    /// <param name="collectionFound">The collection of the element or of the nearest ancestor that has plug-ins.</param>
    /// <returns>Whether a collection was found.</returns>
    internal static bool TryFindForElement(IInputElement captured, [NotNullWhen(true)] out StylusPlugInCollection collectionFound)
    {
        var element = captured is ContentElement content ? MouseGeometry.ContentHost(content) : captured as UIElement;
        collectionFound = null;
        if (element is null)
        {
            return false;
        }

        StylusPlugInCollection best = null;
        var list = _collections;
        for (var index = 0; list is not null && index < list.Count; index++)
        {
            if (!list[index].TryGetTarget(out var collection)
                || !(ReferenceEquals(collection.Element, element) || collection.Element.IsAncestorOf(element)))
            {
                continue;
            }

            if (best is null || IsAbove(collection.Element, best.Element))
            {
                best = collection;
            }
        }

        collectionFound = best;
        return best is not null;
    }

    /// <summary>Counts the collections that are alive.</summary>
    /// <param name="list">The registered collections, or null.</param>
    /// <returns>The number of collections that were not collected.</returns>
    private static int CountAlive(List<WeakReference<StylusPlugInCollection>> list)
    {
        var count = 0;
        for (var index = 0; list is not null && index < list.Count; index++)
        {
            if (list[index].TryGetTarget(out _))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Determines whether the bounds of an element contain a position, which requires that the element can be hit.</summary>
    /// <param name="element">The element that holds plug-ins.</param>
    /// <param name="root">The root element that the position is relative to.</param>
    /// <param name="rootPosition">The position relative to the root element.</param>
    /// <returns>Whether the position is inside the element.</returns>
    private static bool IsHit(UIElement element, UIElement root, Point rootPosition)
    {
        if (!element.IsArrangeValid || !element.IsEnabled || !CanBeHit(element))
        {
            return false;
        }

        if (!ReferenceEquals(MouseGeometry.TopVisual(element), root))
        {
            return false;
        }

        return new Rect(default, element.RenderSize).Contains(PointerGeometry.FromRoot(rootPosition, element));
    }

    /// <summary>Determines whether an element and the elements above it are shown and take part in hit testing, which holds for a tree that is not in a presentation source too.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether the element can be hit.</returns>
    private static bool CanBeHit(UIElement element)
    {
        for (var visual = (DependencyObject)element; visual is not null; visual = VisualTreeHelper.GetParent(visual))
        {
            if (visual is UIElement { Visibility: not Visibility.Visible } or UIElement { IsHitTestVisible: false })
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Determines whether the collection of an element is asked before the collection of another one: a descendant before its ancestor and,
    /// as WPF orders the collections it keeps, the element in the earlier child of the common ancestor before the one in a later child.
    /// </summary>
    /// <param name="element">The element that is compared.</param>
    /// <param name="other">The element it is compared with.</param>
    /// <returns>Whether the first element goes first; elements that are not related keep the order of registration.</returns>
    private static bool IsAbove(UIElement element, UIElement other)
    {
        if (other.IsAncestorOf(element))
        {
            return true;
        }

        if (element.IsAncestorOf(other))
        {
            return false;
        }

        var common = FindCommonAncestor(element, other);
        if (common is null)
        {
            return false;
        }

        var first = BranchUnder(element, common);
        var second = BranchUnder(other, common);
        var count = VisualTreeHelper.GetChildrenCount(common);
        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(common, index);
            if (ReferenceEquals(child, first))
            {
                return true;
            }

            if (ReferenceEquals(child, second))
            {
                return false;
            }
        }

        return false;
    }

    /// <summary>Finds the child of an ancestor that is the visual or leads to it.</summary>
    /// <param name="start">The visual.</param>
    /// <param name="ancestor">The ancestor.</param>
    /// <returns>The visual one level below the ancestor on the way to the start.</returns>
    private static DependencyObject BranchUnder(DependencyObject start, DependencyObject ancestor)
    {
        var current = start;
        while (VisualTreeHelper.GetParent(current) is { } parent && !ReferenceEquals(parent, ancestor))
        {
            current = parent;
        }

        return current;
    }

    /// <summary>Finds the nearest visual that is an ancestor of both elements.</summary>
    /// <param name="first">The first element.</param>
    /// <param name="second">The second element.</param>
    /// <returns>The common ancestor, or null when the elements are not in one tree.</returns>
    private static DependencyObject FindCommonAncestor(UIElement first, UIElement second)
    {
        var current = VisualTreeHelper.GetParent(first);
        while (current is not null)
        {
            if (current is Visual visual && visual.IsAncestorOf(second))
            {
                return current;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }

    /// <summary>Removes the registrations whose collection was collected.</summary>
    /// <param name="list">The registrations.</param>
    private static void Prune(List<WeakReference<StylusPlugInCollection>> list)
    {
        for (var index = list.Count - 1; index >= 0; index--)
        {
            if (!list[index].TryGetTarget(out _))
            {
                list.RemoveAt(index);
            }
        }
    }
}

#nullable restore annotations
