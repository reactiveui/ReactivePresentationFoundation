// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Royale/Themes/Royale.NormalColor.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>Part 10 of the theme dictionary themes/royale.normalcolor: static methods that create its resources.</summary>
internal sealed partial class RoyaleNormalColorDictionary
{
    /// <summary>Creates top level resource 175 of the dictionary (line 5633 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create346()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text46CA44), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text1B9B1A), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 176 of the dictionary (line 5643 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create347()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text70D66F), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text46CA44), Offset = Double0_2 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 177 of the dictionary (line 5654 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create348()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFBCE7C), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextF7B335), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 178 of the dictionary (line 5664 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create349()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFAC055), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextC7902A), Offset = Double0_8 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 179 of the dictionary (line 5674 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create350()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFAC055), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextC7902A), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 180 of the dictionary (line 5684 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create351()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFBCE7C), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextF7B335), Offset = Double0_2 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 181 of the dictionary (line 5695 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create352()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#70BA66"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#229412"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 182 of the dictionary (line 5705 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create353()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text46A638), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text1B770E), Offset = Double0_8 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 183 of the dictionary (line 5715 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create354()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text46A638), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text1B770E), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 185 of the dictionary (line 5728 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create356()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFAEB1AF"), Offset = Double0_1 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite), Offset = Double0_9 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(Text102), StartPoint = ThemeBuildSupport.PointOf(Text00) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6041 of the XAML).</summary>
    /// <param name="tickBar9">The object to add to.</param>
    private static void Create370(FrameworkElementFactory tickBar9)
    {
        tickBar9.SetValue(Grid.RowProperty, Int2);
        tickBar9.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        tickBar9.SetValue(TickBar.PlacementProperty, TickBarPlacement.Bottom);
        tickBar9.SetValue(TickBar.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        tickBar9.SetValue(FrameworkElement.HeightProperty, Double4);
    }

    /// <summary>Adds more to an object of an earlier method (line 6157 of the XAML).</summary>
    /// <param name="tickBar18">The object to add to.</param>
    private static void Create375(FrameworkElementFactory tickBar18)
    {
        tickBar18.SetValue(TickBar.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        tickBar18.SetValue(FrameworkElement.WidthProperty, Double4);
    }

    /// <summary>Creates top level resource 190 of the dictionary (line 6255 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create379()
    {
        var style1 = new Style(typeof(StatusBar));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf("#FFF0F3F8")));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.FontFamilyProperty, new DynamicResourceExtension(SystemFonts.StatusFontFamilyKey)));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, new DynamicResourceExtension(SystemFonts.StatusFontSizeKey)));
        style1.Setters.Add(new Setter(Control.FontStyleProperty, new DynamicResourceExtension(SystemFonts.StatusFontStyleKey)));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, new DynamicResourceExtension(SystemFonts.StatusFontWeightKey)));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var itemsPresenter4 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(itemsPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(StatusBar)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 191 of the dictionary (line 6283 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create380()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf("#FFD6D5D9")));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 1.0));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 1.0));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate(typeof(Separator)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 192 of the dictionary (line 6304 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create381()
    {
        var style1 = new Style(typeof(StatusBarItem));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text3)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(StatusBarItem)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger5);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 193 of the dictionary (line 6343 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create382()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFCFCFE), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFF4F3EE), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 194 of the dictionary (line 6353 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create383()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFCFCFE), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFF4F3EE), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text012), EndPoint = ThemeBuildSupport.PointOf(Text00) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 195 of the dictionary (line 6363 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create384()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFCFCFE), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFF4F3EE), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text102) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 196 of the dictionary (line 6373 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create385()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFCFCFE), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFF4F3EE), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text00) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 197 of the dictionary (line 6383 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create386()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFC9C7BA") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 198 of the dictionary (line 6385 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create387()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#879BB3") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6420 of the XAML).</summary>
    /// <param name="tabPanel8">The object to add to.</param>
    private static void Create389(FrameworkElementFactory tabPanel8)
    {
        tabPanel8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,2,2,0"));
        tabPanel8.SetValue(Panel.IsItemsHostProperty, true);
    }

    /// <summary>Adds more to an object of an earlier method (line 6427 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create390(FrameworkElementFactory grid3)
    {
        var border9 = new FrameworkElementFactory(typeof(Border), TextContentPanel);
        border9.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0011));
        border9.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#D0CEBF"));
        border9.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        border9.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
        border9.SetValue(KeyboardNavigation.TabIndexProperty, Int2);
        border9.SetValue(Grid.ColumnProperty, 0);
        border9.SetValue(Grid.RowProperty, 1);
        var border10 = new FrameworkElementFactory(typeof(Border));
        border10.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border10.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        var border11 = new FrameworkElementFactory(typeof(Border));
        border11.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var contentPresenter12 = new FrameworkElementFactory(typeof(ContentPresenter), "PART_SelectedContentHost");
        contentPresenter12.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter12.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter12.SetValue(ContentPresenter.ContentSourceProperty, "SelectedContent");
        border11.AppendChild(contentPresenter12);
        border10.AppendChild(border11);
        border9.AppendChild(border10);
        grid3.AppendChild(border9);
    }

    /// <summary>Adds more to an object of an earlier method (line 6531 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create393(ControlTemplate controlTemplate2)
    {
        var trigger12 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger12.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger12);
    }

    /// <summary>Creates top level resource 200 of the dictionary (line 6545 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create394()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,3,3,1"));
        rectangle3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle3.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlTextBrushKey);
        rectangle3.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text12));
        rectangle3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 201 of the dictionary (line 6564 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create395()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFFFF), Offset = Double0_2 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFB0C4DC"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 202 of the dictionary (line 6576 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create396()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFFFF), Offset = Double0_3 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFC6DAF2"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 203 of the dictionary (line 6588 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create397()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextFFFCFCFE) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 204 of the dictionary (line 6590 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create398()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextFFF5F4EA) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 205 of the dictionary (line 6592 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create399()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFFFC73C") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 206 of the dictionary (line 6594 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create400()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFE68B2C") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6639 of the XAML).</summary>
    /// <param name="border8">The object to add to.</param>
    private static void Create404(FrameworkElementFactory border8)
    {
        border8.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border8.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var contentPresenter9 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter9.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter9.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter9.SetBinding(
            FrameworkElement.HorizontalAlignmentProperty,
            new Binding { Path = new(Control.HorizontalContentAlignmentProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ItemsControl) } });
        contentPresenter9.SetBinding(
            FrameworkElement.VerticalAlignmentProperty,
            new Binding { Path = new(Control.VerticalContentAlignmentProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ItemsControl) } });
        contentPresenter9.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        border8.AppendChild(contentPresenter9);
    }

    /// <summary>Adds more to an object of an earlier method (line 6715 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create407(ControlTemplate controlTemplate2)
    {
        var multiTrigger18 = new MultiTrigger();
        multiTrigger18.Conditions.Add(new Condition { Property = TabItem.IsSelectedProperty, Value = true });
        multiTrigger18.Conditions.Add(new Condition { Property = TabItem.TabStripPlacementProperty, Value = Dock.Top });
        multiTrigger18.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-2,-2,-2,-1")));
        controlTemplate2.Triggers.Add(multiTrigger18);
        var multiTrigger19 = new MultiTrigger();
        multiTrigger19.Conditions.Add(new Condition { Property = TabItem.IsSelectedProperty, Value = true });
        multiTrigger19.Conditions.Add(new Condition { Property = TabItem.TabStripPlacementProperty, Value = Dock.Bottom });
        multiTrigger19.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-2")));
        controlTemplate2.Triggers.Add(multiTrigger19);
        var multiTrigger20 = new MultiTrigger();
        multiTrigger20.Conditions.Add(new Condition { Property = TabItem.IsSelectedProperty, Value = true });
        multiTrigger20.Conditions.Add(new Condition { Property = TabItem.TabStripPlacementProperty, Value = Dock.Left });
        multiTrigger20.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-2,-2,-1,-2")));
        controlTemplate2.Triggers.Add(multiTrigger20);
        var multiTrigger21 = new MultiTrigger();
        multiTrigger21.Conditions.Add(new Condition { Property = TabItem.IsSelectedProperty, Value = true });
        multiTrigger21.Conditions.Add(new Condition { Property = TabItem.TabStripPlacementProperty, Value = Dock.Right });
        multiTrigger21.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-1,-2,-2,-2")));
        controlTemplate2.Triggers.Add(multiTrigger21);
    }

    /// <summary>Adds more to an object of an earlier method (line 6831 of the XAML).</summary>
    /// <param name="multiTrigger6">The object to add to.</param>
    private static void Create409(MultiTrigger multiTrigger6)
    {
        multiTrigger6.Setters.Add(new Setter(TextBoxBase.SelectionBrushProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightBrushKey)));
        multiTrigger6.Setters.Add(new Setter(TextBoxBase.SelectionTextBrushProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightTextBrushKey)));
    }

    /// <summary>Creates a resource of a local dictionary (line 6850 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create412()
    {
        var style1 = new Style(typeof(FlowDocument));
        style1.Setters.Add(new Setter(FrameworkContentElement.OverridesDefaultStyleProperty, true));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6931 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create415(Style style1)
    {
        var multiTrigger6 = new MultiTrigger();
        multiTrigger6.Conditions.Add(new Condition { Property = PasswordBox.IsInactiveSelectionHighlightEnabledProperty, Value = true });
        multiTrigger6.Conditions.Add(new Condition { Property = PasswordBox.IsSelectionActiveProperty, Value = false });
        multiTrigger6.Setters.Add(new Setter(PasswordBox.SelectionBrushProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightBrushKey)));
        multiTrigger6.Setters.Add(new Setter(PasswordBox.SelectionTextBrushProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightTextBrushKey)));
        style1.Triggers.Add(multiTrigger6);
    }

    /// <summary>Creates top level resource 214 of the dictionary (line 6959 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create416()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        var border5 = new FrameworkElementFactory(typeof(Border));
        border5.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0011));
        border5.SetResourceReference(Border.BackgroundProperty, SystemColors.ControlBrushKey);
        border5.SetResourceReference(Border.BorderBrushProperty, SystemColors.ControlDarkDarkBrushKey);
        grid4.AppendChild(border5);
        var border6 = new FrameworkElementFactory(typeof(Border));
        border6.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0011));
        border6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border6.SetResourceReference(Border.BackgroundProperty, SystemColors.ControlLightLightBrushKey);
        border6.SetResourceReference(Border.BorderBrushProperty, SystemColors.ControlDarkBrushKey);
        grid4.AppendChild(border6);
        var border7 = new FrameworkElementFactory(typeof(Border));
        border7.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        border7.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid4.AppendChild(border7);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 215 of the dictionary (line 6995 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create417()
    {
        var style1 = new Style(typeof(ToolTip));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(SystemColors.WindowFrameBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.InfoBrushKey)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.InfoTextBrushKey)));
        style1.Setters.Add(new Setter(Control.FontFamilyProperty, new DynamicResourceExtension(SystemFonts.StatusFontFamilyKey)));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, new DynamicResourceExtension(SystemFonts.StatusFontSizeKey)));
        style1.Setters.Add(new Setter(Control.FontStyleProperty, new DynamicResourceExtension(SystemFonts.StatusFontStyleKey)));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, new DynamicResourceExtension(SystemFonts.StatusFontWeightKey)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("1,1,3,1")));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(ToolTip.HasDropShadowProperty, new DynamicResourceExtension(SystemParameters.DropShadowKey)));
        style1.Setters.Add(new Setter(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled));
        var systemDropShadowChrome3 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome3.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent));
        systemDropShadowChrome3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var border4 = new FrameworkElementFactory(typeof(Border));
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border4.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter5.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter5.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter5.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border4.AppendChild(contentPresenter5);
        systemDropShadowChrome3.AppendChild(border4);
        var controlTemplate2 = new ControlTemplate(typeof(ToolTip)) { VisualTree = systemDropShadowChrome3 };
        Create418(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7038 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create418(ControlTemplate controlTemplate2)
    {
        var trigger6 = new Trigger { Property = ToolTip.HasDropShadowProperty, Value = true };
        trigger6.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger6.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate2.Triggers.Add(trigger6);
    }

    /// <summary>Adds more to an object of an earlier method (line 7099 of the XAML).</summary>
    /// <param name="trigger6">The object to add to.</param>
    private static void Create420(Trigger trigger6)
    {
        trigger6.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true, "_tv_scrollviewer_"));
    }

    /// <summary>Adds more to an object of an earlier method (line 7108 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create421(Style style1)
    {
        var trigger7 = new Trigger { Property = VirtualizingPanel.IsVirtualizingProperty, Value = true };
        var virtualizingStackPanel9 = new FrameworkElementFactory(typeof(VirtualizingStackPanel));
        var itemsPanelTemplate8 = new ItemsPanelTemplate { VisualTree = virtualizingStackPanel9 };
        trigger7.Setters.Add(new Setter(ItemsControl.ItemsPanelProperty, itemsPanelTemplate8));
        style1.Triggers.Add(trigger7);
    }

    /// <summary>Creates top level resource 217 of the dictionary (line 7126 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create422()
    {
        var style1 = new Style(typeof(ToggleButton));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double19));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double13));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(FrameworkElement.WidthProperty, Double19);
        border3.SetValue(FrameworkElement.HeightProperty, Double13);
        border3.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var border4 = new FrameworkElementFactory(typeof(Border));
        border4.SetValue(FrameworkElement.WidthProperty, Double9);
        border4.SetValue(FrameworkElement.HeightProperty, Double9);
        border4.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border4.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#FF7898B5"));
        border4.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text1));
        border4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var gradientStop6 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite), Offset = Double0_2 };
        ThemeBuildSupport.Freeze(gradientStop6);
        var gradientStop7 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFC0B7A6"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop7);
        var linearGradientBrush5 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text11) };
        linearGradientBrush5.GradientStops.Add(gradientStop6);
        linearGradientBrush5.GradientStops.Add(gradientStop7);
        ThemeBuildSupport.Freeze(linearGradientBrush5);
        border4.SetValue(Border.BackgroundProperty, linearGradientBrush5);
        var path8 = new FrameworkElementFactory(typeof(ShapePath), "ExpandPath");
        path8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1111));
        path8.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextBlack));
        path8.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0 2 L 0 3 L 2 3 L 2 5 L 3 5 L 3 3 L 5 3 L 5 2 L 3 2 L 3 0 L 2 0 L 2 2 Z"));
        border4.AppendChild(path8);
        border3.AppendChild(border4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        Create423(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7164 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create423(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger9.Setters.Add(new Setter(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0 2 L 0 3 L 5 3 L 5 2 Z"), "ExpandPath"));
        controlTemplate2.Triggers.Add(trigger9);
    }

    /// <summary>Creates top level resource 218 of the dictionary (line 7184 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create424()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7215 of the XAML).</summary>
    /// <param name="columnDefinition6">The object to add to.</param>
    private static void Create426(FrameworkElementFactory columnDefinition6)
    {
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text33));
    }

    /// <summary>Adds more to an object of an earlier method (line 7243 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create428(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = TreeViewItem.IsExpandedProperty, Value = false };
        trigger7.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, "ItemsHost"));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = ItemsControl.HasItemsProperty, Value = false };
        trigger8.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Hidden, TextExpander));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = TreeViewItem.IsSelectedProperty, Value = true };
        trigger9.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), TextBd));
        trigger9.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger9);
        var multiTrigger10 = new MultiTrigger();
        multiTrigger10.Conditions.Add(new Condition { Property = TreeViewItem.IsSelectedProperty, Value = true });
        multiTrigger10.Conditions.Add(new Condition { Property = TreeViewItem.IsSelectionActiveProperty, Value = false });
        multiTrigger10.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightBrushKey), TextBd));
        multiTrigger10.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightTextBrushKey)));
        controlTemplate2.Triggers.Add(multiTrigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger11);
    }

    /// <summary>Creates top level resource 220 of the dictionary (line 7303 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create430()
    {
        var style1 = new Style(typeof(UserControl));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(UserControl)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 221 of the dictionary (line 7327 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create431()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var adornerDecorator4 = new FrameworkElementFactory(typeof(AdornerDecorator));
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter));
        adornerDecorator4.AppendChild(contentPresenter5);
        grid3.AppendChild(adornerDecorator4);
        var resizeGrip6 = new FrameworkElementFactory(typeof(ResizeGrip), TextWindowResizeGrip);
        resizeGrip6.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        resizeGrip6.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        resizeGrip6.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        resizeGrip6.SetValue(Control.IsTabStopProperty, false);
        grid3.AppendChild(resizeGrip6);
        border2.AppendChild(grid3);
        var controlTemplate1 = new ControlTemplate(typeof(Window)) { VisualTree = border2 };
        var multiTrigger7 = new MultiTrigger();
        multiTrigger7.Conditions.Add(new Condition { Property = Window.ResizeModeProperty, Value = ResizeMode.CanResizeWithGrip });
        multiTrigger7.Conditions.Add(new Condition { Property = Window.WindowStateProperty, Value = WindowState.Normal });
        multiTrigger7.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextWindowResizeGrip));
        controlTemplate1.Triggers.Add(multiTrigger7);
        return controlTemplate1;
    }

    /// <summary>Creates top level resource 223 of the dictionary (line 7394 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static JournalEntryListConverter Create433()
    {
        return new();
    }

    /// <summary>Creates top level resource 224 of the dictionary (line 7397 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create434()
    {
        var style1 = new Style(typeof(MenuItem));
        style1.Setters.Add(new Setter(HeaderedItemsControl.HeaderProperty, new Binding { Path = new("Name") }));
        style1.Setters.Add(new Setter(MenuItem.CommandProperty, NavigationCommands.NavigateJournal));
        style1.Setters.Add(
            new Setter(MenuItem.CommandTargetProperty, new Binding { RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(NavigationWindow) } }));
        style1.Setters.Add(new Setter(MenuItem.CommandParameterProperty, new Binding { RelativeSource = RelativeSource.Self }));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7467 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create439(ControlTemplate controlTemplate2)
    {
        var trigger11 = new Trigger { Property = MenuItem.IsSuspendingPopupAnimationProperty, Value = true };
        trigger11.Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, TextPART_Popup));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger12.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), TextArrow));
        trigger12.Setters.Add(new Setter(Panel.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), TextPanel));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger13.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), TextArrow));
        controlTemplate2.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger14.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger14.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true, TextShdw));
        trigger14.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate2.Triggers.Add(trigger14);
        var trigger15 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextSubMenuScrollViewer };
        trigger15.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        trigger15.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        controlTemplate2.Triggers.Add(trigger15);
    }

    /// <summary>Creates top level resource 226 of the dictionary (line 7519 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create440()
    {
        var style1 = new Style(typeof(Menu));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var itemsPanelTemplate2 = new ItemsPanelTemplate { VisualTree = dockPanel3 };
        style1.Setters.Add(new Setter(ItemsControl.ItemsPanelProperty, itemsPanelTemplate2));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0000)));
        style1.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.None));
        style1.Setters.Add(new Setter(Menu.IsMainMenuProperty, false));
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter));
        var controlTemplate4 = new ControlTemplate(typeof(Menu)) { VisualTree = itemsPresenter5 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate4));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7583 of the XAML).</summary>
    /// <param name="rectangle7">The object to add to.</param>
    private static void Create442(FrameworkElementFactory rectangle7)
    {
        rectangle7.SetResourceReference(Shape.FillProperty, SystemColors.ControlLightLightBrushKey);
    }

    /// <summary>Adds more to an object of an earlier method (line 7617 of the XAML).</summary>
    /// <param name="ellipse14">The object to add to.</param>
    private static void Create444(FrameworkElementFactory ellipse14)
    {
        var gradientStop19 = new GradientStop { Color = ThemeBuildSupport.ColorOf("black"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop19);
        var gradientStop20 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#ccffffff"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop20);
        var linearGradientBrush18 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush18.GradientStops.Add(gradientStop19);
        linearGradientBrush18.GradientStops.Add(gradientStop20);
        ThemeBuildSupport.Freeze(linearGradientBrush18);
        ellipse14.SetValue(Shape.StrokeProperty, linearGradientBrush18);
    }

    /// <summary>Adds more to an object of an earlier method (line 7631 of the XAML).</summary>
    /// <param name="grid13">The object to add to.</param>
    private static void Create445(FrameworkElementFactory grid13)
    {
        var ellipse18 = new FrameworkElementFactory(typeof(Ellipse), TextEllipseShine);
        ellipse18.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        ellipse18.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,5,5,15"));
        var gradientStop20 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#aaffffff"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop20);
        var gradientStop21 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextTransparent2), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop21);
        var linearGradientBrush19 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush19.GradientStops.Add(gradientStop20);
        linearGradientBrush19.GradientStops.Add(gradientStop21);
        ThemeBuildSupport.Freeze(linearGradientBrush19);
        ellipse18.SetValue(Shape.FillProperty, linearGradientBrush19);
        grid13.AppendChild(ellipse18);
        var path22 = new FrameworkElementFactory(typeof(ShapePath), TextArrow);
        path22.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite2));
        path22.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(Text086403));
        path22.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM0520468c0002034003606790102));
        var scaleTransform24 = new ScaleTransform { ScaleX = Double0_65, ScaleY = Double0_65 };
        ThemeBuildSupport.Freeze(scaleTransform24);
        var translateTransform25 = new TranslateTransform { X = Double11_5, Y = Double10 };
        ThemeBuildSupport.Freeze(translateTransform25);
        var transformGroup23 = new TransformGroup();
        transformGroup23.Children.Add(scaleTransform24);
        transformGroup23.Children.Add(translateTransform25);
        ThemeBuildSupport.Freeze(transformGroup23);
        path22.SetValue(UIElement.RenderTransformProperty, transformGroup23);
        grid13.AppendChild(path22);
    }

    /// <summary>Adds more to an object of an earlier method (line 7706 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create448(ControlTemplate controlTemplate2)
    {
        var trigger8 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        var gradientStop10 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite2), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop10);
        var gradientStop11 = new GradientStop { Color = ThemeBuildSupport.ColorOf("gray"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop11);
        var linearGradientBrush9 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush9.GradientStops.Add(gradientStop10);
        linearGradientBrush9.GradientStops.Add(gradientStop11);
        ThemeBuildSupport.Freeze(linearGradientBrush9);
        trigger8.Setters.Add(new Setter(Shape.FillProperty, linearGradientBrush9, TextEllipseBackground));
        controlTemplate2.Triggers.Add(trigger8);
        var multiTrigger12 = new MultiTrigger();
        multiTrigger12.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger12.Conditions.Add(new Condition { Property = UIElement.IsEnabledProperty, Value = true });
        var gradientStop14 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text25B40E), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop14);
        var gradientStop15 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text086403), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop15);
        var linearGradientBrush13 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush13.GradientStops.Add(gradientStop14);
        linearGradientBrush13.GradientStops.Add(gradientStop15);
        ThemeBuildSupport.Freeze(linearGradientBrush13);
        multiTrigger12.Setters.Add(new Setter(Shape.FillProperty, linearGradientBrush13, TextEllipseBackground));
        multiTrigger12.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent), TextNavWinMenu));
        multiTrigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextL1));
        multiTrigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextR1));
        multiTrigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextT1));
        multiTrigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextB1));
        controlTemplate2.Triggers.Add(multiTrigger12);
        Create449(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 7763 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create449(ControlTemplate controlTemplate2)
    {
        var trigger16 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        var gradientStop18 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text25B40E), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop18);
        var gradientStop19 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text086403), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop19);
        var linearGradientBrush17 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush17.GradientStops.Add(gradientStop18);
        linearGradientBrush17.GradientStops.Add(gradientStop19);
        ThemeBuildSupport.Freeze(linearGradientBrush17);
        trigger16.Setters.Add(new Setter(Shape.FillProperty, linearGradientBrush17, TextEllipseBackground));
        var scaleTransform21 = new ScaleTransform { ScaleX = Double0_65, ScaleY = Double0_65 };
        ThemeBuildSupport.Freeze(scaleTransform21);
        var translateTransform22 = new TranslateTransform { X = Double10, Y = Double12 };
        ThemeBuildSupport.Freeze(translateTransform22);
        var transformGroup20 = new TransformGroup();
        transformGroup20.Children.Add(scaleTransform21);
        transformGroup20.Children.Add(translateTransform22);
        ThemeBuildSupport.Freeze(transformGroup20);
        trigger16.Setters.Add(new Setter(UIElement.RenderTransformProperty, transformGroup20, TextArrow));
        var translateTransform23 = new TranslateTransform { X = 0.0, Y = Double2 };
        ThemeBuildSupport.Freeze(translateTransform23);
        trigger16.Setters.Add(new Setter(UIElement.RenderTransformProperty, translateTransform23, TextEllipseShine));
        controlTemplate2.Triggers.Add(trigger16);
        var trigger24 = new Trigger { Property = MenuItem.IsSubmenuOpenProperty, Value = true };
        trigger24.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextL2));
        trigger24.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextR2));
        trigger24.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextT2));
        trigger24.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextB2));
        controlTemplate2.Triggers.Add(trigger24);
    }
}
