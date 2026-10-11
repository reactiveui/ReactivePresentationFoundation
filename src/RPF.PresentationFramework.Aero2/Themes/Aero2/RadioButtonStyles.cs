// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Microsoft.Windows.Themes;

/// <summary>The style of the Aero2 theme dictionary for <see cref="RadioButton"/> and the brushes of its states.</summary>
internal static class RadioButtonStyles
{
    /// <summary>The name of the round border of the option.</summary>
    internal const string RadioButtonBorderName = "radioButtonBorder";

    /// <summary>The opacity of the option mark of a radio button in the indeterminate state.</summary>
    internal const double IndeterminateOpacity = 0.56;

    /// <summary>The corner radius that makes the border of the option round.</summary>
    private const double BorderCornerRadius = 100;

    /// <summary>The smallest width and height of the option mark.</summary>
    private const double OptionMarkMinimumSize = 6;

    /// <summary>The margin of the border of the option.</summary>
    private const string BorderMargin = "1,1,2,1";

    /// <summary>The margin of the grid around the option mark.</summary>
    private const string MarkGridMargin = "2";

    /// <summary>The color of the marks in every state but the disabled one.</summary>
    private const string GlyphColor = "#FF212121";

    /// <summary>Gets the background of the option (RadioButton.Static.Background).</summary>
    internal static SolidColorBrush StaticBackground { get; } = ThemeParts.CreateBrush("#FFFFFFFF");

    /// <summary>Gets the border of the option (RadioButton.Static.Border).</summary>
    internal static SolidColorBrush StaticBorder { get; } = ThemeParts.CreateBrush("#FF707070");

    /// <summary>Gets the color of the option mark (RadioButton.Static.Glyph).</summary>
    internal static SolidColorBrush StaticGlyph { get; } = ThemeParts.CreateBrush(GlyphColor);

    /// <summary>Gets the background of the option under the mouse (RadioButton.MouseOver.Background).</summary>
    internal static SolidColorBrush MouseOverBackground { get; } = ThemeParts.CreateBrush("#FFF3F9FF");

    /// <summary>Gets the border of the option under the mouse (RadioButton.MouseOver.Border).</summary>
    internal static SolidColorBrush MouseOverBorder { get; } = ThemeParts.CreateBrush("#FF5593FF");

    /// <summary>Gets the color of the option mark under the mouse (RadioButton.MouseOver.Glyph).</summary>
    internal static SolidColorBrush MouseOverGlyph { get; } = ThemeParts.CreateBrush(GlyphColor);

    /// <summary>Gets the background of the option of a pressed radio button (RadioButton.Pressed.Background).</summary>
    internal static SolidColorBrush PressedBackground { get; } = ThemeParts.CreateBrush("#FFD9ECFF");

    /// <summary>Gets the border of the option of a pressed radio button (RadioButton.Pressed.Border).</summary>
    internal static SolidColorBrush PressedBorder { get; } = ThemeParts.CreateBrush("#FF3C77DD");

    /// <summary>Gets the color of the option mark of a pressed radio button (RadioButton.Pressed.Glyph).</summary>
    internal static SolidColorBrush PressedGlyph { get; } = ThemeParts.CreateBrush(GlyphColor);

    /// <summary>Gets the background of the option of a disabled radio button (RadioButton.Disabled.Background).</summary>
    internal static SolidColorBrush DisabledBackground { get; } = ThemeParts.CreateBrush("#FFE6E6E6");

    /// <summary>Gets the border of the option of a disabled radio button (RadioButton.Disabled.Border).</summary>
    internal static SolidColorBrush DisabledBorder { get; } = ThemeParts.CreateBrush("#FFBCBCBC");

    /// <summary>Gets the color of the option mark of a disabled radio button (RadioButton.Disabled.Glyph).</summary>
    internal static SolidColorBrush DisabledGlyph { get; } = ThemeParts.CreateBrush("#FF707070");

