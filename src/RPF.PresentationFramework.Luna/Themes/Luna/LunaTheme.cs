// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace RPF.Themes;

/// <summary>Makes the Luna theme, in its three colors, part of a Native AOT application. This type is an RPF addition to WPF.</summary>
public static class LunaTheme
{
    /// <summary>
    /// Registers the theme dictionaries of this assembly. The call is a static reference that keeps the assembly in a Native AOT executable;
    /// the module initializers of the assembly register the dictionaries too, once the assembly is part of the application.
    /// </summary>
    public static void Register()
    {
        RuntimeHelpers.RunClassConstructor(typeof(Microsoft.Windows.Themes.LunaNormalColorDictionary).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(Microsoft.Windows.Themes.LunaHomesteadDictionary).TypeHandle);
        RuntimeHelpers.RunClassConstructor(typeof(Microsoft.Windows.Themes.LunaMetallicDictionary).TypeHandle);
    }
}
