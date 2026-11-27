// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Input/KeyboardNavigation.cs.
namespace System.Windows.Input;

/// <summary>Remembers the active element of the groups whose navigation mode is <see cref="KeyboardNavigationMode.Once"/>.</summary>
public sealed partial class KeyboardNavigation
{
    /// <summary>Identifies the element that Tab entered or left last in a group.</summary>
    private static readonly DependencyProperty TabOnceActiveElementProperty = DependencyProperty.RegisterAttached(
        "TabOnceActiveElement",
        typeof(WeakReference),
        typeof(KeyboardNavigation));

    /// <summary>Identifies the element that Ctrl+Tab entered or left last in a group.</summary>
    private static readonly DependencyProperty ControlTabOnceActiveElementProperty = DependencyProperty.RegisterAttached(
        "ControlTabOnceActiveElement",
        typeof(WeakReference),
        typeof(KeyboardNavigation));

    /// <summary>Gets the element remembered for a group, when it is still in the visual tree of the group.</summary>
    /// <param name="container">The group.</param>
    /// <param name="property">The navigation-mode property that selects the Tab or Ctrl+Tab memory.</param>
    /// <returns>The remembered element, or null.</returns>
    internal static DependencyObject? GetActiveElement(DependencyObject container, DependencyProperty property)
    {
        var memory = ActiveElementProperty(property);
        if (container.GetValue(memory) is not WeakReference { Target: DependencyObject active })
        {
            return null;
        }

        if (ReferenceEquals(TopVisual(active), TopVisual(container)))
        {
            return active;
        }

        container.SetValue(memory, null);
        return null;
    }

    /// <summary>Records the element that received focus in the group that contains it, for the Tab and Ctrl+Tab memory.</summary>
    /// <param name="activeElement">The element that received focus.</param>
    internal static void UpdateActiveElement(DependencyObject activeElement)
    {
        UpdateActiveElement(activeElement, TabNavigationProperty);
        UpdateActiveElement(activeElement, ControlTabNavigationProperty);
    }

    /// <summary>Gets the property that holds the memory of one navigation-mode property.</summary>
    /// <param name="property">The navigation-mode property.</param>
    /// <returns>The memory property.</returns>
    private static DependencyProperty ActiveElementProperty(DependencyProperty property) =>
        ReferenceEquals(property, ControlTabNavigationProperty) ? ControlTabOnceActiveElementProperty : TabOnceActiveElementProperty;

    /// <summary>Records an element in the group that contains it, for one navigation-mode property.</summary>
    /// <param name="activeElement">The element that received focus.</param>
    /// <param name="property">The navigation-mode property.</param>
    private static void UpdateActiveElement(DependencyObject activeElement, DependencyProperty property)
    {
        var container = GetGroupParent(activeElement, property);
        UpdateActiveElement(container, activeElement, property);
    }

    /// <summary>Records an element in a group that navigates Once, for one navigation-mode property.</summary>
    /// <param name="container">The group.</param>
    /// <param name="activeElement">The active element.</param>
    /// <param name="property">The navigation-mode property.</param>
    private static void UpdateActiveElement(DependencyObject container, DependencyObject activeElement, DependencyProperty property)
    {
        if (ReferenceEquals(activeElement, container) || GetMode(container, property) != KeyboardNavigationMode.Once)
        {
            return;
        }

        container.SetValue(ActiveElementProperty(property), new WeakReference(activeElement));
    }
}
