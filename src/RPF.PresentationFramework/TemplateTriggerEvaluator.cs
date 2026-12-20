// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Applies active template setters to the control or named template elements.</summary>
internal sealed class TemplateTriggerEvaluator
{
    /// <summary>Stores the templated control.</summary>
    private readonly FrameworkElement _control;

    /// <summary>Finds a named part of the tree the template created.</summary>
    private readonly Func<string, object?> _findName;

    /// <summary>Checks ownership of the exact template root and request revision.</summary>
    private readonly Func<bool>? _isCurrent;

    /// <summary>Stores the composed condition evaluator.</summary>
    private readonly StyleTriggerEvaluator _conditions;

    /// <summary>Stores the currently applied property identities.</summary>
    private readonly HashSet<(DependencyObject Element, DependencyProperty Property)> _applied = [];

    /// <summary>Stores values collected in one refresh.</summary>
    private readonly Dictionary<(DependencyObject Element, DependencyProperty Property), object?> _values = [];

    /// <summary>Prevents nested template trigger application.</summary>
    private bool _refreshing;

    /// <summary>Tracks changes occurring during template trigger application.</summary>
    private bool _pending;

    /// <summary>Stores the observation of each binding an active setter has as its value, by the element it is evaluated for.</summary>
    private Dictionary<(FrameworkElement Element, Data.BindingBase Binding), ConditionBindingObserver>? _setterBindings;

    /// <summary>Stores the bindings the setters that are being collected use.</summary>
    private HashSet<(FrameworkElement Element, Data.BindingBase Binding)>? _activeSetterBindings;

    /// <summary>Follows the properties the active setters bind two-way, so that a value given on top of them reaches the source.</summary>
    private SetterBindingWriteBack? _writeBack;

    /// <summary>Stores whether an active setter took its value from a resource, which makes the values depend on the resources.</summary>
    private bool _usesResources;

    /// <summary>Stores the version of the resources the values were collected with.</summary>
    private long _resourceVersion;

    /// <summary>Rejects late callbacks already captured before subscription retirement.</summary>
    private bool _detached;

