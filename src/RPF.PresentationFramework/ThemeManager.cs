// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/ThemeManager.cs.
using System.Windows.Appearance;

namespace System.Windows;

/// <summary>Loads and removes the Fluent theme dictionaries for <see cref="Application.ThemeMode"/> and <see cref="Window.ThemeMode"/>.</summary>
internal static partial class ThemeManager
{
    /// <summary>The factor of the Fluent font size to the classic one.</summary>
    internal const double DefaultFluentFontSizeFactor = 14.0 / 12.0;

    /// <summary>The URI prefix of the Fluent color dictionaries.</summary>
    private const string FluentColorDictionaryUri = "pack://application:,,,/PresentationFramework.Fluent;component/Resources/Theme/";

    /// <summary>The URI prefix of the Fluent theme dictionaries.</summary>
    private const string FluentThemeResourceDictionaryUri = "pack://application:,,,/PresentationFramework.Fluent;component/Themes/";

    /// <summary>The end of the URI of the light theme dictionary.</summary>
    private const string FluentLightDictionary = "Fluent.Light.xaml";

    /// <summary>The end of the URI of the dark theme dictionary.</summary>
    private const string FluentDarkDictionary = "Fluent.Dark.xaml";

    /// <summary>The name of the high contrast theme dictionary.</summary>
    private const string FluentHighContrastDictionary = "Fluent.HC.xaml";

    /// <summary>The name of the theme dictionary without a color dictionary.</summary>
    private const string FluentDictionary = "Fluent.xaml";

    /// <summary>The name of the light color dictionary.</summary>
    private const string LightColorDictionary = "Light.xaml";

    /// <summary>The name of the dark color dictionary.</summary>
    private const string DarkColorDictionary = "Dark.xaml";

    /// <summary>The windows that the Fluent theme is applied to by their own theme mode.</summary>
    private static readonly List<Window> EnabledWindows = [];

    /// <summary>The state that was last applied to the application.</summary>
    private static FluentThemeState _currentFluentThemeState = new(ThemeModeKind.None, false, default);

    /// <summary>The application that asked for a theme before it was published as the current one.</summary>
    private static Application? _themedApplication;

    /// <summary>Initializes static members of the <see cref="ThemeManager"/> class: registers the pack URI scheme that the sources of the Fluent dictionaries use.</summary>
    static ThemeManager() => _ = BaseUriHelper.BaseUriProperty;

    /// <summary>Gets the current application, or the one that asked for a theme before it was published.</summary>
    internal static Application? HostApplication => Application.CurrentOrNull ?? _themedApplication;

    /// <summary>Gets a value indicating whether the application asks for a Fluent theme.</summary>
    internal static bool IsFluentThemeEnabled => HostApplication is { ThemeKind: not ThemeModeKind.None };

    /// <summary>Gets or sets a value indicating whether a change of the application resources is caused by a change of the theme mode.</summary>
    internal static bool SkipAppThemeModeSyncing { get; set; }

    /// <summary>Gets or sets a value indicating whether a change of the window resources is caused by a change of the theme mode.</summary>
    internal static bool IgnoreWindowResourcesChange { get; set; }

    /// <summary>Gets the windows that the Fluent theme is applied to by their own theme mode.</summary>
    internal static IList<Window> FluentEnabledWindows => EnabledWindows;

    /// <summary>Applies the theme again after the dark or light preference or the high contrast setting of the system changed.</summary>
    internal static void OnSystemThemeChanged()
    {
        if (HostApplication is not { ThemeKind: not ThemeModeKind.None } application)
        {
            ReapplyEnabledWindows();
            return;
        }

        SkipAppThemeModeSyncing = true;
        try
        {
            var useLightColors = GetUseLightColors(application.ThemeKind);
            var newState = StateOf(application.ThemeKind, useLightColors);
            if (_currentFluentThemeState != newState)
            {
                AddOrUpdateThemeResources(application.Resources, GetThemeDictionary(application.ThemeKind), null);
            }

            foreach (var window in application.Windows.Snapshot())
            {
                if (window.ThemeKind == ThemeModeKind.None)
                {
                    ApplyStyleOnWindow(window, useLightColors);
                }
                else
                {
                    ApplyFluentOnWindow(window);
                }
            }

            _currentFluentThemeState = newState;
        }
        finally
        {
            SkipAppThemeModeSyncing = false;
        }
    }

