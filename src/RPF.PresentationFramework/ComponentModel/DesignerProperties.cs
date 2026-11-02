// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.ComponentModel;

/// <summary>Provides the attached design-mode flag that tells an element whether it is shown in a designer.</summary>
/// <remarks>The flag is stored per element. No designer host is attached to this platform, so the flag is false unless it is set.</remarks>
public static class DesignerProperties
{
    /// <summary>Identifies the attached property that records whether an element is in design mode.</summary>
    public static readonly DependencyProperty IsInDesignModeProperty = DependencyProperty.RegisterAttached(
        "IsInDesignMode",
        typeof(bool),
        typeof(DesignerProperties),
        new(false));

    /// <summary>Gets whether an element is in design mode.</summary>
    /// <param name="element">The element to read.</param>
    /// <returns>Whether the element is in design mode.</returns>
    public static bool GetIsInDesignMode(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsInDesignModeProperty);
    }

    /// <summary>Sets whether an element is in design mode.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="value">Whether the element is in design mode.</param>
    public static void SetIsInDesignMode(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsInDesignModeProperty, value);
    }
}
