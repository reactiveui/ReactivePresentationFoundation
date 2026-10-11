// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf Condition.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.ComponentModel;
using System.Globalization;
using System.Text;
using System.Windows.Data;
using System.Windows.Markup;

namespace System.Windows;

#nullable disable annotations

/// <summary>Defines one dependency property or binding comparison.</summary>
[XamlSetMarkupExtension(nameof(ReceiveMarkupExtension))]
[XamlSetTypeConverter(nameof(ReceiveTypeConverter))]
public sealed class Condition : ISupportInitialize
{
    /// <summary>The canonical sealed-condition diagnostic.</summary>
    private const string SealedMessage = "After a 'Condition' is in use (sealed), it cannot be modified.";

    /// <summary>The mutually exclusive source diagnostic.</summary>
    private const string ConflictingSourcesMessage = "Condition cannot use both Property and Binding.";

    /// <summary>The unsupported expression diagnostic.</summary>
    private const string ExpressionMessage = "Expression type is not a valid trigger condition.";

    /// <summary>The missing property diagnostic.</summary>
    private const string MissingPropertyMessage = "Must have non-null value for 'Property'.";

    /// <summary>The missing binding diagnostic.</summary>
    private const string MissingBindingMessage = "Must have non-null value for 'Binding'.";

    /// <summary>The cached invalid dependency property value diagnostic format.</summary>
    private static readonly CompositeFormat InvalidValueFormat = CompositeFormat.Parse("'{0}' is not a valid value for property '{1}'.");

    /// <summary>The cached unsupported markup extension diagnostic format.</summary>
    private static readonly CompositeFormat MarkupValueFormat = CompositeFormat.Parse("'{0}' is not a valid trigger condition.");

    /// <summary>Rejects edits after graph sealing starts.</summary>
    private bool _sealed;

    /// <summary>Stores the observed dependency property.</summary>
    private DependencyProperty _property;

    /// <summary>Stores the observed binding declaration.</summary>
    private BindingBase _binding;

    /// <summary>Retains the raw property until dependent metadata is available.</summary>
    private object _unresolvedProperty;

    /// <summary>Retains the raw value until its property is resolved.</summary>
    private object _unresolvedValue;

    /// <summary>Retains XAML services for deferred assignments.</summary>
    private ITypeDescriptorContext _serviceProvider;

    /// <summary>Retains the culture associated with deferred conversion.</summary>
    private CultureInfo _cultureInfoForTypeConverter;

