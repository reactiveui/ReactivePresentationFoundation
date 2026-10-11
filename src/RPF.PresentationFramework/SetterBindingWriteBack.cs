// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>
/// Follows the properties that the setters of one layer of values bind two-way. A value an element is given on top of the layer, as a
/// control gives itself with SetCurrentValue when it is selected, expanded or checked, goes back to the source of the binding.
/// </summary>
internal sealed class SetterBindingWriteBack
{
    /// <summary>The properties bound two-way, by element.</summary>
    private readonly Dictionary<(DependencyObject Element, DependencyProperty Property), Target> _targets = [];

    /// <summary>The properties whose value waited for the focus to be lost when the values were collected again, which still wait.</summary>
    private readonly HashSet<(DependencyObject Element, DependencyProperty Property)> _carried = [];

    /// <summary>Tells whether a source of a value belongs to the layer.</summary>
    private readonly Func<BaseValueSource, bool> _isLayer;

    /// <summary>Writes a value to the source of a binding.</summary>
    private readonly Action<DependencyObject, DependencyProperty, Data.BindingBase, object?> _write;

    /// <summary>Initializes a new instance of the <see cref="SetterBindingWriteBack"/> class.</summary>
    /// <param name="isLayer">Tells whether a source of a value belongs to the layer.</param>
    /// <param name="write">Writes a value of an element to the source of a binding.</param>
    internal SetterBindingWriteBack(Func<BaseValueSource, bool> isLayer, Action<DependencyObject, DependencyProperty, Data.BindingBase, object?> write)
    {
        _isLayer = isLayer;
        _write = write;
    }

    /// <summary>Tells whether a source of a value is a setter of a style or of a trigger of a style, or of its default.</summary>
    /// <param name="source">The source of the value.</param>
    /// <returns>Whether the source is a style layer.</returns>
    internal static bool IsStyleLayer(BaseValueSource source) =>
        source is BaseValueSource.Style or BaseValueSource.StyleTrigger or BaseValueSource.DefaultStyle or BaseValueSource.DefaultStyleTrigger;

    /// <summary>Tells whether a source of a value is a setter of a trigger of a control template.</summary>
    /// <param name="source">The source of the value.</param>
    /// <returns>Whether the source is a template trigger layer.</returns>
    internal static bool IsTemplateTriggerLayer(BaseValueSource source) =>
        source is BaseValueSource.TemplateTrigger or BaseValueSource.ParentTemplateTrigger;

    /// <summary>Tells whether a setter binding writes the value of the target back to its source, and when.</summary>
    /// <param name="element">The element the setter applies to.</param>
    /// <param name="property">The property the setter sets.</param>
    /// <param name="mode">The direction of the binding.</param>
    /// <param name="requested">When the binding asks to write its source.</param>
    /// <param name="onLostFocus">Whether the source is written when the element loses the keyboard focus instead of with each change.</param>
    /// <returns>Whether the binding writes its source.</returns>
    internal static bool Writes(DependencyObject element, DependencyProperty property, Data.BindingMode mode, Data.UpdateSourceTrigger requested, out bool onLostFocus)
    {
        var metadata = property.GetMetadata(element) as FrameworkPropertyMetadata;
        var trigger = requested == Data.UpdateSourceTrigger.Default
            ? metadata?.DefaultUpdateSourceTrigger ?? Data.UpdateSourceTrigger.PropertyChanged
            : requested;
        onLostFocus = trigger == Data.UpdateSourceTrigger.LostFocus;
        return trigger != Data.UpdateSourceTrigger.Explicit && mode switch
        {
            Data.BindingMode.TwoWay or Data.BindingMode.OneWayToSource => true,
            Data.BindingMode.Default => metadata is { BindsTwoWayByDefault: true },
            _ => false,
        };
    }

    /// <summary>Forgets every property, except that a value that waits for the focus to be lost goes on waiting if its property is followed again.</summary>
    internal void Clear()
    {
        _carried.Clear();
        foreach (var item in _targets)
        {
            if (item.Value.Pending)
            {
                _ = _carried.Add(item.Key);
            }
        }

        _targets.Clear();
    }

    /// <summary>Stops following a property.</summary>
    /// <param name="element">The element.</param>
    /// <param name="property">The property.</param>
    internal void Untrack(DependencyObject element, DependencyProperty property) => _ = _targets.Remove((element, property));

