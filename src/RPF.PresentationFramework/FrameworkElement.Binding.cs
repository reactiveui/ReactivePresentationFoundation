// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides framework element behavior.</summary>
public partial class FrameworkElement
{
    /// <summary>Resolves a named target to its dependency property or CLR metadata.</summary>
    /// <param name="property">The CLR property name.</param>
    /// <returns>The canonical target identity.</returns>
    private object ResolveBindingProperty(string property)
    {
        var type = GetType();
        var clrProperty = type.GetProperty(property) ?? throw new InvalidOperationException($"Binding target '{property}' does not exist.");
        return (object?)Data.BindingValueObserver.FindDependencyProperty(type, property) ?? clrProperty;
    }

    /// <summary>Assigns a binding after resolving a named target.</summary>
    /// <param name="property">The CLR property name.</param>
    /// <param name="binding">The binding definition.</param>
    /// <param name="template">Whether the expression supplies a template value.</param>
    /// <returns>The active expression.</returns>
    private Data.BindingExpression SetNamedBinding(string property, Data.Binding binding, bool template)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(property);
        ArgumentNullException.ThrowIfNull(binding);
        VerifyAccess();
        var key = ResolveBindingProperty(property);
        if (key is DependencyProperty dependencyProperty)
        {
            return SetDependencyBinding(dependencyProperty, binding, template);
        }

        RemoveBinding(key);
        var expression = new Data.BindingExpression(this, (Reflection.PropertyInfo)key, binding, template);
        _bindings.Add(key, expression);
        expression.Refresh();
        return expression;
    }

    /// <summary>Assigns a binding while retaining dependency property identity.</summary>
    /// <param name="property">The dependency property.</param>
    /// <param name="binding">The binding definition.</param>
    /// <param name="template">Whether the expression supplies a template value.</param>
    /// <returns>The active expression.</returns>
    private Data.BindingExpression SetDependencyBinding(DependencyProperty property, Data.Binding binding, bool template)
    {
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(binding);
        VerifyAccess();
        RemoveBinding(property);
        var expression = new Data.BindingExpression(this, property, binding, template);
        _bindings.Add(property, expression);
        expression.Refresh();
        return expression;
    }

    /// <summary>Detaches a binding without clearing its target value.</summary>
    /// <param name="property">The canonical target identity.</param>
    private void RemoveBinding(object property)
    {
        if (!_bindings.Remove(property, out var expression))
        {
            return;
        }

        expression.Dispose();
    }

    /// <summary>Applies an assignment while preserving the binding's target layer.</summary>
    /// <param name="property">The dependency property.</param>
    /// <param name="value">The requested local value.</param>
    /// <returns>Whether a source-writing binding handled the assignment.</returns>
    private bool TrySetBoundValue(DependencyProperty property, object? value)
    {
        if (_bindings.TryGetValue(property, out var binding) && !binding.IsTemplate && binding.PreservesTargetAssignment)
        {
            SetCurrentValue(property, value);
            return true;
        }

        if (binding?.IsTemplate == true)
        {
            return false;
        }

        RemoveBinding(property);
        return false;
    }
}
