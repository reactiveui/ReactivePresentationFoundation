// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>The style of the Aero2 theme dictionary for <see cref="CheckBox"/> and the brushes of its states.</summary>
internal static class CheckBoxStyles
{
    /// <summary>The name of the border of the box.</summary>
    internal const string CheckBoxBorderName = "checkBoxBorder";

    /// <summary>The name of the rectangle that marks the indeterminate state.</summary>
    internal const string IndeterminateMarkName = "indeterminateMark";

    /// <summary>The geometry of the check mark.</summary>
    internal const string OptionMarkData =
        "F1 M 9.97498,1.22334L 4.6983,9.09834L 4.52164,9.09834L 0,5.19331L 1.27664,3.52165L 4.255,6.08833L 8.33331,1.52588e-005L 9.97498,1.22334 Z ";

    /// <summary>The padding a check box with content gets, which places its content beside the box.</summary>
    internal const string ContentPadding = "4,-1,0,0";

    /// <summary>The margin of the border of the box.</summary>
    private const string BorderMargin = "1";

    /// <summary>The margin of the check mark.</summary>
    private const string OptionMarkMargin = "1";

    /// <summary>The margin of the rectangle of the indeterminate state.</summary>
    private const string IndeterminateMarkMargin = "2";

    /// <summary>The color of the marks in every state but the disabled one.</summary>
    private const string GlyphColor = "#FF212121";

    /// <summary>Gets the background of the box (OptionMark.Static.Background).</summary>
    internal static SolidColorBrush StaticBackground { get; } = ThemeParts.CreateBrush("#FFFFFFFF");

    /// <summary>Gets the border of the box (OptionMark.Static.Border).</summary>
    internal static SolidColorBrush StaticBorder { get; } = ThemeParts.CreateBrush("#FF707070");

    /// <summary>Gets the color of the marks (OptionMark.Static.Glyph).</summary>
    internal static SolidColorBrush StaticGlyph { get; } = ThemeParts.CreateBrush(GlyphColor);

    /// <summary>Gets the background of the box under the mouse (OptionMark.MouseOver.Background).</summary>
    internal static SolidColorBrush MouseOverBackground { get; } = ThemeParts.CreateBrush("#FFF3F9FF");

    /// <summary>Gets the border of the box under the mouse (OptionMark.MouseOver.Border).</summary>
    internal static SolidColorBrush MouseOverBorder { get; } = ThemeParts.CreateBrush("#FF5593FF");

    /// <summary>Gets the color of the marks under the mouse (OptionMark.MouseOver.Glyph).</summary>
    internal static SolidColorBrush MouseOverGlyph { get; } = ThemeParts.CreateBrush(GlyphColor);

    /// <summary>Gets the background of the box of a pressed check box (OptionMark.Pressed.Background).</summary>
    internal static SolidColorBrush PressedBackground { get; } = ThemeParts.CreateBrush("#FFD9ECFF");

    /// <summary>Gets the border of the box of a pressed check box (OptionMark.Pressed.Border).</summary>
    internal static SolidColorBrush PressedBorder { get; } = ThemeParts.CreateBrush("#FF3C77DD");

    /// <summary>Gets the color of the marks of a pressed check box (OptionMark.Pressed.Glyph).</summary>
    internal static SolidColorBrush PressedGlyph { get; } = ThemeParts.CreateBrush(GlyphColor);

    /// <summary>Gets the background of the box of a disabled check box (OptionMark.Disabled.Background).</summary>
    internal static SolidColorBrush DisabledBackground { get; } = ThemeParts.CreateBrush("#FFE6E6E6");

    /// <summary>Gets the border of the box of a disabled check box (OptionMark.Disabled.Border).</summary>
    internal static SolidColorBrush DisabledBorder { get; } = ThemeParts.CreateBrush("#FFBCBCBC");

    /// <summary>Gets the color of the marks of a disabled check box (OptionMark.Disabled.Glyph).</summary>
    internal static SolidColorBrush DisabledGlyph { get; } = ThemeParts.CreateBrush("#FF707070");

