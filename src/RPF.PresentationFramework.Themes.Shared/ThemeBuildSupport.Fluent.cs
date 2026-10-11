// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace Microsoft.Windows.Themes;

/// <summary>Support of the generated dictionary of the Fluent theme: resource references of freezables and the static values the XAML binds to.</summary>
internal static partial class ThemeBuildSupport
{
    /// <summary>The first build of Windows 11.</summary>
    private const int Windows11Build = 22_000;

    /// <summary>The major version of Windows 10 and Windows 11.</summary>
    private const int WindowsMajorVersion = 10;

    /// <summary>The name of the switch that turns the window backdrop of the Fluent theme off.</summary>
    private const string DisableBackdropSwitch = "Switch.System.Windows.Appearance.DisableFluentThemeWindowBackdrop";

    /// <summary>Makes a property of an object that is not an element refer to a resource, as a DynamicResource of the XAML does for a color of a brush.</summary>
    /// <param name="target">The object.</param>
    /// <param name="property">The property.</param>
    /// <param name="resourceKey">The key of the resource.</param>
    internal static void SetResourceReference(DependencyObject target, DependencyProperty property, object resourceKey) =>
        target.SetValue(property, new DynamicResourceExtension(resourceKey).ProvideValue(null!));

    /// <summary>Gets whether the operating system is Windows 11 or newer, which the window style of the theme reads to draw a backdrop.</summary>
    /// <returns>Whether the system is Windows 11 or newer.</returns>
    internal static bool IsWindows11OrNewer() => OperatingSystem.IsWindowsVersionAtLeast(WindowsMajorVersion, 0, Windows11Build);

    /// <summary>Gets whether the application turned the window backdrop of the Fluent theme off.</summary>
    /// <returns>Whether the switch is set.</returns>
    internal static bool DisableFluentThemeWindowBackdrop() => AppContext.TryGetSwitch(DisableBackdropSwitch, out var disabled) && disabled;
}
