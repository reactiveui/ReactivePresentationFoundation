// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

/// <summary>
/// The styles of the Aero2 theme dictionary for <see cref="TextBoxBase"/>, <see cref="TextBox"/> and
/// <see cref="PasswordBox"/>: a border around a scroll viewer that hosts the text, with the brushes of the mouse over and keyboard focus states.
/// </summary>
internal static class TextBoxStyles
{
    /// <summary>The name of the border of the templates.</summary>
    internal const string BorderName = "border";

    /// <summary>The name of the scroll viewer that hosts the text.</summary>
    internal const string ContentHostName = "PART_ContentHost";

    /// <summary>The opacity of a disabled text box.</summary>
    internal const double DisabledOpacity = 0.56;

    /// <summary>The character that conceals the password.</summary>
    private const char PasswordChar = '●';

    /// <summary>Adds the styles to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        var border = ThemeParts.CreateBrush("#FFABAdB3");
        var hover = ThemeParts.CreateBrush("#FF7EB4EA");
        var focused = ThemeParts.CreateBrush("#FF569DE5");
        dictionary.Add("ƶ", border);
        dictionary.Add("Ʒ", hover);
        dictionary.Add("Ƹ", focused);
        var baseStyle = new Style(typeof(TextBoxBase));
        AddCommonSetters(baseStyle, border);
        baseStyle.Setters.Add(new Setter(Control.TemplateProperty, CreateTemplate(typeof(TextBoxBase), hover, focused)));
        AddSelectionTrigger(
            baseStyle,
            TextBoxBase.IsInactiveSelectionHighlightEnabledProperty,
            TextBoxBase.IsSelectionActiveProperty,
            TextBoxBase.SelectionBrushProperty,
            TextBoxBase.SelectionTextBrushProperty);
        dictionary.Add(typeof(TextBoxBase), baseStyle);
        dictionary.Add(typeof(TextBox), new Style(typeof(TextBox), baseStyle));
        var password = new Style(typeof(PasswordBox));
        password.Setters.Add(new Setter(PasswordBox.PasswordCharProperty, PasswordChar));
        AddCommonSetters(password, border);
        password.Setters.Add(new Setter(Control.TemplateProperty, CreateTemplate(typeof(PasswordBox), hover, focused)));
        AddSelectionTrigger(
            password,
            PasswordBox.IsInactiveSelectionHighlightEnabledProperty,
            PasswordBox.IsSelectionActiveProperty,
            PasswordBox.SelectionBrushProperty,
            PasswordBox.SelectionTextBrushProperty);
        dictionary.Add(typeof(PasswordBox), password);
    }

    /// <summary>Adds the setters that the styles of the text boxes have in common.</summary>
    /// <param name="style">The style.</param>
    /// <param name="border">The border brush.</param>
    private static void AddCommonSetters(Style style, Brush border)
    {
        style.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, border));
        style.Setters.Add(new Setter(Control.ForegroundProperty, ThemeParts.ControlTextBrush));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.None));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(UIElement.AllowDropProperty, true));
        style.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
    }

    /// <summary>
    /// Adds the trigger that gives an inactive selection its colors. The trigger that WPF adds for the colors of a selection that is not drawn
    /// by an adorner is left out: RPF has no such switch, and the default of the switch makes that trigger inactive.
    /// </summary>
    /// <param name="style">The style.</param>
    /// <param name="enabled">The property that tells whether an inactive selection is highlighted, of the control the style is for.</param>
    /// <param name="active">The property that tells whether the selection is active.</param>
    /// <param name="selection">The property of the brush of the selection.</param>
    /// <param name="selectionText">The property of the brush of the selected text.</param>
    private static void AddSelectionTrigger(Style style, DependencyProperty enabled, DependencyProperty active, DependencyProperty selection, DependencyProperty selectionText) =>
        style.Triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(enabled, true), new(active, false)],
            new Setter(selection, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightBrushKey)),
            new Setter(selectionText, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightTextBrushKey))));

    /// <summary>Creates the template of a text box: the border around the scroll viewer that hosts the text.</summary>
    /// <param name="targetType">The type of the control.</param>
    /// <param name="hover">The border brush of the mouse over state.</param>
    /// <param name="focused">The border brush of the keyboard focus state.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTemplate(Type targetType, Brush hover, Brush focused)
    {
        var host = new FrameworkElementFactory(typeof(ScrollViewer), ContentHostName);
        host.SetValue(UIElement.FocusableProperty, false);
        host.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        host.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        var border = new FrameworkElementFactory(typeof(Border), BorderName);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border.AppendChild(host);
        var template = new ControlTemplate(targetType) { VisualTree = border };
        template.Triggers.Add(ThemeParts.CreateTrigger(UIElement.IsEnabledProperty, false, new Setter(UIElement.OpacityProperty, DisabledOpacity, BorderName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(UIElement.IsMouseOverProperty, true, new Setter(Border.BorderBrushProperty, hover, BorderName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(UIElement.IsKeyboardFocusedProperty, true, new Setter(Border.BorderBrushProperty, focused, BorderName)));
        return template;
    }
}
