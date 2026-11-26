// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Themes/Fluent.Light.xaml, Fluent.Dark.xaml and Fluent.HC.xaml.
using System.Windows;

namespace Microsoft.Windows.Themes;

/// <summary>
/// Builds the theme dictionaries <c>Themes/Fluent.Light.xaml</c>, <c>Themes/Fluent.Dark.xaml</c> and <c>Themes/Fluent.HC.xaml</c> of WPF. Each is the
/// dictionary of <c>Themes/Fluent.xaml</c> with the entries of one of the color dictionaries of <c>Resources/Theme</c> added to it, as WPF generates
/// the XAML of these three from the other files (the entries it adds are the ones that a color dictionary holds, in the same notation). The
/// styles are generated once, in <see cref="FluentDictionary"/>, and the colors in the dictionaries of the palettes.
/// </summary>
internal static class FluentThemeDictionaries
{
    /// <summary>Creates the dictionary of the styles with the entries of a color dictionary added to it.</summary>
    /// <param name="createPalette">The method that creates the color dictionary.</param>
    /// <returns>The dictionary.</returns>
    internal static ResourceDictionary Compose(Func<ResourceDictionary> createPalette)
    {
        var dictionary = FluentDictionary.Create();
        var palette = createPalette();
        dictionary.BeginInit();
        foreach (var key in palette.Keys)
        {
            dictionary[key] = palette[key];
        }

        dictionary.EndInit();
        return dictionary;
    }
}
