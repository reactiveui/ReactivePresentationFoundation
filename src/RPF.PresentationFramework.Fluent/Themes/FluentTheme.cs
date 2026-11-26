// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace RPF.Themes;

/// <summary>Makes the Fluent theme part of a Native AOT application. This type is an RPF addition to WPF.</summary>
public static class FluentTheme
{
    /// <summary>
    /// Registers the theme dictionaries of this assembly. The call is a static reference that keeps the assembly in a Native AOT executable;
    /// the module initializers of the assembly register the dictionaries too, once the assembly is part of the application.
    /// </summary>
    public static void Register()
    {
        RuntimeHelpers.RunClassConstructor(typeof(Microsoft.Windows.Themes.FluentDictionary).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(Microsoft.Windows.Themes.FluentLightPaletteDictionary).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(Microsoft.Windows.Themes.FluentDarkPaletteDictionary).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(Microsoft.Windows.Themes.FluentHighContrastPaletteDictionary).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(Microsoft.Windows.Themes.FluentLightDictionary).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(Microsoft.Windows.Themes.FluentDarkDictionary).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(Microsoft.Windows.Themes.FluentHighContrastDictionary).TypeHandle);
    }
}
