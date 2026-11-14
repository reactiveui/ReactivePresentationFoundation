// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <content>Evaluates the bindings that the setters of the styles of this element have as values.</content>
public partial class FrameworkElement
{
    /// <summary>Stores the observation of each binding a setter of the current styles supplies; null while there is none.</summary>
    private Dictionary<Data.BindingBase, ConditionBindingObserver>? _styleBindings;

    /// <summary>
    /// Replaces the bindings among the collected style values with the values they have for this element. A binding in a setter is shared
    /// by every element the style applies to, so each element observes it on its own and collects its styles again when the value changes.
    /// </summary>
    private void ResolveStyleBindings()
    {
        HashSet<Data.BindingBase>? active = null;
        ResolveStyleBindings(_styleSetterValues, ref active);
        ResolveStyleBindings(_styleTriggerValues, ref active);
        RetireStyleBindings(active);
    }

    /// <summary>Replaces the bindings in one layer of style values.</summary>
    /// <param name="values">The collected values of the layer.</param>
    /// <param name="active">The bindings in use, which is created when the first one is found.</param>
    private void ResolveStyleBindings(Dictionary<DependencyProperty, object?> values, ref HashSet<Data.BindingBase>? active)
    {
        List<(DependencyProperty Property, Data.BindingBase Binding)>? bound = null;
        foreach (var item in values)
        {
            if (item.Value is Data.BindingBase binding)
            {
                (bound ??= []).Add((item.Key, binding));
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