    /// <summary>Initializes a new instance of the <see cref="Condition"/> class.</summary>
    public Condition()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Condition"/> class with a property comparison.</summary>
    /// <param name="conditionProperty">The property to compare.</param>
    /// <param name="conditionValue">The matching value.</param>
    public Condition(DependencyProperty conditionProperty, object conditionValue)
        : this(conditionProperty, conditionValue, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Condition"/> class with a named property comparison.</summary>
    /// <param name="conditionProperty">The property to compare.</param>
    /// <param name="conditionValue">The matching value.</param>
    /// <param name="sourceName">The named source, or null for the styled element.</param>
    public Condition(DependencyProperty conditionProperty, object conditionValue, string sourceName)
    {
        ArgumentNullException.ThrowIfNull(conditionProperty);
        if (!conditionProperty.IsValidValue(conditionValue))
        {
            throw new ArgumentException(FormatInvalidValue(conditionValue, conditionProperty));
        }

        _property = conditionProperty;
        Value = conditionValue;
        SourceName = sourceName;
    }

    /// <summary>Initializes a new instance of the <see cref="Condition"/> class with a binding comparison.</summary>
    /// <param name="binding">The binding declaration to compare.</param>
    /// <param name="conditionValue">The matching value.</param>
    public Condition(BindingBase binding, object conditionValue)
    {
        ArgumentNullException.ThrowIfNull(binding);
        Binding = binding;
        Value = conditionValue;
    }

    /// <summary>Gets or sets the observed dependency property.</summary>
    [Ambient]
    [DefaultValue(null)]
    public DependencyProperty Property
    {
        get => _property;
        set => SetProperty(value);
    }

    /// <summary>Gets or sets the observed binding declaration.</summary>
    [DefaultValue(null)]
    public BindingBase Binding
    {
        get => _binding;
        set => SetBinding(value);
    }

    /// <summary>Gets or sets the matching value.</summary>
    [TypeConverter(typeof(SetterTriggerConditionValueConverter))]
    public object Value
    {
        get;
        set
        {
            CheckMutable();
            field = ValidateValue(value);
            ResourceDictionary.AdvanceVersion();
        }
    } = DependencyProperty.UnsetValue;

    /// <summary>Gets or sets the name of the element whose property is observed.</summary>
    [DefaultValue(null)]
    public string SourceName
    {
        get;
        set
        {
            CheckMutable();
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    }

    /// <summary>Captures a binding declaration assigned through XAML.</summary>
    /// <param name="targetObject">The object receiving the assignment.</param>
    /// <param name="eventArgs">The markup extension assignment data.</param>
    public static void ReceiveMarkupExtension(object targetObject, XamlSetMarkupExtensionEventArgs eventArgs)
    {
        ArgumentNullException.ThrowIfNull(targetObject);
        ArgumentNullException.ThrowIfNull(eventArgs);
        if (targetObject is not Condition condition || eventArgs.Member.Name != nameof(Binding) ||
            eventArgs.MarkupExtension is not BindingBase binding)
        {
            return;
        }

        condition.Binding = binding;
        eventArgs.Handled = true;
    }

    /// <summary>Defers property and value conversion until dependent members are assigned.</summary>
    /// <param name="targetObject">The object receiving the assignment.</param>
    /// <param name="eventArgs">The converter assignment data.</param>
    public static void ReceiveTypeConverter(object targetObject, XamlSetTypeConverterEventArgs eventArgs)
    {
        if (targetObject is not Condition condition)
        {
            throw new ArgumentNullException(nameof(targetObject));
        }

        ArgumentNullException.ThrowIfNull(eventArgs);
        if (eventArgs.Member.Name == nameof(Property))
        {
            condition._unresolvedProperty = eventArgs.Value;
        }
        else if (eventArgs.Member.Name == nameof(Value))
        {
            condition._unresolvedValue = eventArgs.Value;
        }
        else
        {
            return;
        }

        condition._serviceProvider = eventArgs.ServiceProvider;
        condition._cultureInfoForTypeConverter = eventArgs.CultureInfo;
        eventArgs.Handled = true;
    }

    /// <summary>Marks the beginning of XAML initialization.</summary>
    void ISupportInitialize.BeginInit()
    {
    }

    /// <summary>Resolves deferred XAML assignments after dependent members are assigned.</summary>
    void ISupportInitialize.EndInit() => EndInitialization();

    /// <summary>Seals before validating the condition, preserving ordered partial failure.</summary>
    /// <param name="useBindings">Whether this condition belongs to a data trigger.</param>
    internal void Seal(bool useBindings)
    {
        if (_sealed)
        {
            return;
        }

        _sealed = true;
        if (Property is not null && Binding is not null)
        {
            throw new InvalidOperationException(ConflictingSourcesMessage);
        }

        if (useBindings)
        {
            if (Binding is null)
            {
                throw new InvalidOperationException(MissingBindingMessage);
            }
        }
        else
        {
            ValidateProperty();
        }

        StyleSealContext.SealValue(Value);
    }

    /// <summary>Formats the canonical invalid-value diagnostic.</summary>
    /// <param name="value">The invalid value.</param>
    /// <param name="property">The destination property.</param>
    /// <returns>The formatted diagnostic.</returns>
    private static string FormatInvalidValue(object value, DependencyProperty property) =>
        string.Format(
            CultureInfo.CurrentCulture,
            InvalidValueFormat,
            value,
            property.Name);

    /// <summary>Rejects unsupported condition expressions and markup extensions.</summary>
    /// <param name="value">The proposed matching value.</param>
    /// <returns>The accepted value.</returns>
    private static object ValidateValue(object value)
    {
        if (value is MarkupExtension)
        {
            throw new ArgumentException(string.Format(
                CultureInfo.CurrentCulture,
                MarkupValueFormat,
                value.GetType().Name));
        }

        if (value is Expression)
        {
            throw new ArgumentException(ExpressionMessage);
        }

        return value;
    }

    /// <summary>Assigns a property after validating mutability and source exclusivity.</summary>
    /// <param name="value">The proposed property.</param>
    private void SetProperty(DependencyProperty value)
    {
        CheckMutable();
        if (_binding is not null)
        {
            throw new InvalidOperationException(ConflictingSourcesMessage);
        }

        _property = value;
        ResourceDictionary.AdvanceVersion();
    }

    /// <summary>Assigns a binding after validating mutability and source exclusivity.</summary>
    /// <param name="value">The proposed binding.</param>
    private void SetBinding(BindingBase value)
    {
        CheckMutable();
        if (_property is not null)
        {
            throw new InvalidOperationException(ConflictingSourcesMessage);
        }

        _binding = value;
        ResourceDictionary.AdvanceVersion();
    }

    /// <summary>Validates the source and value used by a property trigger.</summary>
    private void ValidateProperty()
    {
        if (Property is null)
        {
            throw new InvalidOperationException(MissingPropertyMessage);
        }

        if (Property.IsValidValue(Value))
        {
            return;
        }

        throw new InvalidOperationException(FormatInvalidValue(Value, Property));
    }

    /// <summary>Rejects structural changes during or after sealing.</summary>
    private void CheckMutable()
    {
        if (!_sealed)
        {
            return;
        }

        throw new InvalidOperationException(SealedMessage);
    }

    /// <summary>Resolves deferred property and value assignments in dependency order.</summary>
    private void EndInitialization()
    {
        ResolveDeferredProperty();
        ResolveDeferredValue();
        _serviceProvider = null;
        _cultureInfoForTypeConverter = null;
    }

    /// <summary>Resolves the deferred property and clears it even when conversion fails.</summary>
    private void ResolveDeferredProperty()
    {
        if (_unresolvedProperty is null)
        {
            return;
        }

        try
        {
            Property = DependencyPropertyConverter.ResolveProperty(
                _serviceProvider,
                SourceName,
                _unresolvedProperty);
        }
        finally
        {
            _unresolvedProperty = null;
        }
    }

    /// <summary>Resolves the deferred value and clears it even when conversion fails.</summary>
    private void ResolveDeferredValue()
    {
        if (_unresolvedValue is null)
        {
            return;
        }

        try
        {
            Value = SetterTriggerConditionValueConverter.ResolveValue(
                _serviceProvider,
                Property,
                _cultureInfoForTypeConverter,
                _unresolvedValue);
        }
        finally
        {
            _unresolvedValue = null;
        }
    }
}

#nullable restore annotations