    /// <summary>Adds the brushes and the style to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add("ź", StaticBackground);
        dictionary.Add("Ż", StaticBorder);
        dictionary.Add("ż", StaticGlyph);
        dictionary.Add("Ž", MouseOverBackground);
        dictionary.Add("ž", MouseOverBorder);
        dictionary.Add("ſ", MouseOverGlyph);
        dictionary.Add("ƀ", PressedBackground);
        dictionary.Add("Ɓ", PressedBorder);
        dictionary.Add("Ƃ", PressedGlyph);
        dictionary.Add("ƃ", DisabledBackground);
        dictionary.Add("Ƅ", DisabledBorder);
        dictionary.Add("ƅ", DisabledGlyph);
        var style = new Style(typeof(RadioButton));
        style.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, FocusVisualStyles.FocusVisual));
        style.Setters.Add(new Setter(Control.BackgroundProperty, StaticBackground));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, StaticBorder));
        style.Setters.Add(new Setter(Control.ForegroundProperty, ThemeParts.ControlTextBrush));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateTemplate()));
        dictionary.Add(typeof(RadioButton), style);
    }

    /// <summary>Creates the template: the round option with its mark beside the content.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTemplate()
    {
        var root = ThemeParts.CreateOptionRoot();
        var border = ThemeParts.CreateOptionBorder(RadioButtonBorderName, BorderMargin);
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(BorderCornerRadius));
        var markGrid = new FrameworkElementFactory(typeof(Grid), ThemeParts.MarkGridName);
        markGrid.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(MarkGridMargin));
        var optionMark = new FrameworkElementFactory(typeof(Ellipse), ThemeParts.OptionMarkName);
        optionMark.SetValue(UIElement.OpacityProperty, 0.0);
        optionMark.SetValue(FrameworkElement.MinWidthProperty, OptionMarkMinimumSize);
        optionMark.SetValue(FrameworkElement.MinHeightProperty, OptionMarkMinimumSize);
        optionMark.SetValue(Shape.FillProperty, StaticGlyph);
        markGrid.AppendChild(optionMark);
        border.AppendChild(markGrid);
        root.AppendChild(border);
        root.AppendChild(ThemeParts.CreateContentPresenter(true));
        var template = new ControlTemplate(typeof(RadioButton)) { VisualTree = root };
        AddTriggers(template.Triggers);
        return template;
    }

    /// <summary>Adds the triggers of the content, the states and the check state.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddTriggers(TriggerCollection triggers)
    {
        triggers.Add(ThemeParts.CreateTrigger(
            ContentControl.HasContentProperty,
            true,
            new Setter(FrameworkElement.FocusVisualStyleProperty, FocusVisualStyles.OptionMarkFocusVisual),
            new Setter(Control.PaddingProperty, ThemeParts.ParseThickness(CheckBoxStyles.ContentPadding))));
        triggers.Add(CreateStateTrigger(UIElement.IsMouseOverProperty, true, MouseOverBackground, MouseOverBorder, MouseOverGlyph));
        triggers.Add(CreateStateTrigger(UIElement.IsEnabledProperty, false, DisabledBackground, DisabledBorder, DisabledGlyph));
        triggers.Add(CreateStateTrigger(ButtonBase.IsPressedProperty, true, PressedBackground, PressedBorder, PressedGlyph));
        triggers.Add(ThemeParts.CreateTrigger(ToggleButton.IsCheckedProperty, true, new Setter(UIElement.OpacityProperty, 1.0, ThemeParts.OptionMarkName)));
        triggers.Add(ThemeParts.CreateTrigger(
            ToggleButton.IsCheckedProperty,
            null,
            new Setter(UIElement.OpacityProperty, IndeterminateOpacity, ThemeParts.OptionMarkName)));
    }

    /// <summary>Creates the trigger that gives the option and its mark the brushes of a state.</summary>
    /// <param name="property">The state property.</param>
    /// <param name="value">The value of the state.</param>
    /// <param name="background">The background of the option.</param>
    /// <param name="border">The border of the option.</param>
    /// <param name="glyph">The color of the option mark.</param>
    /// <returns>The trigger.</returns>
    private static Trigger CreateStateTrigger(DependencyProperty property, bool value, Brush background, Brush border, Brush glyph) =>
        ThemeParts.CreateTrigger(
            property,
            value,
            new Setter(Border.BackgroundProperty, background, RadioButtonBorderName),
            new Setter(Border.BorderBrushProperty, border, RadioButtonBorderName),
            new Setter(Shape.FillProperty, glyph, ThemeParts.OptionMarkName));
}
