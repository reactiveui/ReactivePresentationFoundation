// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Data;

namespace Microsoft.Windows.Themes;

/// <summary>The part of the build support that reaches the internals of PresentationFramework, which the theme assemblies see directly, through reflection.</summary>
internal static partial class ThemeBuildSupport
{
    /// <summary>The internal type that mirrors the system parameters for the triggers of the default styles.</summary>
    private const string ProxyType = "System.Windows.SystemParametersProxy";

    /// <summary>The name of the method that creates the binding to the high contrast setting.</summary>
    private const string BindingMethod = "CreateHighContrastBinding";

    /// <summary>Creates the binding to the high contrast setting that the triggers of the themes use.</summary>
    /// <returns>The binding.</returns>
    internal static Binding HighContrastBinding() => (Binding)typeof(FrameworkElement).Assembly.GetType(ProxyType, throwOnError: true)!
        .GetMethod(BindingMethod, BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, null)!;
}
