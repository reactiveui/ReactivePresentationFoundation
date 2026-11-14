// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <content>Evaluates the bindings and the resource references that the setters of the styles of this element have as values.</content>
public partial class FrameworkElement
{
    /// <summary>Stores the observation of each binding a setter of the current styles supplies; null while there is none.</summary>
    private Dictionary<Data.BindingBase, ConditionBindingObserver>? _styleBindings;

    /// <summary>
    /// The properties a setter of the style binds two-way, each with its binding and the value last read from the source. A value the
    /// element is given on top of the style, as a control gives itself with SetCurrentValue, is written back to the source.
    /// </summary>
    private Dictionary<DependencyProperty, StyleBindingTarget>? _styleBindingTargets;

    /// <summary>Lets the triggers of the template of a control take the resources their setters refer to again after the resources changed.</summary>
    internal virtual void RefreshTemplateTriggerResources()
    {
    }

    /// <summary>Evaluates the style and the resources of the element again when they are stale.</summary>
    private void RefreshStaleResources()
    {
        EnsureResourceSubscription();
        if (_admittingResourceStyle || _publishingLocalStyle || (_resourcesResolved && _resourceVersion == ResourceDictionary.GetVersion() && !HasInvalidResourceExpression))
        {
            return;
        }

        RefreshResources(false);
    }

    /// <summary>
    /// Adds the values of the active triggers of the default style. As in WPF they take precedence over the setters of the default style
    /// and yield to everything the application style sets.
    /// </summary>
    private void CollectThemeTriggerValues()
    {
        if (!_themeTriggersObserved)
        {
            _themeTriggersObserved = true;
            if (Controls.DefaultControlStyle.FindTriggeredStyle(GetType()) is { } style)
            {
                _themeTriggerEvaluator = new(this, style, RequestTriggerRefresh);
            }
        }

        if (_themeTriggerEvaluator is not { } evaluator)
        {
            return;
        }

        evaluator.CollectValues(_styleSetterValues);
        if (_themeStyleInitialized)
        {
            return;
        }

        // A template is activated at the theme initialization boundary, whether a setter or a trigger of the default style supplies it.
        _ = _styleSetterValues.Remove(Control.TemplateProperty);
    }

    /// <summary>
    /// Replaces the bindings among the collected style values with the values they have for this element. A binding in a setter is shared
    /// by every element the style applies to, so each element observes it on its own and collects its styles again when the value changes.
    /// </summary>
    private void ResolveStyleBindings()
    {
        HashSet<Data.BindingBase>? active = null;
        _styleBindingTargets?.Clear();
        ResolveStyleBindings(_styleSetterValues, ref active);
        ResolveStyleBindings(_styleTriggerValues, ref active);
        RetireStyleBindings(active);
    }

    /// <summary>Replaces the bindings and the resource references in one layer of style values.</summary>
    /// <param name="values">The collected values of the layer.</param>
    /// <param name="active">The bindings in use, which is created when the first one is found.</param>
    private void ResolveStyleBindings(Dictionary<DependencyProperty, object?> values, ref HashSet<Data.BindingBase>? active)
    {
        List<(DependencyProperty Property, Data.BindingBase Binding)>? bound = null;
        List<(DependencyProperty Property, DynamicResourceExtension Reference)>? referenced = null;
        foreach (var item in values)
        {
            if (item.Value is Data.BindingBase binding)
            {
                (bound ??= []).Add((item.Key, binding));
            }
            else if (item.Value is DynamicResourceExtension reference)
            {
                (referenced ??= []).Add((item.Key, reference));
            }
        }

        foreach (var (property, reference) in referenced ?? [])
        {
            values[property] = ReadStyleResource(property, reference);
        }

        if (bound is null)
        {
            return;
        }

        active ??= [with(comparer: ReferenceEqualityComparer.Instance)];
        foreach (var (property, binding) in bound)
        {
            _ = active.Add(binding);
            var value = ReadStyleBinding(property, binding);
            values[property] = value;
            TrackStyleBindingTarget(property, binding, value);
        }
    }

    /// <summary>Remembers a property a setter binds two-way, so that a value given on top of the style reaches the source.</summary>
    /// <param name="property">The property the setter sets.</param>
    /// <param name="binding">The binding of the setter.</param>
    /// <param name="value">The value read from the source.</param>
    private void TrackStyleBindingTarget(DependencyProperty property, Data.BindingBase binding, object? value)
    {
        if (binding is not Data.Binding single || !WritesStyleBindingSource(property, single, out var onLostFocus))
        {
            _ = _styleBindingTargets?.Remove(property);
            return;
        }

        (_styleBindingTargets ??= [])[property] = new(single, value, onLostFocus);
    }

    /// <summary>Tells whether a setter binding writes the value of the target back to its source, and when.</summary>
    /// <param name="property">The property the setter sets.</param>
    /// <param name="binding">The binding of the setter.</param>
    /// <param name="onLostFocus">Whether the source is written when the element loses the keyboard focus instead of with each change.</param>
    /// <returns>Whether the binding writes its source.</returns>
    private bool WritesStyleBindingSource(DependencyProperty property, Data.Binding binding, out bool onLostFocus)
    {
        var metadata = property.GetMetadata(this) as FrameworkPropertyMetadata;
        var trigger = binding.UpdateSourceTrigger == Data.UpdateSourceTrigger.Default
            ? metadata?.DefaultUpdateSourceTrigger ?? Data.UpdateSourceTrigger.PropertyChanged
            : binding.UpdateSourceTrigger;
        onLostFocus = trigger == Data.UpdateSourceTrigger.LostFocus;
        return trigger != Data.UpdateSourceTrigger.Explicit && binding.Mode switch
        {
            Data.BindingMode.TwoWay or Data.BindingMode.OneWayToSource => true,
            Data.BindingMode.Default => metadata is { BindsTwoWayByDefault: true },
            _ => false,
        };
    }

