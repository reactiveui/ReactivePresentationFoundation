// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Maintains local resource expression invalidation alongside resource scopes.</summary>
public partial class FrameworkElement
{
    /// <summary>Gets whether an invalidation was published after a read captured the dictionary generation.</summary>
    private bool HasInvalidResourceExpression
    {
        get
        {
            foreach (var expression in _resourceReferences.Values)
            {
                if (expression.IsResourceInvalid)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>Registers an admitted resource expression and retires the superseded local binding.</summary>
    /// <param name="property">The owned property.</param>
    /// <param name="expression">The attached owner.</param>
    internal void RegisterResourceExpression(DependencyProperty property, ResourceReferenceExpression expression)
    {
        _resourceReferences[property] = expression;
        _resourceExpressionsChanged = true;
        _resourcesResolved = false;
        EnsureResourceSubscription();
        if (_bindings.GetValueOrDefault(property)?.IsTemplate == true)
        {
            return;
        }

        RemoveBinding(property);
    }

    /// <summary>Removes only the expression retiring its own invalidation subscription.</summary>
    /// <param name="property">The owned property.</param>
    /// <param name="expression">The retiring owner.</param>
    internal void UnregisterResourceExpression(DependencyProperty property, ResourceReferenceExpression expression)
    {
        if (!ReferenceEquals(_resourceReferences.GetValueOrDefault(property), expression))
        {
            return;
        }

        _ = _resourceReferences.Remove(property);
        _resourceExpressionsChanged = true;
        _resourcesResolved = false;
    }
}
