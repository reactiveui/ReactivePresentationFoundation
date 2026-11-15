// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Retains trigger contribution ownership only for elements receiving template trigger values.</summary>
public partial class FrameworkElement
{
    /// <summary>Separates evaluator ownership for owner and parent-template precedence layers.</summary>
    private Dictionary<(DependencyProperty Property, bool FromParent), TemplateTriggerEvaluator>? _templateTriggerOwners;

    /// <summary>Publishes the actual evaluator before a property callback can install a replacement.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="value">The selected value.</param>
    /// <param name="owner">The contributing evaluator.</param>
    /// <param name="fromParent">Whether the contribution belongs to the parent-template layer.</param>
    internal void ApplyOwnedTemplateTriggerValue(DependencyProperty property, object? value, TemplateTriggerEvaluator owner, bool fromParent)
    {
        (_templateTriggerOwners ??= [])[(property, fromParent)] = owner;
        if (fromParent)
        {
            ApplyParentTemplateTriggerValue(property, value);
            return;
        }

        ApplyTemplateTriggerValue(property, value);
    }

    /// <summary>Removes only the contribution still owned by the retiring evaluator.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="owner">The retiring evaluator.</param>
    /// <param name="fromParent">The distinct target precedence layer.</param>
    internal void RemoveOwnedTemplateTriggerValue(DependencyProperty property, TemplateTriggerEvaluator owner, bool fromParent)
    {
        var owners = _templateTriggerOwners;
        if (owners is null || !owners.TryGetValue((property, fromParent), out var current) || !ReferenceEquals(current, owner))
        {
            return;
        }

        _ = owners.Remove((property, fromParent));
        if (owners.Count == 0)
        {
            _templateTriggerOwners = null;
        }

        if (fromParent)
        {
            RemoveParentTemplateTriggerValue(property);
            return;
        }

        RemoveTemplateTriggerValue(property);
    }

    /// <summary>Lets the templates whose triggers set properties of this element write a value the element gave itself to the source of a setter binding.</summary>
    /// <param name="e">The change of the property.</param>
    private void UpdateTemplateTriggerBindingSource(DependencyPropertyChangedEventArgs e)
    {
        if (_templateTriggerOwners is not { Count: > 0 } owners)
        {
            return;
        }

        if (ReferenceEquals(e.Property, IsKeyboardFocusWithinProperty))
        {
            var evaluators = new TemplateTriggerEvaluator[owners.Count];
            owners.Values.CopyTo(evaluators, 0);
            foreach (var evaluator in evaluators)
            {
                evaluator.WriteBack(this, e);
            }

            return;
        }

        if (owners.TryGetValue((e.Property, false), out var control))
        {
            control.WriteBack(this, e);
        }

        if (!owners.TryGetValue((e.Property, true), out var parent))
        {
            return;
        }

        parent.WriteBack(this, e);
    }
}
