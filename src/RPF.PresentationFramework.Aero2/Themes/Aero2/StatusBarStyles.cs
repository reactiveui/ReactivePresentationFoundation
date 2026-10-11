// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

/// <summary>The styles of the Aero2 theme dictionary for <see cref="StatusBar"/> and <see cref="StatusBarItem"/>, and the style of its separators.</summary>
internal static class StatusBarStyles
{
    /// <summary>The color of the background of a status bar.</summary>
    private const string BarBackground = "#FFF1EDED";

    /// <summary>The padding of a status bar item.</summary>
    private const double ItemPadding = 3;

    /// <summary>The margin of a separator of a status bar.</summary>
    private const double SeparatorMargin = 2;

    /// <summary>Adds the styles to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add(typeof(StatusBar), CreateBarStyle());
        dictionary.Add(StatusBar.SeparatorStyleKey, CreateSeparatorStyle());
        dictionary.Add(typeof(StatusBarItem), CreateItemStyle());
    }

    /// <summary>Creates the style of a status bar: the status font of the system and a border around the items.</summary>
    /// <returns>The style.</returns>
    private static Style CreateBarStyle()
    {
        var style = new Style(typeof(StatusBar));
        style.Setters.Add(new Setter(Control.BackgroundProperty, ThemeParts.CreateBrush(BarBackground)));
        style.Setters.Add(new Setter(Control.ForegroundProperty, ThemeParts.ControlTextBrush));
        style.Setters.Add(new Setter(Control.FontFamilyProperty, new DynamicResourceExtension(SystemFonts.StatusFontFamilyKey)));
        style.Setters.Add(new Setter(Control.FontSizeProperty, new DynamicResourceExtension(SystemFonts.StatusFontSizeKey)));
        style.Setters.Add(new Setter(Control.FontStyleProperty, new DynamicResourceExtension(SystemFonts.StatusFontStyleKey)));
        style.Setters.Add(new Setter(Control.FontWeightProperty, new DynamicResourceExtension(SystemFonts.StatusFontWeightKey)));
        var border = ThemeParts.CreateContentBorder();
        var items = new FrameworkElementFactory(typeof(ItemsPresenter));
        ThemeParts.TemplateBind(items, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        border.AppendChild(items);
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(StatusBar)) { VisualTree = border }));
        return style;
    }

    /// <summary>Creates the style of the separators of a status bar: a line of the dark color of the system.</summary>
    /// <returns>The style.</returns>
    private static Style CreateSeparatorStyle()
    {
        var style = new Style(typeof(Separator));
        style.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlDarkDarkBrushKey)));
        style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 1.0));
        style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 1.0));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(SeparatorMargin)));
        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(Separator)) { VisualTree = border }));
        return style;
    }

    /// <summary>Creates the style of a status bar item: its content in a border with padding, in the gray text color while it is disabled.</summary>
    /// <returns>The style.</returns>
    private static Style CreateItemStyle()
    {
        var style = new Style(typeof(StatusBarItem));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(ItemPadding)));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var border = ThemeParts.CreateContentBorder();
        border.AppendChild(ThemeParts.CreateAlignedPresenter());
        var template = new ControlTemplate(typeof(StatusBarItem)) { VisualTree = border };
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsEnabledProperty,
            false,
            new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey))));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }
}
