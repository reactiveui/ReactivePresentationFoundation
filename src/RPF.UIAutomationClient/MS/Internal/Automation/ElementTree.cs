// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace MS.Internal.Automation;

/// <summary>Navigates the tree of providers: the desktop above the top-level windows of the process, and the fragments below them.</summary>
internal static class ElementTree
{
    /// <summary>Moves from a provider in the raw view of the tree.</summary>
    /// <param name="provider">The provider.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The provider reached, or null.</returns>
    internal static IRawElementProviderSimple? Navigate(IRawElementProviderSimple provider, NavigateDirection direction)
    {
        if (provider is DesktopProvider desktop)
        {
            return desktop.Navigate(direction);
        }

        var rootIndex = AutomationRootRegistry.IndexOf(provider);
        if (rootIndex >= 0)
        {
            return NavigateFromRoot(provider, rootIndex, direction);
        }

        return provider is IRawElementProviderFragment fragment ? fragment.Navigate(direction) : null;
    }

    /// <summary>Finds the first or last child that satisfies a condition, taking the children of elements that do not satisfy it as their own.</summary>
    /// <param name="provider">The parent.</param>
    /// <param name="first">True for the first child, false for the last.</param>
    /// <param name="condition">The condition that describes the view.</param>
    /// <returns>The child, or null.</returns>
    internal static IRawElementProviderSimple? FilteredChild(IRawElementProviderSimple provider, bool first, Condition condition)
    {
        var start = first ? NavigateDirection.FirstChild : NavigateDirection.LastChild;
        var step = first ? NavigateDirection.NextSibling : NavigateDirection.PreviousSibling;
        for (var child = Navigate(provider, start); child is not null; child = Navigate(child, step))
        {
            if (Matches(child, condition))
            {
                return child;
            }

            if (FilteredChild(child, first, condition) is { } inner)
            {
                return inner;
            }
        }

        return null;
    }

    /// <summary>Finds the nearest ancestor that satisfies a condition.</summary>
    /// <param name="provider">The element.</param>
    /// <param name="condition">The condition that describes the view.</param>
    /// <returns>The ancestor, or null.</returns>
    internal static IRawElementProviderSimple? FilteredParent(IRawElementProviderSimple provider, Condition condition)
    {
        for (var ancestor = Navigate(provider, NavigateDirection.Parent); ancestor is not null; ancestor = Navigate(ancestor, NavigateDirection.Parent))
        {
            if (Matches(ancestor, condition))
            {
                return ancestor;
            }
        }

        return null;
    }

    /// <summary>Finds the next or previous sibling in a view of the tree.</summary>
    /// <param name="provider">The element.</param>
    /// <param name="next">True for the next sibling, false for the previous.</param>
    /// <param name="condition">The condition that describes the view.</param>
    /// <returns>The sibling, or null.</returns>
    internal static IRawElementProviderSimple? FilteredSibling(IRawElementProviderSimple provider, bool next, Condition condition)
    {
        var step = next ? NavigateDirection.NextSibling : NavigateDirection.PreviousSibling;
        var current = provider;
        while (Navigate(current, NavigateDirection.Parent) is { } parent)
        {
            for (var sibling = Navigate(current, step); sibling is not null; sibling = Navigate(sibling, step))
            {
                if (Matches(sibling, condition))
                {
                    return sibling;
                }

                if (FilteredChild(sibling, next, condition) is { } inner)
                {
                    return inner;
                }
            }

            // A parent that is not part of the view is skipped: its siblings are the siblings of its children.
            if (Matches(parent, condition))
            {
                return null;
            }

            current = parent;
        }

        return null;
    }

    /// <summary>Tests a provider against a condition.</summary>
    /// <param name="provider">The provider.</param>
    /// <param name="condition">The condition.</param>
    /// <returns>True when the element satisfies the condition.</returns>
    internal static bool Matches(IRawElementProviderSimple provider, Condition condition) =>
        ReferenceEquals(condition, Condition.TrueCondition) || condition.Matches(AutomationElement.FromProvider(provider)!);

    /// <summary>Moves from one of the top-level windows, whose parent is the desktop.</summary>
    /// <param name="provider">The window provider.</param>
    /// <param name="rootIndex">The index of the window in the registry.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The provider reached, or null.</returns>
    private static IRawElementProviderSimple? NavigateFromRoot(IRawElementProviderSimple provider, int rootIndex, NavigateDirection direction)
    {
        if (direction == NavigateDirection.Parent)
        {
            return DesktopProvider.Instance;
        }

        if (direction is NavigateDirection.NextSibling or NavigateDirection.PreviousSibling)
        {
            var roots = AutomationRootRegistry.Snapshot();
            var target = rootIndex + (direction == NavigateDirection.NextSibling ? 1 : -1);
            return target < 0 || target >= roots.Length ? null : roots[target];
        }

        return provider is IRawElementProviderFragment fragment ? fragment.Navigate(direction) : null;
    }
}
