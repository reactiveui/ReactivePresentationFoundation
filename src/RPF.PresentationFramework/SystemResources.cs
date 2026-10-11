// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/SystemResources.cs.
using System.Collections.Concurrent;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace System.Windows;

/// <summary>
/// Finds the resources of the theme dictionaries and the generic dictionaries of assemblies, as WPF does. WPF reads them from the BAML
/// resources themes/&lt;theme&gt;.&lt;color&gt; and themes/generic of an assembly; RPF builds them in code, so an assembly registers a
/// factory for each of these resources through its <see cref="ThemeDictionaryProviderAttribute"/>, and the dictionary is created when it is first needed.
/// </summary>
internal static partial class SystemResources
{
    /// <summary>The resource name of a generic dictionary.</summary>
    internal const string GenericResourceName = "themes/generic";

    /// <summary>The resource name of the theme dictionary used while no visual style is active.</summary>
    internal const string ClassicResourceName = "themes/classic";

    /// <summary>The name of the assembly whose theme dictionaries are always in a theme assembly of their own.</summary>
    internal const string PresentationFrameworkName = "PresentationFramework";

    /// <summary>The suffix of the name of an assembly that holds the generic dictionary of another assembly.</summary>
    private const string GenericAssemblySuffix = "generic";

    /// <summary>Separates the assembly name from the resource name in a registration key.</summary>
    private const char RegistrationSeparator = '|';

    /// <summary>Guards the dictionaries, the registrations and the creation of cached entries.</summary>
    private static readonly Lock ThemeDictionaryLock = new();

    /// <summary>
    /// The registered dictionary factories, by holding assembly name and resource name. A theme assembly registers from a static constructor that
    /// can run while another thread holds <see cref="ThemeDictionaryLock"/> and waits for that constructor, so registering takes no lock.
    /// </summary>
    private static readonly ConcurrentDictionary<string, Func<ResourceDictionary>> Registrations = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The assemblies whose dictionary providers were already asked to register their dictionaries.</summary>
    private static readonly HashSet<string> LoadedAssemblies = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>The dictionary slots of the assemblies resources were looked up for.</summary>
    private static readonly Dictionary<Assembly, ResourceDictionaries> Dictionaries = [];

    /// <summary>The resources found by key; a miss is cached as <see cref="SpecialNull"/>.</summary>
    private static readonly ConcurrentDictionary<object, object> ResourceCache = new();

    /// <summary>The theme styles found by default style key; a miss is cached as <see cref="SpecialNull"/>.</summary>
    private static readonly ConcurrentDictionary<object, object> ThemeStyleCache = new();

    /// <summary>Marks a cached miss.</summary>
    private static readonly object SpecialNull = new();

    /// <summary>One after a registration changed the dictionaries that the next use of <see cref="ThemeDictionaryLock"/> must forget.</summary>
    private static int _registrationPending;

    /// <summary>
    /// Registers the factory of a theme or generic dictionary, which WPF would load from a BAML resource of an assembly.
    /// A theme assembly calls it from the static constructor of its dictionary class. The module initializer of the assembly runs that
    /// constructor when the assembly is part of the application; otherwise this class runs it after loading the assembly by name.
    /// </summary>
    /// <param name="assemblyName">The simple name of the assembly that holds the dictionary, such as PresentationFramework.Aero2.</param>
    /// <param name="resourceName">The resource name of the dictionary, such as themes/aero2.normalcolor or themes/generic.</param>
    /// <param name="factory">Creates the dictionary the first time a resource is looked up in it.</param>
    internal static void RegisterThemeDictionary(string assemblyName, string resourceName, Func<ResourceDictionary> factory)
    {
        ArgumentException.ThrowIfNullOrEmpty(assemblyName);
        ArgumentException.ThrowIfNullOrEmpty(resourceName);
        ArgumentNullException.ThrowIfNull(factory);

        // No lock: the static constructor of a dictionary class calls this while a thread that holds the lock waits for that constructor to finish.
        Registrations[CreateRegistrationKey(assemblyName, resourceName)] = factory;
        ResourceCache.Clear();
        ThemeStyleCache.Clear();
        _ = Interlocked.Exchange(ref _registrationPending, 1);
        ResourceDictionary.AdvanceVersion();
    }

