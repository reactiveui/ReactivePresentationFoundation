// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Themes/Fluent.Light.xaml.
using System.Windows;

[assembly: ThemeDictionaryProvider(typeof(Microsoft.Windows.Themes.FluentLightDictionary))]

namespace Microsoft.Windows.Themes;

/// <summary>The theme dictionary <c>Themes/Fluent.Light.xaml</c> of PresentationFramework.Fluent, which has the light colors.</summary>
internal static class FluentLightDictionary
{
    /// <summary>The resource name of the dictionary.</summary>
    internal const string ResourceName = "themes/fluent.light";

    /// <summary>Initializes static members of the <see cref="FluentLightDictionary"/> class: registers the dictionary.</summary>
    static FluentLightDictionary()
    {
        SystemResources.RegisterThemeDictionary(FluentDictionary.AssemblyName, ResourceName, Create);
        ResourceDictionary.RegisterSource(new("/PresentationFramework.Fluent;component/Themes/Fluent.Light.xaml", UriKind.RelativeOrAbsolute), Create);
        ResourceDictionary.RegisterSource(new("/PresentationFramework.Fluent;component/themes/fluent.light.xaml", UriKind.RelativeOrAbsolute), Create);
    }

    /// <summary>Creates the dictionary.</summary>
    /// <returns>The dictionary.</returns>
    internal static ResourceDictionary Create() => FluentThemeDictionaries.Compose(FluentLightPaletteDictionary.Create);
}
