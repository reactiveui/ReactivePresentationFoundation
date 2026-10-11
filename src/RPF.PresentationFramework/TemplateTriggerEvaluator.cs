// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Applies active template setters to the control or named template elements.</summary>
internal sealed class TemplateTriggerEvaluator
{
    /// <summary>Stores the templated control.</summary>
    private readonly Controls.Control _control;

    /// <summary>Stores the composed condition evaluator.</summary>
    private readonly StyleTriggerEvaluator _conditions;

    /// <summary>Stores the currently applied property identities.</summary>
    private readonly HashSet<(FrameworkElement Element, DependencyProperty Property)> _applied = [];

    /// <summary>Stores values collected in one refresh.</summary>
    private readonly Dictionary<(FrameworkElement Element, DependencyProperty Property), object?> _values = [];

    /// <summary>Prevents nested template trigger application.</summary>
    private bool _refreshing;

    /// <summary>Tracks changes occurring during template trigger application.</summary>
    private bool _pending;

    /// <summary>Initializes a new instance of the <see cref="TemplateTriggerEvaluator"/> class.</summary>
    /// <param name="control">The templated control.</param>
    /// <param name="template">The selected template.</param>
    internal TemplateTriggerEvaluator(Controls.Control control, Controls.ControlTemplate template)
    {
        _control = control;
        var style = new Style(control.GetType());
        foreach (var trigger in template.Triggers)
        {
            style.Triggers.Add(trigger);
        }

        style.CollectValues(control.GetType(), [], []);
        _conditions = new(control, style, Refresh);
        Refresh();
    }

    /// <summary>Releases condition subscriptions and removes template trigger values.</summary>
    internal void Detach()
    {
        _conditions.Detach();
        foreach (var applied in _applied)
        {
            RemoveValue(applied.Element, applied.Property);
        }

        _applied.Clear();
        _values.Clear();
    }

    /// <summary>Updates template setters when any condition changes.</summary>
    private void Refresh()
    {
        if (_refreshing)
        {
            _pending = true;
            return;
        }

        const int MaximumTemplatePasses = 32;
        _refreshing = true;
        try
        {
            for (var pass = 0;; pass++)
            {
                if (pass == MaximumTemplatePasses)
                {
                    throw new InvalidOperationException("Template trigger conditions contain an unstable feedback cycle.");
                }

                _pending = false;
                ApplyValues();
                if (!_pending)
                {
                    break;
                }
            }
        }
        finally
        {
            _refreshing = false;
        }
    }

    /// <summary>Restores inactive targets and applies current template values.</summary>
    private void ApplyValues()
    {
        _values.Clear();
        _conditions.CollectSetters(CollectSetter);
        foreach (var applied in _applied)
        {
            if (!_values.ContainsKey(applied))
            {
                RemoveValue(applied.Element, applied.Property);
            }
        }

        _applied.Clear();
        foreach (var value in _values)
        {
            if (ReferenceEquals(value.Key.Element, _control))
            {
                _control.ApplyTemplateTriggerValue(value.Key.Property, value.Value);
            }
            else
            {
                value.Key.Element.ApplyParentTemplateTriggerValue(value.Key.Property, value.Value);
            }

            _ = _applied.Add(value.Key);
        }
    }

    /// <summary>Resolves a named target and records the final setter value.</summary>
    /// <param name="setter">The active setter.</param>
    private void CollectSetter(Setter setter)
    {
        var element = setter.TargetName is null
            ? _control
            : _control.FindTemplateName(setter.TargetName) as FrameworkElement ?? throw new InvalidOperationException($"Template target '{setter.TargetName}' was not found.");
        var property = setter.Property ?? throw new InvalidOperationException("A template setter requires a dependency property.");
        _values[(element, property)] = setter.Value;
    }

    /// <summary>Removes the appropriate template precedence layer.</summary>
    /// <param name="element">The target element.</param>
    /// <param name="property">The target property.</param>
    private void RemoveValue(FrameworkElement element, DependencyProperty property)
    {
        if (ReferenceEquals(element, _control))
        {
            element.RemoveTemplateTriggerValue(property);
        }
        else
        {
            element.RemoveParentTemplateTriggerValue(property);
        }
    }
}
