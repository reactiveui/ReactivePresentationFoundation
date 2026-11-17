// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

/// <summary>The style of the Aero2 theme dictionary for <see cref="ToolTip"/> and the brushes of its colors.</summary>
internal static class ToolTipStyles
{
    /// <summary>The name of the border of the template.</summary>
    internal const string BorderName = "Border";

    /// <summary>The key of the background brush of a tool tip.</summary>
    internal const string BackgroundKey = "ǒ";

    /// <summary>The key of the border brush of a tool tip.</summary>
    internal const string BorderBrushKey = "Ǔ";

    /// <summary>The key of the text brush of a tool tip.</summary>
    internal const string ForegroundKey = "ǔ";

    /// <summary>The padding of a tool tip.</summary>
    private const string PaddingValue = "6,4";

    /// <summary>Gets the background of a tool tip.</summary>
    internal static SolidColorBrush BackgroundBrush { get; } = ThemeParts.CreateBrush("#FFF1F2F7");

    /// <summary>Gets the border of a tool tip.</summary>
    internal static SolidColorBrush BorderBrush { get; } = ThemeParts.CreateBrush("#FF767676");

    /// <summary>Gets the text color of a tool tip.</summary>
    internal static SolidColorBrush ForegroundBrush { get; } = ThemeParts.CreateBrush("#FF575757");

    /// <summary>Adds the brushes and the style to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add(BackgroundKey, BackgroundBrush);
        dictionary.Add(BorderBrushKey, BorderBrush);
        dictionary.Add(ForegroundKey, ForegroundBrush);
        dictionary.Add(typeof(ToolTip), CreateStyle());
    }

    /// <summary>Creates the style: the status font and colors of the system and a border around the content.</summary>
    /// <returns>The style.</returns>
    private static Style CreateStyle()
    {
        var style = new Style(typeof(ToolTip));
        style.Setters.Add(new Setter(Control.BackgroundProperty, BackgroundBrush));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, BorderBrush));
        style.Setters.Add(new Setter(Control.ForegroundProperty, ForegroundBrush));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.PaddingProperty, ThemeParts.ParseThickness(PaddingValue)));
        style.Setters.Add(new Setter(Control.FontFamilyProperty, new DynamicResourceExtension(SystemFonts.StatusFontFamilyKey)));
        style.Setters.Add(new Setter(Control.FontSizeProperty, new DynamicResourceExtension(SystemFonts.StatusFontSizeKey)));
        style.Setters.Add(new Setter(Control.FontStyleProperty, new DynamicResourceExtension(SystemFonts.StatusFontStyleKey)));
        style.Setters.Add(new Setter(Control.FontWeightProperty, new DynamicResourceExtension(SystemFonts.StatusFontWeightKey)));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(ToolTip.HasDropShadowProperty, false));
        style.Setters.Add(new Setter(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled));
        style.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateTemplate()));
        return style;
    }

    /// <summary>Creates the template: a border around a content presenter that takes the padding as its margin.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTemplate()
    {
        var border = new FrameworkElementFactory(typeof(Border), BorderName);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        ThemeParts.TemplateBind(presenter, FrameworkElement.MarginProperty, Control.PaddingProperty);
        ThemeParts.TemplateBind(presenter, FrameworkElement.HorizontalAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        ThemeParts.TemplateBind(presenter, FrameworkElement.VerticalAlignmentProperty, Control.VerticalContentAlignmentProperty);
        ThemeParts.TemplateBind(presenter, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        border.AppendChild(presenter);
        return new(typeof(ToolTip)) { VisualTree = border };
    }
}
