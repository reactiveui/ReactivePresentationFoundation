// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Application.cs (ThemeMode and the Fluent resources).
#nullable disable annotations

using System.Diagnostics.CodeAnalysis;

namespace System.Windows;

/// <summary>The Fluent theme mode of the application.</summary>
public partial class Application
{
    /// <summary>The Fluent theme mode.</summary>
    private ThemeModeKind _themeKind;

    /// <summary>Whether the Fluent dictionary is added again when the resources are assigned, because they were not assigned before the theme mode.</summary>
    private bool _reloadFluentDictionary;

    /// <summary>Whether the resources of the application were assigned or changed.</summary>
    private bool _resourcesInitialized;

    /// <summary>The merged dictionaries of the resources whose changes keep the theme mode in sync.</summary>
    private INotifyCollectionChanged _syncedMergedDictionaries;

    /// <summary>Gets or sets the Fluent theme mode of the application.</summary>
    /// <exception cref="ArgumentException">The value is not None, Light, Dark or System.</exception>
    [Experimental("WPF0001")]
    [TypeConverter("System.Windows.ThemeModeConverter, PresentationFramework")]
    public ThemeMode ThemeMode
    {
        get
        {
            VerifyAccess();
            return ThemeManager.ToThemeMode(_themeKind);
        }

        set
        {
            VerifyAccess();
            if (!ThemeManager.TryGetKind(value, out var kind))
            {
                throw new ArgumentException($"ThemeMode value {value} is invalid. Use None, System, Light or Dark");
            }

            ThemeKind = kind;
        }
    }

    /// <summary>Gets the theme dictionaries the application built, which it merges again when a theme state comes back.</summary>
    internal ThemeDictionaryCache ThemeDictionaries { get; } = new();

    /// <summary>Gets or sets the Fluent theme mode as the value the framework works with, and loads or removes the Fluent dictionaries when it changes.</summary>
    internal ThemeModeKind ThemeKind
    {
        get => _themeKind;
        set
        {
            var oldValue = _themeKind;
            _themeKind = value;
            ThemeManager.OnApplicationThemeChanged(this, oldValue, value);
            if (_resourcesInitialized)
            {
                return;
            }

            // The resources may not have been assigned yet: the Fluent dictionary is added again when they are.
            _reloadFluentDictionary = true;
        }
    }

    /// <summary>Marks the resources as assigned or changed and keeps the theme mode in sync with the Fluent dictionary they include.</summary>
    /// <param name="resources">The resources, or null.</param>
    internal void OnResourcesAssigned(ResourceDictionary resources)
    {
        if (_reloadFluentDictionary && !_resourcesInitialized && resources is not null && _themeKind != ThemeModeKind.None)
        {
            AddThemeDictionary(resources);
        }

        _reloadFluentDictionary = false;
        _resourcesInitialized = true;
        SyncMergedDictionaries(resources);
        if (ThemeManager.SkipAppThemeModeSyncing)
        {
            return;
        }

        _ = ThemeManager.SyncApplicationThemeMode(this);
    }

    /// <summary>Inserts the theme dictionary of the current theme mode first among the merged dictionaries of resources.</summary>
    /// <param name="resources">The resources.</param>
    private void AddThemeDictionary(ResourceDictionary resources)
    {
        ThemeManager.IgnoreWindowResourcesChange = true;
        try
        {
            resources.MergedDictionaries.Insert(0, ThemeManager.GetThemeDictionary(_themeKind));
        }
        finally
        {
            ThemeManager.IgnoreWindowResourcesChange = false;
        }
    }

    /// <summary>Follows the merged dictionaries of the resources, so that a Fluent dictionary that is added or removed by hand changes the theme mode.</summary>
    /// <param name="resources">The resources.</param>
    private void SyncMergedDictionaries(ResourceDictionary resources)
    {
        var merged = resources?.MergedDictionaries as INotifyCollectionChanged;
        if (ReferenceEquals(merged, _syncedMergedDictionaries))
        {
            return;
        }

        if (_syncedMergedDictionaries is not null)
        {
            _syncedMergedDictionaries.CollectionChanged -= OnMergedDictionariesChanged;
        }

        _syncedMergedDictionaries = merged;
        if (merged is null)
        {
            return;
        }

        merged.CollectionChanged += OnMergedDictionariesChanged;
    }

    /// <summary>Keeps the theme mode in sync after a dictionary was added to or removed from the merged dictionaries of the resources.</summary>
    /// <param name="sender">The collection.</param>
    /// <param name="e">The event data.</param>
    private void OnMergedDictionariesChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (ThemeManager.SkipAppThemeModeSyncing)
        {
            return;
        }

        _resourcesInitialized = true;
        _ = ThemeManager.SyncApplicationThemeMode(this);
    }
}
