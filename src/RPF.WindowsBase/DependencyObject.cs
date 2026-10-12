// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Stores dependency-property values on its creating thread through RPF.Core.</summary>
public class DependencyObject
{
    /// <summary>The invalid property value message.</summary>
    private const string InvalidValueMessage = "The value does not match the property type.";

    /// <summary>Stores the properties.</summary>
    private readonly ReactivePropertyStore _properties = new();

    /// <summary>Stores explicit assignments independently of effective values.</summary>
    private readonly Dictionary<DependencyProperty, object?> _localValues = [];

    /// <summary>Stores style values below explicit assignments.</summary>
    private readonly Dictionary<DependencyProperty, object?> _styleValues = [];

    /// <summary>Stores ancestor values below style and local assignments.</summary>
    private readonly Dictionary<DependencyProperty, object?> _inheritedValues = [];

    /// <summary>Stores parent template trigger values.</summary>
    private readonly Dictionary<DependencyProperty, object?> _parentTemplateTriggerValues = [];

    /// <summary>Stores parent template attribute values.</summary>
    private readonly Dictionary<DependencyProperty, object?> _templateValues = [];

    /// <summary>Stores style trigger values.</summary>
    private readonly Dictionary<DependencyProperty, object?> _styleTriggerValues = [];

    /// <summary>Stores control template trigger values.</summary>
    private readonly Dictionary<DependencyProperty, object?> _templateTriggerValues = [];

    /// <summary>Gets the dispatcher.</summary>
    public Dispatcher Dispatcher { get; } = Dispatcher.CurrentDispatcher;

    /// <summary>Performs the check access operation.</summary>
    /// <returns>The operation result.</returns>
    public bool CheckAccess() => _properties.CheckAccess();

    /// <summary>Performs the verify access operation.</summary>
    public void VerifyAccess() => _properties.VerifyAccess();

    /// <summary>Performs the get value operation.</summary>
    /// <param name = "dependencyProperty">The property value.</param>
    /// <returns>The operation result.</returns>
    public virtual object? GetValue(DependencyProperty dependencyProperty)
    {
        ArgumentNullException.ThrowIfNull(dependencyProperty);
        VerifyAccess();
        if (_properties.HasLocalValue(dependencyProperty.Storage))
        {
            return _properties.GetValue(dependencyProperty.Storage);
        }

        return TryGetDefaultStyleValue(dependencyProperty, out var value) ? value : ResolveFallbackValue(dependencyProperty);
    }

    /// <summary>Performs the has local value operation.</summary>
    /// <param name = "property">The property value.</param>
    /// <returns>The operation result.</returns>
    public bool HasLocalValue(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        return _localValues.ContainsKey(property);
    }

    /// <summary>Performs the set value operation.</summary>
    /// <param name = "dependencyProperty">The property value.</param>
    /// <param name = "value">The value.</param>
    public virtual void SetValue(DependencyProperty dependencyProperty, object? value)
    {
        ArgumentNullException.ThrowIfNull(dependencyProperty);
        dependencyProperty.EnsureWritable();
        SetLocalValue(dependencyProperty, value);
    }

    /// <summary>Assigns a read-only property using its authorization key.</summary>
    /// <param name="key">The property's authorization key.</param>
    /// <param name="value">The local value.</param>
    public void SetValue(DependencyPropertyKey key, object? value)
    {
        ArgumentNullException.ThrowIfNull(key);
        key.DependencyProperty.ValidateKey(key);
        SetLocalValue(key.DependencyProperty, value);
    }

    /// <summary>Changes the current value while preserving its expression.</summary>
    /// <param name="dependencyProperty">The property identity.</param>
    /// <param name="value">The current value.</param>
    public virtual void SetCurrentValue(DependencyProperty dependencyProperty, object? value)
    {
        ArgumentNullException.ThrowIfNull(dependencyProperty);
        dependencyProperty.EnsureWritable();
        VerifyAccess();
        if (value is not null && !dependencyProperty.PropertyType.IsInstanceOfType(value))
        {
            throw new ArgumentException(InvalidValueMessage, nameof(value));
        }

        ValidateRequestedValue(dependencyProperty, value);
        InitializeStorage(dependencyProperty);
        var previous = GetValue(dependencyProperty);
        _localValues[dependencyProperty] = value;
        UpdateEffectiveValue(dependencyProperty, value, previous);
    }

