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

/// <summary>Assigns a dependency property through a style.</summary>
[Markup.XamlSetMarkupExtension(nameof(ReceiveMarkupExtension))]
[Markup.XamlSetTypeConverter(nameof(ReceiveTypeConverter))]
public class Setter : SetterBase, ISupportInitialize
{
    /// <summary>Retains the raw property name until type and target metadata are available.</summary>
    private object? _unresolvedProperty;

    /// <summary>Retains the raw value until the dependency property's converter is known.</summary>
    private object? _unresolvedValue;

    /// <summary>Retains the XAML services used to resolve both deferred assignments.</summary>
    private ITypeDescriptorContext? _serviceProvider;

    /// <summary>Retains the culture used to convert the deferred value.</summary>
    private CultureInfo? _cultureInfoForTypeConverter;

    /// <summary>Initializes a new instance of the <see cref = "Setter"/> class.</summary>
    public Setter()
    {
    }

    /// <summary>Initializes a new instance of the <see cref = "Setter"/> class.</summary>
    /// <param name = "property">The property value.</param>
    /// <param name = "value">The assigned property value.</param>
    public Setter(DependencyProperty property, object? value)
    {
        if (ReferenceEquals(value, DependencyProperty.UnsetValue))
        {
            throw new ArgumentException("Cannot unset a Setter value.");
        }

        Property = property;
        Value = value;
    }

    /// <summary>Initializes a new instance of the <see cref="Setter"/> class.</summary>
    /// <param name="property">The property to assign.</param>
    /// <param name="value">The assigned value.</param>
    /// <param name="targetName">The target element name.</param>
    public Setter(DependencyProperty property, object? value, string? targetName)
        : this(property, value) => TargetName = targetName;