    /// <summary>Forgets the theme of an application that exits.</summary>
    /// <param name="application">The application.</param>
    internal static void OnApplicationExit(Application application)
    {
        if (!ReferenceEquals(_themedApplication, application) && !ReferenceEquals(Application.CurrentOrNull, application))
        {
            return;
        }

        _themedApplication = null;
        _currentFluentThemeState = StateOf(ThemeModeKind.None, false);
        EnabledWindows.Clear();
    }

    /// <summary>Loads, replaces or removes the theme dictionary of the application after its theme mode changed.</summary>
    /// <param name="owner">The application whose theme mode changed.</param>
    /// <param name="oldThemeMode">The previous theme mode.</param>
    /// <param name="newThemeMode">The new theme mode.</param>
    internal static void OnApplicationThemeChanged(Application owner, ThemeModeKind oldThemeMode, ThemeModeKind newThemeMode)
    {
        _themedApplication = owner;
        SkipAppThemeModeSyncing = true;
        try
        {
            if (newThemeMode == ThemeModeKind.None)
            {
                RemoveFluentFromApplication(oldThemeMode);
                return;
            }

            var useLightColors = GetUseLightColors(newThemeMode);
            AddOrUpdateThemeResources(owner.Resources, GetThemeDictionary(newThemeMode), null);
            foreach (var window in owner.Windows.Snapshot())
            {
                if (!EnabledWindows.Contains(window))
                {
                    ApplyStyleOnWindow(window, useLightColors);
                }
            }

            _currentFluentThemeState = StateOf(newThemeMode, useLightColors);
            SubscribeToSystemChanges();
        }
        finally
        {
            SkipAppThemeModeSyncing = false;
        }
    }

    /// <summary>Loads, replaces or removes the theme dictionary of a window after its theme mode changed.</summary>
    /// <param name="window">The window.</param>
    /// <param name="oldThemeMode">The previous theme mode.</param>
    /// <param name="newThemeMode">The new theme mode.</param>
    internal static void OnWindowThemeChanged(Window window, ThemeModeKind oldThemeMode, ThemeModeKind newThemeMode)
    {
        if (newThemeMode == ThemeModeKind.None)
        {
            if (newThemeMode != oldThemeMode)
            {
                RemoveFluentFromWindow(window);
            }

            return;
        }

        ApplyFluentOnWindow(window);
        SubscribeToSystemChanges();
    }

    /// <summary>Sets the theme mode of the application to the one of the Fluent dictionary that its resources include.</summary>
    /// <param name="owner">The application, or null for the current one.</param>
    /// <returns>Whether the theme mode was changed to one that is not <see cref="ThemeModeKind.None"/>.</returns>
    internal static bool SyncApplicationThemeMode(Application? owner = null)
    {
        var application = owner ?? HostApplication;
        if (application is null)
        {
            return false;
        }

        var themeMode = GetThemeModeFromResourceDictionary(application.Resources);
        if (application.ThemeKind == themeMode)
        {
            return false;
        }

        _synchronizing = true;
        try
        {
            application.ThemeKind = themeMode;
        }
        finally
        {
            _synchronizing = false;
        }

        return themeMode != ThemeModeKind.None;
    }

    /// <summary>Sets the theme mode of a window to the one of the Fluent dictionary that its resources include.</summary>
    /// <param name="window">The window.</param>
    internal static void SyncWindowThemeMode(Window window)
    {
        var themeMode = GetThemeModeFromResourceDictionary(window.Resources);
        if (window.ThemeKind == themeMode)
        {
            return;
        }

        _synchronizing = true;
        try
        {
            window.ThemeKind = themeMode;
        }
        finally
        {
            _synchronizing = false;
        }
    }

