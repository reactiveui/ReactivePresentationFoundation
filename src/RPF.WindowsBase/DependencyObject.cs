// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Stores dependency-property values on its creating thread through RPF.Core.</summary>
public class DependencyObject
{
    /// <summary>Stores the properties.</summary>
    private readonly ReactivePropertyStore _properties = new();

    /// <summary>Stores explicit assignments independently of effective values.</summary>
    private readonly Dictionary<DependencyProperty, object?> _localValues = [];

    /// <summary>Stores style values below explicit assignments.</summary>
    private readonly Dictionary<DependencyProperty, object?> _styleValues = [];

    /// <summary>Gets the dispatcher.</summary>
    public Threading.Dispatcher Dispatcher { get; } = Threading.Dispatcher.CurrentDispatcher;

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
        return _properties.GetValue(dependencyProperty.Storage);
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
        if (value is not null && !dependencyProperty.PropertyType.IsInstanceOfType(value))
        {
            throw new ArgumentException("The value does not match the property type.", nameof(value));
        }

        VerifyAccess();
        _localValues[dependencyProperty] = value;
        UpdateEffectiveValue(dependencyProperty, value);
    }

    /// <summary>Performs the clear value operation.</summary>
    /// <param name = "dependencyProperty">The dependencyProperty value.</param>
    public virtual void ClearValue(DependencyProperty dependencyProperty)
    {
        ArgumentNullException.ThrowIfNull(dependencyProperty);
        VerifyAccess();
        if (!_localValues.Remove(dependencyProperty))
        {
            return;
        }

        UpdateEffectiveValue(dependencyProperty, _styleValues.TryGetValue(dependencyProperty, out var value) ? value : dependencyProperty.DefaultMetadata.DefaultValue);
    }

    /// <summary>Performs the observe changes operation.</summary>
    /// <param name="property">The property identity.</param>
    /// <returns>The property changes.</returns>
    public IObservable<ReactivePropertyChange<object?>> ObserveChanges(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        return _properties.ObserveChanges(property.Storage);
    }

    /// <summary>Observes the current effective value and subsequent changes.</summary>
    /// <param name="property">The property identity.</param>
    /// <returns>The property values.</returns>
    public IObservable<object?> ObserveValue(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        return _properties.ObserveValue(property.Storage);
    }

    /// <summary>Assigns a style value without replacing an explicit assignment.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The style value.</param>
    protected void SetStyleValue(DependencyProperty property, object? value)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        if (value is not null && !property.PropertyType.IsInstanceOfType(value))
        {
            throw new ArgumentException("The value does not match the property type.", nameof(value));
        }

        _styleValues[property] = value;
        if (_localValues.ContainsKey(property))
        {
            return;
        }

        UpdateEffectiveValue(property, value);
    }

    /// <summary>Removes a style value while preserving explicit assignments.</summary>
    /// <param name="property">The property identity.</param>
    protected void ClearStyleValue(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        if (!_styleValues.Remove(property) || _localValues.ContainsKey(property))
        {
            return;
        }

        UpdateEffectiveValue(property, property.DefaultMetadata.DefaultValue);
    }

    /// <summary>Performs the on property changed operation.</summary>
    /// <param name = "args">The args value.</param>
    protected virtual void OnPropertyChanged(DependencyPropertyChangedEventArgs args)
    {
    }

    /// <summary>Commits and publishes an effective value.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The effective value.</param>
    private void UpdateEffectiveValue(DependencyProperty property, object? value)
    {
        var previous = _properties.GetValue(property.Storage);
        _properties.SetValue(property.Storage, value);
        if (Equals(previous, value))
        {
            return;
        }

        var change = new DependencyPropertyChangedEventArgs(property, previous, value);
        property.DefaultMetadata.PropertyChangedCallback?.Invoke(this, change);
        OnPropertyChanged(change);
    }
}