    /// <summary>Gets or sets the dependency property.</summary>
    [Markup.Ambient]
    [DefaultValue(null)]
    [MaybeNull]
    [Localizability(LocalizationCategory.None, Modifiability = Modifiability.Unmodifiable, Readability = Readability.Unreadable)]
    public DependencyProperty Property
    {
        get;
        set
        {
            CheckValidProperty(value);
            CheckSealed();
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    } = null!;

    /// <summary>Gets or sets the assigned value.</summary>
    [Markup.DependsOn(nameof(Property))]
    [Markup.DependsOn(nameof(TargetName))]
    [Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
    [TypeConverter(typeof(SetterTriggerConditionValueConverter))]
    public object? Value
    {
        get;
        set
        {
            if (ReferenceEquals(value, DependencyProperty.UnsetValue))
            {
                throw new ArgumentException("Cannot unset a Setter value.");
            }

            CheckSealed();
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    } = DependencyProperty.UnsetValue;

    /// <summary>Gets or sets the name of the template element to update.</summary>
    [DefaultValue(null)]
    [Markup.Ambient]
    public string? TargetName
    {
        get;
        set
        {
            CheckSealed();
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    }

    /// <summary>Receives markup-extension assignments and leaves unsupported expressions to normal writer handling.</summary>
    /// <param name="targetObject">The object receiving the assignment.</param>
    /// <param name="eventArgs">The markup-extension assignment data.</param>
    public static void ReceiveMarkupExtension(object targetObject, XamlSetMarkupExtensionEventArgs eventArgs)
    {
        ArgumentNullException.ThrowIfNull(targetObject);
        ArgumentNullException.ThrowIfNull(eventArgs);
        if (targetObject is not Setter setter || eventArgs.Member.Name != nameof(Value))
        {
            return;
        }

        if (eventArgs.MarkupExtension is StaticResourceExtension staticResource)
        {
            // Resolve immediately because deferred resource references are unavailable in this foundation.
            setter.Value = staticResource.ProvideValue(eventArgs.ServiceProvider);
            eventArgs.Handled = true;
            return;
        }

        if (eventArgs.MarkupExtension is not (DynamicResourceExtension or Data.BindingBase))
        {
            return;
        }

        setter.Value = eventArgs.MarkupExtension;
        eventArgs.Handled = true;
    }

    /// <summary>Defers XAML property and value conversion until all dependent members are assigned.</summary>
    /// <param name="targetObject">The object receiving the assignment.</param>
    /// <param name="eventArgs">The converter assignment data.</param>
    public static void ReceiveTypeConverter(object targetObject, XamlSetTypeConverterEventArgs eventArgs)
    {
        if (targetObject is not Setter setter)
        {
            throw new ArgumentNullException(nameof(targetObject));
        }

        ArgumentNullException.ThrowIfNull(eventArgs);

        if (eventArgs.Member.Name == nameof(Property))
        {
            setter._unresolvedProperty = eventArgs.Value;
            setter._serviceProvider = eventArgs.ServiceProvider;
            setter._cultureInfoForTypeConverter = eventArgs.CultureInfo;
            eventArgs.Handled = true;
        }
        else if (eventArgs.Member.Name == nameof(Value))
        {
            setter._unresolvedValue = eventArgs.Value;
            setter._serviceProvider = eventArgs.ServiceProvider;
            setter._cultureInfoForTypeConverter = eventArgs.CultureInfo;
            eventArgs.Handled = true;
        }
    }

    /// <summary>Marks the beginning of XAML initialization.</summary>
    void ISupportInitialize.BeginInit()
    {
    }

    /// <summary>Resolves deferred property and value strings after XAML initialization.</summary>
    void ISupportInitialize.EndInit() => EndInitialization();

    /// <summary>Rejects a binding as the value of a setter of a template trigger, even for object-typed properties: it would need an expression per target.</summary>
    /// <param name="value">The captured setter value.</param>
    internal static void ValidateExpressionSupport(object? value)
    {
        if (value is not Data.BindingBase)
        {
            return;
        }

        throw new NotSupportedException("Binding values in the setters of template triggers require unsupported per-target expressions.");
    }

    /// <inheritdoc/>
    internal override void ValidateSeal()
    {
        var property = Property ?? throw new ArgumentException("Must have non-null value for 'Setter.Property'.");
        if (Value is Data.BindingBase binding)
        {
            // Each element the style applies to evaluates the binding for itself, so only its definition is checked here.
            ConditionBindingObserver.ValidateDefinition(binding);
            return;
        }

        if (Value is DynamicResourceExtension reference)
        {
            // Each element the style applies to finds the resource for itself.
            _ = reference.ResourceKey ?? throw new InvalidOperationException("A DynamicResource setter value requires a resource key.");
            return;
        }

        if (ReferenceEquals(Value, DependencyProperty.UnsetValue) || !property.IsValidValue(Value))
        {
            throw new ArgumentException("A setter value is invalid for the dependency property.");
        }

        if (Value is not Freezable { IsFrozen: false } freezable)
        {
            return;
        }

        if (!freezable.CanFreeze)
        {
            throw new NotSupportedException("A setter value that cannot be frozen requires unsupported per-instance value creation.");
        }

        freezable.Freeze();
    }

    /// <summary>Resolves deferred XAML assignments in dependency order.</summary>
    private void EndInitialization()
    {
        if (_unresolvedProperty is not null)
        {
            try
            {
                Property = Markup.DependencyPropertyConverter.ResolveProperty(_serviceProvider, TargetName, _unresolvedProperty);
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
                Value = Markup.SetterTriggerConditionValueConverter.ResolveValue(_serviceProvider, Property, _cultureInfoForTypeConverter, _unresolvedValue);
            }
            finally
            {
                _unresolvedValue = null;
            }
        }

        _serviceProvider = null;
        _cultureInfoForTypeConverter = null;
    }

    /// <summary>Rejects properties that WPF setters cannot assign.</summary>
    /// <param name="property">The proposed dependency property.</param>
    private void CheckValidProperty(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        if (property.ReadOnly)
        {
            throw new ArgumentException($"'{GetType().Name}' object cannot specify value for read-only property '{property.Name}'.");
        }

        if (!ReferenceEquals(property, FrameworkElement.NameProperty))
        {
            return;
        }

        throw new InvalidOperationException("'Name' property cannot be set in the current element's Style.");
    }
}