    /// <summary>Performs the clear value operation.</summary>
    /// <param name = "dependencyProperty">The dependencyProperty value.</param>
    public virtual void ClearValue(DependencyProperty dependencyProperty)
    {
        ArgumentNullException.ThrowIfNull(dependencyProperty);
        dependencyProperty.EnsureWritable();
        ClearLocalValue(dependencyProperty);
    }

    /// <summary>Clears a read-only property's local value using its authorization key.</summary>
    /// <param name="key">The property's authorization key.</param>
    public void ClearValue(DependencyPropertyKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        key.DependencyProperty.ValidateKey(key);
        ClearLocalValue(key.DependencyProperty);
    }

    /// <summary>Recomputes an effective value from its preserved precedence-layer value.</summary>
    /// <param name="dependencyProperty">The property identity.</param>
    public void CoerceValue(DependencyProperty dependencyProperty)
    {
        ArgumentNullException.ThrowIfNull(dependencyProperty);
        VerifyAccess();
        UpdateEffectiveValue(dependencyProperty, ResolveValue(dependencyProperty));
    }

    /// <summary>Performs the observe changes operation.</summary>
    /// <param name="property">The property identity.</param>
    /// <returns>The property changes.</returns>
    public IObservable<ReactivePropertyChange<object?>> ObserveChanges(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        InitializeStorage(property);
        return _properties.ObserveChanges(property.Storage);
    }

    /// <summary>Observes the current effective value and subsequent changes.</summary>
    /// <param name="property">The property identity.</param>
    /// <returns>The property values.</returns>
    public IObservable<object?> ObserveValue(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        InitializeStorage(property);
        return _properties.ObserveValue(property.Storage);
    }

    /// <summary>Assigns a value in the Template layer.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The layer value.</param>
    public void SetTemplateValue(DependencyProperty property, object? value) => SetLayerValue(_templateValues, property, value);

    /// <summary>Removes a value from the Template layer.</summary>
    /// <param name="property">The property identity.</param>
    public void ClearTemplateValue(DependencyProperty property) => ClearLayerValue(_templateValues, property);

    /// <summary>Determines whether the parent template supplies a value.</summary>
    /// <param name="property">The dependency property.</param>
    /// <returns>Whether a parent template attribute is present.</returns>
    public bool HasTemplateValue(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        return _templateValues.ContainsKey(property);
    }

    /// <summary>Assigns a value in the Style layer.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The layer value.</param>
    protected void SetStyleValue(DependencyProperty property, object? value) => SetLayerValue(_styleValues, property, value);

    /// <summary>Removes a value from the Style layer.</summary>
    /// <param name="property">The property identity.</param>
    protected void ClearStyleValue(DependencyProperty property) => ClearLayerValue(_styleValues, property);

    /// <summary>Assigns the ancestor value below every explicit value layer.</summary>
    /// <param name="property">The inherited property.</param>
    /// <param name="value">The ancestor value.</param>
    protected void SetInheritedValue(DependencyProperty property, object? value) => SetLayerValue(_inheritedValues, property, value);

    /// <summary>Removes an ancestor assignment after detachment.</summary>
    /// <param name="property">The inherited property.</param>
    protected void ClearInheritedValue(DependencyProperty property) => ClearLayerValue(_inheritedValues, property);

    /// <summary>Assigns a value in the StyleTrigger layer.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The layer value.</param>
    protected void SetStyleTriggerValue(DependencyProperty property, object? value) => SetLayerValue(_styleTriggerValues, property, value);

    /// <summary>Removes a value from the StyleTrigger layer.</summary>
    /// <param name="property">The property identity.</param>
    protected void ClearStyleTriggerValue(DependencyProperty property) => ClearLayerValue(_styleTriggerValues, property);

    /// <summary>Assigns a value in the TemplateTrigger layer.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The layer value.</param>
    protected void SetTemplateTriggerValue(DependencyProperty property, object? value) => SetLayerValue(_templateTriggerValues, property, value);

    /// <summary>Removes a value from the TemplateTrigger layer.</summary>
    /// <param name="property">The property identity.</param>
    protected void ClearTemplateTriggerValue(DependencyProperty property) => ClearLayerValue(_templateTriggerValues, property);

