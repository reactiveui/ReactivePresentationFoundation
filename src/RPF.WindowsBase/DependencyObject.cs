// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Stores dependency-property values on its creating thread through RPF.Core.</summary>
public class DependencyObject
{
    /// <summary>Stores the properties.</summary>
    private readonly ReactivePropertyStore _properties = new();

    /// <summary>Gets the dispatcher.</summary>
    public Threading.Dispatcher Dispatcher { get; } = Threading.Dispatcher.CurrentDispatcher;

    /// <summary>Performs the check access operation.</summary>
    /// <returns>The operation result.</returns>
    public bool CheckAccess() => _properties.CheckAccess();

    /// <summary>Performs the verify access operation.</summary>
    public void VerifyAccess() => _properties.VerifyAccess();

    /// <summary>Performs the get value operation.</summary>
    /// <param name = "property">The property value.</param>
    /// <returns>The operation result.</returns>
    public object? GetValue(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        return _properties.GetValue(property.Storage);
    }

    /// <summary>Performs the has local value operation.</summary>
    /// <param name = "property">The property value.</param>
    /// <returns>The operation result.</returns>
    public bool HasLocalValue(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        return _properties.HasLocalValue(property.Storage);
    }

    /// <summary>Performs the set value operation.</summary>
    /// <param name = "property">The property value.</param>
    /// <param name = "value">The value.</param>
    public void SetValue(DependencyProperty property, object? value)
    {
        ArgumentNullException.ThrowIfNull(property);
        if (value is not null && !property.PropertyType.IsInstanceOfType(value))
        {
            throw new ArgumentException("The value does not match the property type.", nameof(value));
        }

        var previous = GetValue(property);
        _properties.SetValue(property.Storage, value);
        if (Equals(previous, value))
        {
            return;
        }

        var change = new DependencyPropertyChangedEventArgs(property, previous, value);
        property.DefaultMetadata.PropertyChangedCallback?.Invoke(this, change);
        OnPropertyChanged(change);
    }

    /// <summary>Performs the clear value operation.</summary>
    /// <param name = "dependencyProperty">The dependencyProperty value.</param>
    public virtual void ClearValue(DependencyProperty dependencyProperty)
    {
        ArgumentNullException.ThrowIfNull(dependencyProperty);
        var previous = GetValue(dependencyProperty);
        _properties.ClearValue(dependencyProperty.Storage);
        var current = GetValue(dependencyProperty);
        if (Equals(previous, current))
        {
            return;
        }

        var change = new DependencyPropertyChangedEventArgs(dependencyProperty, previous, current);
        dependencyProperty.DefaultMetadata.PropertyChangedCallback?.Invoke(this, change);
        OnPropertyChanged(change);
    }

    /// <summary>Performs the observe changes operation.</summary>
    /// <param name = "property">The property value.</param>
    /// <returns>The operation result.</returns>
    public IObservable<ReactivePropertyChange<object?>> ObserveChanges(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        return _properties.ObserveChanges(property.Storage);
    }

    /// <summary>Observes the current effective value and subsequent changes on the owner thread.</summary>
    /// <param name = "property">The property value.</param>
    /// <returns>The operation result.</returns>
    public IObservable<object?> ObserveValue(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        return _properties.ObserveValue(property.Storage);
    }

    /// <summary>Performs the on property changed operation.</summary>
    /// <param name = "args">The args value.</param>
    protected virtual void OnPropertyChanged(DependencyPropertyChangedEventArgs args)
    {
    }
}
