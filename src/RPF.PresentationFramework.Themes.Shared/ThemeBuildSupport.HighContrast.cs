// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Data;

namespace Microsoft.Windows.Themes;

/// <summary>The part of the build support of the generated theme dictionaries that reaches the internals of PresentationFramework.</summary>
internal static partial class ThemeBuildSupport
{
    /// <summary>Creates the binding to the high contrast setting that the triggers of the themes use, as {Binding Path=(SystemParameters.HighContrast)} does.</summary>
    /// <returns>The binding.</returns>
    internal static Binding HighContrastBinding() => SystemParametersProxy.CreateHighContrastBinding();
}
