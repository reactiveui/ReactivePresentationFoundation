// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.ThemedControlsAot;

/// <summary>Makes the theme assemblies part of the executable, as an application does that uses no other type of them.</summary>
public static class ThemeSetup
{
    /// <summary>Registers the Aero2 and Fluent themes, which keep their assemblies in the Native AOT executable.</summary>
    [Before(Assembly)]
    public static void RegisterThemes()
    {
        Themes.Aero2Theme.Register();
        Themes.FluentTheme.Register();
    }
}
