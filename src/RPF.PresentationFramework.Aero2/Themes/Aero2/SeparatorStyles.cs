// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;

namespace Microsoft.Windows.Themes;

/// <summary>The style of the Aero2 theme dictionary for <see cref="Separator"/>: a one pixel high line.</summary>
internal static class SeparatorStyles
{
    /// <summary>The margin of a separator.</summary>
    private const string SeparatorMargin = "0,2,0,2";

    /// <summary>The height of the line of a separator.</summary>
    private const double LineHeight = 1;

    /// <summary>Adds the style to the theme dictionary, with the key of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        var style = new Style(typeof(Separator));
        style.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey)));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(SeparatorMargin)));
        style.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border.SetValue(FrameworkElement.HeightProperty, LineHeight);
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(Separator)) { VisualTree = border }));
        dictionary.Add(typeof(Separator), style);
    }
}
