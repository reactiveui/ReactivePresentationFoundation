// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides helper methods that report how dependency property values are set.</summary>
public static class DependencyPropertyHelper
{
    /// <summary>Gets the source of the effective value of a dependency property.</summary>
    /// <param name="dependencyObject">The object that owns the property.</param>
    /// <param name="dependencyProperty">The property.</param>
    /// <returns>The value source.</returns>
    public static ValueSource GetValueSource(DependencyObject dependencyObject, DependencyProperty dependencyProperty)
    {
        ArgumentNullException.ThrowIfNull(dependencyObject);
        ArgumentNullException.ThrowIfNull(dependencyProperty);
        var source = dependencyObject.ReadValueSource(dependencyProperty, out var modifiers);
        return new(source, modifiers.IsExpression, modifiers.IsAnimated, modifiers.IsCoerced, modifiers.IsCurrent);
    }

    /// <summary>Reports whether a templated property value is dynamic, meaning it is an expression such as a binding or a dynamic resource.</summary>
    /// <param name="elementInTemplate">The element created from the template.</param>
    /// <param name="dependencyProperty">The property.</param>
    /// <returns>Whether the value is an expression.</returns>
    public static bool IsTemplatedValueDynamic(DependencyObject elementInTemplate, DependencyProperty dependencyProperty)
    {
        ArgumentNullException.ThrowIfNull(elementInTemplate);
        ArgumentNullException.ThrowIfNull(dependencyProperty);
        _ = elementInTemplate.ReadValueSource(dependencyProperty, out var modifiers);
        return modifiers.IsExpression;
    }
}
