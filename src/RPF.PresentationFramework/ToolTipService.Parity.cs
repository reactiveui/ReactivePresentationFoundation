// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Controls;

/// <summary>Drop-shadow and keyboard-focus attached properties of <see cref="ToolTipService"/>.</summary>
public static partial class ToolTipService
{
    /// <summary>Identifies the attached property that requests a drop shadow.</summary>
    public static readonly DependencyProperty HasDropShadowProperty = DependencyProperty.RegisterAttached(
        "HasDropShadow",
        typeof(bool),
        typeof(ToolTipService),
        new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the attached property that shows tooltips when an element receives keyboard focus.</summary>
    public static readonly DependencyProperty ShowsToolTipOnKeyboardFocusProperty = DependencyProperty.RegisterAttached(
        "ShowsToolTipOnKeyboardFocus",
        typeof(bool?),
        typeof(ToolTipService),
        new FrameworkPropertyMetadata((bool?)null));

    /// <summary>Gets whether the tooltip of an element has a drop shadow.</summary>
    /// <param name="element">The element to query.</param>
    /// <returns>The attached value.</returns>
    public static bool GetHasDropShadow(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(HasDropShadowProperty);
    }

    /// <summary>Sets whether the tooltip of an element has a drop shadow.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="value">The attached value.</param>
    public static void SetHasDropShadow(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(HasDropShadowProperty, value);
    }

    /// <summary>Gets whether keyboard focus shows the tooltip of an element.</summary>
    /// <param name="element">The element to query.</param>
    /// <returns>The attached value, or null when unspecified.</returns>
    public static bool? GetShowsToolTipOnKeyboardFocus(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool?)element.GetValue(ShowsToolTipOnKeyboardFocusProperty);
    }

    /// <summary>Sets whether keyboard focus shows the tooltip of an element.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="value">The attached value, or null to inherit the default.</param>
    public static void SetShowsToolTipOnKeyboardFocus(DependencyObject element, bool? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ShowsToolTipOnKeyboardFocusProperty, value);
    }
}
