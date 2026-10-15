// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Applies active template setters to the control or named template elements.</summary>
internal sealed class TemplateTriggerEvaluator
{
    /// <summary>Stores the templated control.</summary>
    private readonly Control _control;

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

    /// <summary>Rejects late callbacks already captured before subscription retirement.</summary>
    private bool _detached;

    /// <summary>Initializes a new instance of the <see cref="TemplateTriggerEvaluator"/> class.</summary>
    /// <param name="control">The templated control.</param>
    /// <param name="template">The selected template.</param>
    internal TemplateTriggerEvaluator(Control control, ControlTemplate template)
    {
        _control = control;
        var style = new Style(control.GetType());
        foreach (var trigger in template.Triggers)
        {
            style.Triggers.Add(trigger);
        }

        style.ValidateTemplateTriggers();
        _conditions = new(control, style, Refresh);
        try
        {
            Refresh();
        }
        catch (Exception exception)
        {
            var original = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            Runtime.ExceptionServices.ExceptionDispatchInfo? failure = original;
            DetachCore(ref failure);
            original.Throw();
        }
    }

    /// <summary>Releases condition subscriptions and removes template trigger values.</summary>
    internal void Detach()
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        DetachCore(ref failure);
        failure?.Throw();
    }

    /// <summary>Updates template setters when any condition changes.</summary>
    private void Refresh()
    {
        if (_detached)
        {
            return;
        }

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
                if (_detached || !_pending)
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
        if (_detached)
        {
            return;
        }

        foreach (var applied in _applied)
        {
            if (!_values.ContainsKey(applied))
            {
                RemoveValue(applied.Element, applied.Property);
                if (_detached)
                {
                    return;
                }
            }
        }

        _applied.IntersectWith(_values.Keys);
        foreach (var value in _values)
        {
            _ = _applied.Add(value.Key);
            value.Key.Element.ApplyOwnedTemplateTriggerValue(value.Key.Property, value.Value, this, !ReferenceEquals(value.Key.Element, _control));
            if (_detached)
            {
                return;
            }
        }
    }

    /// <summary>Resolves a named target and records the final setter value.</summary>
    /// <param name="setter">The active setter.</param>
    private void CollectSetter(Setter setter)
    {
        if (_detached)
        {
            return;
        }

        var value = setter.Value;
        Setter.ValidateExpressionSupport(value);
        var element = setter.TargetName is null
            ? _control
            : _control.FindTemplateName(setter.TargetName) as FrameworkElement ?? throw new InvalidOperationException($"Template target '{setter.TargetName}' was not found.");
        var property = setter.Property ?? throw new InvalidOperationException("A template setter requires a dependency property.");
        _values[(element, property)] = value;
    }

    /// <summary>Removes the appropriate template precedence layer.</summary>
    /// <param name="element">The target element.</param>
    /// <param name="property">The target property.</param>
    private void RemoveValue(FrameworkElement element, DependencyProperty property) =>
        element.RemoveOwnedTemplateTriggerValue(property, this, !ReferenceEquals(element, _control));

    /// <summary>Completes every release while preserving the first setup or callback failure.</summary>
    /// <param name="failure">The original or first cleanup failure.</param>
    private void DetachCore(ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (_detached)
        {
            return;
        }

        _detached = true;
        var applied = new (FrameworkElement Element, DependencyProperty Property)[_applied.Count];
        _applied.CopyTo(applied);
        _applied.Clear();
        _values.Clear();
        try
        {
            _conditions.Detach();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        foreach (var item in applied)
        {
            try
            {
                RemoveValue(item.Element, item.Property);
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }
    }
}
