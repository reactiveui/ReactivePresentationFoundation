// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
// Adapted from dotnet/wpf ThemeDictionaryExtension.cs.
using System.Reflection;
using System.Windows.Markup;

namespace System.Windows;

/// <summary>Lets application authors customize control styles based on the current system theme.</summary>
[MarkupExtensionReturnType(typeof(Uri))]
public class ThemeDictionaryExtension : MarkupExtension
{
    /// <summary>The assembly that supplies the PresentationFramework theme dictionaries.</summary>
    internal const string PresentationFrameworkName = "PresentationFramework";

    /// <summary>The theme used on every platform, which has no native theme query.</summary>
    internal const string ThemeName = "Aero2";

    /// <summary>The resource path, without extension, of the themed dictionary.</summary>
    internal const string ThemedResourceName = $"themes/{ThemeName}.NormalColor";

    /// <summary>Guards <see cref="Registrations"/>.</summary>
    private static readonly Lock RegistrationGate = new();

    /// <summary>The dictionaries that had this extension applied and the assembly each one names.</summary>
    private static readonly List<(WeakReference<ResourceDictionary> Dictionary, string AssemblyName)> Registrations = [];

    /// <summary>The ResourceDictionary.Source property that this extension may target.</summary>
    private static readonly PropertyInfo? SourceProperty = typeof(ResourceDictionary).GetProperty(nameof(ResourceDictionary.Source));

    /// <summary>The assembly that contains the themed dictionary.</summary>
    private string? _assemblyName;

    /// <summary>Initializes a new instance of the <see cref="ThemeDictionaryExtension"/> class.</summary>
    public ThemeDictionaryExtension()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ThemeDictionaryExtension"/> class.</summary>
    /// <param name="assemblyName">The name of the assembly that contains the themed dictionary.</param>
    public ThemeDictionaryExtension(string assemblyName)
    {
        ArgumentNullException.ThrowIfNull(assemblyName);
        _assemblyName = assemblyName;
    }

    /// <summary>Gets or sets the name of the assembly that contains the themed dictionary.</summary>
    [ConstructorArgument("assemblyName")]
    public string? AssemblyName
    {
        get => _assemblyName;
        set => _assemblyName = value;
    }

    /// <summary>Returns the URI of the themed dictionary and registers the target dictionary for theme changes.</summary>
    /// <param name="serviceProvider">The service provider.</param>
    /// <returns>The URI of the themed dictionary.</returns>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        if (string.IsNullOrEmpty(_assemblyName))
        {
            throw new InvalidOperationException("ThemeDictionaryExtension must have its AssemblyName property set.");
        }

        if (serviceProvider?.GetService(typeof(IProvideValueTarget)) is not IProvideValueTarget target)
        {
            throw new InvalidOperationException($"Markup extension '{GetType().Name}' requires 'IProvideValueTarget' be implemented in the IServiceProvider for ProvideValue.");
        }

        var property = target.TargetProperty as PropertyInfo;
        if (target.TargetObject is not ResourceDictionary dictionary || (target.TargetProperty is not null && property != SourceProperty))
        {
            throw new InvalidOperationException("ThemeDictionaryExtension can only be set on the Source property of a ResourceDictionary.");
        }

        Register(dictionary, _assemblyName);
        dictionary.IsSourcedFromThemeDictionary = true;
        return GenerateUri(_assemblyName, ThemedResourceName, ThemeName);
    }

    /// <summary>Builds the fallback URI for a dictionary that was registered with this extension.</summary>
    /// <param name="dictionary">The dictionary.</param>
    /// <param name="resourceName">The themed resource name, such as <c>themes/Aero2.NormalColor</c>.</param>
    /// <returns>The URI, or <see langword="null"/> when the dictionary was never registered.</returns>
    internal static Uri? GenerateFallbackUri(ResourceDictionary dictionary, string resourceName)
    {
        lock (RegistrationGate)
        {
            for (var i = Registrations.Count - 1; i >= 0; i--)
            {
                if (!Registrations[i].Dictionary.TryGetTarget(out var registered))
                {
                    Registrations.RemoveAt(i);
                }
                else if (ReferenceEquals(registered, dictionary))
                {
                    var parts = resourceName.Split('/');
                    if (parts.Length < 2)
                    {
                        throw new ArgumentException("The resource name must contain a theme segment.", nameof(resourceName));
                    }

                    return GenerateUri(Registrations[i].AssemblyName, resourceName, parts[1]);
                }
            }
        }

        return null;
    }

    /// <summary>Builds <c>/Assembly;component/themes/Theme.Color.xaml</c>; PresentationFramework adds the theme to the assembly name.</summary>
    /// <param name="assemblyName">The assembly name.</param>
    /// <param name="resourceName">The resource path without extension.</param>
    /// <param name="themeName">The theme name.</param>
    /// <returns>The relative URI.</returns>
    private static Uri GenerateUri(string assemblyName, string resourceName, string themeName)
    {
        var themed = assemblyName.Equals(PresentationFrameworkName, StringComparison.OrdinalIgnoreCase) ? $"{assemblyName}.{themeName}" : assemblyName;
        return new($"/{themed};component/{resourceName}.xaml", UriKind.RelativeOrAbsolute);
    }

    /// <summary>Remembers a dictionary so theme-aware lookups can rebuild its URI.</summary>
    /// <param name="dictionary">The dictionary.</param>
    /// <param name="assemblyName">The assembly that supplies its themes.</param>
    private static void Register(ResourceDictionary dictionary, string assemblyName)
    {
        lock (RegistrationGate)
        {
            Registrations.Add((new(dictionary), assemblyName));
        }
    }
}