    /// <summary>Applies the window style and the appearance of the window for the theme of the window or the application.</summary>
    /// <param name="window">The window.</param>
    internal static void ApplyStyleOnWindow(Window window)
    {
        if (!IsFluentThemeEnabled && window.ThemeKind == ThemeModeKind.None)
        {
            return;
        }

        var mode = window.ThemeKind != ThemeModeKind.None ? window.ThemeKind : HostApplication!.ThemeKind;
        ApplyStyleOnWindow(window, GetUseLightColors(mode));
    }

    /// <summary>Creates the theme dictionary for a theme mode, with the sources WPF uses.</summary>
    /// <param name="themeMode">The theme mode.</param>
    /// <returns>The dictionary, empty for <see cref="ThemeModeKind.None"/>.</returns>
    internal static ResourceDictionary GetThemeDictionary(ThemeModeKind themeMode)
    {
        if (themeMode == ThemeModeKind.None)
        {
            return [];
        }

        if (SystemParameters.HighContrast)
        {
            return new() { Source = new(FluentThemeResourceDictionaryUri + FluentHighContrastDictionary, UriKind.Absolute) };
        }

        var state = StateOf(themeMode, GetUseLightColors(themeMode));
        var cache = HostApplication?.ThemeDictionaries;
        if (cache is not null && cache.TryGet(in state, out var cached))
        {
            return cached;
        }

        // The new dictionary is merged nowhere yet, so what loading it changes concerns no element.
        var published = ResourceDictionary.SuppressPublication();
        ResourceDictionary built;
        try
        {
            built = BuildThemeDictionary(themeMode, state.UseLightColors);
        }
        finally
        {
            ResourceDictionary.RestorePublication(published);
        }

        cache?.Add(state, built);
        return built;
    }

    /// <summary>Gets a value indicating whether the resources of the application include a Fluent theme dictionary.</summary>
    /// <returns>Whether a Fluent theme dictionary is included.</returns>
    internal static bool IsFluentThemeDictionaryIncluded() => HostApplication is { } application && LastIndexOfFluentThemeDictionary(application.Resources) != -1;

    /// <summary>Builds the theme dictionary of a theme mode and colour scheme from its sources.</summary>
    /// <param name="themeMode">The theme mode, which is not <see cref="ThemeModeKind.None"/>.</param>
    /// <param name="useLightColors">Whether the colours are the light ones.</param>
    /// <returns>The dictionary.</returns>
    private static ResourceDictionary BuildThemeDictionary(ThemeModeKind themeMode, bool useLightColors)
    {
        if (themeMode != ThemeModeKind.System)
        {
            var themeFileName = useLightColors ? FluentLightDictionary : FluentDarkDictionary;
            return new() { Source = new(FluentThemeResourceDictionaryUri + themeFileName, UriKind.Absolute) };
        }

        ResourceDictionary dictionary = new() { Source = new(FluentThemeResourceDictionaryUri + FluentDictionary, UriKind.Absolute) };
        var colorFileName = useLightColors ? LightColorDictionary : DarkColorDictionary;
        dictionary.MergedDictionaries.Insert(0, new() { Source = new(FluentColorDictionaryUri + colorFileName, UriKind.Absolute) });
        return dictionary;
    }

    /// <summary>Removes the Fluent dictionaries from the application resources and the window styles that came with them.</summary>
    /// <param name="oldThemeMode">The previous theme mode.</param>
    private static void RemoveFluentFromApplication(ThemeModeKind oldThemeMode)
    {
        if (oldThemeMode == ThemeModeKind.None || HostApplication is not { } application)
        {
            return;
        }

        RemoveFluentDictionaries(application.Resources, null);
        _currentFluentThemeState = StateOf(ThemeModeKind.None, false);
        foreach (var window in application.Windows.Snapshot())
        {
            if (!EnabledWindows.Contains(window))
            {
                RemoveStyleFromWindow(window);
            }
        }
    }

