// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/ThemeManager.cs.
using System.Windows.Threading;

namespace System.Windows;

/// <summary>Helpers of <see cref="ThemeManager"/> that read the system theme and the theme dictionaries of resources.</summary>
internal static partial class ThemeManager
{
    /// <summary>The path of the registry key with the dark and light preference of the system, on Windows.</summary>
    private const string RegPersonalizeKeyPath = "HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize";

    /// <summary>The name of the value that holds the preference of the applications.</summary>
    private const string AppsUseLightTheme = "AppsUseLightTheme";

    /// <summary>The name of the value that holds the preference of the system.</summary>
    private const string SystemUsesLightTheme = "SystemUsesLightTheme";

    /// <summary>The luminance of the window color from which the system is taken as light, where the system tells no preference.</summary>
    private const double LightLuminanceThreshold = 0.5;

    /// <summary>The weight of the red channel in the luminance.</summary>
    private const double RedWeight = 0.2126;

    /// <summary>The weight of the green channel in the luminance.</summary>
    private const double GreenWeight = 0.7152;

    /// <summary>The weight of the blue channel in the luminance.</summary>
    private const double BlueWeight = 0.0722;

    /// <summary>The highest value of a color channel.</summary>
    private const double ChannelMaximum = 255.0;

    /// <summary>Whether the theme mode is being set from the dictionary that the resources include.</summary>
    private static bool _synchronizing;

    /// <summary>Whether the handler for changes of the system theme is attached.</summary>
    private static bool _subscribedToSystemChanges;

    /// <summary>Gets or sets the source that tells whether the system prefers light colors, or null to read the system.</summary>
    /// <remarks>
    /// This is the seam for the dark and light preference. A desktop palette source can tell it, as the one of macOS does. Otherwise Windows
    /// is read from the personalization key of the registry as WPF does, and the luminance of the system window color is used elsewhere.
    /// A host or a test sets this to supply the preference. Setting it does not apply the theme: call <see cref="OnSystemThemeChanged"/>.
    /// </remarks>
    internal static Func<bool>? SystemThemeLightSource { get; set; }

    /// <summary>Gets the theme state that was applied to the application last.</summary>
    internal static FluentThemeState CurrentThemeState => _currentFluentThemeState;

    /// <summary>Creates the state of a theme with the accent color of the system, so that a change of the accent color applies the theme again.</summary>
    /// <param name="themeMode">The theme mode.</param>
    /// <param name="useLightColors">Whether the light colors are in use.</param>
    /// <returns>The state.</returns>
    internal static FluentThemeState StateOf(ThemeModeKind themeMode, bool useLightColors) => new(themeMode, useLightColors, SystemColors.AccentColor);

    /// <summary>Gets whether the system theme is light, from the seam or the system.</summary>
    /// <returns>Whether the system theme is light.</returns>
    internal static bool IsSystemThemeLight() => SystemThemeLightSource?.Invoke() ?? SystemColorPalette.PrefersLightColors ?? ReadSystemThemeLight();

    /// <summary>Tells whether a resource dictionary source is one of the Fluent theme dictionaries.</summary>
    /// <param name="source">The source.</param>
    /// <returns>Whether the source starts with the URI of the Fluent theme dictionaries.</returns>
    internal static bool IsFluentSource(Uri? source) =>
        source?.ToString().StartsWith(FluentThemeResourceDictionaryUri, StringComparison.OrdinalIgnoreCase) ?? false;

