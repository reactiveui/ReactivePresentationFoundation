// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

/// <summary>
/// The styles of the Aero2 theme dictionary for <see cref="Button"/>, <see cref="ToggleButton"/> and <see cref="RepeatButton"/>, which are
/// all based on one button style, and the brushes of their states.
/// </summary>
internal static class ButtonStyles
{
    /// <summary>The key of the shared button style (BaseButtonStyle in the theme sources).</summary>
    internal const string BaseButtonStyleKey = "Ü";

    /// <summary>The name of the border of the template.</summary>
    internal const string BorderName = "border";

    /// <summary>Gets the background of a button (Button.Static.Background).</summary>
    internal static SolidColorBrush StaticBackground { get; } = ThemeParts.CreateBrush("#FFDDDDDD");

    /// <summary>Gets the border of a button (Button.Static.Border).</summary>
    internal static SolidColorBrush StaticBorder { get; } = ThemeParts.CreateBrush("#FF707070");

    /// <summary>Gets the background of a button under the mouse (Button.MouseOver.Background).</summary>
    internal static SolidColorBrush MouseOverBackground { get; } = ThemeParts.CreateBrush("#FFBEE6FD");

    /// <summary>Gets the border of a button under the mouse (Button.MouseOver.Border).</summary>
    internal static SolidColorBrush MouseOverBorder { get; } = ThemeParts.CreateBrush("#FF3C7FB1");

    /// <summary>Gets the background of a pressed button (Button.Pressed.Background).</summary>
    internal static SolidColorBrush PressedBackground { get; } = ThemeParts.CreateBrush("#FFC4E5F6");

    /// <summary>Gets the border of a pressed button (Button.Pressed.Border).</summary>
    internal static SolidColorBrush PressedBorder { get; } = ThemeParts.CreateBrush("#FF2C628B");

    /// <summary>Gets the background of a checked toggle button (Button.Checked.Background).</summary>
    internal static SolidColorBrush CheckedBackground { get; } = ThemeParts.CreateBrush("#FFBCDDEE");

    /// <summary>Gets the border of a checked toggle button (Button.Checked.Border).</summary>
    internal static SolidColorBrush CheckedBorder { get; } = ThemeParts.CreateBrush("#FF245A83");

    /// <summary>Gets the background of a disabled button (Button.Disabled.Background).</summary>
    internal static SolidColorBrush DisabledBackground { get; } = ThemeParts.CreateBrush("#FFF4F4F4");

    /// <summary>Gets the border of a disabled button (Button.Disabled.Border).</summary>
    internal static SolidColorBrush DisabledBorder { get; } = ThemeParts.CreateBrush("#FFADB2B5");

    /// <summary>Gets the text color of a disabled button (Button.Disabled.Foreground).</summary>
    internal static SolidColorBrush DisabledForeground { get; } = ThemeParts.CreateBrush("#FF838383");

    /// <summary>Adds the brushes and the styles to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add("Ñ", StaticBackground);
        dictionary.Add("Ò", StaticBorder);
        dictionary.Add("Ó", MouseOverBackground);
        dictionary.Add("Ô", MouseOverBorder);
        dictionary.Add("Õ", PressedBackground);
        dictionary.Add("Ö", PressedBorder);
        dictionary.Add("×", CheckedBackground);
        dictionary.Add("Ø", CheckedBorder);
        dictionary.Add("Ù", DisabledBackground);
        dictionary.Add("Ú", DisabledBorder);
        dictionary.Add("Û", DisabledForeground);
        var baseStyle = CreateBaseButtonStyle();
        dictionary.Add(BaseButtonStyleKey, baseStyle);
        dictionary.Add(typeof(ToggleButton), CreateToggleButtonStyle(baseStyle));
        var repeatButton = new Style(typeof(RepeatButton), baseStyle);
        repeatButton.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        dictionary.Add(typeof(RepeatButton), repeatButton);
        dictionary.Add(typeof(Button), new Style(typeof(Button), baseStyle));
    }

    /// <summary>Creates the style the button styles are based on.</summary>
    /// <returns>The style.</returns>
    private static Style CreateBaseButtonStyle()
    {
        var style = new Style(typeof(ButtonBase));
        style.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, FocusVisualStyles.FocusVisual));
        style.Setters.Add(new Setter(Control.BackgroundProperty, StaticBackground));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, StaticBorder));
        style.Setters.Add(new Setter(Control.ForegroundProperty, ThemeParts.ControlTextBrush));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateTemplate()));
        return style;
    }

    /// <summary>Creates the template: the content in a border, with the brushes of the states.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTemplate()
    {
        var border = new FrameworkElementFactory(typeof(Border), BorderName);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border.AppendChild(ThemeParts.CreateContentPresenter(false));
        var template = new ControlTemplate(typeof(ButtonBase)) { VisualTree = border };
        template.Triggers.Add(ThemeParts.CreateTrigger(
            Button.IsDefaultedProperty,
            true,
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), BorderName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsMouseOverProperty,
            true,
            new Setter(Border.BackgroundProperty, MouseOverBackground, BorderName),
            new Setter(Border.BorderBrushProperty, MouseOverBorder, BorderName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            ButtonBase.IsPressedProperty,
            true,
            new Setter(Border.BackgroundProperty, PressedBackground, BorderName),
            new Setter(Border.BorderBrushProperty, PressedBorder, BorderName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            ToggleButton.IsCheckedProperty,
            true,
            new Setter(Border.BackgroundProperty, CheckedBackground, BorderName),
            new Setter(Border.BorderBrushProperty, CheckedBorder, BorderName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsEnabledProperty,
            false,
            new Setter(Border.BackgroundProperty, DisabledBackground, BorderName),
            new Setter(Border.BorderBrushProperty, DisabledBorder, BorderName),
            new Setter(TextElement.ForegroundProperty, DisabledForeground)));
        return template;
    }

    /// <summary>Creates the style of a toggle button, which under high contrast marks a checked button with the highlight colors.</summary>
    /// <param name="baseStyle">The shared button style.</param>
    /// <returns>The style.</returns>
    private static Style CreateToggleButtonStyle(Style baseStyle)
    {
        var style = new Style(typeof(ToggleButton), baseStyle);
        style.Triggers.Add(CreateHighContrastCheckedTrigger(false, SystemColors.HighlightBrushKey));
        style.Triggers.Add(CreateHighContrastCheckedTrigger(true, SystemColors.HighlightTextBrushKey));
        return style;
    }

    /// <summary>Creates the trigger that gives a checked toggle button a system border color under high contrast.</summary>
    /// <param name="keyboardFocused">Whether the trigger is for a toggle button with the keyboard focus.</param>
    /// <param name="borderBrushKey">The key of the system brush of the border.</param>
    /// <returns>The trigger.</returns>
    private static MultiDataTrigger CreateHighContrastCheckedTrigger(bool keyboardFocused, ResourceKey borderBrushKey)
    {
        var trigger = new MultiDataTrigger();
        trigger.Conditions.Add(new(SystemParametersProxy.CreateHighContrastBinding(), true));
        trigger.Conditions.Add(new(SelfBinding(ToggleButton.IsCheckedProperty), true));
        trigger.Conditions.Add(new(SelfBinding(UIElement.IsKeyboardFocusedProperty), keyboardFocused));
        trigger.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(borderBrushKey)));
        return trigger;
    }

    /// <summary>Creates a binding to a property of the styled element.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The binding.</returns>
    private static Binding SelfBinding(DependencyProperty property) =>
        new() { RelativeSource = new(RelativeSourceMode.Self), Path = new(property) };
}