    /// <summary>Removes the Fluent dictionaries from the resources of a window and the window style that came with them.</summary>
    /// <param name="window">The window.</param>
    private static void RemoveFluentFromWindow(Window window)
    {
        if (window.IsCloseCommitted)
        {
            return;
        }

        RemoveFluentDictionaries(window.Resources, window);
        RemoveStyleFromWindow(window);
        _ = EnabledWindows.Remove(window);
    }

    /// <summary>Loads the theme dictionary of the window and applies its style and appearance.</summary>
    /// <param name="window">The window.</param>
    private static void ApplyFluentOnWindow(Window window)
    {
        if (window.IsCloseCommitted)
        {
            return;
        }

        var useLightColors = GetUseLightColors(window.ThemeKind);
        AddOrUpdateThemeResources(window.Resources, GetThemeDictionary(window.ThemeKind), window);
        ApplyStyleOnWindow(window, useLightColors);
        if (EnabledWindows.Contains(window))
        {
            return;
        }

        EnabledWindows.Add(window);
    }

    /// <summary>Reverts the appearance of a window to the one without Fluent theme.</summary>
    /// <param name="window">The window.</param>
    private static void RemoveStyleFromWindow(Window window)
    {
        if (window.IsCloseCommitted)
        {
            return;
        }

        if (IsFluentThemeEnabled || window.ThemeKind != ThemeModeKind.None)
        {
            var useLightColors = GetUseLightColors(HostApplication?.ThemeKind ?? ThemeModeKind.None);
            window.SetImmersiveDarkMode(!useLightColors);
            _ = WindowBackdropManager.SetBackdrop(window, WindowBackdropType.MainWindow);
            return;
        }

        window.SetImmersiveDarkMode(false);
        _ = WindowBackdropManager.SetBackdrop(window, WindowBackdropType.None);
    }

    /// <summary>Sets the default window style, the immersive dark mode and the backdrop of a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="useLightColors">Whether the light colors are in use.</param>
    private static void ApplyStyleOnWindow(Window window, bool useLightColors)
    {
        if (window.IsCloseCommitted)
        {
            return;
        }

        // The style is only set when the window has none, so that the style of the application is not overridden.
        if (window.Style is null)
        {
            window.SetResourceReference(FrameworkElement.StyleProperty, window is NavigationWindow ? typeof(NavigationWindow) : typeof(Window));
        }

        window.SetImmersiveDarkMode(!useLightColors);
        _ = WindowBackdropManager.SetBackdrop(window, SystemParameters.HighContrast ? WindowBackdropType.None : WindowBackdropType.MainWindow);
    }

    /// <summary>Applies the theme again to the windows that have a theme mode of their own, or removes it from them.</summary>
    private static void ReapplyEnabledWindows()
    {
        foreach (var window in EnabledWindows.ToArray())
        {
            if (window.IsCloseCommitted)
            {
                continue;
            }

            if (window.ThemeKind == ThemeModeKind.None)
            {
                RemoveFluentFromWindow(window);
            }
            else
            {
                ApplyFluentOnWindow(window);
            }
        }
    }

    /// <summary>Removes every Fluent theme dictionary from a resource dictionary.</summary>
    /// <param name="resources">The resources.</param>
    /// <param name="scope">The window whose resources these are, or null for the application resources.</param>
    private static void RemoveFluentDictionaries(ResourceDictionary resources, FrameworkElement? scope)
    {
        HashSet<object> changedKeys = [];
        IgnoreWindowResourcesChange = true;
        var published = ResourceDictionary.SuppressPublication();
        try
        {
            for (var i = resources.MergedDictionaries.Count - 1; i >= 0; i--)
            {
                if (IsFluentSource(resources.MergedDictionaries[i].Source))
                {
                    CollectKeys(changedKeys, resources.MergedDictionaries[i]);
                    resources.MergedDictionaries.RemoveAt(i);
                }
            }
        }
        finally
        {
            ResourceDictionary.RestorePublication(published);
            IgnoreWindowResourcesChange = false;
            ResourceDictionary.NotifyChanged(changedKeys, scope);
        }
    }
}
