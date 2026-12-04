// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Window.cs (ThemeMode, AddFluentDictionary, SetImmersiveDarkMode).
#nullable disable annotations

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Appearance;

namespace System.Windows;

/// <summary>The Fluent theme mode of a window.</summary>
public partial class Window
{
    /// <summary>Stores the requested theme mode.</summary>
    private ThemeModeKind _themeKind;

    /// <summary>Whether the Fluent dictionary is added again when the resources are assigned, because they were not assigned before the theme mode.</summary>
    private bool _reloadFluentDictionary;

    /// <summary>Whether the platform put the title bar of the window in the dark mode.</summary>
    private bool _useDarkMode;

    /// <summary>The merged dictionaries of the resources whose changes keep the theme mode in sync.</summary>
    private INotifyCollectionChanged _syncedMergedDictionaries;

    /// <summary>Gets or sets the Fluent theme mode of the window.</summary>
    /// <exception cref="ArgumentException">The value is not None, Light, Dark or System.</exception>
    [Experimental("WPF0001")]
    [TypeConverter("System.Windows.ThemeModeConverter, PresentationFramework")]
    public ThemeMode ThemeMode
    {
        get => ThemeManager.ToThemeMode(_themeKind);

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

    /// <summary>Gets the host of the window as a backdrop host, or null when the host cannot draw a backdrop or the window has no host.</summary>
    internal RPF.Presentation.IWindowBackdropHost BackdropHost => _host as RPF.Presentation.IWindowBackdropHost;

    /// <summary>Gets or sets the Fluent theme mode as the value the framework works with, and loads or removes the Fluent dictionaries when it changes.</summary>
    internal ThemeModeKind ThemeKind
    {
        get => _themeKind;
        set
        {
            var oldTheme = _themeKind;
            _themeKind = value;
            SyncMergedDictionaries(Resources);
            var wereResourcesInitialized = AreResourcesInitialized;
            ThemeManager.OnWindowThemeChanged(this, oldTheme, value);
            if (wereResourcesInitialized)
            {
                return;
            }

            // The resources may not have been assigned yet: the Fluent dictionary is added again when they are.
            AreResourcesInitialized = false;
            _reloadFluentDictionary = true;
        }
    }

    /// <summary>Gets or sets a value indicating whether the resources of the window were assigned or changed.</summary>
    internal bool AreResourcesInitialized { get; set; }

    /// <summary>Adds the Fluent dictionary to resources that are assigned after the theme mode was, and follows their merged dictionaries.</summary>
    /// <param name="resources">The assigned resources, or null.</param>
    internal override void OnResourcesAssigned(ResourceDictionary resources)
    {
        if (_reloadFluentDictionary && !AreResourcesInitialized && resources is not null && _themeKind != ThemeModeKind.None)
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

        _reloadFluentDictionary = false;
        AreResourcesInitialized = true;
        SyncMergedDictionaries(resources);
        if (ThemeManager.IgnoreWindowResourcesChange)
        {
            return;
        }

        ThemeManager.SyncWindowThemeMode(this);
    }

    /// <summary>Follows the merged dictionaries of the resources that were created by the first read.</summary>
    /// <param name="resources">The created resources.</param>
    internal override void OnResourcesCreated(ResourceDictionary resources) => SyncMergedDictionaries(resources);

    /// <summary>Asks the platform to switch the title bar of the window to the dark mode, when it is not in that mode.</summary>
    /// <param name="useDarkMode">Whether to use the dark mode.</param>
    internal void SetImmersiveDarkMode(bool useDarkMode)
    {
        if (_useDarkMode == useDarkMode)
        {
            return;
        }

        _useDarkMode = WindowBackdropManager.SetImmersiveDarkMode(this, useDarkMode) ? useDarkMode : _useDarkMode;
    }

    /// <summary>Applies the Fluent style and appearance to the window when the native window exists.</summary>
    private void ApplyFluentThemeOnSourceInitialized()
    {
        if (!ThemeManager.IsFluentThemeEnabled && _themeKind == ThemeModeKind.None)
        {
            return;
        }

        ThemeManager.ApplyStyleOnWindow(this);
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
        if (ThemeManager.IgnoreWindowResourcesChange)
        {
            return;
        }

        AreResourcesInitialized = true;
        ThemeManager.SyncWindowThemeMode(this);
    }
}
