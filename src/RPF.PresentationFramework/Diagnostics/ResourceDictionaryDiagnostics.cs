// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
// Adapted from dotnet/wpf ResourceDictionaryDiagnostics.cs.
namespace System.Windows.Diagnostics;

/// <summary>Provides diagnostics tools with information about loaded resource dictionaries and their owners.</summary>
public static class ResourceDictionaryDiagnostics
{
    /// <summary>The recorded theme dictionaries.</summary>
    private static readonly List<ResourceDictionaryInfo> ThemedInfos = [];

    /// <summary>The recorded generic dictionaries.</summary>
    private static readonly List<ResourceDictionaryInfo> GenericInfos = [];

    /// <summary>Guards the recorded dictionaries.</summary>
    private static readonly Lock Gate = new();

    /// <summary>Raised when a theme dictionary loads.</summary>
    private static EventHandler<ResourceDictionaryLoadedEventArgs>? _themedLoaded;

    /// <summary>Raised when a theme dictionary unloads.</summary>
    private static EventHandler<ResourceDictionaryUnloadedEventArgs>? _themedUnloaded;

    /// <summary>Raised when a generic dictionary loads.</summary>
    private static EventHandler<ResourceDictionaryLoadedEventArgs>? _genericLoaded;

    /// <summary>Raised when a static resource resolves.</summary>
    private static EventHandler<StaticResourceResolvedEventArgs>? _staticResolved;

    /// <summary>Occurs when a theme dictionary is loaded.</summary>
    public static event EventHandler<ResourceDictionaryLoadedEventArgs> ThemedResourceDictionaryLoaded
    {
        add
        {
            if (!BindingDiagnostics.IsEnabled)
            {
                return;
            }

            lock (Gate)
            {
                _themedLoaded += value;
            }
        }

        remove
        {
            lock (Gate)
            {
                _themedLoaded -= value;
            }
        }
    }

    /// <summary>Occurs when a theme dictionary is unloaded.</summary>
    public static event EventHandler<ResourceDictionaryUnloadedEventArgs> ThemedResourceDictionaryUnloaded
    {
        add
        {
            if (!BindingDiagnostics.IsEnabled)
            {
                return;
            }

            lock (Gate)
            {
                _themedUnloaded += value;
            }
        }

        remove
        {
            lock (Gate)
            {
                _themedUnloaded -= value;
            }
        }
    }

    /// <summary>Occurs when a generic dictionary is loaded.</summary>
    public static event EventHandler<ResourceDictionaryLoadedEventArgs> GenericResourceDictionaryLoaded
    {
        add
        {
            if (!BindingDiagnostics.IsEnabled)
            {
                return;
            }

            lock (Gate)
            {
                _genericLoaded += value;
            }
        }

        remove
        {
            lock (Gate)
            {
                _genericLoaded -= value;
            }
        }
    }

    /// <summary>Occurs when a static resource reference is resolved.</summary>
    public static event EventHandler<StaticResourceResolvedEventArgs> StaticResourceResolved
    {
        add
        {
            if (!BindingDiagnostics.IsEnabled)
            {
                return;
            }

            lock (Gate)
            {
                _staticResolved += value;
            }
        }

        remove
        {
            lock (Gate)
            {
                _staticResolved -= value;
            }
        }
    }

    /// <summary>Gets the theme dictionaries currently loaded; empty when diagnostics are disabled.</summary>
    public static IEnumerable<ResourceDictionaryInfo> ThemedResourceDictionaries => Snapshot(ThemedInfos);

    /// <summary>Gets the generic dictionaries currently loaded; empty when diagnostics are disabled.</summary>
    public static IEnumerable<ResourceDictionaryInfo> GenericResourceDictionaries => Snapshot(GenericInfos);

    /// <summary>Gets the dictionaries loaded from the given source.</summary>
    /// <param name="uri">The dictionary source.</param>
    /// <returns>The matching dictionaries; empty when diagnostics are disabled.</returns>
    public static IEnumerable<ResourceDictionary> GetResourceDictionariesForSource(Uri uri)
    {
        List<ResourceDictionary> matches = [];
        if (!BindingDiagnostics.IsEnabled || uri is null)
        {
            return matches;
        }

        lock (Gate)
        {
            foreach (var info in ThemedInfos)
            {
                if (info.SourceUri == uri)
                {
                    matches.Add(info.ResourceDictionary);
                }
            }

            foreach (var info in GenericInfos)
            {
                if (info.SourceUri == uri)
                {
                    matches.Add(info.ResourceDictionary);
                }
            }
        }

        return matches;
    }

    /// <summary>Gets the framework elements that use a dictionary; empty when diagnostics are disabled.</summary>
    /// <param name="dictionary">The dictionary.</param>
    /// <returns>The owning elements.</returns>
    public static IEnumerable<FrameworkElement> GetFrameworkElementOwners(ResourceDictionary dictionary) => Owners<FrameworkElement>();

    /// <summary>Gets the framework content elements that use a dictionary; empty when diagnostics are disabled.</summary>
    /// <param name="dictionary">The dictionary.</param>
    /// <returns>The owning content elements.</returns>
    public static IEnumerable<FrameworkContentElement> GetFrameworkContentElementOwners(ResourceDictionary dictionary) => Owners<FrameworkContentElement>();

    /// <summary>Gets the applications that use a dictionary; empty when diagnostics are disabled.</summary>
    /// <param name="dictionary">The dictionary.</param>
    /// <returns>The owning applications.</returns>
    public static IEnumerable<Application> GetApplicationOwners(ResourceDictionary dictionary) => Owners<Application>();

    /// <summary>Gets the owners of a dictionary; none are tracked yet.</summary>
    /// <typeparam name="T">The owner type.</typeparam>
    /// <returns>An empty list.</returns>
    private static List<T> Owners<T>() => [];

    /// <summary>Copies a recorded list under the lock.</summary>
    /// <param name="source">The list to copy.</param>
    /// <returns>The copy, or an empty list when diagnostics are disabled.</returns>
    private static List<ResourceDictionaryInfo> Snapshot(List<ResourceDictionaryInfo> source)
    {
        if (!BindingDiagnostics.IsEnabled)
        {
            return [];
        }

        lock (Gate)
        {
            return [.. source];
        }
    }
}
