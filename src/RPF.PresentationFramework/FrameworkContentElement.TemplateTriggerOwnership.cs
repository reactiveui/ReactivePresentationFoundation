// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Retains trigger contribution ownership for content elements, such as grid definitions, that receive template trigger values.</summary>
public partial class FrameworkContentElement
{
    /// <summary>Stores the evaluator that contributes each property in the template precedence layer.</summary>
    private Dictionary<DependencyProperty, TemplateTriggerEvaluator>? _templateTriggerOwners;

    /// <summary>Applies a value of an active template trigger setter that names this element.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="value">The selected value.</param>
    /// <param name="owner">The contributing evaluator.</param>
    /// <param name="fromParent">Whether the contribution is for an element of the template rather than the templated control itself.</param>
    internal void ApplyOwnedTemplateTriggerValue(DependencyProperty property, object? value, TemplateTriggerEvaluator owner, bool fromParent)
    {
        (_templateTriggerOwners ??= [])[property] = owner;
        if (fromParent)
        {
            SetParentTemplateTriggerValue(property, value);
            return;
        }

        SetTemplateTriggerValue(property, value);
    }

    /// <summary>Removes only the contribution still owned by the retiring evaluator.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="owner">The retiring evaluator.</param>
    /// <param name="fromParent">Whether the contribution is for an element of the template rather than the templated control itself.</param>
    internal void RemoveOwnedTemplateTriggerValue(DependencyProperty property, TemplateTriggerEvaluator owner, bool fromParent)
    {
        var owners = _templateTriggerOwners;
        if (owners is null || !owners.TryGetValue(property, out var current) || !ReferenceEquals(current, owner))
        {
            return;
        }

        _ = owners.Remove(property);
        if (owners.Count == 0)
        {
            _templateTriggerOwners = null;
        }

        if (fromParent)
        {
            ClearParentTemplateTriggerValue(property);
            return;
        }

        ClearTemplateTriggerValue(property);
    }
}