    /// <summary>Assigns a value in the ParentTemplateTrigger layer.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The layer value.</param>
    protected void SetParentTemplateTriggerValue(DependencyProperty property, object? value) => SetLayerValue(_parentTemplateTriggerValues, property, value);

    /// <summary>Removes a value from the ParentTemplateTrigger layer.</summary>
    /// <param name="property">The property identity.</param>
    protected void ClearParentTemplateTriggerValue(DependencyProperty property) => ClearLayerValue(_parentTemplateTriggerValues, property);

    /// <summary>Determines whether an explicit precedence layer supplies the property.</summary>
    /// <param name="property">The property identity.</param>
    /// <returns>Whether a layer above default styles and inheritance supplies the value.</returns>
    protected bool HasValueAboveInheritance(DependencyProperty property) =>
        _localValues.ContainsKey(property) || _parentTemplateTriggerValues.ContainsKey(property) ||
        _templateValues.ContainsKey(property) || _styleTriggerValues.ContainsKey(property) ||
        _templateTriggerValues.ContainsKey(property) || _styleValues.ContainsKey(property);

    /// <summary>Determines whether reactive storage already tracks the property.</summary>
    /// <param name="property">The dependency property.</param>
    /// <returns>Whether an effective value has been initialized.</returns>
    protected bool HasEffectiveValueStorage(DependencyProperty property) => _properties.HasLocalValue(property.Storage);

    /// <summary>Resolves a default style setter below explicit styles and above inherited values.</summary>
    /// <param name="dependencyProperty">The property identity.</param>
    /// <param name="value">The default style value, including an explicit null.</param>
    /// <returns>Whether a default style setter supplies the property.</returns>
    protected virtual bool TryGetDefaultStyleValue(DependencyProperty dependencyProperty, out object? value)
    {
        value = null;
        return false;
    }

    /// <summary>Resolves inherited values or the owner's metadata default.</summary>
    /// <param name="dependencyProperty">The property identity.</param>
    /// <returns>The fallback value below default styles.</returns>
    protected virtual object? ResolveFallbackValue(DependencyProperty dependencyProperty) => dependencyProperty.GetMetadata(GetType()).DefaultValue;

    /// <summary>Performs the on property changed operation.</summary>
    /// <param name = "args">The args value.</param>
    protected virtual void OnPropertyChanged(DependencyPropertyChangedEventArgs args)
    {
    }

    /// <summary>Begins a scope before committing and publishing an effective property change.</summary>
    /// <param name="args">The pending effective property change.</param>
    /// <returns>The state passed to the matching end hook.</returns>
    protected virtual object? BeginPropertyChange(DependencyPropertyChangedEventArgs args) => null;

    /// <summary>Ends the property change scope after publication, including failed callbacks.</summary>
    /// <param name="state">The state returned by the begin hook.</param>
    protected virtual void EndPropertyChange(object? state)
    {
    }

    /// <summary>Completes a committed property change even when publication fails.</summary>
    /// <param name="args">The committed effective property change.</param>
    /// <param name="state">The state returned by the begin hook.</param>
    protected virtual void EndPropertyChange(DependencyPropertyChangedEventArgs args, object? state) => EndPropertyChange(state);

    /// <summary>Checks a requested value before changing any layer.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The requested value.</param>
    private static void ValidateRequestedValue(DependencyProperty property, object? value)
    {
        if (property.ValidateValueCallback is not { } validate || validate(value))
        {
            return;
        }

        throw new ArgumentException("The value fails dependency-property validation.", nameof(value));
    }

    /// <summary>Validates and assigns an authorized local value.</summary>
    /// <param name="dependencyProperty">The property identity.</param>
    /// <param name="value">The requested value.</param>
    private void SetLocalValue(DependencyProperty dependencyProperty, object? value)
    {
        if (value is not null && !dependencyProperty.PropertyType.IsInstanceOfType(value))
        {
            throw new ArgumentException(InvalidValueMessage, nameof(value));
        }

        VerifyAccess();
        ValidateRequestedValue(dependencyProperty, value);
        InitializeStorage(dependencyProperty);
        var previous = GetValue(dependencyProperty);
        _localValues[dependencyProperty] = value;
        UpdateEffectiveValue(dependencyProperty, value, previous);
    }

