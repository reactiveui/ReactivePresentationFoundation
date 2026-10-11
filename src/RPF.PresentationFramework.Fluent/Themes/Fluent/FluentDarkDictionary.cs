// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Themes/Fluent.Dark.xaml.
using System.Windows;

[assembly: ThemeDictionaryProvider(typeof(Microsoft.Windows.Themes.FluentDarkDictionary))]

namespace Microsoft.Windows.Themes;

/// <summary>The theme dictionary <c>Themes/Fluent.Dark.xaml</c> of PresentationFramework.Fluent, which has the dark colors.</summary>
internal static class FluentDarkDictionary
{
    /// <summary>The resource name of the dictionary.</summary>
    internal const string ResourceName = "themes/fluent.dark";

    /// <summary>Initializes static members of the <see cref="FluentDarkDictionary"/> class: registers the dictionary.</summary>
    static FluentDarkDictionary()
    {
        SystemResources.RegisterThemeDictionary(FluentDictionary.AssemblyName, ResourceName, Create);
        ResourceDictionary.RegisterSource(new("/PresentationFramework.Fluent;component/Themes/Fluent.Dark.xaml", UriKind.RelativeOrAbsolute), Create);
        ResourceDictionary.RegisterSource(new("/PresentationFramework.Fluent;component/themes/fluent.dark.xaml", UriKind.RelativeOrAbsolute), Create);
    }

    /// <summary>Creates the dictionary.</summary>
    /// <returns>The dictionary.</returns>
    internal static ResourceDictionary Create() => FluentThemeDictionaries.Compose(FluentDarkPaletteDictionary.Create);
}
