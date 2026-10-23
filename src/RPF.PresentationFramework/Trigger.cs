// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;

namespace System.Windows;

#nullable disable annotations

/// <summary>Applies setters when a dependency property matches a value.</summary>
[ContentProperty(nameof(Setters))]
[XamlSetTypeConverter(nameof(ReceiveTypeConverter))]
public class Trigger : TriggerBase, IAddChild, ISupportInitialize
{
    /// <summary>Retains the raw property name until target metadata is available.</summary>
    private object _unresolvedProperty;

    /// <summary>Retains the raw value until its dependency property is resolved.</summary>
    private object _unresolvedValue;

    /// <summary>Retains XAML services for the deferred assignments.</summary>
    private ITypeDescriptorContext _serviceProvider;

    /// <summary>Retains the culture for deferred value conversion.</summary>
    private CultureInfo _cultureInfoForTypeConverter;

    /// <summary>Gets or sets the observed dependency property.</summary>
    [Ambient]
    [Localizability(
        LocalizationCategory.None,
        Modifiability = Modifiability.Unmodifiable,
        Readability = Readability.Unreadable)]
    public DependencyProperty Property
    {
        get;
        set
        {
            CheckMutable();
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    }

    /// <summary>Gets or sets the matching value.</summary>
    [DependsOn(nameof(Property))]
    [DependsOn(nameof(SourceName))]
    [Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
    [TypeConverter(typeof(SetterTriggerConditionValueConverter))]
    public object Value
    {
        get;
        set
        {
            CheckMutable();
            field = NormalizeConditionValue(value);
            ResourceDictionary.AdvanceVersion();
        }
    } = DependencyProperty.UnsetValue;

    /// <summary>Gets or sets the name of the element whose property is observed.</summary>
    [DefaultValue(null)]
    [Ambient]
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

    /// <summary>Gets the setters applied when this trigger matches.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public new SetterBaseCollection Setters => base.Setters;

    /// <summary>Defers property and value conversion until dependent members are assigned.</summary>
    /// <param name="targetObject">The object receiving the assignment.</param>
    /// <param name="eventArgs">The converter assignment data.</param>
    public static void ReceiveTypeConverter(object targetObject, XamlSetTypeConverterEventArgs eventArgs)
    {
        if (targetObject is not Trigger trigger)
        {
            throw new ArgumentNullException(nameof(targetObject));
        }

        ArgumentNullException.ThrowIfNull(eventArgs);
        if (eventArgs.Member.Name == nameof(Property))
        {
            trigger._unresolvedProperty = eventArgs.Value;
            trigger._serviceProvider = eventArgs.ServiceProvider;
            trigger._cultureInfoForTypeConverter = eventArgs.CultureInfo;
            eventArgs.Handled = true;
        }
        else if (eventArgs.Member.Name == nameof(Value))
        {
            trigger._unresolvedValue = eventArgs.Value;
            trigger._serviceProvider = eventArgs.ServiceProvider;
            trigger._cultureInfoForTypeConverter = eventArgs.CultureInfo;
            eventArgs.Handled = true;
        }
    }

    /// <summary>Adds a setter to the trigger's content collection.</summary>
    /// <param name="value">The setter to add.</param>
    void IAddChild.AddChild(object value)
    {
        Setters.Add(CheckChildIsSetter(value));
    }

    /// <summary>Accepts whitespace between setter elements.</summary>
    /// <param name="text">The text supplied by the XAML reader.</param>
    void IAddChild.AddText(string text)
    {
        if (text is null)
        {
            return;
        }

        foreach (var character in text)
        {
            if (!char.IsWhiteSpace(character))
            {
                throw new ArgumentException(
                    $"'{text}' text cannot be added because text is not valid in this element.");
            }
        }
    }

    /// <summary>Marks the beginning of XAML initialization.</summary>
    void ISupportInitialize.BeginInit()
    {
    }

    /// <summary>Resolves deferred XAML assignments after dependent members are assigned.</summary>
    void ISupportInitialize.EndInit() => EndInitialization();

    /// <inheritdoc/>
    internal override void SealBeforeSetters()
    {
        if (Property?.IsValidValue(Value) == false)
        {
            throw new InvalidOperationException("A trigger value is invalid for the dependency property.");
        }

        StyleSealContext.SealValue(Value);
    }

    /// <summary>Normalizes null extensions and rejects unsupported condition expressions.</summary>
    /// <param name="value">The proposed condition value.</param>
    /// <returns>The normalized condition value.</returns>
    private static object NormalizeConditionValue(object value)
    {
        if (value is NullExtension)
        {
            value = null;
        }

        if (value is MarkupExtension)
        {
            throw new ArgumentException($"'{value.GetType().Name}' is not a valid trigger condition.");
        }

        if (value is Expression)
        {
            throw new ArgumentException("Expression type is not a valid trigger condition.");
        }

        return value;
    }

    /// <summary>Checks the setter content accepted by the canonical child interface.</summary>
    /// <param name="o">The child supplied by the reader.</param>
    /// <returns>The accepted setter.</returns>
    private static Setter CheckChildIsSetter(object o)
    {
        ArgumentNullException.ThrowIfNull(o);
        if (o is not Setter setter)
        {
            throw new ArgumentException(
                $"Parameter is unexpected type '{o.GetType()}'. Expected type is '{typeof(Setter)}'.",
                nameof(o));
        }

        return setter;
    }

    /// <summary>Resolves deferred property and value assignments in dependency order.</summary>
    private void EndInitialization()
    {
        if (_unresolvedProperty is not null)
        {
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

        if (_unresolvedValue is not null)
        {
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

        _serviceProvider = null;
        _cultureInfoForTypeConverter = null;
    }
}

#nullable restore annotations
