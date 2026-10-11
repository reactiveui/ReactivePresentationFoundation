// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Provides binding operations behavior.</summary>
public static class BindingOperations
{
    /// <summary>Gets the binding installed on a target property.</summary>
    /// <param name="target">The binding target.</param>
    /// <param name="property">The target property.</param>
    /// <returns>The installed expression, if present.</returns>
    public static BindingExpression? GetBindingExpression(FrameworkElement target, DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(target);
        return target.GetBindingExpression(property);
    }

    /// <summary>Detaches the binding installed on a target property.</summary>
    /// <param name="target">The binding target.</param>
    /// <param name="property">The target property.</param>
    public static void ClearBinding(FrameworkElement target, DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.ClearBinding(property);
    }

    /// <summary>Performs the set binding operation.</summary>
    /// <param name = "target">The target value.</param>
    /// <param name = "property">The property value.</param>
    /// <param name = "binding">The binding value.</param>
    /// <returns>The operation result.</returns>
    public static BindingExpression SetBinding(FrameworkElement target, DependencyProperty property, Binding binding)
    {
        ArgumentNullException.ThrowIfNull(target);
        return target.SetBinding(property, binding);
    }

    /// <summary>Performs the set binding operation.</summary>
    /// <param name = "target">The target value.</param>
    /// <param name = "property">The property value.</param>
    /// <param name = "binding">The binding value.</param>
    /// <returns>The operation result.</returns>
    public static BindingExpression SetBinding(FrameworkElement target, string property, Binding binding)
    {
        ArgumentNullException.ThrowIfNull(target);
        return target.SetBinding(property, binding);
    }
}
