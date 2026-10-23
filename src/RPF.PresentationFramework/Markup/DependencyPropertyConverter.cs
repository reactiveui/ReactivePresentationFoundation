// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Controls;
using System.Xaml;

namespace System.Windows.Markup;

#nullable disable annotations

/// <summary>Converts XAML property names to registered dependency property identities.</summary>
/// <remarks>Style target types are resolved from ambient XAML context. Template owners and named targets are resolved from deferred template metadata. BAML resolution is not implemented.</remarks>
public sealed class DependencyPropertyConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) =>
        sourceType == typeof(string) || sourceType == typeof(byte[]);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) => false;

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Preserves the canonical WPF parameter name source.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Preserves the canonical WPF parameter name source.")]
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object source)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(source);
        return ResolveProperty(context, null, source) ?? throw GetConvertFromException(source);
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType) =>
        throw GetConvertToException(value, destinationType);

    /// <summary>Resolves a dependency property from a qualified name or the ambient style target type.</summary>
    /// <param name="serviceProvider">The XAML services used for type and ambient lookup.</param>
    /// <param name="targetName">An optional template target name.</param>
    /// <param name="source">The dependency property or property name.</param>
    /// <returns>The registered dependency property, or null when the name is not registered.</returns>
    internal static DependencyProperty ResolveProperty(IServiceProvider serviceProvider, string targetName, object source)
    {
        if (source is DependencyProperty dependencyProperty)
        {
            return dependencyProperty;
        }

        if (source is not string value)
        {
            throw CannotResolveProperty();
        }

        value = value.Trim();
        var separator = value.LastIndexOf('.');
        var owner = ResolveOwner(serviceProvider, value, separator);
        if (owner is null && targetName is not null)
        {
            owner = ResolveNamedOwner(serviceProvider, targetName);
        }

        owner ??= ResolveAmbientOwner(serviceProvider);
        var propertyName = value[(separator < 0 ? value.LastIndexOf(':') + 1 : separator + 1)..];
        return owner is null ? throw CannotResolveProperty() : DependencyProperty.FromName(propertyName, owner);
    }

    /// <summary>Resolves the explicit owner of a qualified property name.</summary>
    /// <param name="serviceProvider">The XAML services.</param>
    /// <param name="value">The trimmed property name.</param>
    /// <param name="separator">The last owner separator, or minus one.</param>
    /// <returns>The explicit owner type, when present.</returns>
    private static Type ResolveOwner(IServiceProvider serviceProvider, string value, int separator)
    {
        if (separator < 0)
        {
            return null;
        }

        var resolver = serviceProvider.GetService(typeof(IXamlTypeResolver)) as IXamlTypeResolver;
        return resolver!.Resolve(value[..separator]);
    }

    /// <summary>Finds a declared name in the nearest ambient template content.</summary>
    /// <param name="serviceProvider">The XAML services.</param>
    /// <param name="targetName">The declared template name.</param>
    /// <returns>The declared runtime type, when available.</returns>
    private static Type ResolveNamedOwner(IServiceProvider serviceProvider, string targetName)
    {
        var ambientProvider = serviceProvider.GetService(typeof(IAmbientProvider)) as IAmbientProvider;
        var schemaProvider = serviceProvider.GetService(typeof(IXamlSchemaContextProvider)) as IXamlSchemaContextProvider;
        var templateType = schemaProvider!.SchemaContext.GetXamlType(typeof(FrameworkTemplate));
        var ambient = ambientProvider!.GetFirstAmbientValue([templateType], templateType.GetMember(nameof(FrameworkTemplate.Template)));
        var content = ambient!.Value as TemplateContent;
        return content?.GetTypeForName(targetName).UnderlyingType;
    }

    /// <summary>Finds the nearest ambient style or template target type.</summary>
    /// <param name="serviceProvider">The XAML services.</param>
    /// <returns>The ambient target type, when available.</returns>
    private static Type ResolveAmbientOwner(IServiceProvider serviceProvider)
    {
        if (serviceProvider?.GetService(typeof(IXamlSchemaContextProvider)) is not IXamlSchemaContextProvider schemaProvider ||
            serviceProvider.GetService(typeof(IAmbientProvider)) is not IAmbientProvider ambientProvider)
        {
            throw CannotResolveProperty();
        }

        var schema = schemaProvider.SchemaContext;
        var styleType = schema.GetXamlType(typeof(Style));
        var templateType = schema.GetXamlType(typeof(FrameworkTemplate));
        var dataType = schema.GetXamlType(typeof(DataTemplate));
        var controlType = schema.GetXamlType(typeof(ControlTemplate));
        var ambient = ambientProvider.GetFirstAmbientValue(
            [styleType, templateType, dataType, controlType],
            styleType.GetMember(nameof(Style.TargetType)),
            templateType.GetMember(nameof(FrameworkTemplate.Template)),
            controlType.GetMember(nameof(ControlTemplate.TargetType)));
        return ambient?.Value switch
        {
            Type type => type,
            TemplateContent content => content.OwnerTemplate.TargetTypeInternal,
            null when ambient is null => null,
            _ => throw CannotResolveProperty(),
        };
    }

    /// <summary>Creates the canonical property conversion failure.</summary>
    /// <returns>The conversion exception.</returns>
    private static NotSupportedException CannotResolveProperty() =>
        new("Cannot convert the value in attribute 'Property' to object of type 'System.Windows.DependencyProperty'.");
}

#nullable restore annotations
