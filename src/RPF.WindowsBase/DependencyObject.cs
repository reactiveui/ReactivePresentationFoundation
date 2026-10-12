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
        return _properties.HasLocalValue(dependencyProperty.Storage) ? _properties.GetValue(dependencyProperty.Storage) : dependencyProperty.GetMetadata(GetType()).DefaultValue;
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
        _localValues[dependencyProperty] = value;
        UpdateEffectiveValue(dependencyProperty, value);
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

    /// <summary>Performs the on property changed operation.</summary>
    /// <param name = "args">The args value.</param>
    protected virtual void OnPropertyChanged(DependencyPropertyChangedEventArgs args)
    {
    }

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
        _localValues[dependencyProperty] = value;
        UpdateEffectiveValue(dependencyProperty, value);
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

    /// <summary>Initializes reactive storage with the owner's metadata default.</summary>
    /// <param name="property">The property identity.</param>
    private void InitializeStorage(DependencyProperty property)
    {
        VerifyAccess();
        if (_properties.HasLocalValue(property.Storage))
        {
            return;
        }

        _properties.SetValue(property.Storage, CoerceEffectiveValue(property, property.GetMetadata(GetType()).DefaultValue));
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
        layer[property] = value;
        UpdateEffectiveValue(property, ResolveValue(property));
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
            _inheritedValues.TryGetValue(property, out value)
            ? value
            : property.GetMetadata(GetType()).DefaultValue;
    }

    /// <summary>Commits and publishes an effective value.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The effective value.</param>
    private void UpdateEffectiveValue(DependencyProperty property, object? value)
    {
        var previous = GetValue(property);
        value = CoerceEffectiveValue(property, value);
        if (ReferenceEquals(value, DependencyProperty.UnsetValue))
        {
            return;
        }

        _properties.SetValue(property.Storage, value);
        if (Equals(previous, value))
        {
            return;
        }

        var change = new DependencyPropertyChangedEventArgs(property, previous, value);
        property.GetMetadata(GetType()).PropertyChangedCallback?.Invoke(this, change);
        OnPropertyChanged(change);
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