    /// <summary>Finds the theme style of a default style key, as the theme style of an element is found in WPF.</summary>
    /// <param name="key">The default style key, normally the type of the control.</param>
    /// <returns>The theme style with its activation policy; null when the theme and generic dictionaries have none.</returns>
    /// <exception cref="InvalidOperationException">The resource found for the key is not a style.</exception>
    internal static DefaultStyleEntry? FindThemeStyle(object key)
    {
        if (ThemeStyleCache.TryGetValue(key, out var cached))
        {
            return cached as DefaultStyleEntry;
        }

        var resource = FindResourceInternal(key);
        if (resource is not null and not Style)
        {
            throw new InvalidOperationException($"System resource for type '{key}' is not a Style object.");
        }

        // Without a style in the dictionaries the default value of the Style property of the type is the theme style.
        var style = resource as Style ?? (key is Type type ? FrameworkElement.StyleProperty.GetMetadata(type).DefaultValue as Style : null);
        lock (ThemeDictionaryLock)
        {
            ApplyPendingRegistrations();
            var entry = style is null ? null : Controls.DefaultControlStyle.GetThemeEntry(style);
            ThemeStyleCache[key] = entry ?? SpecialNull;
            return entry;
        }
    }

    /// <summary>Finds a resource of a theme or generic dictionary, as the last step of a resource lookup.</summary>
    /// <param name="key">The resource key, which only finds a resource when it is a type or a resource key.</param>
    /// <returns>The resource, or null.</returns>
    internal static object? FindResourceInternal(object key)
    {
        if (key is not (Type or ResourceKey) || key is ISystemResourceKey)
        {
            return null;
        }

        if (ResourceCache.TryGetValue(key, out var cached))
        {
            return ReferenceEquals(cached, SpecialNull) ? null : cached;
        }

        lock (ThemeDictionaryLock)
        {
            ApplyPendingRegistrations();
            var assembly = key is Type typeKey ? typeKey.Assembly : ((ResourceKey)key).Assembly;
            var resource = assembly is null || IgnoreAssembly(assembly) ? null : FindDictionaryResource(key, assembly);
            ResourceCache[key] = resource ?? SpecialNull;
            return resource;
        }
    }

    /// <summary>Finds a resource of a theme or generic dictionary for a lookup through the tree, which reaches these dictionaries last.</summary>
    /// <param name="key">The resource key, which only finds a resource when it is a type or a resource key.</param>
    /// <param name="resource">The resource.</param>
    /// <returns>Whether a theme or generic dictionary has the resource.</returns>
    internal static bool TryFindThemeResource(object key, [NotNullWhen(true)] out object? resource)
    {
        resource = FindResourceInternal(key);
        return resource is not null;
    }

    /// <summary>Forgets every theme dictionary and every cached theme resource after the theme of the system changed.</summary>
    internal static void OnThemeChanged()
    {
        lock (ThemeDictionaryLock)
        {
            ApplyPendingRegistrations();
            ClearCaches(includeGeneric: false);
        }
    }

    /// <summary>Creates the key of a registration.</summary>
    /// <param name="assemblyName">The simple name of the holding assembly.</param>
    /// <param name="resourceName">The resource name of the dictionary.</param>
    /// <returns>The key.</returns>
    private static string CreateRegistrationKey(string assemblyName, string resourceName) =>
        $"{assemblyName}{RegistrationSeparator}{resourceName}";

    /// <summary>Forgets the dictionaries that a registration since the last call made stale; the caller holds the lock.</summary>
    private static void ApplyPendingRegistrations()
    {
        if (Volatile.Read(ref _registrationPending) != 0 && Interlocked.Exchange(ref _registrationPending, 0) != 0)
        {
            ClearCaches(includeGeneric: true);
        }
    }

    /// <summary>Clears the caches and the loaded dictionaries; the caller holds the lock.</summary>
    /// <param name="includeGeneric">Whether the generic dictionaries are forgotten too.</param>
    private static void ClearCaches(bool includeGeneric)
    {
        ResourceCache.Clear();
        ThemeStyleCache.Clear();
        foreach (var dictionaries in Dictionaries.Values)
        {
            dictionaries.ClearThemedDictionary();
            if (includeGeneric)
            {
                dictionaries.ClearGenericDictionary();
            }
        }
    }

    /// <summary>Searches the theme dictionary and then the generic dictionary of an assembly; the caller holds the lock.</summary>
    /// <param name="key">The resource key.</param>
    /// <param name="assembly">The assembly the key belongs to.</param>
    /// <returns>The resource, frozen when it is a freezable, or null.</returns>
    private static object? FindDictionaryResource(object key, Assembly assembly)
    {
        ref var dictionaries = ref CollectionsMarshal.GetValueRefOrAddDefault(Dictionaries, assembly, out _);
        dictionaries ??= new(assembly);

        object? resource = null;
        if (dictionaries.LoadThemedDictionary() is { } themed && themed.TryGetValue(key, out var themedValue, out _))
        {
            resource = themedValue;
        }
        else if (dictionaries.LoadGenericDictionary() is { } generic && generic.TryGetValue(key, out var genericValue, out _))
        {
            resource = genericValue;
        }

