// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Themes/Fluent.HC.xaml.
using System.Windows;

[assembly: ThemeDictionaryProvider(typeof(Microsoft.Windows.Themes.FluentHighContrastDictionary))]

namespace Microsoft.Windows.Themes;

/// <summary>The theme dictionary <c>Themes/Fluent.HC.xaml</c> of PresentationFramework.Fluent, which has the colors of the high contrast mode.</summary>
internal static class FluentHighContrastDictionary
{
    /// <summary>The resource name of the dictionary.</summary>
    internal const string ResourceName = "themes/fluent.hc";

    /// <summary>Initializes static members of the <see cref="FluentHighContrastDictionary"/> class: registers the dictionary.</summary>
    static FluentHighContrastDictionary()
    {
        SystemResources.RegisterThemeDictionary(FluentDictionary.AssemblyName, ResourceName, Create);
        ResourceDictionary.RegisterSource(new("/PresentationFramework.Fluent;component/Themes/Fluent.HC.xaml", UriKind.RelativeOrAbsolute), Create);
        ResourceDictionary.RegisterSource(new("/PresentationFramework.Fluent;component/themes/fluent.hc.xaml", UriKind.RelativeOrAbsolute), Create);
    }

    /// <summary>Creates the dictionary.</summary>
    /// <returns>The dictionary.</returns>
    internal static ResourceDictionary Create() => FluentThemeDictionaries.Compose(FluentHighContrastPaletteDictionary.Create);
}
