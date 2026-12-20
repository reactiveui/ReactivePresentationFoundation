// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;

namespace System.Windows;

/// <content>Evaluates the bindings and the resource references that the setters of the styles of this element have as values.</content>
public partial class FrameworkElement
{
    /// <summary>Stores the observation of each binding a setter of the current styles supplies; null while there is none.</summary>
    private Dictionary<Data.BindingBase, ConditionBindingObserver>? _styleBindings;

    /// <summary>
    /// Follows the properties a setter of the style binds two-way. A value the element is given on top of the style, as a control gives
    /// itself with SetCurrentValue, is written back to the source.
    /// </summary>
    private SetterBindingWriteBack? _styleWriteBack;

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
        ObserveThemeTriggers();
        if (_themeTriggerEvaluator is not { } evaluator)
        {
            return;
        }

        evaluator.CollectValues(_styleSetterValues);
        if (IsThemeStyleActive)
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
        _styleWriteBack?.Clear();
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

        // The references are collected in a pooled buffer, so that refreshing a style with resource references allocates nothing.
        (DependencyProperty Property, DynamicResourceExtension Reference)[]? referenced = null;
        try
        {
            var referenceCount = CollectStyleExpressions(values, ref bound, ref referenced);
            for (var index = 0; index < referenceCount; index++)
            {
                var (property, reference) = referenced![index];
                values[property] = ReadStyleResource(property, reference);
            }
        }
        finally
        {
            if (referenced is not null)
            {
                ArrayPool<(DependencyProperty Property, DynamicResourceExtension Reference)>.Shared.Return(referenced, clearArray: true);
            }
        }

        if (bound is null)
        {
            return;
        }

        active ??= [with(comparer: ReferenceEqualityComparer.Instance)];
        foreach (var (property, binding) in bound)
        {
            _ = active.Add(binding);
            values[property] = ReadStyleBinding(property, binding);
        }
    }

    /// <summary>Collects the bindings and the resource references in one layer of style values, and stops writing back the properties no binding sets.</summary>
    /// <param name="values">The collected values of the layer.</param>
    /// <param name="bound">The bindings, which is created when the first one is found.</param>
    /// <param name="referenced">The resource references, rented from the shared pool when the first one is found; the caller returns it.</param>
    /// <returns>The number of resource references.</returns>
    private int CollectStyleExpressions(
        Dictionary<DependencyProperty, object?> values,
        ref List<(DependencyProperty Property, Data.BindingBase Binding)>? bound,
        ref (DependencyProperty Property, DynamicResourceExtension Reference)[]? referenced)
    {
        var referenceCount = 0;
        foreach (var item in values)
        {
            if (item.Value is Data.BindingBase binding)
            {
                (bound ??= []).Add((item.Key, binding));
                continue;
            }

            _styleWriteBack?.Untrack(this, item.Key);
            if (item.Value is DynamicResourceExtension reference)
            {
                referenced ??= ArrayPool<(DependencyProperty Property, DynamicResourceExtension Reference)>.Shared.Rent(values.Count);
                referenced[referenceCount] = (item.Key, reference);
                referenceCount++;
            }
        }

        return referenceCount;
    }

    /// <summary>Reads the value a binding of a setter has for this element, and follows the property when the binding writes back.</summary>
    /// <param name="property">The property the setter sets.</param>
    /// <param name="binding">The binding.</param>
    /// <returns>The value; the default value of the property when the binding has no value the property accepts.</returns>
    private object? ReadStyleBinding(DependencyProperty property, Data.BindingBase binding)
    {
        var observer = ObserveStyleBinding(property, binding);
        var value = observer.ReadValueFor(property);
        (_styleWriteBack ??= new(SetterBindingWriteBack.IsStyleLayer, WriteStyleBindingSource)).Track(this, property, binding, observer, value);
        return value;
    }

    /// <summary>Writes the value of a property a setter binds two-way back to the source of the binding, when the value was given on top of the style.</summary>
    /// <param name="e">The change of the property.</param>
    private void UpdateStyleBindingSource(DependencyPropertyChangedEventArgs e) => _styleWriteBack?.Changed(this, e);

    /// <summary>Writes a value to the source of a setter binding.</summary>
    /// <param name="element">The element, which is this one.</param>
    /// <param name="property">The property of the element the value is of.</param>
    /// <param name="binding">The binding.</param>
    /// <param name="value">The value of the target.</param>
    private void WriteStyleBindingSource(DependencyObject element, DependencyProperty property, Data.BindingBase binding, object? value)
    {
        if (_styleBindings is null || !_styleBindings.TryGetValue(binding, out var observer))
        {
            return;
        }

        observer.WriteValue(property, value);
    }

    /// <summary>Finds the observation of a binding of a setter for this element, and starts observing the binding when it is new.</summary>
    /// <param name="property">The property the setter sets.</param>
    /// <param name="binding">The binding.</param>
    /// <returns>The observation.</returns>
    private ConditionBindingObserver ObserveStyleBinding(DependencyProperty property, Data.BindingBase binding)
    {
        _styleBindings ??= [with(comparer: ReferenceEqualityComparer.Instance)];
        if (!_styleBindings.TryGetValue(binding, out var observer))
        {
            observer = new(this, binding, RequestTriggerRefresh, property);
            _styleBindings.Add(binding, observer);
            observer.Initialize();
        }

        return observer;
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
}