    /// <summary>Adds the brushes and the style to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add("â", StaticBackground);
        dictionary.Add("ã", StaticBorder);
        dictionary.Add("ä", StaticGlyph);
        dictionary.Add("å", MouseOverBackground);
        dictionary.Add("æ", MouseOverBorder);
        dictionary.Add("ç", MouseOverGlyph);
        dictionary.Add("è", PressedBackground);
        dictionary.Add("é", PressedBorder);
        dictionary.Add("ê", PressedGlyph);
        dictionary.Add("ë", DisabledBackground);
        dictionary.Add("ì", DisabledBorder);
        dictionary.Add("í", DisabledGlyph);
        var style = new Style(typeof(CheckBox));
        style.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, FocusVisualStyles.FocusVisual));
        style.Setters.Add(new Setter(Control.BackgroundProperty, StaticBackground));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, StaticBorder));
        style.Setters.Add(new Setter(Control.ForegroundProperty, ThemeParts.ControlTextBrush));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateTemplate()));
        dictionary.Add(typeof(CheckBox), style);
    }

    /// <summary>Creates the template: the box with the check mark and the indeterminate mark beside the content.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTemplate()
    {
        var root = ThemeParts.CreateOptionRoot();
        var border = ThemeParts.CreateOptionBorder(CheckBoxBorderName, BorderMargin);
        var markGrid = new FrameworkElementFactory(typeof(Grid), ThemeParts.MarkGridName);
        var optionMark = new FrameworkElementFactory(typeof(ShapePath), ThemeParts.OptionMarkName);
        optionMark.SetValue(UIElement.OpacityProperty, 0.0);
        optionMark.SetValue(Shape.StretchProperty, Stretch.None);
        optionMark.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(OptionMarkMargin));
        optionMark.SetValue(Shape.FillProperty, StaticGlyph);
        optionMark.SetValue(ShapePath.DataProperty, ThemeParts.CreateGeometry(OptionMarkData));
        markGrid.AppendChild(optionMark);
        var indeterminateMark = new FrameworkElementFactory(typeof(Rectangle), IndeterminateMarkName);
        indeterminateMark.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(IndeterminateMarkMargin));
        indeterminateMark.SetValue(UIElement.OpacityProperty, 0.0);
        indeterminateMark.SetValue(Shape.FillProperty, StaticGlyph);
        markGrid.AppendChild(indeterminateMark);
        border.AppendChild(markGrid);
        root.AppendChild(border);
        root.AppendChild(ThemeParts.CreateContentPresenter(true));
        var template = new ControlTemplate(typeof(CheckBox)) { VisualTree = root };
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
            new Setter(Control.PaddingProperty, ThemeParts.ParseThickness(ContentPadding))));
        triggers.Add(CreateStateTrigger(UIElement.IsMouseOverProperty, true, MouseOverBackground, MouseOverBorder, MouseOverGlyph));
        triggers.Add(CreateStateTrigger(UIElement.IsEnabledProperty, false, DisabledBackground, DisabledBorder, DisabledGlyph));
        triggers.Add(CreateStateTrigger(ButtonBase.IsPressedProperty, true, PressedBackground, PressedBorder, PressedGlyph));
        triggers.Add(ThemeParts.CreateTrigger(
            ToggleButton.IsCheckedProperty,
            true,
            new Setter(UIElement.OpacityProperty, 1.0, ThemeParts.OptionMarkName),
            new Setter(UIElement.OpacityProperty, 0.0, IndeterminateMarkName)));
        triggers.Add(ThemeParts.CreateTrigger(
            ToggleButton.IsCheckedProperty,
            null,
            new Setter(UIElement.OpacityProperty, 0.0, ThemeParts.OptionMarkName),
            new Setter(UIElement.OpacityProperty, 1.0, IndeterminateMarkName)));
    }

    /// <summary>Creates the trigger that gives the box and the marks the brushes of a state.</summary>
    /// <param name="property">The state property.</param>
    /// <param name="value">The value of the state.</param>
    /// <param name="background">The background of the box.</param>
    /// <param name="border">The border of the box.</param>
    /// <param name="glyph">The color of the marks.</param>
    /// <returns>The trigger.</returns>
    private static Trigger CreateStateTrigger(DependencyProperty property, bool value, Brush background, Brush border, Brush glyph) =>
        ThemeParts.CreateTrigger(
            property,
            value,
            new Setter(Border.BackgroundProperty, background, CheckBoxBorderName),
            new Setter(Border.BorderBrushProperty, border, CheckBoxBorderName),
            new Setter(Shape.FillProperty, glyph, ThemeParts.OptionMarkName),
            new Setter(Shape.FillProperty, glyph, IndeterminateMarkName));
}