    /// <summary>Gets the index of the last Fluent dictionary among the merged dictionaries of a resource dictionary.</summary>
    /// <param name="resources">The resources.</param>
    /// <returns>The index, or -1.</returns>
    private static int LastIndexOfFluentThemeDictionary(ResourceDictionary resources)
    {
        ArgumentNullException.ThrowIfNull(resources);
        for (var i = resources.MergedDictionaries.Count - 1; i >= 0; i--)
        {
            if (IsFluentSource(resources.MergedDictionaries[i].Source))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Tells whether the colors of a theme mode are the light ones.</summary>
    /// <param name="themeMode">The theme mode.</param>
    /// <returns>Whether the colors are light.</returns>
    private static bool GetUseLightColors(ThemeModeKind themeMode) => themeMode switch
    {
        ThemeModeKind.None or ThemeModeKind.Light => true,
        ThemeModeKind.System => IsSystemThemeLight(),
        _ => false,
    };

    /// <summary>Gets the theme mode that the Fluent dictionary of a resource dictionary stands for.</summary>
    /// <param name="resources">The resources.</param>
    /// <returns>The theme mode, <see cref="ThemeModeKind.None"/> without a Fluent dictionary.</returns>
    private static ThemeModeKind GetThemeModeFromResourceDictionary(ResourceDictionary resources)
    {
        var index = LastIndexOfFluentThemeDictionary(resources);
        return index == -1 ? ThemeModeKind.None : GetThemeModeFromSourceUri(resources.MergedDictionaries[index].Source);
    }

    /// <summary>Gets the theme mode that the source of a Fluent dictionary stands for.</summary>
    /// <param name="source">The source.</param>
    /// <returns>The theme mode.</returns>
    private static ThemeModeKind GetThemeModeFromSourceUri(Uri? source)
    {
        var text = source?.ToString();
        if (text is null)
        {
            return ThemeModeKind.None;
        }

        if (text.EndsWith(FluentLightDictionary, StringComparison.OrdinalIgnoreCase))
        {
            return ThemeModeKind.Light;
        }

        return text.EndsWith(FluentDarkDictionary, StringComparison.OrdinalIgnoreCase) ? ThemeModeKind.Dark : ThemeModeKind.System;
    }

    /// <summary>Replaces the last Fluent dictionary of a resource dictionary with a new one, or inserts it first.</summary>
    /// <param name="resources">The resources.</param>
    /// <param name="newDictionary">The new dictionary.</param>
    /// <param name="scope">The window whose resources these are, or null for the application resources.</param>
    private static void AddOrUpdateThemeResources(ResourceDictionary resources, ResourceDictionary newDictionary, FrameworkElement? scope)
    {
        var index = LastIndexOfFluentThemeDictionary(resources);
        if (index >= 0 && _synchronizing)
        {
            // The dictionary that the resources include is the one of the mode: it was merged by hand, and the collection is announcing it.
            return;
        }

        if (index >= 0 && ReferenceEquals(resources.MergedDictionaries[index], newDictionary))
        {
            // The dictionary of this state is merged already, so nothing changes and nothing needs to look anything up again.
            return;
        }

        var changedKeys = CollectReplacedKeys(index >= 0 ? resources.MergedDictionaries[index] : null, newDictionary);
        IgnoreWindowResourcesChange = true;
        var published = ResourceDictionary.SuppressPublication();
        try
        {
            if (index < 0)
            {
                resources.MergedDictionaries.Insert(0, newDictionary);
                return;
            }

            // The new dictionary is added after the old one and the old one is removed, so that no resource is unresolved in between.
            resources.MergedDictionaries.Insert(index + 1, newDictionary);
            resources.MergedDictionaries.RemoveAt(index);
        }
        finally
        {
            ResourceDictionary.RestorePublication(published);
            IgnoreWindowResourcesChange = false;
            ResourceDictionary.NotifyChanged(changedKeys, scope);
        }
    }

    /// <summary>Collects the keys of a dictionary that a mode replaces and of the dictionary that replaces it.</summary>
    /// <param name="replaced">The dictionary that leaves, or null when none does.</param>
    /// <param name="added">The dictionary that arrives.</param>
    /// <returns>The keys of both.</returns>
    private static HashSet<object> CollectReplacedKeys(ResourceDictionary? replaced, ResourceDictionary added)
    {
        // The old and the new dictionary of a mode hold almost the same keys, so one set with the room for the larger one is filled by both.
        var addedCount = CountKeys(added);
        var replacedCount = replaced is null ? 0 : CountKeys(replaced);
        HashSet<object> keys = [with(Math.Max(addedCount, replacedCount))];
        if (replaced is not null)
        {
            AddKeys(keys, replaced);
        }

        AddKeys(keys, added);
        return keys;
    }

    /// <summary>Adds the keys of a dictionary and of its merged dictionaries to a set.</summary>
    /// <param name="keys">The set.</param>
    /// <param name="dictionary">The dictionary.</param>
    private static void CollectKeys(HashSet<object> keys, ResourceDictionary dictionary)
    {
        // One growth of the set covers every dictionary of the tree, instead of one doubling after the other.
        _ = keys.EnsureCapacity(keys.Count + CountKeys(dictionary));
        AddKeys(keys, dictionary);
    }

    /// <summary>Counts the local keys of a dictionary and of its merged dictionaries.</summary>
    /// <param name="dictionary">The dictionary.</param>
    /// <returns>The number of keys, counting a key of two dictionaries twice.</returns>
    private static int CountKeys(ResourceDictionary dictionary)
    {
        var count = dictionary.Count;
        var merged = dictionary.MergedDictionaries;
        for (var index = 0; index < merged.Count; index++)
        {
            count += CountKeys(merged[index]);
        }

        return count;
    }

    /// <summary>Adds the local keys of a dictionary and of its merged dictionaries to a set that has the capacity.</summary>
    /// <param name="keys">The set.</param>
    /// <param name="dictionary">The dictionary.</param>
    private static void AddKeys(HashSet<object> keys, ResourceDictionary dictionary)
    {
        dictionary.AddLocalKeysTo(keys);
        var merged = dictionary.MergedDictionaries;
        for (var index = 0; index < merged.Count; index++)
        {
            AddKeys(keys, merged[index]);
        }
    }

    /// <summary>Reads the light preference from the registry on Windows and from the window color elsewhere.</summary>
    /// <returns>Whether the system theme is light.</returns>
    private static bool ReadSystemThemeLight()
    {
        if (OperatingSystem.IsWindows())
        {
            var value = Microsoft.Win32.Registry.GetValue(RegPersonalizeKeyPath, AppsUseLightTheme, null) as int?
                ?? Microsoft.Win32.Registry.GetValue(RegPersonalizeKeyPath, SystemUsesLightTheme, null) as int?;
            return value is not null && value != 0;
        }

        var color = SystemColors.WindowColor;
        var luminance = ((RedWeight * color.R) + (GreenWeight * color.G) + (BlueWeight * color.B)) / ChannelMaximum;
        return luminance >= LightLuminanceThreshold;
    }

    /// <summary>Attaches the handler that applies the theme again when the palette or the high contrast setting of the system changes.</summary>
    private static void SubscribeToSystemChanges()
    {
        if (_subscribedToSystemChanges)
        {
            return;
        }

        _subscribedToSystemChanges = true;
        SystemColorPalette.Changed += OnSystemPaletteChanged;
    }

    /// <summary>Applies the theme again on the dispatcher of the application after the system palette changed.</summary>
    /// <param name="sender">The palette.</param>
    /// <param name="e">The event data.</param>
    private static void OnSystemPaletteChanged(object? sender, EventArgs e)
    {
        var dispatcher = HostApplication?.Dispatcher;
        if (dispatcher is null)
        {
            return;
        }

        if (dispatcher.CheckAccess())
        {
            OnSystemThemeChanged();
            return;
        }

        _ = dispatcher.BeginInvoke(DispatcherPriority.Normal, OnSystemThemeChanged);
    }
}