        // Resources of these dictionaries are shared by every thread.
        if (resource is Freezable { IsFrozen: false } freezable && freezable.CanFreeze)
        {
            freezable.Freeze();
        }

        return resource;
    }

    /// <summary>Creates the registered dictionary of a resource of an assembly; the caller holds the lock.</summary>
    /// <param name="assemblyName">The simple name of the holding assembly.</param>
    /// <param name="resourceName">The resource name of the dictionary.</param>
    /// <param name="nearAssembly">The assembly whose version and public key the holding assembly shares.</param>
    /// <returns>The dictionary, or null when none is registered.</returns>
    private static ResourceDictionary? LoadDictionary(string assemblyName, string resourceName, Assembly nearAssembly)
    {
        var key = CreateRegistrationKey(assemblyName, resourceName);
        if (!Registrations.TryGetValue(key, out var factory) && LoadAssembly(assemblyName, nearAssembly))
        {
            _ = Registrations.TryGetValue(key, out factory);
        }

        // Nobody can use the dictionary before it is complete, so building it publishes no changes: a lookup that was running when the dictionary was
        // asked for would otherwise be asked again by the first entry, find nothing yet, and never take the resource that the dictionary then holds.
        var published = ResourceDictionary.SuppressPublication();
        ResourceDictionary? dictionary;
        try
        {
            dictionary = factory?.Invoke();
        }
        finally
        {
            ResourceDictionary.RestorePublication(published);
        }

        if (dictionary is null)
        {
            return null;
        }

        SealDictionary(dictionary);
        return dictionary;
    }

    /// <summary>
    /// Seals the styles and templates of a new dictionary and freezes its freezables on the thread that created them, as BAML loading does
    /// for a theme dictionary, so that every thread can use them.
    /// </summary>
    /// <param name="dictionary">The dictionary.</param>
    private static void SealDictionary(ResourceDictionary dictionary)
    {
        foreach (var value in dictionary.Values)
        {
            if (value is Style style)
            {
                _ = Controls.DefaultControlStyle.GetThemeEntry(style);
            }
            else if (value is FrameworkTemplate template)
            {
                template.Seal();
            }
            else if (value is Freezable { IsFrozen: false, CanFreeze: true } freezable)
            {
                freezable.Freeze();
            }
        }
    }

    /// <summary>
    /// Loads an assembly that may hold dictionaries by name, as WPF loads a theme assembly, where the runtime can load assemblies, and runs the
    /// static constructors of the providers its <see cref="ThemeDictionaryProviderAttribute"/> names, which register the dictionaries, as WPF runs
    /// the class constructor of KnownTypeHelper. Each assembly is asked once.
    /// </summary>
    /// <param name="assemblyName">The simple name of the assembly.</param>
    /// <param name="nearAssembly">The assembly whose version, culture and public key the assembly shares.</param>
    /// <returns>Whether the assembly was loaded and asked for its dictionaries by this call.</returns>
    private static bool LoadAssembly(string assemblyName, Assembly nearAssembly)
    {
        // The lookup by name is the fallback for runtimes that can load assemblies. A Native AOT executable has no metadata for an assembly
        // named by a computed string; the theme assemblies register their dictionaries from a module initializer, before this lookup is needed.
        if (!RuntimeFeature.IsDynamicCodeSupported)
        {
            return false;
        }

        if (!LoadedAssemblies.Add(assemblyName))
        {
            return false;
        }

        var name = new AssemblyName(nearAssembly.FullName!) { Name = assemblyName };
        Assembly assembly;
        try
        {
            assembly = Assembly.Load(name);
        }
        catch (FileNotFoundException)
        {
            return false;
        }
        catch (FileLoadException)
        {
            return false;
        }
        catch (BadImageFormatException)
        {
            return false;
        }

        foreach (var provider in assembly.GetCustomAttributes<ThemeDictionaryProviderAttribute>())
        {
            RuntimeHelpers.RunClassConstructor(provider.ProviderType.TypeHandle);
        }

        return true;
    }

    /// <summary>Gets whether an assembly is known to have no theme resources.</summary>
    /// <param name="assembly">The assembly.</param>
    /// <returns>True for the core library, PresentationCore and WindowsBase.</returns>
    private static bool IgnoreAssembly(Assembly assembly) =>
        ReferenceEquals(assembly, typeof(object).Assembly) ||
        ReferenceEquals(assembly, typeof(UIElement).Assembly) ||
        ReferenceEquals(assembly, typeof(DependencyObject).Assembly);
}