    /// <summary>Initializes a new instance of the <see cref="TemplateTriggerEvaluator"/> class.</summary>
    /// <param name="control">The templated control.</param>
    /// <param name="template">The selected template.</param>
    /// <param name="isCurrent">The optional exact template instance ownership check.</param>
    internal TemplateTriggerEvaluator(Control control, ControlTemplate template, Func<bool>? isCurrent = null)
        : this(control, template, template.Triggers, control.FindTemplateName, control, isCurrent)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TemplateTriggerEvaluator"/> class for the triggers of any template.</summary>
    /// <param name="control">The control or presenter the template is applied to: the templated parent of the tree the template created.</param>
    /// <param name="template">The template whose triggers apply.</param>
    /// <param name="triggers">The triggers of the template.</param>
    /// <param name="findName">Finds a named part of the tree the template created.</param>
    /// <param name="bindingElement">The element the bindings of the triggers are evaluated for.</param>
    /// <param name="isCurrent">The optional exact template instance ownership check.</param>
    internal TemplateTriggerEvaluator(
        FrameworkElement control,
        FrameworkTemplate template,
        TriggerCollection triggers,
        Func<string, object?> findName,
        FrameworkElement bindingElement,
        Func<bool>? isCurrent)
    {
        _control = control;
        _findName = findName;
        _isCurrent = isCurrent;
        var style = new Style(control.GetType());
        foreach (var trigger in triggers)
        {
            style.Triggers.Add(trigger);
        }

        style.ValidateTemplateTriggers();
        _conditions = new(control, style, Refresh, ResolveSource, template, bindingElement);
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

    /// <summary>Collects the values again when an active setter refers to a resource and the resources changed since.</summary>
    internal void RefreshForResources()
    {
        if (!_usesResources || _resourceVersion == ResourceDictionary.GetVersion())
        {
            return;
        }

        Refresh();
    }

    /// <summary>Writes a value an element gave itself on top of a setter binding of this template back to its source.</summary>
    /// <param name="element">The element whose property changed.</param>
    /// <param name="e">The change of the property.</param>
    internal void WriteBack(FrameworkElement element, DependencyPropertyChangedEventArgs e) => _writeBack?.Changed(element, e);

    /// <summary>Finds a resource from the place of an element of the template in the tree.</summary>
    /// <param name="element">The element.</param>
    /// <param name="key">The key of the resource.</param>
    /// <returns>The resource, or null.</returns>
    private static object? FindResource(DependencyObject element, object key) => element switch
    {
        FrameworkElement visual => visual.TryFindResource(key),
        FrameworkContentElement content => content.TryFindResource(key),
        _ => null,
    };

    /// <summary>Updates template setters when any condition changes.</summary>
    private void Refresh()
    {
        if (!EnsureCurrent())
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
                if (!EnsureCurrent() || !_pending)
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
        _usesResources = false;
        _resourceVersion = ResourceDictionary.GetVersion();
        _activeSetterBindings?.Clear();
        _writeBack?.Clear();
        _conditions.CollectSetters(CollectSetter);
        RetireSetterBindings();
        if (!EnsureCurrent())
        {
            return;
        }

        foreach (var applied in _applied)
        {
            if (!_values.ContainsKey(applied))
            {
                RemoveValue(applied.Element, applied.Property);
                if (!EnsureCurrent())
                {
                    return;
                }
            }
        }

        _applied.IntersectWith(_values.Keys);
        foreach (var value in _values)
        {
            _ = _applied.Add(value.Key);
            ApplyValue(value.Key.Element, value.Key.Property, value.Value);
            if (!EnsureCurrent())
            {
                return;
            }
        }
    }

    /// <summary>Retires observations and owned values as soon as the captured root becomes stale.</summary>
    /// <returns>Whether this evaluator can still collect or publish setters.</returns>
    private bool EnsureCurrent()
    {
        if (_detached)
        {
            return false;
        }

        if (_isCurrent?.Invoke() != false)
        {
            return true;
        }

        Detach();
        return false;
    }

    /// <summary>Resolves only actual dependency objects in this template's name scope.</summary>
    /// <param name="name">The declared source name, including an explicitly empty name.</param>
    /// <returns>The named dependency object.</returns>
    private DependencyObject ResolveSource(string name)
    {
        if (name.Length != 0 && _findName(name) is DependencyObject source)
        {
            return source;
        }

        throw new InvalidOperationException($"Template source '{name}' was not found.");
    }

    /// <summary>Resolves a named target and records the final setter value.</summary>
    /// <param name="setter">The active setter.</param>
    private void CollectSetter(Setter setter)
    {
        if (!EnsureCurrent())
        {
            return;
        }

        var value = setter.Value;
        var target = setter.TargetName is null
            ? _control
            : _findName(setter.TargetName) as DependencyObject ?? throw new InvalidOperationException($"Template target '{setter.TargetName}' was not found.");
        var property = setter.Property ?? throw new InvalidOperationException("A template setter requires a dependency property.");
        value = ResolveResource(value, target, property);
        if (target is not FrameworkElement element)
        {
            // Only the visuals of a template have the observation of bindings; a definition of a grid and the like takes plain values.
            _values[(target, property)] = value is Data.BindingBase ? throw new InvalidOperationException($"A setter of '{setter.TargetName}' cannot have a binding as its value.") : value;
            return;
        }

        value = value is Data.BindingBase binding ? ReadSetterBinding(element, property, binding) : Untracked(element, property, value);

        _values[(element, property)] = value;
    }

    /// <summary>Replaces a reference to a resource by the resource that the target finds from its own place in the tree, as it does for a setter of a style.</summary>
    /// <param name="value">The value of the setter.</param>
    /// <param name="target">The element the setter targets.</param>
    /// <param name="property">The property the setter sets.</param>
    /// <returns>The value, or the resource, or the default value of the property when the resource is none the property accepts.</returns>
    private object? ResolveResource(object? value, DependencyObject target, DependencyProperty property)
    {
        if (value is not DynamicResourceExtension reference)
        {
            return value;
        }

        _usesResources = true;
        var resource = reference.ResourceKey is { } key ? FindResource(target, key) : null;
        return resource is not null && property.IsValidValue(resource) ? resource : property.GetMetadata(target).DefaultValue;
    }

    /// <summary>Reads the value a binding of an active setter has for the element it targets, and follows the property when the binding writes back.</summary>
    /// <param name="element">The element the setter targets.</param>
    /// <param name="property">The property the setter sets.</param>
    /// <param name="binding">The binding.</param>
    /// <returns>The value; the default value of the property when the binding has no value the property accepts.</returns>
    private object? ReadSetterBinding(FrameworkElement element, DependencyProperty property, Data.BindingBase binding)
    {
        var observer = ObserveSetterBinding(element, property, binding);
        var value = observer.ReadValueFor(property);
        (_writeBack ??= new(SetterBindingWriteBack.IsTemplateTriggerLayer, WriteSetterBinding)).Track(element, property, binding, observer, value);
        return value;
    }

    /// <summary>Stops following a property, whose setter has a value that is not a binding.</summary>
    /// <param name="element">The element the setter targets.</param>
    /// <param name="property">The property the setter sets.</param>
    /// <param name="value">The value of the setter.</param>
    /// <returns>The value.</returns>
    private object? Untracked(FrameworkElement element, DependencyProperty property, object? value)
    {
        _writeBack?.Untrack(element, property);
        return value;
    }

    /// <summary>
    /// Finds the observation of a binding of an active setter for the element the setter targets, and starts observing the binding when it
    /// is new. A template is shared by its controls, so each target evaluates the binding for itself.
    /// </summary>
    /// <param name="element">The element the setter targets.</param>
    /// <param name="property">The property the setter sets.</param>
    /// <param name="binding">The binding.</param>
    /// <returns>The observation.</returns>
    private ConditionBindingObserver ObserveSetterBinding(FrameworkElement element, DependencyProperty property, Data.BindingBase binding)
    {
        var key = (element, binding);
        _setterBindings ??= [];
        if (!_setterBindings.TryGetValue(key, out var observer))
        {
            observer = new(element, binding, Refresh, property);
            _setterBindings.Add(key, observer);
            observer.Initialize();
        }

        _ = (_activeSetterBindings ??= []).Add(key);
        return observer;
    }

    /// <summary>Writes a value of an element to the source of a setter binding.</summary>
    /// <param name="element">The element the setter targets.</param>
    /// <param name="property">The property of the element the value is of.</param>
    /// <param name="binding">The binding.</param>
    /// <param name="value">The value of the element.</param>
    private void WriteSetterBinding(DependencyObject element, DependencyProperty property, Data.BindingBase binding, object? value)
    {
        if (element is not FrameworkElement target || _setterBindings is null || !_setterBindings.TryGetValue((target, binding), out var observer))
        {
            return;
        }

        observer.WriteValue(property, value);
    }

    /// <summary>Stops observing the bindings no active setter uses any more.</summary>
    private void RetireSetterBindings()
    {
        if (_setterBindings is not { Count: > 0 } observed)
        {
            return;
        }

        List<(FrameworkElement Element, Data.BindingBase Binding)>? retired = null;
        foreach (var key in observed.Keys)
        {
            if (_activeSetterBindings?.Contains(key) != true)
            {
                (retired ??= []).Add(key);
            }
        }

        foreach (var key in retired ?? [])
        {
            if (observed.Remove(key, out var observer))
            {
                observer.Dispose();
            }
        }
    }

    /// <summary>Removes the appropriate template precedence layer.</summary>
    /// <param name="element">The target element.</param>
    /// <param name="property">The target property.</param>
    private void RemoveValue(DependencyObject element, DependencyProperty property)
    {
        var fromParent = !ReferenceEquals(element, _control);
        if (element is FrameworkElement visual)
        {
            visual.RemoveOwnedTemplateTriggerValue(property, this, fromParent);
            return;
        }

        (element as FrameworkContentElement)?.RemoveOwnedTemplateTriggerValue(property, this, fromParent);
    }

    /// <summary>Applies a template setter value to the element it targets, in the template precedence layer of the element.</summary>
    /// <param name="element">The target, which is the control, an element of the template or a content element such as a grid definition.</param>
    /// <param name="property">The target property.</param>
    /// <param name="value">The value.</param>
    private void ApplyValue(DependencyObject element, DependencyProperty property, object? value)
    {
        var fromParent = !ReferenceEquals(element, _control);
        if (element is FrameworkElement visual)
        {
            visual.ApplyOwnedTemplateTriggerValue(property, value, this, fromParent);
            return;
        }

        (element as FrameworkContentElement)?.ApplyOwnedTemplateTriggerValue(property, value, this, fromParent);
    }

    /// <summary>Completes every release while preserving the first setup or callback failure.</summary>
    /// <param name="failure">The original or first cleanup failure.</param>
    private void DetachCore(ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (_detached)
        {
            return;
        }

        _detached = true;
        var applied = new (DependencyObject Element, DependencyProperty Property)[_applied.Count];
        _applied.CopyTo(applied);
        _applied.Clear();
        _values.Clear();
        _writeBack?.Clear();
        _activeSetterBindings?.Clear();
        try
        {
            RetireSetterBindings();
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
