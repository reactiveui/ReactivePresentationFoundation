// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Themes.Tests;

/// <summary>
/// Reaches the experimental theme mode of PresentationFramework and its theme manager by reflection: a test cannot name the experimental
/// <c>ThemeMode</c> type without suppressing its diagnostic, and the theme manager is internal.
/// </summary>
internal static class FluentThemeAccess
{
    /// <summary>The name of the property of an application or window that holds the theme mode.</summary>
    private const string ThemeModeProperty = "ThemeMode";

    /// <summary>The assembly of the framework.</summary>
    private static readonly Assembly Framework = typeof(FrameworkElement).Assembly;

    /// <summary>The type of a theme mode.</summary>
    private static readonly Type ThemeModeType = Framework.GetType("System.Windows.ThemeMode", throwOnError: true)!;

    /// <summary>The theme manager.</summary>
    private static readonly Type ThemeManagerType = Framework.GetType("System.Windows.ThemeManager", throwOnError: true)!;

    /// <summary>Gets one of the predefined theme modes.</summary>
    /// <param name="name">The name: None, Light, Dark or System.</param>
    /// <returns>The theme mode, boxed.</returns>
    internal static object Mode(string name) => ThemeModeType.GetProperty(name, BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;

    /// <summary>Gets a theme mode with any value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The theme mode, boxed.</returns>
    internal static object CustomMode(string value) => Activator.CreateInstance(ThemeModeType, value)!;

    /// <summary>Sets the theme mode of an application.</summary>
    /// <param name="application">The application.</param>
    /// <param name="mode">The theme mode, boxed.</param>
    internal static void SetMode(Application application, object mode) => Set(typeof(Application), application, mode);

    /// <summary>Sets the theme mode of a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="mode">The theme mode, boxed.</param>
    internal static void SetMode(Window window, object mode) => Set(typeof(Window), window, mode);

    /// <summary>Gets the value of the theme mode of an application.</summary>
    /// <param name="application">The application.</param>
    /// <returns>The value: None, Light, Dark or System.</returns>
    internal static string GetMode(Application application) => ValueOf(typeof(Application).GetProperty(ThemeModeProperty)!.GetValue(application)!);

    /// <summary>Gets the value of the theme mode of a window.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The value: None, Light, Dark or System.</returns>
    internal static string GetMode(Window window) => ValueOf(typeof(Window).GetProperty(ThemeModeProperty)!.GetValue(window)!);

    /// <summary>Sets the source that tells whether the system theme is light, and applies the theme again.</summary>
    /// <param name="isLight">The answer of the system, or null to read the system again.</param>
    internal static void SetSystemTheme(bool? isLight)
    {
        var property = ThemeManagerType.GetProperty("SystemThemeLightSource", BindingFlags.Static | BindingFlags.NonPublic)!;
        property.SetValue(null, isLight is { } light ? new Func<bool>(() => light) : null);
    }

    /// <summary>Applies the theme again, as the system does when its theme changed.</summary>
    internal static void NotifySystemThemeChanged() => _ = ThemeManagerType.GetMethod("OnSystemThemeChanged", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, null);

    /// <summary>Applies the style and the appearance of the theme to a window, as the theme manager does when a window gets its native window.</summary>
    /// <param name="window">The window.</param>
    internal static void ApplyStyle(Window window) =>
        _ = ThemeManagerType.GetMethod("ApplyStyleOnWindow", BindingFlags.Static | BindingFlags.NonPublic, [typeof(Window)])!.Invoke(null, [window]);

    /// <summary>Publishes an application as the current one, as the host does after its construction.</summary>
    /// <param name="application">The application.</param>
    internal static void Activate(Application application) => RPF.Presentation.PresentationRuntime.ActivateApplication(application);

    /// <summary>Registers a window with an application, as showing the window does.</summary>
    /// <param name="application">The application.</param>
    /// <param name="window">The window.</param>
    internal static void Register(Application application, Window window) =>
        _ = typeof(Application).GetMethod("RegisterWindow", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(application, [window]);

    /// <summary>Sets the handlers of the platform that set the backdrop and the dark mode of a window.</summary>
    /// <param name="backdrop">The handler of the backdrop, which takes the window and the name of the backdrop type; null removes it.</param>
    /// <param name="support">The handler that tells whether a backdrop is supported; null removes it.</param>
    /// <param name="darkMode">The handler of the dark mode; null removes it.</param>
    internal static void SetPlatform(Func<Window, string, bool>? backdrop, Func<string, bool>? support, Func<Window, bool, bool>? darkMode)
    {
        var manager = Framework.GetType("System.Windows.Appearance.WindowBackdropManager", throwOnError: true)!;
        manager.GetProperty("BackdropHandler", BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null, backdrop);
        manager.GetProperty("BackdropSupport", BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null, support);
        manager.GetProperty("DarkModeHandler", BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null, darkMode);
    }

    /// <summary>Gets how many times an element resolved its resources again.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The count.</returns>
    internal static int RefreshCount(FrameworkElement element) =>
        (int)typeof(FrameworkElement).GetProperty("ResourceRefreshCount", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(element)!;

    /// <summary>Gets how many theme dictionaries the cache of an application built.</summary>
    /// <param name="application">The application.</param>
    /// <returns>The count.</returns>
    internal static int ThemeBuilds(Application application)
    {
        var cache = typeof(Application).GetProperty("ThemeDictionaries", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(application)!;
        return (int)cache.GetType().GetProperty("Builds", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(cache)!;
    }

    /// <summary>Sets the theme mode property of an object.</summary>
    /// <param name="owner">The type that declares the property.</param>
    /// <param name="instance">The object.</param>
    /// <param name="mode">The theme mode, boxed.</param>
    private static void Set(Type owner, object instance, object mode)
    {
        try
        {
            owner.GetProperty(ThemeModeProperty)!.SetValue(instance, mode);
        }
        catch (TargetInvocationException error) when (error.InnerException is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error.InnerException).Throw();
        }
    }

    /// <summary>Gets the value of a theme mode.</summary>
    /// <param name="mode">The theme mode, boxed.</param>
    /// <returns>The value.</returns>
    private static string ValueOf(object mode) => (string)ThemeModeType.GetProperty("Value")!.GetValue(mode)!;
}
