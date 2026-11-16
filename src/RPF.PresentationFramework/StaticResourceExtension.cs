// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
// Adapted from dotnet/wpf StaticResourceExtension.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.Globalization;
using System.Text;
using System.Windows.Markup;
using System.Xaml;

namespace System.Windows;

#nullable disable annotations
/// <summary>Resolves a resource while XAML is being loaded.</summary>
[MarkupExtensionReturnType(typeof(object))]
[Localizability(LocalizationCategory.NeverLocalize)]

// Theme and system resources and deferred references are not implemented yet.
public class StaticResourceExtension : MarkupExtension
{
    /// <summary>The canonical diagnostic for a missing writer service.</summary>
    private static readonly CompositeFormat MissingContextMessage = CompositeFormat.Parse(
        "Markup extension '{0}' requires '{1}' be implemented in the IServiceProvider for ProvideValue.");

    /// <summary>The canonical diagnostic for an unresolved resource key.</summary>
    private static readonly CompositeFormat MissingResourceMessage = CompositeFormat.Parse(
        "Cannot find resource named '{0}'. Resource names are case sensitive.");

    /// <summary>The key to resolve.</summary>
    private object _resourceKey;

    /// <summary>Initializes a new instance of the <see cref="StaticResourceExtension"/> class.</summary>
    public StaticResourceExtension()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="StaticResourceExtension"/> class.</summary>
    /// <param name="resourceKey">The resource key to resolve.</param>
    public StaticResourceExtension(object resourceKey)
    {
        ArgumentNullException.ThrowIfNull(resourceKey);
        _resourceKey = resourceKey;
    }

    /// <summary>Gets or sets the key in a resource dictionary.</summary>
    [ConstructorArgument("resourceKey")]
    public object ResourceKey
    {
        get => _resourceKey;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _resourceKey = value;
        }
    }

    /// <summary>Returns the resource found in the current ambient resource scopes.</summary>
    /// <param name="serviceProvider">The XAML services for the active writer.</param>
    /// <returns>The resolved resource value.</returns>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        // Preserve the canonical service lookup order and diagnostics. A null provider
        // follows the writer's historical dereference behavior.
        var schemaProvider = GetRequiredService<IXamlSchemaContextProvider>(serviceProvider);
        var ambientProvider = GetRequiredService<IAmbientProvider>(serviceProvider);
        return ResolveResource(schemaProvider.SchemaContext, ambientProvider);
    }

    /// <summary>Gets a required XAML writer service, preserving its diagnostic when absent.</summary>
    /// <typeparam name="TService">The requested service type.</typeparam>
    /// <param name="serviceProvider">The active writer's service provider.</param>
    /// <returns>The requested service.</returns>
    private TService GetRequiredService<TService>(IServiceProvider serviceProvider)
        where TService : class
    {
        return serviceProvider.GetService(typeof(TService)) as TService
            ?? throw new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                MissingContextMessage,
                GetType().Name,
                typeof(TService).Name));
    }

    /// <summary>Resolves the key against ambient scopes and the current application.</summary>
    /// <param name="schema">The active XAML schema context.</param>
    /// <param name="ambientProvider">The active ambient-value provider.</param>
    /// <returns>The resource value.</returns>
    private object ResolveResource(XamlSchemaContext schema, IAmbientProvider ambientProvider)
    {
        var frameworkElementType = schema.GetXamlType(typeof(FrameworkElement));
        var frameworkContentElementType = schema.GetXamlType(typeof(FrameworkContentElement));
        var styleType = schema.GetXamlType(typeof(Style));
        var applicationType = schema.GetXamlType(typeof(Application));
        var resourceDictionaryType = schema.GetXamlType(typeof(ResourceDictionary));

        var templateType = schema.GetXamlType(typeof(FrameworkTemplate));
        XamlMember[] properties =
        [
            frameworkContentElementType.GetMember(nameof(FrameworkContentElement.Resources)),
            frameworkElementType.GetMember(nameof(FrameworkElement.Resources)),
            styleType.GetMember(nameof(Style.Resources)),
            templateType.GetMember(nameof(FrameworkTemplate.Resources)),
            styleType.GetMember(nameof(Style.BasedOn)),
            applicationType.GetMember(nameof(Application.Resources)),
        ];

        return TryFindAmbientResource(ambientProvider, resourceDictionaryType, properties, out var value)
            ? value
            : FindApplicationResource();
    }

    /// <summary>Searches the ambient scopes in the writer's established order.</summary>
    /// <param name="ambientProvider">The active ambient-value provider.</param>
    /// <param name="resourceDictionaryType">The resource dictionary XAML type.</param>
    /// <param name="properties">The ambient properties that can supply resources.</param>
    /// <param name="value">Receives the matching resource value, including a null value.</param>
    /// <returns><see langword="true"/> when an ambient resource was found.</returns>
    private bool TryFindAmbientResource(
        IAmbientProvider ambientProvider,
        XamlType resourceDictionaryType,
        XamlMember[] properties,
        out object value)
    {
        foreach (var ambientValue in ambientProvider.GetAllAmbientValues(
            null,
            false,
            [resourceDictionaryType],
            properties))
        {
            if (TryGetAmbientValue(ambientValue.Value, out value))
            {
                return true;
            }
        }

        value = null;
        return false;
    }

    /// <summary>Checks one ambient value for the requested resource key.</summary>
    /// <param name="ambientValue">The value yielded by the ambient provider.</param>
    /// <param name="value">Receives the matching resource value, including a null value.</param>
    /// <returns><see langword="true"/> when the value contains the requested key.</returns>
    private bool TryGetAmbientValue(object ambientValue, out object value)
    {
        if (ambientValue is ResourceDictionary dictionary
            && dictionary.TryGetValue(ResourceKey, out value, out _))
        {
            return true;
        }

        if (ambientValue is Style style && style.TryFindResource(ResourceKey, out value, out _))
        {
            return true;
        }

        if (ambientValue is FrameworkTemplate template && template.TryFindResource(ResourceKey, out value, out _))
        {
            return true;
        }

        value = null;
        return false;
    }

    /// <summary>Checks the current application and then the theme dictionaries after the ambient scope search.</summary>
    /// <returns>The application resource value or throws when the key is missing.</returns>
    private object FindApplicationResource()
    {
        // The framework's ambient enumeration normally includes Application.Resources.
        // Keep the explicit current-application fallback for writers that omit it.
        if (Application.CurrentOrNull is { } application
            && application.Resources.TryGetValue(ResourceKey, out var applicationValue, out _)
            && applicationValue is not null)
        {
            return applicationValue;
        }

        // As in WPF the theme and generic dictionaries are searched last, for every key.
        if (ThemeResources.TryFind(ResourceKey, out var themeValue))
        {
            return themeValue;
        }

        ThrowMissingResource();
        return null;
    }

    /// <summary>Throws the framework-compatible diagnostic for an unresolved key.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Compatibility",
        "CA2201",
        Justification = "WPF throws System.Exception for ParserNoResource; preserve that observable contract.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Compatibility",
        "SST2409",
        Justification = "WPF throws System.Exception for ParserNoResource; preserve that observable contract.")]
    private void ThrowMissingResource()
    {
        throw new Exception(string.Format(
            CultureInfo.CurrentCulture,
            MissingResourceMessage,
            ResourceKey.ToString()));
    }
}
#nullable restore annotations
