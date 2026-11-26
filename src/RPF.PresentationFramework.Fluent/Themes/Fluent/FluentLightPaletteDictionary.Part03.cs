// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Resources/Theme/Light.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

/// <summary>Part 3 of the theme dictionary resources/theme/light: static methods that create its resources.</summary>
internal sealed partial class FluentLightPaletteDictionary
{
    /// <summary>Creates top level resource 124 of the dictionary (line 371 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create124()
    {
        var solidColorBrush1 = new SolidColorBrush();
        ThemeBuildSupport.SetResourceReference(solidColorBrush1, SolidColorBrush.ColorProperty, TextControlFillColorTransparent);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 281 of the dictionary (line 601 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create281()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("Transparent") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }
}