    /// <summary>Follows a property when its setter binds it two-way, so that a value given on top of the layer reaches the source.</summary>
    /// <param name="element">The element the setter applies to.</param>
    /// <param name="property">The property the setter sets.</param>
    /// <param name="binding">The binding of the setter.</param>
    /// <param name="observer">The observation of the binding for the element.</param>
    /// <param name="value">The value read from the source.</param>
    internal void Track(FrameworkElement element, DependencyProperty property, Data.BindingBase binding, ConditionBindingObserver observer, object? value)
    {
        if (!observer.TryGetWriteTransfer(out var mode, out var requested))
        {
            _ = _targets.Remove((element, property));
            return;
        }

        _ = Track(element, property, binding, mode, requested, value);
    }

    /// <summary>Follows a property when its setter binds it two-way, given how the binding transfers values.</summary>
    /// <param name="element">The element the setter applies to.</param>
    /// <param name="property">The property the setter sets.</param>
    /// <param name="binding">The binding of the setter.</param>
    /// <param name="mode">The direction of the binding.</param>
    /// <param name="requested">When the binding writes its source.</param>
    /// <param name="value">The value read from the source.</param>
    /// <returns>Whether the property is followed.</returns>
    internal bool Track(DependencyObject element, DependencyProperty property, Data.BindingBase binding, Data.BindingMode mode, Data.UpdateSourceTrigger requested, object? value)
    {
        if (!Writes(element, property, mode, requested, out var onLostFocus))
        {
            _ = _targets.Remove((element, property));
            return false;
        }

        _targets[(element, property)] = new(binding, value, onLostFocus, onLostFocus && _carried.Contains((element, property)));
        return true;
    }

    /// <summary>
    /// Writes the value of a followed property back to the source of its binding, when the value was given on top of the layer and not
    /// by a local value, which takes the place of the binding as in WPF; or writes the values that waited for the focus to be lost.
    /// </summary>
    /// <param name="element">The element whose property changed.</param>
    /// <param name="e">The change of the property.</param>
    internal void Changed(DependencyObject element, DependencyPropertyChangedEventArgs e) => Changed(element, e.Property, e.NewValue);

    /// <summary>Writes the new value of a followed property back to the source of its binding, or the values that waited for the focus to be lost.</summary>
    /// <param name="element">The element whose property changed.</param>
    /// <param name="property">The property.</param>
    /// <param name="newValue">The new value of the property.</param>
    internal void Changed(DependencyObject element, DependencyProperty property, object? newValue)
    {
        if (_targets.Count == 0)
        {
            return;
        }

        if (ReferenceEquals(property, UIElement.IsKeyboardFocusWithinProperty) && newValue is false)
        {
            WritePending(element);
            return;
        }

        if (!_targets.TryGetValue((element, property), out var target) || Equals(newValue, target.LastRead) || !IsCurrentOverLayer(element, property))
        {
            return;
        }

        if (target.OnLostFocus && element.GetValue(UIElement.IsKeyboardFocusWithinProperty) is true)
        {
            _targets[(element, property)] = target with { Pending = true };
            return;
        }

        _write(element, property, target.Binding, newValue);
    }

    /// <summary>Tells whether the effective value of a property is a current value on top of a value of the layer.</summary>
    /// <param name="element">The element.</param>
    /// <param name="property">The property.</param>
    /// <returns>Whether a current value covers a value of the layer.</returns>
    private bool IsCurrentOverLayer(DependencyObject element, DependencyProperty property)
    {
        var source = DependencyPropertyHelper.GetValueSource(element, property);
        return source.IsCurrent && _isLayer(source.BaseValueSource);
    }

    /// <summary>Writes the values of an element that waited for it to lose the keyboard focus.</summary>
    /// <param name="element">The element.</param>
    private void WritePending(DependencyObject element)
    {
        List<DependencyProperty>? pending = null;
        foreach (var item in _targets)
        {
            if (item.Value.Pending && ReferenceEquals(item.Key.Element, element))
            {
                (pending ??= []).Add(item.Key.Property);
            }
        }

        foreach (var property in pending ?? [])
        {
            var target = _targets[(element, property)];
            _targets[(element, property)] = target with { Pending = false };
            if (IsCurrentOverLayer(element, property))
            {
                _write(element, property, target.Binding, element.GetValue(property));
            }
        }
    }

    /// <summary>A property a setter binds two-way.</summary>
    /// <param name="Binding">The binding of the setter.</param>
    /// <param name="LastRead">The value last read from the source.</param>
    /// <param name="OnLostFocus">Whether the source is written when the element loses the keyboard focus.</param>
    /// <param name="Pending">Whether a value waits for the element to lose the keyboard focus.</param>
    private readonly record struct Target(Data.BindingBase Binding, object? LastRead, bool OnLostFocus, bool Pending = false);
}
