// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Resources/Theme/HC.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;

[assembly: ThemeDictionaryProvider(typeof(Microsoft.Windows.Themes.FluentHighContrastPaletteDictionary))]

namespace Microsoft.Windows.Themes;

/// <summary>The theme dictionary resources/theme/hc of PresentationFramework.Fluent, built in code from HC.xaml.</summary>
internal sealed partial class FluentHighContrastPaletteDictionary
{
    /// <summary>The name of the assembly that holds the dictionary.</summary>
    internal const string AssemblyName = "PresentationFramework.Fluent";

    /// <summary>The resource name of the dictionary.</summary>
    internal const string ResourceName = "resources/theme/hc";

    /// <summary>The dictionary that is being built.</summary>
    private readonly ResourceDictionary _resources = new();

    /// <summary>Initializes static members of the <see cref="FluentHighContrastPaletteDictionary"/> class: registers the dictionary and the element types its templates create.</summary>
    static FluentHighContrastPaletteDictionary()
    {
        SystemResources.RegisterThemeDictionary(AssemblyName, ResourceName, Create);
        ResourceDictionary.RegisterSource(new("/PresentationFramework.Fluent;component/Resources/Theme/HC.xaml", UriKind.RelativeOrAbsolute), Create);
        ResourceDictionary.RegisterSource(new("/PresentationFramework.Fluent;component/resources/theme/hc.xaml", UriKind.RelativeOrAbsolute), Create);
    }

    /// <summary>Builds the dictionary in one initialization phase, as BAML does, so that consumers hear of it once.</summary>
    /// <returns>The dictionary.</returns>
    internal static ResourceDictionary Create() => new FluentHighContrastPaletteDictionary().Build();

    /// <summary>Adds every top level resource of the XAML file to the dictionary.</summary>
    /// <returns>The dictionary.</returns>
    private ResourceDictionary Build()
    {
        _resources.BeginInit();
        Build518();
        Build519();
        Build520();
        Build521();
        Build522();
        Build523();
        Build524();
        Build525();
        Build526();
        Build527();
        Build528();
        Build529();
        Build530();
        Build531();
        Build532();
        Build533();
        Build534();
        Build535();
        Build536();
        Build537();
        Build538();
        Build539();
        Build540();
        Build541();
        Build542();
        Build543();
        _resources.EndInit();
        return _resources;
    }
}
