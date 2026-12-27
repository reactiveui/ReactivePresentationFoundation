// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Themes/Fluent.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Microsoft.Windows.Themes;

/// <summary>Part 12 of the theme dictionary themes/fluent: instance methods that create its resources.</summary>
internal sealed partial class FluentDictionary
{
    /// <summary>Creates top level resource 4 of the dictionary (line 34 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create4()
    {
        return new() { BasedOn = (Style)_resources[ResourceKeys.DefaultControlFocusVisualStyle]! };
    }

    /// <summary>Creates top level resource 5 of the dictionary (line 41 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private SolidColorBrush Create5()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = (Color)_resources[ResourceKeys.TextFillColorLightPrimary]! };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 6 of the dictionary (line 42 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private SolidColorBrush Create6()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = (Color)_resources[ResourceKeys.TextFillColorLightSecondary]! };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 7 of the dictionary (line 43 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private SolidColorBrush Create7()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = (Color)_resources[ResourceKeys.TextFillColorLightTertiary]! };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 8 of the dictionary (line 44 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private SolidColorBrush Create8()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = (Color)_resources[ResourceKeys.TextFillColorLightDisabled]! };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 9 of the dictionary (line 45 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private SolidColorBrush Create9()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = (Color)_resources[ResourceKeys.TextFillColorLightInverse]! };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 10 of the dictionary (line 51 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private SolidColorBrush Create10()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = (Color)_resources[ResourceKeys.TextFillColorDarkPrimary]! };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 11 of the dictionary (line 52 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private SolidColorBrush Create11()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = (Color)_resources[ResourceKeys.TextFillColorDarkSecondary]! };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 12 of the dictionary (line 53 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private SolidColorBrush Create12()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = (Color)_resources[ResourceKeys.TextFillColorDarkTertiary]! };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 13 of the dictionary (line 54 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private SolidColorBrush Create13()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = (Color)_resources[ResourceKeys.TextFillColorDarkDisabled]! };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 14 of the dictionary (line 55 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private SolidColorBrush Create14()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = (Color)_resources[ResourceKeys.TextFillColorDarkInverse]! };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 15 of the dictionary (line 57 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private SolidColorBrush Create15()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = (Color)_resources[ResourceKeys.ApplicationBackgroundColorLight]! };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 16 of the dictionary (line 59 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private SolidColorBrush Create16()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = (Color)_resources[ResourceKeys.ApplicationBackgroundColorDark]! };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 17 of the dictionary (line 61 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private SolidColorBrush Create17()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = (Color)_resources[ResourceKeys.ControlStrongFillColorLight]! };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 18 of the dictionary (line 63 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private SolidColorBrush Create18()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = (Color)_resources[ResourceKeys.ControlStrongFillColorDark]! };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 19 of the dictionary (line 95 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create19()
    {
        var style1 = new Style(typeof(ButtonBase));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, new DynamicResourceExtension(ResourceKeys.DefaultControlFocusVisualStyle)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ButtonBackground")));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("ButtonForeground")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("ButtonBorderBrush")));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, (Thickness)_resources[ResourceKeys.ButtonBorderThemeThickness]!));
        style1.Setters.Add(new Setter(Control.PaddingProperty, (Thickness)_resources[ResourceKeys.ButtonPadding]!));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.Normal));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.ControlCornerRadius)));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border), TextContentBorder);
        border3.SetValue(FrameworkElement.WidthProperty, new TemplateBindingExtension(FrameworkElement.WidthProperty));
        border3.SetValue(FrameworkElement.HeightProperty, new TemplateBindingExtension(FrameworkElement.HeightProperty));
        border3.SetValue(FrameworkElement.MinWidthProperty, new TemplateBindingExtension(FrameworkElement.MinWidthProperty));
        border3.SetValue(FrameworkElement.MinHeightProperty, new TemplateBindingExtension(FrameworkElement.MinHeightProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(FrameworkElement.HorizontalAlignmentProperty));
        border3.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(FrameworkElement.VerticalAlignmentProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter), TextContentPresenter);
        Create20(contentPresenter4);
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ButtonBase)) { VisualTree = border3 };
        Create21(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 20 of the dictionary (line 137 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create22()
    {
        var style1 = new Style(typeof(Button));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, new DynamicResourceExtension(ResourceKeys.DefaultControlFocusVisualStyle)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("AccentButtonBackground")));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("AccentButtonForeground")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("AccentButtonBorderBrush")));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, (Thickness)_resources[ResourceKeys.ButtonBorderThemeThickness]!));
        style1.Setters.Add(new Setter(Control.PaddingProperty, (Thickness)_resources[ResourceKeys.ButtonPadding]!));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.Normal));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.ControlCornerRadius)));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border), TextContentBorder);
        border3.SetValue(FrameworkElement.WidthProperty, new TemplateBindingExtension(FrameworkElement.WidthProperty));
        border3.SetValue(FrameworkElement.HeightProperty, new TemplateBindingExtension(FrameworkElement.HeightProperty));
        border3.SetValue(FrameworkElement.MinWidthProperty, new TemplateBindingExtension(FrameworkElement.MinWidthProperty));
        border3.SetValue(FrameworkElement.MinHeightProperty, new TemplateBindingExtension(FrameworkElement.MinHeightProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(FrameworkElement.HorizontalAlignmentProperty));
        border3.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(FrameworkElement.VerticalAlignmentProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter), TextContentPresenter);
        Create23(contentPresenter4);
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = border3 };
        Create24(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 21 of the dictionary (line 179 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create25()
    {
        return new(typeof(ButtonBase), (Style)_resources[ResourceKeys.DefaultButtonStyle]!);
    }

    /// <summary>Creates top level resource 22 of the dictionary (line 180 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create26()
    {
        return new(typeof(Button), (Style)_resources[ResourceKeys.DefaultButtonStyle]!);
    }

    /// <summary>Creates top level resource 26 of the dictionary (line 476 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create53()
    {
        var style1 = new Style(typeof(Calendar));
        style1.Setters.Add(new Setter(Calendar.CalendarButtonStyleProperty, (Style)_resources[ResourceKeys.DefaultCalendarButtonStyle]!));
        style1.Setters.Add(new Setter(Calendar.CalendarDayButtonStyleProperty, (Style)_resources[ResourceKeys.DefaultCalendarDayButtonStyle]!));
        style1.Setters.Add(new Setter(Calendar.CalendarItemStyleProperty, (Style)_resources[ResourceKeys.DefaultCalendarItemStyle]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.CalendarViewForeground)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("CalendarViewBackground")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("CalendarViewBorderBrush")));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        var border3 = new FrameworkElementFactory(typeof(Border), TextPART_Root);
        border3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        border3.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text4));
        var calendarItem4 = new FrameworkElementFactory(typeof(CalendarItem), "PART_CalendarItem");
        calendarItem4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        calendarItem4.SetValue(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0));
        calendarItem4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
        calendarItem4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);
        calendarItem4.SetValue(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        calendarItem4.SetValue(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        calendarItem4.SetValue(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0));
        calendarItem4.SetValue(FrameworkElement.StyleProperty, new TemplateBindingExtension(Calendar.CalendarItemStyleProperty));
        border3.AppendChild(calendarItem4);
        var controlTemplate2 = new ControlTemplate(typeof(Calendar)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 27 of the dictionary (line 496 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create54()
    {
        return new(typeof(Calendar), (Style)_resources[ResourceKeys.DefaultCalendarStyle]!);
    }

    /// <summary>Creates top level resource 28 of the dictionary (line 506 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create55()
    {
        var style1 = new Style(typeof(CheckBox));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, new DynamicResourceExtension(ResourceKeys.DefaultControlFocusVisualStyle)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("CheckBoxBackgroundUnchecked")));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("CheckBoxForegroundUnchecked")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("CheckBoxBorderBrushUnchecked")));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, (Thickness)_resources[ResourceKeys.CheckBoxBorderThickness]!));
        style1.Setters.Add(new Setter(Control.PaddingProperty, (Thickness)_resources[ResourceKeys.CheckBoxPadding]!));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.ControlCornerRadius)));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Top));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.Normal));
        style1.Setters.Add(new Setter(KeyboardNavigation.IsTabStopProperty, true));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, (double)_resources[ResourceKeys.CheckBoxMinWidth]!));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, (double)_resources[ResourceKeys.CheckBoxHeight]!));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border), TextRootBorder);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        var grid4 = new FrameworkElementFactory(typeof(Grid), TextRootGrid);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create56(columnDefinition6);
        grid4.AppendChild(columnDefinition6);
        Create57(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(CheckBox)) { VisualTree = border3 };
        Create59(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 534 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create57(FrameworkElementFactory grid4)
    {
        var border7 = new FrameworkElementFactory(typeof(Border), TextControlBorderIconPresenter);
        border7.SetValue(FrameworkElement.WidthProperty, (double)_resources[ResourceKeys.CheckBoxSize]!);
        border7.SetValue(FrameworkElement.HeightProperty, (double)_resources[ResourceKeys.CheckBoxSize]!);
        border7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        border7.SetResourceReference(Border.BackgroundProperty, "CheckBoxCheckBackgroundFillUnchecked");
        border7.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        var border8 = new FrameworkElementFactory(typeof(Border), TextStrokeBorder);
        border8.SetResourceReference(Border.BorderBrushProperty, "CheckBoxCheckBackgroundStrokeUnchecked");
        border8.SetValue(Border.BorderThicknessProperty, (Thickness)_resources[ResourceKeys.CheckBoxBorderThickness]!);
        border8.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        var grid9 = new FrameworkElementFactory(typeof(Grid));
        var textBlock10 = new FrameworkElementFactory(typeof(TextBlock), TextControlIcon);
        textBlock10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        textBlock10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        textBlock10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        textBlock10.SetValue(TextBlock.FontSizeProperty, (double)_resources[ResourceKeys.CheckBoxIconSize]!);
        textBlock10.SetValue(TextBlock.FontWeightProperty, FontWeights.Bold);
        textBlock10.SetResourceReference(TextBlock.ForegroundProperty, "CheckBoxCheckGlyphForeground");
        textBlock10.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        textBlock10.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        textBlock10.SetValue(TextBlock.TextProperty, (string)_resources[ResourceKeys.CheckBoxCheckedGlyph]!);
        grid9.AppendChild(textBlock10);
        border8.AppendChild(grid9);
        border7.AppendChild(border8);
        grid4.AppendChild(border7);
        var contentPresenter11 = new FrameworkElementFactory(typeof(ContentPresenter), TextContentPresenter);
        contentPresenter11.SetValue(Grid.ColumnProperty, 1);
        contentPresenter11.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        Create58(contentPresenter11);
        grid4.AppendChild(contentPresenter11);
    }

    /// <summary>Adds more to an object of an earlier method (line 545 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create59(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = ContentControl.ContentProperty, Value = null };
        trigger7.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0), TextContentPresenter));
        trigger7.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double30));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = ContentControl.ContentProperty, Value = Text192 };
        trigger8.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0), TextContentPresenter));
        trigger8.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double30));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = null };
        trigger9.Setters.Add(new Setter(TextBlock.TextProperty, (string)_resources[ResourceKeys.CheckBoxIndeterminateGlyph]!, TextControlIcon));
        trigger9.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextControlIcon));
        trigger9.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("CheckBoxCheckBackgroundFillIndeterminate"), TextControlBorderIconPresenter));
        trigger9.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("CheckBoxCheckBackgroundStrokeIndeterminate"), TextStrokeBorder));
        trigger9.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("CheckBoxBorderBrushIndeterminate"), TextRootBorder));
        trigger9.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("CheckBoxBackgroundIndeterminate"), TextRootBorder));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextControlIcon));
        trigger10.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("CheckBoxCheckBackgroundFillChecked"), TextControlBorderIconPresenter));
        trigger10.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("CheckBoxCheckBackgroundStrokeChecked"), TextStrokeBorder));
        trigger10.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("CheckBoxBorderBrushChecked"), TextRootBorder));
        trigger10.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("CheckBoxBackgroundChecked"), TextRootBorder));
        controlTemplate2.Triggers.Add(trigger10);
        var multiTrigger11 = new MultiTrigger();
        multiTrigger11.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger11.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = false });
        multiTrigger11.Conditions.Add(new Condition { Property = ButtonBase.IsPressedProperty, Value = false });
        multiTrigger11.Setters.Add(
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension("CheckBoxCheckBackgroundFillUncheckedPointerOver"), TextControlBorderIconPresenter));
        Create60(multiTrigger11);
        controlTemplate2.Triggers.Add(multiTrigger11);
        Create61(controlTemplate2);
    }

    /// <summary>Creates top level resource 29 of the dictionary (line 658 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create63()
    {
        return new(typeof(CheckBox), (Style)_resources[ResourceKeys.DefaultCheckBoxStyle]!);
    }

    /// <summary>Creates top level resource 33 of the dictionary (line 745 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create70()
    {
        var style1 = new Style(typeof(ComboBoxItem));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, new DynamicResourceExtension(ResourceKeys.DefaultControlFocusVisualStyle)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.ComboBoxForeground)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, (Thickness)_resources[ResourceKeys.ComboBoxItemMargin]!));
        style1.Setters.Add(new Setter(Control.PaddingProperty, (Thickness)_resources[ResourceKeys.ComboBoxItemContentMargin]!));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.ControlCornerRadius)));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var border4 = new FrameworkElementFactory(typeof(Border), TextContentBorder);
        border4.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(FrameworkElement.MarginProperty));
        border4.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0));
        border4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);
        border4.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        border4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var grid5 = new FrameworkElementFactory(typeof(Grid));
        var contentPresenter6 = new FrameworkElementFactory(typeof(ContentPresenter), TextPART_ContentPresenter);
        contentPresenter6.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter6.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid5.AppendChild(contentPresenter6);
        var rectangle7 = new FrameworkElementFactory(typeof(Rectangle), TextActiveRectangle);
        rectangle7.SetValue(FrameworkElement.WidthProperty, Double3);
        rectangle7.SetValue(FrameworkElement.HeightProperty, Double16);
        rectangle7.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        rectangle7.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        rectangle7.SetResourceReference(Shape.FillProperty, "ComboBoxItemPillFillBrush");
        Create71(rectangle7);
        grid5.AppendChild(rectangle7);
        border4.AppendChild(grid5);
        grid3.AppendChild(border4);
        var controlTemplate2 = new ControlTemplate(typeof(ComboBoxItem)) { VisualTree = grid3 };
        Create72(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 34 of the dictionary (line 781 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create73()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid), "LayoutGrid");
        var columnDefinition3 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition3.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid2.AppendChild(columnDefinition3);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("38"));
        grid2.AppendChild(columnDefinition4);
        var border5 = new FrameworkElementFactory(typeof(Border), TextContentBorder);
        border5.SetValue(Grid.ColumnSpanProperty, Int2);
        border5.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border5.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border5.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border5.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        grid2.AppendChild(border5);
        var contentPresenter6 = new FrameworkElementFactory(typeof(ContentPresenter), TextPART_ContentPresenter);
        contentPresenter6.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemProperty));
        contentPresenter6.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemTemplateProperty));
        contentPresenter6.SetValue(ContentPresenter.ContentTemplateSelectorProperty, new TemplateBindingExtension(ItemsControl.ItemTemplateSelectorProperty));
        contentPresenter6.SetValue(ContentPresenter.ContentStringFormatProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemStringFormatProperty));
        contentPresenter6.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter6.SetValue(TextElement.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        contentPresenter6.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter6.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter6.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter6.SetValue(UIElement.IsHitTestVisibleProperty, false);
        grid2.AppendChild(contentPresenter6);
        var toggleButton7 = new FrameworkElementFactory(typeof(ToggleButton), TextToggleButton);
        toggleButton7.SetValue(Grid.ColumnSpanProperty, Int2);
        Create74(toggleButton7);
        grid2.AppendChild(toggleButton7);
        Create75(grid2);
        var controlTemplate1 = new ControlTemplate(typeof(ComboBox)) { VisualTree = grid2 };
        Create80(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 789 of the XAML).</summary>
    /// <param name="toggleButton7">The object to add to.</param>
    private void Create74(FrameworkElementFactory toggleButton7)
    {
        toggleButton7.SetValue(UIElement.FocusableProperty, false);
        toggleButton7.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(ComboBox.IsDropDownOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        toggleButton7.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.DefaultComboBoxToggleButtonStyle]!);
    }

    /// <summary>Adds more to an object of an earlier method (line 790 of the XAML).</summary>
    /// <param name="grid2">The object to add to.</param>
    private void Create75(FrameworkElementFactory grid2)
    {
        var textBlock8 = new FrameworkElementFactory(typeof(TextBlock), TextChevronIcon);
        textBlock8.SetValue(Grid.ColumnProperty, 1);
        textBlock8.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        textBlock8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        textBlock8.SetValue(UIElement.IsHitTestVisibleProperty, false);
        textBlock8.SetValue(UIElement.RenderTransformOriginProperty, ThemeBuildSupport.PointOf(Text0505));
        textBlock8.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        textBlock8.SetValue(TextBlock.FontSizeProperty, (double)_resources[ResourceKeys.ComboBoxChevronSize]!);
        textBlock8.SetValue(TextBlock.TextProperty, (string)_resources[ResourceKeys.ComboBoxChevronDownGlyph]!);
        textBlock8.SetValue(UIElement.RenderTransformProperty, ThemeBuildSupport.Fresh(Create76));
        grid2.AppendChild(textBlock8);
        var popup9 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup9.SetValue(FrameworkElement.MinWidthProperty, new TemplateBindingExtension(FrameworkElement.ActualWidthProperty));
        popup9.SetValue(Popup.AllowsTransparencyProperty, true);
        popup9.SetValue(UIElement.FocusableProperty, false);
        popup9.SetValue(Popup.PlacementProperty, new TemplateBindingExtension(Popup.PlacementProperty));
        popup9.SetValue(Popup.PopupAnimationProperty, new TemplateBindingExtension(Popup.PopupAnimationProperty));
        popup9.SetValue(Popup.VerticalOffsetProperty, 1.0);
        var border10 = new FrameworkElementFactory(typeof(Border), TextDropDownBorder);
        border10.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf("0,4,0,6"));
        border10.SetResourceReference(Border.BackgroundProperty, "ComboBoxDropDownBackground");
        border10.SetResourceReference(Border.BorderBrushProperty, "ComboBoxDropDownBorderBrush");
        border10.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf("1.5"));
        border10.SetResourceReference(Border.CornerRadiusProperty, ResourceKeys.PopupCornerRadius);
        border10.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border10.SetValue(UIElement.RenderTransformProperty, ThemeBuildSupport.Fresh(Create77));
        var grid11 = new FrameworkElementFactory(typeof(Grid));
        var scrollViewer12 = new FrameworkElementFactory(typeof(ScrollViewer));
        Create78(scrollViewer12);
        grid11.AppendChild(scrollViewer12);
        border10.AppendChild(grid11);
        Create79(border10);
        popup9.AppendChild(border10);
        grid2.AppendChild(popup9);
    }

    /// <summary>Adds more to an object of an earlier method (line 812 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private void Create80(ControlTemplate controlTemplate1)
    {
        var trigger8 = new Trigger { Property = ComboBox.IsDropDownOpenProperty, Value = true };
        var doubleAnimation11 = new DoubleAnimation { From = 0.0, To = Double180, Duration = ThemeBuildSupport.DurationOf(Text000000167) };
        doubleAnimation11.SetValue(Storyboard.TargetNameProperty, TextChevronIcon);
        doubleAnimation11.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, RotateTransform.AngleProperty));
        var circleEase13 = new CircleEase { EasingMode = EasingMode.EaseOut };
        ThemeBuildSupport.Freeze(circleEase13);
        var doubleAnimation12 = new DoubleAnimation { From = DoubleMinus90, To = 0.0, Duration = ThemeBuildSupport.DurationOf(Text000000167), EasingFunction = circleEase13 };
        doubleAnimation12.SetValue(Storyboard.TargetNameProperty, TextDropDownBorder);
        doubleAnimation12.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, TranslateTransform.YProperty));
        var storyboard10 = new Storyboard();
        storyboard10.Children.Add(doubleAnimation11);
        storyboard10.Children.Add(doubleAnimation12);
        var beginStoryboard9 = new BeginStoryboard { Storyboard = storyboard10 };
        trigger8.EnterActions.Add(beginStoryboard9);
        var doubleAnimation16 = new DoubleAnimation { From = Double180, To = 0.0, Duration = ThemeBuildSupport.DurationOf(Text000000167) };
        doubleAnimation16.SetValue(Storyboard.TargetNameProperty, TextChevronIcon);
        doubleAnimation16.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, RotateTransform.AngleProperty));
        var storyboard15 = new Storyboard();
        storyboard15.Children.Add(doubleAnimation16);
        var beginStoryboard14 = new BeginStoryboard { Storyboard = storyboard15 };
        trigger8.ExitActions.Add(beginStoryboard14);
        controlTemplate1.Triggers.Add(trigger8);
        Create81(controlTemplate1);
    }

    /// <summary>Adds more to an object of an earlier method (line 833 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private void Create81(ControlTemplate controlTemplate1)
    {
        var trigger17 = new Trigger { Property = ItemsControl.HasItemsProperty, Value = false };
        trigger17.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, (double)_resources[ResourceKeys.ComboBoxPopupMinHeight]!, TextDropDownBorder));
        controlTemplate1.Triggers.Add(trigger17);
        var trigger18 = new Trigger { Property = Popup.AllowsTransparencyProperty, Value = false, SourceName = TextPART_Popup };
        trigger18.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text0), TextDropDownBorder));
        controlTemplate1.Triggers.Add(trigger18);
        var trigger19 = new Trigger { Property = ItemsControl.IsGroupingProperty, Value = true };
        trigger19.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        controlTemplate1.Triggers.Add(trigger19);
        var trigger20 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger20.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("ComboBoxBackgroundPointerOver"), TextContentBorder));
        trigger20.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("ComboBoxBorderBrushPointerOver"), TextContentBorder));
        trigger20.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("ComboBoxForegroundPointerOver"), TextPART_ContentPresenter));
        controlTemplate1.Triggers.Add(trigger20);
        var trigger21 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true, SourceName = TextToggleButton };
        trigger21.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("ComboBoxBackgroundPressed"), TextContentBorder));
        trigger21.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("ComboBoxBorderBrushPressed"), TextContentBorder));
        trigger21.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("ComboBoxForegroundPressed"), TextPART_ContentPresenter));
        controlTemplate1.Triggers.Add(trigger21);
        var trigger22 = new Trigger { Property = UIElement.IsFocusedProperty, Value = true };
        trigger22.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("ComboBoxForegroundFocused"), TextPART_ContentPresenter));
        trigger22.Setters.Add(new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension("ComboBoxDropDownGlyphForegroundFocused"), TextChevronIcon));
        controlTemplate1.Triggers.Add(trigger22);
        var multiTrigger23 = new MultiTrigger();
        multiTrigger23.Conditions.Add(new Condition { Property = UIElement.IsFocusedProperty, Value = true });
        multiTrigger23.Conditions.Add(new Condition { Property = ButtonBase.IsPressedProperty, Value = true, SourceName = TextToggleButton });
        multiTrigger23.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("ComboBoxForegroundFocusedPressed"), TextPART_ContentPresenter));
        multiTrigger23.Setters.Add(new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension("ComboBoxDropDownGlyphForegroundFocusedPressed"), TextChevronIcon));
        controlTemplate1.Triggers.Add(multiTrigger23);
        Create82(controlTemplate1);
    }

    /// <summary>Creates top level resource 35 of the dictionary (line 877 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create83()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid), "LayoutGrid");
        var columnDefinition3 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition3.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid2.AppendChild(columnDefinition3);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("38"));
        grid2.AppendChild(columnDefinition4);
        var border5 = new FrameworkElementFactory(typeof(Border), TextContentBorder);
        border5.SetValue(Grid.ColumnSpanProperty, Int2);
        border5.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border5.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border5.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border5.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        grid2.AppendChild(border5);
        var textBox6 = new FrameworkElementFactory(typeof(TextBox), TextPART_EditableTextBox);
        textBox6.SetValue(Grid.ColumnSpanProperty, Int2);
        textBox6.SetValue(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text115386));
        textBox6.SetValue(Control.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        textBox6.SetValue(Control.FontSizeProperty, new TemplateBindingExtension(Control.FontSizeProperty));
        textBox6.SetValue(TextBoxBase.IsReadOnlyProperty, new TemplateBindingExtension(ComboBox.IsReadOnlyProperty));
        textBox6.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.DefaultComboBoxTextBoxStyle]!);
        textBox6.SetValue(AutomationProperties.NameProperty, new TemplateBindingExtension(AutomationProperties.NameProperty));
        grid2.AppendChild(textBox6);
        var border7 = new FrameworkElementFactory(typeof(Border), TextDropDownOverlay);
        border7.SetValue(Grid.ColumnProperty, 1);
        border7.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4));
        border7.SetValue(FrameworkElement.WidthProperty, Double30);
        border7.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        Create84(border7);
        grid2.AppendChild(border7);
        Create85(grid2);
        var controlTemplate1 = new ControlTemplate(typeof(ComboBox)) { VisualTree = grid2 };
        Create89(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 885 of the XAML).</summary>
    /// <param name="border7">The object to add to.</param>
    private void Create84(FrameworkElementFactory border7)
    {
        border7.SetValue(Border.CornerRadiusProperty, (CornerRadius)_resources[ResourceKeys.ComboBoxDropDownButtonBackgroundCornerRadius]!);
    }

    /// <summary>Adds more to an object of an earlier method (line 886 of the XAML).</summary>
    /// <param name="grid2">The object to add to.</param>
    private void Create85(FrameworkElementFactory grid2)
    {
        var toggleButton8 = new FrameworkElementFactory(typeof(ToggleButton), TextToggleButton);
        toggleButton8.SetValue(Grid.ColumnProperty, 1);
        toggleButton8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4));
        toggleButton8.SetValue(UIElement.FocusableProperty, false);
        toggleButton8.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(ComboBox.IsDropDownOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        toggleButton8.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.DefaultComboBoxToggleButtonStyle]!);
        grid2.AppendChild(toggleButton8);
        var textBlock9 = new FrameworkElementFactory(typeof(TextBlock), TextChevronIcon);
        textBlock9.SetValue(Grid.ColumnProperty, 1);
        textBlock9.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        textBlock9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        textBlock9.SetValue(UIElement.IsHitTestVisibleProperty, false);
        textBlock9.SetValue(UIElement.RenderTransformOriginProperty, ThemeBuildSupport.PointOf(Text0505));
        textBlock9.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        textBlock9.SetValue(TextBlock.FontSizeProperty, (double)_resources[ResourceKeys.ComboBoxChevronSize]!);
        textBlock9.SetValue(TextBlock.TextProperty, (string)_resources[ResourceKeys.ComboBoxChevronDownGlyph]!);
        textBlock9.SetValue(UIElement.RenderTransformProperty, ThemeBuildSupport.Fresh(Create76));
        grid2.AppendChild(textBlock9);
        var popup10 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup10.SetValue(UIElement.FocusableProperty, false);
        popup10.SetValue(Popup.AllowsTransparencyProperty, true);
        popup10.SetValue(FrameworkElement.MinWidthProperty, new TemplateBindingExtension(FrameworkElement.ActualWidthProperty));
        popup10.SetValue(Popup.PlacementProperty, new TemplateBindingExtension(Popup.PlacementProperty));
        popup10.SetValue(Popup.PopupAnimationProperty, new TemplateBindingExtension(Popup.PopupAnimationProperty));
        popup10.SetValue(Popup.VerticalOffsetProperty, 1.0);
        var border11 = new FrameworkElementFactory(typeof(Border), TextDropDownBorder);
        Create87(border11);
        popup10.AppendChild(border11);
        grid2.AppendChild(popup10);
    }

    /// <summary>Adds more to an object of an earlier method (line 909 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private void Create89(ControlTemplate controlTemplate1)
    {
        var trigger8 = new Trigger { Property = ComboBox.IsDropDownOpenProperty, Value = true };
        var doubleAnimation11 = new DoubleAnimation { From = 0.0, To = Double180, Duration = ThemeBuildSupport.DurationOf(Text000000167) };
        doubleAnimation11.SetValue(Storyboard.TargetNameProperty, TextChevronIcon);
        doubleAnimation11.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, RotateTransform.AngleProperty));
        var circleEase13 = new CircleEase { EasingMode = EasingMode.EaseOut };
        ThemeBuildSupport.Freeze(circleEase13);
        var doubleAnimation12 = new DoubleAnimation { From = DoubleMinus90, To = 0.0, Duration = ThemeBuildSupport.DurationOf(Text000000167), EasingFunction = circleEase13 };
        doubleAnimation12.SetValue(Storyboard.TargetNameProperty, TextDropDownBorder);
        doubleAnimation12.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, TranslateTransform.YProperty));
        var storyboard10 = new Storyboard();
        storyboard10.Children.Add(doubleAnimation11);
        storyboard10.Children.Add(doubleAnimation12);
        var beginStoryboard9 = new BeginStoryboard { Storyboard = storyboard10 };
        trigger8.EnterActions.Add(beginStoryboard9);
        var doubleAnimation16 = new DoubleAnimation { From = Double180, To = 0.0, Duration = ThemeBuildSupport.DurationOf(Text000000167) };
        doubleAnimation16.SetValue(Storyboard.TargetNameProperty, TextChevronIcon);
        doubleAnimation16.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, RotateTransform.AngleProperty));
        var storyboard15 = new Storyboard();
        storyboard15.Children.Add(doubleAnimation16);
        var beginStoryboard14 = new BeginStoryboard { Storyboard = storyboard15 };
        trigger8.ExitActions.Add(beginStoryboard14);
        controlTemplate1.Triggers.Add(trigger8);
        Create90(controlTemplate1);
    }

    /// <summary>Adds more to an object of an earlier method (line 930 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private void Create90(ControlTemplate controlTemplate1)
    {
        var trigger17 = new Trigger { Property = ItemsControl.HasItemsProperty, Value = false };
        trigger17.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, (double)_resources[ResourceKeys.ComboBoxPopupMinHeight]!, TextDropDownBorder));
        controlTemplate1.Triggers.Add(trigger17);
        var trigger18 = new Trigger { Property = Popup.AllowsTransparencyProperty, Value = false, SourceName = TextPART_Popup };
        trigger18.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text0), TextDropDownBorder));
        controlTemplate1.Triggers.Add(trigger18);
        var trigger19 = new Trigger { Property = ItemsControl.IsGroupingProperty, Value = true };
        trigger19.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        controlTemplate1.Triggers.Add(trigger19);
        var trigger20 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger20.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("ComboBoxBackgroundPointerOver"), TextContentBorder));
        trigger20.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("ComboBoxBorderBrushPointerOver"), TextContentBorder));
        trigger20.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("ComboBoxForegroundPointerOver"), TextPART_EditableTextBox));
        controlTemplate1.Triggers.Add(trigger20);
        var trigger21 = new Trigger { Property = UIElement.IsFocusedProperty, Value = true };
        trigger21.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("ComboBoxForegroundFocused"), TextPART_EditableTextBox));
        trigger21.Setters.Add(new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.ComboBoxEditableDropDownGlyphForeground), TextChevronIcon));
        controlTemplate1.Triggers.Add(trigger21);
        var trigger22 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true, SourceName = TextToggleButton };
        trigger22.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("ComboBoxDropDownBackgroundPointerOver"), TextDropDownOverlay));
        controlTemplate1.Triggers.Add(trigger22);
        var trigger23 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true, SourceName = TextToggleButton };
        trigger23.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("ComboBoxDropDownBackgroundPointerPressed"), TextDropDownOverlay));
        controlTemplate1.Triggers.Add(trigger23);
        var multiTrigger24 = new MultiTrigger();
        multiTrigger24.Conditions.Add(new Condition { Property = UIElement.IsFocusedProperty, Value = true });
        multiTrigger24.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true, SourceName = TextToggleButton });
        multiTrigger24.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("ComboBoxDropDownBackgroundPointerOver"), TextDropDownOverlay));
        Create91(multiTrigger24);
        controlTemplate1.Triggers.Add(multiTrigger24);
        Create92(controlTemplate1);
    }

    /// <summary>Creates top level resource 36 of the dictionary (line 986 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create93()
    {
        var style1 = new Style(typeof(ComboBox));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, new DynamicResourceExtension(ResourceKeys.DefaultControlFocusVisualStyle)));
        style1.Setters.Add(new Setter(FrameworkElement.ContextMenuProperty, new DynamicResourceExtension(ResourceKeys.DefaultControlContextMenu)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.ComboBoxForeground)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ComboBoxBackground")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("ComboBoxBorderBrush")));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, (Thickness)_resources[ResourceKeys.ComboBoxBorderThemeThickness]!));
        style1.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.IsDeferredScrollingEnabledProperty, false));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension(ResourceKeys.TextControlThemeMinHeight)));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, new DynamicResourceExtension(ResourceKeys.TextControlThemeMinWidth)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, new DynamicResourceExtension(ResourceKeys.ComboBoxPadding)));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.ControlCornerRadius)));
        style1.Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None));
        style1.Setters.Add(new Setter(Popup.PlacementProperty, PlacementMode.Bottom));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[ResourceKeys.DefaultComboBoxTemplate]!));
        var trigger2 = new Trigger { Property = ComboBox.IsEditableProperty, Value = true };
        trigger2.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[ResourceKeys.EditableComboBoxTemplate]!));
        style1.Triggers.Add(trigger2);
        return style1;
    }

    /// <summary>Creates top level resource 37 of the dictionary (line 1016 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create94()
    {
        return new(typeof(ComboBoxItem), (Style)_resources[ResourceKeys.DefaultComboBoxItemStyle]!);
    }

    /// <summary>Creates top level resource 38 of the dictionary (line 1017 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create95()
    {
        return new(typeof(ComboBox), (Style)_resources[ResourceKeys.DefaultComboBoxStyle]!);
    }

    /// <summary>Creates top level resource 40 of the dictionary (line 1028 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create97()
    {
        var style1 = new Style(typeof(ContextMenu));
        style1.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("ContextMenuForeground")));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("ContextMenuForeground")));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ContextMenuBackground")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("ContextMenuBorderBrush")));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, (Thickness)_resources[ResourceKeys.ContextMenuBorderThickness]!));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double140));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(ContextMenu.HasDropShadowProperty, false));
        style1.Setters.Add(new Setter(Grid.IsSharedSizeScopeProperty, true));
        style1.Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border3.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0303));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text8));
        border3.SetValue(UIElement.RenderTransformProperty, ThemeBuildSupport.Fresh(Create77));
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer));
        scrollViewer4.SetValue(ScrollViewer.CanContentScrollProperty, true);
        scrollViewer4.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled);
        scrollViewer4.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
        var stackPanel5 = new FrameworkElementFactory(typeof(StackPanel));
        stackPanel5.SetValue(UIElement.ClipToBoundsProperty, true);
        stackPanel5.SetValue(Panel.IsItemsHostProperty, true);
        Create99(stackPanel5);
        scrollViewer4.AppendChild(stackPanel5);
        border3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(ContextMenu)) { VisualTree = border3 };
        Create100(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 41 of the dictionary (line 1072 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create101()
    {
        return new(typeof(ContextMenu), (Style)_resources[ResourceKeys.DefaultContextMenuStyle]!);
    }

    /// <summary>Creates top level resource 45 of the dictionary (line 1102 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create105()
    {
        var style1 = new Style(typeof(Button));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), TextBorder);
        rectangle4.SetValue(Shape.FillProperty, ThemeBuildSupport.Fresh(Create106));
        rectangle4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        rectangle4.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        grid3.AppendChild(rectangle4);
        var polygon5 = new FrameworkElementFactory(typeof(Polygon), TextArrow);
        polygon5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("8,8,3,3"));
        polygon5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        polygon5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        polygon5.SetValue(UIElement.OpacityProperty, Double0_15);
        polygon5.SetValue(Polygon.PointsProperty, ThemeBuildSupport.PointCollectionOf("0,10 10,10 10,0"));
        polygon5.SetValue(Shape.StretchProperty, Stretch.Uniform);
        polygon5.SetValue(Shape.FillProperty, ThemeBuildSupport.Fresh(Create107));
        grid3.AppendChild(polygon5);
        grid3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create108));
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 1114 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private VisualStateGroup[] Create108()
    {
        var visualState2 = new VisualState { Name = TextNormal };
        var easingColorKeyFrame6 = new EasingColorKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = (Color)_resources[ResourceKeys.ControlMouseOverColor]! };
        ThemeBuildSupport.Freeze(easingColorKeyFrame6);
        var colorAnimationUsingKeyFrames5 = new ColorAnimationUsingKeyFrames();
        colorAnimationUsingKeyFrames5.SetValue(Storyboard.TargetNameProperty, TextBorder);
        colorAnimationUsingKeyFrames5.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, Shape.FillProperty, SolidColorBrush.ColorProperty));
        _ = colorAnimationUsingKeyFrames5.KeyFrames.Add(easingColorKeyFrame6);
        var storyboard4 = new Storyboard();
        storyboard4.Children.Add(colorAnimationUsingKeyFrames5);
        var visualState3 = new VisualState { Name = TextMouseOver, Storyboard = storyboard4 };
        var visualState7 = new VisualState { Name = TextPressed };
        var visualState8 = new VisualState { Name = TextDisabled };
        var visualStateGroup1 = new VisualStateGroup { Name = TextCommonStates };
        _ = visualStateGroup1.States.Add(visualState2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState7);
        _ = visualStateGroup1.States.Add(visualState8);
        return [visualStateGroup1];
    }

    /// <summary>Creates top level resource 47 of the dictionary (line 1161 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create110()
    {
        var style1 = new Style(typeof(DataGridCell));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Stretch));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double32));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[ResourceKeys.DataGridCellFocusVisual]!));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border3.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(FrameworkElement.HorizontalAlignmentProperty));
        border3.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(FrameworkElement.VerticalAlignmentProperty));
        border3.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        border3.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(contentPresenter4);
        border3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create111));
        var controlTemplate2 = new ControlTemplate(typeof(DataGridCell)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = DataGridCell.IsSelectedProperty, Value = true };
        trigger5.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("DataGridRowSelectedBackgroundThemeBrush"), TextBorder));
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("DataGridRowSelectedForegroundThemeBrush")));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsFocusedProperty, Value = true };
        trigger6.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1), TextBorder));
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(DataGrid.FocusBorderBrushKey), TextBorder));
        controlTemplate2.Triggers.Add(trigger6);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }
}
