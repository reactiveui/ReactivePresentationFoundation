// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Finds the elements that a theme template puts between a control and its content or items.</summary>
internal static class ThemeTemplateTree
{
    /// <summary>Finds the first visual descendant of a type, depth first, below an element.</summary>
    /// <typeparam name="T">The type of the descendant.</typeparam>
    /// <param name="root">The element.</param>
    /// <returns>The descendant, or null.</returns>
    internal static T? FindDescendant<T>(DependencyObject root)
        where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is T found)
            {
                return found;
            }

            if (FindDescendant<T>(child) is { } nested)
            {
                return nested;
            }
        }

        return null;
    }

    /// <summary>
    /// Finds the panel that hosts the item containers of an items control: inside the items presenter of its template, or its first visual
    /// child while it has no template, as an element that was never initialized has not looked up its theme style.
    /// </summary>
    /// <param name="items">The items control.</param>
    /// <returns>The panel.</returns>
    internal static Panel ItemsHost(ItemsControl items) => (Panel)VisualTreeHelper.GetChild(FindDescendant<ItemsPresenter>(items) ?? (DependencyObject)items, 0);
}