    /// <summary>Clears an authorized local assignment.</summary>
    /// <param name="dependencyProperty">The property identity.</param>
    private void ClearLocalValue(DependencyProperty dependencyProperty)
    {
        VerifyAccess();
        if (!_localValues.Remove(dependencyProperty))
        {
            return;
        }

        UpdateEffectiveValue(dependencyProperty, ResolveValue(dependencyProperty));
    }

    /// <summary>Initializes reactive storage with the current effective value.</summary>
    /// <param name="property">The property identity.</param>
    private void InitializeStorage(DependencyProperty property)
    {
        VerifyAccess();
        if (_properties.HasLocalValue(property.Storage))
        {
            return;
        }

        var value = ResolveValue(property);
        var coerced = CoerceEffectiveValue(property, value);
        _properties.SetValue(property.Storage, ReferenceEquals(coerced, DependencyProperty.UnsetValue) ? value : coerced);
    }

    /// <summary>Validates and assigns one precedence layer.</summary>
    /// <param name="layer">The value layer.</param>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The layer value.</param>
    private void SetLayerValue(Dictionary<DependencyProperty, object?> layer, DependencyProperty property, object? value)
    {
        ArgumentNullException.ThrowIfNull(property);
        property.EnsureWritable();
        VerifyAccess();
        if (value is not null && !property.PropertyType.IsInstanceOfType(value))
        {
            throw new ArgumentException(InvalidValueMessage, nameof(value));
        }

        ValidateRequestedValue(property, value);
        InitializeStorage(property);
        var previous = GetValue(property);
        layer[property] = value;
        UpdateEffectiveValue(property, ResolveValue(property), previous);
    }

    /// <summary>Removes an assignment from one layer.</summary>
    /// <param name="layer">The value layer.</param>
    /// <param name="property">The property identity.</param>
    private void ClearLayerValue(Dictionary<DependencyProperty, object?> layer, DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        property.EnsureWritable();
        VerifyAccess();
        if (!layer.Remove(property))
        {
            return;
        }

        UpdateEffectiveValue(property, ResolveValue(property));
    }

    /// <summary>Resolves the highest priority property assignment.</summary>
    /// <param name="property">The property identity.</param>
    /// <returns>The effective value.</returns>
    private object? ResolveValue(DependencyProperty property)
    {
        return _localValues.TryGetValue(property, out var value) ||
            _parentTemplateTriggerValues.TryGetValue(property, out value) ||
            _templateValues.TryGetValue(property, out value) ||
            _styleTriggerValues.TryGetValue(property, out value) ||
            _templateTriggerValues.TryGetValue(property, out value) ||
            _styleValues.TryGetValue(property, out value) ||
            TryGetDefaultStyleValue(property, out value) ||
            _inheritedValues.TryGetValue(property, out value)
            ? value
            : ResolveFallbackValue(property);
    }

    /// <summary>Commits and publishes an effective value.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The effective value.</param>
    private void UpdateEffectiveValue(DependencyProperty property, object? value)
    {
        var previous = _properties.HasLocalValue(property.Storage) ? _properties.GetValue(property.Storage) : GetValue(property);
        UpdateEffectiveValue(property, value, previous);
    }

    /// <summary>Commits an effective value using the value captured before its source changed.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The effective value.</param>
    /// <param name="previous">The prior effective value.</param>
    private void UpdateEffectiveValue(DependencyProperty property, object? value, object? previous)
    {
        value = CoerceEffectiveValue(property, value);
        if (ReferenceEquals(value, DependencyProperty.UnsetValue))
        {
            return;
        }

        if (Equals(previous, value))
        {
            _properties.SetValue(property.Storage, value);
            return;
        }

        var change = new DependencyPropertyChangedEventArgs(property, previous, value);
        var state = BeginPropertyChange(change);
        try
        {
            _properties.SetValue(property.Storage, value);
            property.GetMetadata(GetType()).PropertyChangedCallback?.Invoke(this, change);
            OnPropertyChanged(change);
        }
        finally
        {
            EndPropertyChange(change, state);
        }
    }

    /// <summary>Applies the owner's effective-value constraint.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The requested value.</param>
    /// <returns>The constrained value.</returns>
    private object? CoerceEffectiveValue(DependencyProperty property, object? value)
    {
        var coerce = property.GetMetadata(GetType()).CoerceValueCallback;
        return coerce is null ? value : coerce(this, value);
    }
}
