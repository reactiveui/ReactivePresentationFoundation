// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

/// <summary>
/// The styles of the Aero2 theme dictionary for the separators, buttons, toggle buttons, check boxes and radio buttons of a
/// <see cref="ToolBar"/>, keyed by the style keys of the tool bar.
/// </summary>
internal static class ToolBarItemStyles
{
    /// <summary>The padding of a button of a tool bar.</summary>
    private const double ButtonPadding = 2;

    /// <summary>The margin of a separator of a tool bar.</summary>
    private const double SeparatorMargin = 2;

    /// <summary>Adds the styles to the theme dictionary, with the keys of the tool bar.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add(ToolBar.SeparatorStyleKey, CreateSeparatorStyle(dictionary));
        dictionary.Add(ToolBar.ButtonStyleKey, CreateButtonStyle(dictionary));
        var toggle = CreateToggleButtonStyle(dictionary);
        dictionary.Add(ToolBar.ToggleButtonStyleKey, toggle);
        dictionary.Add(ToolBar.CheckBoxStyleKey, new Style(typeof(CheckBox), toggle));
        dictionary.Add(ToolBar.RadioButtonStyleKey, new Style(typeof(RadioButton), toggle));
    }

    /// <summary>Creates the style of a separator: a line in the color of the tool bar separators.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The style.</returns>
    private static Style CreateSeparatorStyle(ResourceDictionary dictionary)
    {
        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var style = new Style(typeof(Separator));
        style.Setters.Add(new Setter(Control.BackgroundProperty, dictionary[ToolBarStyles.SeparatorKey]));
        style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 1.0));
        style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 1.0));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(SeparatorMargin)));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(Separator)) { VisualTree = border }));
        style.Seal();
        return style;
    }

    /// <summary>Adds the setters that the styles of the buttons of a tool bar share.</summary>
    /// <param name="style">The style.</param>
    private static void AddButtonSetters(Style style)
    {
        style.Setters.Add(new Setter(Control.ForegroundProperty, ThemeParts.ControlTextBrush));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(ButtonPadding)));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
    }

    /// <summary>Creates the border and the presenter of the template of a button of a tool bar.</summary>
    /// <param name="name">The name of the border, or null.</param>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateButtonBorder(string? name)
    {
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        ThemeParts.TemplateBind(presenter, FrameworkElement.HorizontalAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        ThemeParts.TemplateBind(presenter, FrameworkElement.VerticalAlignmentProperty, Control.VerticalContentAlignmentProperty);
        ThemeParts.TemplateBind(presenter, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        var border = new FrameworkElementFactory(typeof(Border), name);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(border, Border.PaddingProperty, Control.PaddingProperty);
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border.AppendChild(presenter);
        return border;
    }

    /// <summary>Creates the trigger that grays the foreground of a disabled item.</summary>
    /// <returns>The trigger.</returns>
    private static Trigger CreateDisabledTrigger() =>
        ThemeParts.CreateTrigger(UIElement.IsEnabledProperty, false, new Setter(Control.ForegroundProperty, ToolBarStyles.System(SystemColors.GrayTextBrushKey)));

    /// <summary>Creates the style of a button: no chrome until the mouse, the keyboard or a press gives its border a color and a background.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The style.</returns>
    private static Style CreateButtonStyle(ResourceDictionary dictionary)
    {
        var style = new Style(typeof(Button));
        AddButtonSetters(style);
        var template = new ControlTemplate(typeof(Button)) { VisualTree = CreateButtonBorder(ToolBarStyles.BorderName) };
        template.Triggers.Add(ToolBarStyles.CreateStateTrigger(UIElement.IsMouseOverProperty, ToolBarStyles.HoverBorderKey, ToolBarStyles.HoverBackgroundKey, dictionary, ToolBarStyles.BorderName));
        template.Triggers.Add(ToolBarStyles.CreateStateTrigger(
            UIElement.IsKeyboardFocusedProperty,
            ToolBarStyles.HoverBorderKey,
            ToolBarStyles.HoverBackgroundKey,
            dictionary,
            ToolBarStyles.BorderName));
        template.Triggers.Add(ToolBarStyles.CreateStateTrigger(ButtonBase.IsPressedProperty, ToolBarStyles.PressedBorderKey, ToolBarStyles.PressedBackgroundKey, dictionary, ToolBarStyles.BorderName));
        template.Triggers.Add(CreateDisabledTrigger());
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        style.Seal();
        return style;
    }

    /// <summary>Creates the style of a toggle button, whose states set the border and the background of the button itself.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The style.</returns>
    private static Style CreateToggleButtonStyle(ResourceDictionary dictionary)
    {
        var style = new Style(typeof(ToggleButton));
        AddButtonSetters(style);
        var template = new ControlTemplate(typeof(ToggleButton)) { VisualTree = CreateButtonBorder(null) };
        template.Triggers.Add(ToolBarStyles.CreateStateTrigger(ToggleButton.IsCheckedProperty, ToolBarStyles.HoverBorderKey, ToolBarStyles.CheckedBackgroundKey, dictionary, null));
        template.Triggers.Add(ToolBarStyles.CreateStateTrigger(UIElement.IsMouseOverProperty, ToolBarStyles.HoverBorderKey, ToolBarStyles.HoverBackgroundKey, dictionary, null));
        template.Triggers.Add(ToolBarStyles.CreateStateTrigger(UIElement.IsKeyboardFocusedProperty, ToolBarStyles.HoverBorderKey, ToolBarStyles.HoverBackgroundKey, dictionary, null));
        template.Triggers.Add(CreateCheckedTrigger(UIElement.IsMouseOverProperty, dictionary));
        template.Triggers.Add(CreateCheckedTrigger(UIElement.IsKeyboardFocusedProperty, dictionary));
        template.Triggers.Add(ToolBarStyles.CreateStateTrigger(ButtonBase.IsPressedProperty, ToolBarStyles.PressedBorderKey, ToolBarStyles.PressedBackgroundKey, dictionary, null));
        template.Triggers.Add(CreateDisabledTrigger());
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        style.Seal();
        return style;
    }

    /// <summary>Creates the trigger of a toggle button that is checked and has the mouse or the keyboard focus.</summary>
    /// <param name="property">The property of the mouse or the keyboard.</param>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The trigger.</returns>
    private static MultiTrigger CreateCheckedTrigger(DependencyProperty property, ResourceDictionary dictionary) =>
        ThemeParts.CreateMultiTrigger(
            [new(property, true), new(ToggleButton.IsCheckedProperty, true)],
            new Setter(Control.BorderBrushProperty, dictionary[ToolBarStyles.PressedBorderKey]),
            new Setter(Control.BackgroundProperty, dictionary[ToolBarStyles.PressedBackgroundKey]));
}