    /// <summary>
    /// Writes the value of a property a setter binds two-way back to the source of the binding, when the value was given on top of the
    /// style and not by a local value, which takes the place of the binding as in WPF.
    /// </summary>
    /// <param name="e">The change of the property.</param>
    private void UpdateStyleBindingSource(DependencyPropertyChangedEventArgs e)
    {
        if (_styleBindingTargets is not { Count: > 0 } targets)
        {
            return;
        }

        if (ReferenceEquals(e.Property, IsKeyboardFocusWithinProperty) && e.NewValue is false)
        {
            WritePendingStyleBindingSources(targets);
            return;
        }

        if (!targets.TryGetValue(e.Property, out var target) || Equals(e.NewValue, target.LastRead) || !IsCurrentValueOverStyle(e.Property))
        {
            return;
        }

        if (target.OnLostFocus && IsKeyboardFocusWithin)
        {
            targets[e.Property] = target with { Pending = true };
            return;
        }

        WriteStyleBindingSource(target.Binding, e.NewValue);
    }

    /// <summary>Tells whether the effective value of a property is a current value on top of a value of a style.</summary>
    /// <param name="property">The property.</param>
    /// <returns>Whether a current value covers a style value.</returns>
    private bool IsCurrentValueOverStyle(DependencyProperty property)
    {
        var source = DependencyPropertyHelper.GetValueSource(this, property);
        return source.IsCurrent && source.BaseValueSource is BaseValueSource.Style or BaseValueSource.StyleTrigger or BaseValueSource.DefaultStyle or
            BaseValueSource.DefaultStyleTrigger;
    }

    /// <summary>Writes the values that waited for the element to lose the keyboard focus.</summary>
    /// <param name="targets">The properties bound two-way.</param>
    private void WritePendingStyleBindingSources(Dictionary<DependencyProperty, StyleBindingTarget> targets)
    {
        List<DependencyProperty>? pending = null;
        foreach (var item in targets)
        {
            if (item.Value.Pending)
            {
                (pending ??= []).Add(item.Key);
            }
        }

        foreach (var property in pending ?? [])
        {
            var target = targets[property];
            targets[property] = target with { Pending = false };
            if (IsCurrentValueOverStyle(property))
            {
                WriteStyleBindingSource(target.Binding, GetValue(property));
            }
        }
    }

    /// <summary>Writes a value to the source of a setter binding.</summary>
    /// <param name="binding">The binding.</param>
    /// <param name="value">The value of the target.</param>
    private void WriteStyleBindingSource(Data.Binding binding, object? value)
    {
        if (_styleBindings is null || !_styleBindings.TryGetValue(binding, out var observer))
        {
            return;
        }

        observer.WriteValue(value);
    }

    /// <summary>Reads the value a binding of a setter has for this element, and starts observing the binding when it is new.</summary>
    /// <param name="property">The property the setter sets.</param>
    /// <param name="binding">The binding.</param>
    /// <returns>The value; the default value of the property when the binding has no value the property accepts.</returns>
    private object? ReadStyleBinding(DependencyProperty property, Data.BindingBase binding)
    {
        _styleBindings ??= [with(comparer: ReferenceEqualityComparer.Instance)];
        if (!_styleBindings.TryGetValue(binding, out var observer))
        {
            observer = new(this, binding, RequestTriggerRefresh);
            _styleBindings.Add(binding, observer);
            observer.Initialize();
        }

        var value = observer.ReadValue();
        return !ReferenceEquals(value, DependencyProperty.UnsetValue) && property.IsValidValue(value) ? value : property.GetMetadata(this).DefaultValue;
    }

    /// <summary>
    /// Finds the resource a setter refers to, from this element upwards. The style values are collected again whenever the resources
    /// change, which keeps the value current.
    /// </summary>
    /// <param name="property">The property the setter sets.</param>
    /// <param name="reference">The reference to the resource.</param>
    /// <returns>The resource; the default value of the property when there is none the property accepts.</returns>
    private object? ReadStyleResource(DependencyProperty property, DynamicResourceExtension reference)
    {
        var value = reference.ResourceKey is { } key ? TryFindResource(key) : null;
        return value is not null && property.IsValidValue(value) ? value : property.GetMetadata(this).DefaultValue;
    }

    /// <summary>Stops observing the bindings no setter of the current styles supplies any more.</summary>
    /// <param name="active">The bindings in use; null when there is none.</param>
    private void RetireStyleBindings(HashSet<Data.BindingBase>? active)
    {
        if (_styleBindings is not { Count: > 0 } observed)
        {
            return;
        }

        List<Data.BindingBase>? retired = null;
        foreach (var binding in observed.Keys)
        {
            if (active?.Contains(binding) != true)
            {
                (retired ??= []).Add(binding);
            }
        }

        if (retired is null)
        {
            return;
        }

        foreach (var binding in retired)
        {
            if (observed.Remove(binding, out var observer))
            {
                observer.Dispose();
            }
        }
    }

    /// <summary>A property a setter binds two-way.</summary>
    /// <param name="Binding">The binding of the setter.</param>
    /// <param name="LastRead">The value last read from the source.</param>
    /// <param name="OnLostFocus">Whether the source is written when the element loses the keyboard focus.</param>
    /// <param name="Pending">Whether a value waits for the element to lose the keyboard focus.</param>
    private readonly record struct StyleBindingTarget(Data.Binding Binding, object? LastRead, bool OnLostFocus, bool Pending = false);
}
