// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Themes/Fluent.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Microsoft.Windows.Themes;

/// <summary>Part 10 of the theme dictionary themes/fluent: static methods that create its resources.</summary>
internal sealed partial class FluentDictionary
{
    /// <summary>Creates the visual state groups of an instance of a template (line 4006 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create363()
    {
        var doubleAnimation4 = new DoubleAnimation { To = Double0_86, Duration = ThemeBuildSupport.DurationOf(Text0001) };
        doubleAnimation4.SetValue(Storyboard.TargetNameProperty, TextSliderInnerThumb);
        doubleAnimation4.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, ScaleTransform.ScaleXProperty));
        var doubleAnimation5 = new DoubleAnimation { To = Double0_86, Duration = ThemeBuildSupport.DurationOf(Text0001) };
        doubleAnimation5.SetValue(Storyboard.TargetNameProperty, TextSliderInnerThumb);
        doubleAnimation5.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, ScaleTransform.ScaleYProperty));
        var storyboard3 = new Storyboard();
        storyboard3.Children.Add(doubleAnimation4);
        storyboard3.Children.Add(doubleAnimation5);
        var visualState2 = new VisualState { Name = TextNormal, Storyboard = storyboard3 };
        var doubleAnimation8 = new DoubleAnimation { To = Double1_167, Duration = ThemeBuildSupport.DurationOf(Text0001) };
        doubleAnimation8.SetValue(Storyboard.TargetNameProperty, TextSliderInnerThumb);
        doubleAnimation8.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, ScaleTransform.ScaleXProperty));
        var doubleAnimation9 = new DoubleAnimation { To = Double1_167, Duration = ThemeBuildSupport.DurationOf(Text0001) };
        doubleAnimation9.SetValue(Storyboard.TargetNameProperty, TextSliderInnerThumb);
        doubleAnimation9.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, ScaleTransform.ScaleYProperty));
        var storyboard7 = new Storyboard();
        storyboard7.Children.Add(doubleAnimation8);
        storyboard7.Children.Add(doubleAnimation9);
        var visualState6 = new VisualState { Name = TextMouseOver, Storyboard = storyboard7 };
        var doubleAnimation12 = new DoubleAnimation { To = Double0_71, Duration = ThemeBuildSupport.DurationOf(Text0001) };
        doubleAnimation12.SetValue(Storyboard.TargetNameProperty, TextSliderInnerThumb);
        doubleAnimation12.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, ScaleTransform.ScaleXProperty));
        var doubleAnimation13 = new DoubleAnimation { To = Double0_71, Duration = ThemeBuildSupport.DurationOf(Text0001) };
        doubleAnimation13.SetValue(Storyboard.TargetNameProperty, TextSliderInnerThumb);
        doubleAnimation13.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, ScaleTransform.ScaleYProperty));
        var storyboard11 = new Storyboard();
        storyboard11.Children.Add(doubleAnimation12);
        storyboard11.Children.Add(doubleAnimation13);
        var visualState10 = new VisualState { Name = TextPressed, Storyboard = storyboard11 };
        var visualStateGroup1 = new VisualStateGroup { Name = TextCommonStates };
        _ = visualStateGroup1.States.Add(visualState2);
        _ = visualStateGroup1.States.Add(visualState6);
        _ = visualStateGroup1.States.Add(visualState10);
        return [visualStateGroup1];
    }

    /// <summary>Adds more to an object of an earlier method (line 4044 of the XAML).</summary>
    /// <param name="border9">The object to add to.</param>
    private static void Create365(FrameworkElementFactory border9)
    {
        border9.SetValue(FrameworkElement.HeightProperty, Double4);
        border9.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        border9.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text2));
        border9.SetResourceReference(Border.BackgroundProperty, ResourceKeys.SliderThumbBackground);
        border9.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0));
    }

    /// <summary>Adds more to an object of an earlier method (line 4045 of the XAML).</summary>
    /// <param name="canvas8">The object to add to.</param>
    private static void Create366(FrameworkElementFactory canvas8)
    {
        var border10 = new FrameworkElementFactory(typeof(Border), TextPART_SelectedRange);
        border10.SetValue(FrameworkElement.HeightProperty, Double4);
        border10.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        border10.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text2));
        border10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0000));
        border10.SetResourceReference(Border.BackgroundProperty, ResourceKeys.SliderThumbBackground);
        border10.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0));
        canvas8.AppendChild(border10);
    }

    /// <summary>Adds more to an object of an earlier method (line 4062 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create368(ControlTemplate controlTemplate1)
    {
        var trigger10 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.TopLeft };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextTopTick));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.BottomRight };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextBottomTick));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.Both };
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextTopTick));
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextBottomTick));
        controlTemplate1.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger13.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("SliderTrackFillPointerOver"), TextTrackBackground));
        trigger13.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("SliderThumbBackgroundPointerOver"), TextThumb));
        controlTemplate1.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = Slider.IsSelectionRangeEnabledProperty, Value = true };
        trigger14.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextPART_SelectionRange));
        controlTemplate1.Triggers.Add(trigger14);
        var trigger15 = new Trigger { Property = Slider.IsSelectionRangeEnabledProperty, Value = false };
        trigger15.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextPART_SelectedRange));
        controlTemplate1.Triggers.Add(trigger15);
    }

    /// <summary>Adds more to an object of an earlier method (line 4095 of the XAML).</summary>
    /// <param name="border9">The object to add to.</param>
    private static void Create370(FrameworkElementFactory border9)
    {
        border9.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        border9.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text2));
        border9.SetResourceReference(Border.BackgroundProperty, ResourceKeys.SliderThumbBackground);
        border9.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0));
    }

    /// <summary>Adds more to an object of an earlier method (line 4096 of the XAML).</summary>
    /// <param name="canvas8">The object to add to.</param>
    private static void Create371(FrameworkElementFactory canvas8)
    {
        var border10 = new FrameworkElementFactory(typeof(Border), TextPART_SelectedRange);
        border10.SetValue(FrameworkElement.WidthProperty, Double4);
        border10.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        border10.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text2));
        border10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0000));
        border10.SetResourceReference(Border.BackgroundProperty, ResourceKeys.SliderThumbBackground);
        border10.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0));
        canvas8.AppendChild(border10);
    }

    /// <summary>Creates top level resource 171 of the dictionary (line 4150 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create375()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(ResourceKeys.ControlElevationBorderBrush)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("6,0")));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1100)));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(FrameworkElement.WidthProperty, new TemplateBindingExtension(FrameworkElement.WidthProperty));
        border3.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(FrameworkElement.MarginProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var controlTemplate2 = new ControlTemplate(typeof(Separator)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 172 of the dictionary (line 4165 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create376()
    {
        var style1 = new Style(typeof(StatusBar));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextFillColorPrimaryBrush)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.ControlFillColorDefaultBrush)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(ResourceKeys.ControlElevationBorderBrush)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text12)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        return style1;
    }

    /// <summary>Creates top level resource 173 of the dictionary (line 4182 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create377()
    {
        var style1 = new Style(typeof(StatusBarItem));
        style1.Setters.Add(new Setter(Control.PaddingProperty, new DynamicResourceExtension(ResourceKeys.StatusBarItemPadding)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("StatusBarItemBackground")));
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
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("StatusBarItemForegroundDisabled")));
        trigger5.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("StatusBarItemBackgroundDisabled")));
        controlTemplate2.Triggers.Add(trigger5);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 175 of the dictionary (line 4205 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create379()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        var rowDefinition3 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition3.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid2.AppendChild(rowDefinition3);
        var rowDefinition4 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition4.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid2.AppendChild(rowDefinition4);
        var tabPanel5 = new FrameworkElementFactory(typeof(TabPanel), TextHeaderPanel);
        tabPanel5.SetValue(Grid.RowProperty, 0);
        tabPanel5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        tabPanel5.SetValue(Panel.ZIndexProperty, 1);
        tabPanel5.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        tabPanel5.SetValue(Panel.IsItemsHostProperty, true);
        tabPanel5.SetValue(KeyboardNavigation.TabIndexProperty, 1);
        grid2.AppendChild(tabPanel5);
        var border6 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border6.SetValue(Grid.RowProperty, 1);
        border6.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border6.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border6.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border6.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text0444));
        border6.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
        border6.SetValue(KeyboardNavigation.TabIndexProperty, Int2);
        border6.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        var contentPresenter7 = new FrameworkElementFactory(typeof(ContentPresenter), TextPART_SelectedContentHost);
        contentPresenter7.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter7.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        Create380(contentPresenter7);
        border6.AppendChild(contentPresenter7);
        grid2.AppendChild(border6);
        Create381(grid2);
        return new(typeof(TabControl)) { VisualTree = grid2 };
    }

    /// <summary>Adds more to an object of an earlier method (line 4213 of the XAML).</summary>
    /// <param name="contentPresenter7">The object to add to.</param>
    private static void Create380(FrameworkElementFactory contentPresenter7)
    {
        contentPresenter7.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
        contentPresenter7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);
        contentPresenter7.SetValue(ContentPresenter.ContentSourceProperty, "SelectedContent");
        contentPresenter7.SetValue(TextElement.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 4215 of the XAML).</summary>
    /// <param name="grid2">The object to add to.</param>
    private static void Create381(FrameworkElementFactory grid2)
    {
        grid2.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create382));
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 4215 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create382()
    {
        var visualState2 = new VisualState { Name = TextDisabled };
        var visualStateGroup1 = new VisualStateGroup { Name = TextCommonStates };
        _ = visualStateGroup1.States.Add(visualState2);
        return [visualStateGroup1];
    }

    /// <summary>Creates top level resource 176 of the dictionary (line 4223 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create383()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        var rowDefinition3 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition3.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid2.AppendChild(rowDefinition3);
        var rowDefinition4 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition4.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid2.AppendChild(rowDefinition4);
        var tabPanel5 = new FrameworkElementFactory(typeof(TabPanel), TextHeaderPanel);
        tabPanel5.SetValue(Grid.RowProperty, 1);
        tabPanel5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        tabPanel5.SetValue(Panel.ZIndexProperty, 1);
        tabPanel5.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        tabPanel5.SetValue(Panel.IsItemsHostProperty, true);
        tabPanel5.SetValue(KeyboardNavigation.TabIndexProperty, 1);
        grid2.AppendChild(tabPanel5);
        var border6 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border6.SetValue(Grid.RowProperty, 0);
        border6.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border6.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border6.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border6.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text0444));
        border6.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
        border6.SetValue(KeyboardNavigation.TabIndexProperty, Int2);
        border6.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        var contentPresenter7 = new FrameworkElementFactory(typeof(ContentPresenter), TextPART_SelectedContentHost);
        contentPresenter7.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter7.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        Create380(contentPresenter7);
        border6.AppendChild(contentPresenter7);
        grid2.AppendChild(border6);
        Create381(grid2);
        return new(typeof(TabControl)) { VisualTree = grid2 };
    }

    /// <summary>Creates top level resource 177 of the dictionary (line 4241 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create387()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        var columnDefinition3 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition3.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid2.AppendChild(columnDefinition3);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid2.AppendChild(columnDefinition4);
        var tabPanel5 = new FrameworkElementFactory(typeof(TabPanel), TextHeaderPanel);
        tabPanel5.SetValue(Grid.ColumnProperty, 0);
        tabPanel5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        tabPanel5.SetValue(Panel.ZIndexProperty, 1);
        tabPanel5.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        tabPanel5.SetValue(Panel.IsItemsHostProperty, true);
        tabPanel5.SetValue(KeyboardNavigation.TabIndexProperty, 1);
        grid2.AppendChild(tabPanel5);
        var border6 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border6.SetValue(Grid.ColumnProperty, 1);
        border6.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border6.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border6.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border6.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text0444));
        border6.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
        border6.SetValue(KeyboardNavigation.TabIndexProperty, Int2);
        border6.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        var contentPresenter7 = new FrameworkElementFactory(typeof(ContentPresenter), TextPART_SelectedContentHost);
        contentPresenter7.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter7.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        Create380(contentPresenter7);
        border6.AppendChild(contentPresenter7);
        grid2.AppendChild(border6);
        Create381(grid2);
        return new(typeof(TabControl)) { VisualTree = grid2 };
    }

    /// <summary>Creates top level resource 178 of the dictionary (line 4259 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create391()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        var columnDefinition3 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition3.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid2.AppendChild(columnDefinition3);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid2.AppendChild(columnDefinition4);
        var tabPanel5 = new FrameworkElementFactory(typeof(TabPanel), TextHeaderPanel);
        tabPanel5.SetValue(Grid.ColumnProperty, 1);
        tabPanel5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        tabPanel5.SetValue(Panel.ZIndexProperty, 1);
        tabPanel5.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        tabPanel5.SetValue(Panel.IsItemsHostProperty, true);
        tabPanel5.SetValue(KeyboardNavigation.TabIndexProperty, 1);
        grid2.AppendChild(tabPanel5);
        var border6 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border6.SetValue(Grid.ColumnProperty, 0);
        border6.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border6.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border6.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border6.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text0444));
        border6.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
        border6.SetValue(KeyboardNavigation.TabIndexProperty, Int2);
        border6.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        var contentPresenter7 = new FrameworkElementFactory(typeof(ContentPresenter), TextPART_SelectedContentHost);
        contentPresenter7.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter7.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        Create380(contentPresenter7);
        border6.AppendChild(contentPresenter7);
        grid2.AppendChild(border6);
        Create381(grid2);
        return new(typeof(TabControl)) { VisualTree = grid2 };
    }

    /// <summary>Creates top level resource 180 of the dictionary (line 4301 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create396()
    {
        var style1 = new Style(typeof(TabItem));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("TabViewItemHeaderBackground")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Stretch));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, new DynamicResourceExtension(ResourceKeys.DefaultControlFocusVisualStyle)));
        style1.Setters.Add(new Setter(KeyboardNavigation.IsTabStopProperty, true));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        var grid3 = new FrameworkElementFactory(typeof(Grid), "Root");
        var border4 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border4.SetValue(FrameworkElement.MinHeightProperty, Double32);
        border4.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text6));
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1110));
        border4.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("8,8,0,0"));
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter), "ContentSite");
        contentPresenter5.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter5.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter5.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter5.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter5.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter5.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        border4.AppendChild(contentPresenter5);
        grid3.AppendChild(border4);
        Create397(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(TabItem)) { VisualTree = grid3 };
        Create399(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4320 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create397(FrameworkElementFactory grid3)
    {
        grid3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create398));
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 4320 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create398()
    {
        var visualState2 = new VisualState { Name = TextUnselected };
        var visualState3 = new VisualState { Name = TextSelected };
        var visualStateGroup1 = new VisualStateGroup { Name = TextSelectionStates };
        _ = visualStateGroup1.States.Add(visualState2);
        _ = visualStateGroup1.States.Add(visualState3);
        var visualState5 = new VisualState { Name = TextNormal };
        var visualState6 = new VisualState { Name = TextMouseOver };
        var doubleAnimation9 = new DoubleAnimation { From = 0.0, To = Double0_5, Duration = ThemeBuildSupport.DurationOf("0:0:.16") };
        doubleAnimation9.SetValue(Storyboard.TargetNameProperty, TextBorder);
        doubleAnimation9.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, Panel.BackgroundProperty, Brush.OpacityProperty));
        var storyboard8 = new Storyboard();
        storyboard8.Children.Add(doubleAnimation9);
        var visualState7 = new VisualState { Name = TextDisabled, Storyboard = storyboard8 };
        var visualStateGroup4 = new VisualStateGroup { Name = TextCommonStates };
        _ = visualStateGroup4.States.Add(visualState5);
        _ = visualStateGroup4.States.Add(visualState6);
        _ = visualStateGroup4.States.Add(visualState7);
        return [visualStateGroup1, visualStateGroup4];
    }

    /// <summary>Adds more to an object of an earlier method (line 4337 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create399(ControlTemplate controlTemplate2)
    {
        var trigger6 = new Trigger { Property = TabItem.IsSelectedProperty, Value = true };
        trigger6.Setters.Add(new Setter(Panel.ZIndexProperty, Int100));
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("TabViewItemHeaderBackgroundSelected"), TextBorder));
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("TabViewSelectedItemBorderBrush"), TextBorder));
        trigger6.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("TabViewItemForegroundSelected")));
        controlTemplate2.Triggers.Add(trigger6);
        var multiDataTrigger7 = new MultiDataTrigger();
        multiDataTrigger7.Conditions.Add(
            new Condition
            {
                Binding = new Binding
                {
                    Path = new(TabControl.TabStripPlacementProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(TabControl) }
                },
                Value = Dock.Bottom
            });
        multiDataTrigger7.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1011), TextBorder));
        multiDataTrigger7.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("0,0,8,8"), TextBorder));
        controlTemplate2.Triggers.Add(multiDataTrigger7);
        var multiDataTrigger8 = new MultiDataTrigger();
        multiDataTrigger8.Conditions.Add(
            new Condition
            {
                Binding = new Binding
                {
                    Path = new(TabControl.TabStripPlacementProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(TabControl) }
                },
                Value = Dock.Left
            });
        Create400(multiDataTrigger8);
        controlTemplate2.Triggers.Add(multiDataTrigger8);
        Create401(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 4354 of the XAML).</summary>
    /// <param name="multiDataTrigger8">The object to add to.</param>
    private static void Create400(MultiDataTrigger multiDataTrigger8)
    {
        multiDataTrigger8.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1101), TextBorder));
        multiDataTrigger8.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("8,0,0,8"), TextBorder));
    }

    /// <summary>Adds more to an object of an earlier method (line 4357 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create401(ControlTemplate controlTemplate2)
    {
        var multiDataTrigger9 = new MultiDataTrigger();
        multiDataTrigger9.Conditions.Add(
            new Condition
            {
                Binding = new Binding
                {
                    Path = new(TabControl.TabStripPlacementProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(TabControl) }
                },
                Value = Dock.Right
            });
        multiDataTrigger9.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1101), TextBorder));
        multiDataTrigger9.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("0,8,8,0"), TextBorder));
        controlTemplate2.Triggers.Add(multiDataTrigger9);
    }

    /// <summary>Creates top level resource 191 of the dictionary (line 4417 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create412()
    {
        var style1 = new Style(typeof(TextBoxBase));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(FrameworkElement.ContextMenuProperty, new DynamicResourceExtension(ResourceKeys.DefaultControlContextMenu)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlForeground)));
        style1.Setters.Add(new Setter(TextBoxBase.CaretBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlForeground)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlBackground)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlElevationBorderBrush)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, new DynamicResourceExtension(ResourceKeys.TextControlBorderThemeThickness)));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Top));
        style1.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.IBeam));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension(ResourceKeys.TextControlThemeMinHeight)));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, new DynamicResourceExtension(ResourceKeys.TextControlThemeMinWidth)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, new DynamicResourceExtension(ResourceKeys.TextControlThemePadding)));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.ControlCornerRadius)));
        style1.Setters.Add(new Setter(UIElement.AllowDropProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(TextBoxBase.SelectionBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlSelectionHighlightColor)));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var border4 = new FrameworkElementFactory(typeof(Border), TextContentBorder);
        border4.SetValue(FrameworkElement.MinWidthProperty, new TemplateBindingExtension(FrameworkElement.MinWidthProperty));
        border4.SetValue(FrameworkElement.MinHeightProperty, new TemplateBindingExtension(FrameworkElement.MinHeightProperty));
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        Create342(border4);
        grid3.AppendChild(border4);
        Create67(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(TextBoxBase)) { VisualTree = grid3 };
        Create316(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates a resource of a local dictionary (line 4471 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create417()
    {
        var style1 = new Style(typeof(Button));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("TextControlButtonForeground")));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("TextControlButtonBackground")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("TextControlButtonBorderBrush")));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.ControlCornerRadius)));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), RelativeSource = RelativeSource.Self }));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border), TextButtonLayoutBorder);
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter), TextGlyphElement);
        contentPresenter4.SetValue(TextElement.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger5.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("TextControlButtonBackgroundPointerOver")));
        trigger5.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("TextControlButtonBorderBrushPointerOver")));
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("TextControlButtonForegroundPointerOver")));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger6.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("TextControlButtonBackgroundPressed")));
        trigger6.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("TextControlButtonBorderBrushPressed")));
        trigger6.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("TextControlButtonForegroundPressed")));
        controlTemplate2.Triggers.Add(trigger6);
        Create418(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4495 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create418(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(UIElement.OpacityProperty, 0.0, TextButtonLayoutBorder));
        controlTemplate2.Triggers.Add(trigger7);
    }

    /// <summary>Adds more to an object of an earlier method (line 4543 of the XAML).</summary>
    /// <param name="trigger14">The object to add to.</param>
    private static void Create421(Trigger trigger14)
    {
        trigger14.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlBackgroundDisabled), TextContentBorder));
        trigger14.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlBorderBrushDisabled), TextContentBorder));
        trigger14.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlForegroundDisabled), TextPART_ContentHost));
    }

    /// <summary>Adds more to an object of an earlier method (line 4547 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create422(ControlTemplate controlTemplate1)
    {
        var trigger15 = new Trigger { Property = TextBoxBase.AcceptsReturnProperty, Value = true };
        trigger15.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextDeleteButton));
        controlTemplate1.Triggers.Add(trigger15);
        var trigger16 = new Trigger { Property = TextBox.TextWrappingProperty, Value = TextWrapping.Wrap };
        trigger16.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextDeleteButton));
        controlTemplate1.Triggers.Add(trigger16);
        var trigger17 = new Trigger { Property = TextBox.TextWrappingProperty, Value = TextWrapping.WrapWithOverflow };
        trigger17.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextDeleteButton));
        controlTemplate1.Triggers.Add(trigger17);
    }

    /// <summary>Creates top level resource 197 of the dictionary (line 4590 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create427()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ThumbBackground")));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.ControlCornerRadius)));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = border3 };
        var trigger4 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger4.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("ThumbBackgroundDisabled"), TextBorder));
        controlTemplate2.Triggers.Add(trigger4);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4636 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create431(ControlTemplate controlTemplate2)
    {
        var multiTrigger5 = new MultiTrigger();
        multiTrigger5.Conditions.Add(new Condition { Property = UIElement.IsEnabledProperty, Value = false });
        multiTrigger5.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = false });
        multiTrigger5.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ToggleButtonBackgroundDisabled")));
        multiTrigger5.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("ToggleButtonBorderBrushDisabled")));
        multiTrigger5.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("ToggleButtonForegroundDisabled"), TextContentPresenter));
        controlTemplate2.Triggers.Add(multiTrigger5);
        var multiTrigger6 = new MultiTrigger();
        multiTrigger6.Conditions.Add(new Condition { Property = UIElement.IsEnabledProperty, Value = false });
        multiTrigger6.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = true });
        multiTrigger6.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ToggleButtonBackgroundCheckedDisabled")));
        multiTrigger6.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("ToggleButtonBorderBrushCheckedDisabled")));
        multiTrigger6.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("ToggleButtonForegroundCheckedDisabled"), TextContentPresenter));
        controlTemplate2.Triggers.Add(multiTrigger6);
        var multiTrigger7 = new MultiTrigger();
        multiTrigger7.Conditions.Add(new Condition { Property = UIElement.IsEnabledProperty, Value = true });
        multiTrigger7.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = true });
        multiTrigger7.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ToggleButtonBackgroundChecked")));
        multiTrigger7.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("AccentControlElevationBorderBrush")));
        multiTrigger7.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("ToggleButtonForegroundChecked"), TextContentPresenter));
        controlTemplate2.Triggers.Add(multiTrigger7);
        var multiTrigger8 = new MultiTrigger();
        multiTrigger8.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger8.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = false });
        multiTrigger8.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ToggleButtonBackgroundPointerOver")));
        controlTemplate2.Triggers.Add(multiTrigger8);
        var multiTrigger9 = new MultiTrigger();
        multiTrigger9.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger9.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = true });
        Create432(multiTrigger9);
        controlTemplate2.Triggers.Add(multiTrigger9);
        Create433(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 4675 of the XAML).</summary>
    /// <param name="multiTrigger9">The object to add to.</param>
    private static void Create432(MultiTrigger multiTrigger9)
    {
        multiTrigger9.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ToggleButtonBackgroundCheckedPointerOver")));
    }

    /// <summary>Adds more to an object of an earlier method (line 4677 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create433(ControlTemplate controlTemplate2)
    {
        var multiTrigger10 = new MultiTrigger();
        multiTrigger10.Conditions.Add(new Condition { Property = ButtonBase.IsPressedProperty, Value = true });
        multiTrigger10.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = false });
        multiTrigger10.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ToggleButtonBackgroundPressed")));
        multiTrigger10.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("ToggleButtonBorderBrushPressed")));
        multiTrigger10.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("ToggleButtonForegroundPressed"), TextContentPresenter));
        controlTemplate2.Triggers.Add(multiTrigger10);
        var multiTrigger11 = new MultiTrigger();
        multiTrigger11.Conditions.Add(new Condition { Property = ButtonBase.IsPressedProperty, Value = true });
        multiTrigger11.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = true });
        multiTrigger11.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ToggleButtonBackgroundCheckedPressed")));
        multiTrigger11.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("ToggleButtonBorderBrushCheckedPressed")));
        multiTrigger11.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("ToggleButtonForegroundCheckedPressed"), TextContentPresenter));
        controlTemplate2.Triggers.Add(multiTrigger11);
    }

    /// <summary>Creates top level resource 201 of the dictionary (line 4702 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create435()
    {
        var style1 = new Style(typeof(ButtonBase));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border3.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf("12,6"));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter4.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ButtonBase)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        var doubleAnimation8 = new DoubleAnimation { From = 0.0, To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text00016) };
        doubleAnimation8.SetValue(Storyboard.TargetNameProperty, TextBorder);
        doubleAnimation8.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, Border.BackgroundProperty, Brush.OpacityProperty));
        var storyboard7 = new Storyboard();
        storyboard7.Children.Add(doubleAnimation8);
        var beginStoryboard6 = new BeginStoryboard { Storyboard = storyboard7 };
        trigger5.EnterActions.Add(beginStoryboard6);
        var doubleAnimation11 = new DoubleAnimation { From = 1.0, To = 0.0, Duration = ThemeBuildSupport.DurationOf(Text00016) };
        doubleAnimation11.SetValue(Storyboard.TargetNameProperty, TextBorder);
        doubleAnimation11.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, Border.BackgroundProperty, Brush.OpacityProperty));
        var storyboard10 = new Storyboard();
        storyboard10.Children.Add(doubleAnimation11);
        var beginStoryboard9 = new BeginStoryboard { Storyboard = storyboard10 };
        trigger5.ExitActions.Add(beginStoryboard9);
        controlTemplate2.Triggers.Add(trigger5);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 209 of the dictionary (line 4747 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create443()
    {
        var style1 = new Style(typeof(TextBox));
        style1.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.None));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(UIElement.AllowDropProperty, true));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border3.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2));
        border3.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        border3.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        border3.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0));
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        border3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(TextBox)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 210 of the dictionary (line 4763 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create444()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.SizeAll));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,2"));
        var geometryDrawing7 = new GeometryDrawing { Brush = ThemeBuildSupport.BrushOf("#AAA"), Geometry = ThemeBuildSupport.GeometryOf("M 4 4 L 4 8 L 8 8 L 8 4 z") };
        ThemeBuildSupport.Freeze(geometryDrawing7);
        var drawingGroup6 = new DrawingGroup();
        drawingGroup6.Children.Add(geometryDrawing7);
        ThemeBuildSupport.Freeze(drawingGroup6);
        var drawingBrush5 = new DrawingBrush
        {
            TileMode = TileMode.Tile,
            Viewbox = ThemeBuildSupport.RectOf("0,0,8,8"),
            ViewboxUnits = BrushMappingMode.Absolute,
            Viewport = ThemeBuildSupport.RectOf(Text0044),
            ViewportUnits = BrushMappingMode.Absolute,
            Drawing = drawingGroup6
        };
        ThemeBuildSupport.Freeze(drawingBrush5);
        rectangle4.SetValue(Shape.FillProperty, drawingBrush5);
        border3.AppendChild(rectangle4);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4827 of the XAML).</summary>
    /// <param name="border7">The object to add to.</param>
    private static void Create447(FrameworkElementFactory border7)
    {
        border7.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("12,0,12,18"));
        border7.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0303));
        border7.SetResourceReference(Border.BorderBrushProperty, "MenuBorderColorDefaultBrush");
        border7.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border7.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text8));
        border7.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border7.SetValue(Border.BackgroundProperty, ThemeBuildSupport.Fresh(Create448));
        var toolBarOverflowPanel8 = new FrameworkElementFactory(typeof(ToolBarOverflowPanel), "PART_ToolBarOverflowPanel");
        toolBarOverflowPanel8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        toolBarOverflowPanel8.SetValue(FrameworkElement.FocusVisualStyleProperty, null);
        toolBarOverflowPanel8.SetValue(UIElement.FocusableProperty, true);
        toolBarOverflowPanel8.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        toolBarOverflowPanel8.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        toolBarOverflowPanel8.SetValue(ToolBarOverflowPanel.WrapWidthProperty, Double200);
        border7.AppendChild(toolBarOverflowPanel8);
    }

    /// <summary>Creates a value of a template that an animation changes or that refers to a resource (line 4828 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create448()
    {
        var solidColorBrush1 = new SolidColorBrush();
        ThemeBuildSupport.SetResourceReference(solidColorBrush1, SolidColorBrush.ColorProperty, "SystemFillColorSolidNeutralBackground");
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4840 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create450(ControlTemplate controlTemplate2)
    {
        var trigger8 = new Trigger { Property = ToolBar.IsOverflowOpenProperty, Value = true };
        trigger8.Setters.Add(new Setter(UIElement.IsEnabledProperty, false, TextToolBarThumb));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = ToolBarTray.IsLockedProperty, Value = true };
        trigger9.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextToolBarThumb));
        controlTemplate2.Triggers.Add(trigger9);
    }

    /// <summary>Creates top level resource 213 of the dictionary (line 4851 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create451()
    {
        var style1 = new Style(typeof(ToolBarTray));
        style1.Setters.Add(new Setter(ToolBarTray.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.ControlFillColorDefaultBrush)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4885 of the XAML).</summary>
    /// <param name="border3">The object to add to.</param>
    private static void Create453(FrameworkElementFactory border3)
    {
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter5.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter5.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter5.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter5.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(contentPresenter5);
    }

    /// <summary>Creates top level resource 216 of the dictionary (line 4898 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create455()
    {
        var style1 = new Style(typeof(TreeView));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("TreeViewItemForeground")));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border3.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text4));
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer), "ItemsPresenterScrollViewer");
        scrollViewer4.SetValue(ScrollViewer.CanContentScrollProperty, false);
        scrollViewer4.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, new TemplateBindingExtension(ScrollViewer.HorizontalScrollBarVisibilityProperty));
        scrollViewer4.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, new TemplateBindingExtension(ScrollViewer.VerticalScrollBarVisibilityProperty));
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter5.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        scrollViewer4.AppendChild(itemsPresenter5);
        border3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(TreeView)) { VisualTree = border3 };
        Create456(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create457(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4920 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create456(ControlTemplate controlTemplate2)
    {
        var trigger6 = new Trigger { Property = VirtualizingPanel.IsVirtualizingProperty, Value = true };
        trigger6.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true, "ItemsPresenterScrollViewer"));
        controlTemplate2.Triggers.Add(trigger6);
    }

    /// <summary>Adds more to an object of an earlier method (line 4928 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create457(Style style1)
    {
        var trigger6 = new Trigger { Property = VirtualizingPanel.IsVirtualizingProperty, Value = true };
        var virtualizingStackPanel8 = new FrameworkElementFactory(typeof(VirtualizingStackPanel));
        var itemsPanelTemplate7 = new ItemsPanelTemplate { VisualTree = virtualizingStackPanel8 };
        trigger6.Setters.Add(new Setter(ItemsControl.ItemsPanelProperty, itemsPanelTemplate7));
        style1.Triggers.Add(trigger6);
    }

    /// <summary>Adds more to an object of an earlier method (line 4971 of the XAML).</summary>
    /// <param name="trigger6">The object to add to.</param>
    private static void Create461(Trigger trigger6)
    {
        var doubleAnimation12 = new DoubleAnimation { To = 0.0, Duration = ThemeBuildSupport.DurationOf(Text00016) };
        doubleAnimation12.SetValue(Storyboard.TargetNameProperty, TextChevronContainer);
        doubleAnimation12.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, RotateTransform.AngleProperty));
        var storyboard11 = new Storyboard();
        storyboard11.Children.Add(doubleAnimation12);
        var beginStoryboard10 = new BeginStoryboard { Storyboard = storyboard11 };
        trigger6.ExitActions.Add(beginStoryboard10);
    }

    /// <summary>Adds more to an object of an earlier method (line 5005 of the XAML).</summary>
    /// <param name="columnDefinition9">The object to add to.</param>
    private static void Create463(FrameworkElementFactory columnDefinition9)
    {
        columnDefinition9.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 5006 of the XAML).</summary>
    /// <param name="columnDefinition10">The object to add to.</param>
    private static void Create464(FrameworkElementFactory columnDefinition10)
    {
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
    }

    /// <summary>Adds more to an object of an earlier method (line 5013 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create466(FrameworkElementFactory grid3)
    {
        var grid11 = new FrameworkElementFactory(typeof(Grid));
        grid11.SetValue(Grid.RowProperty, 1);
        var columnDefinition12 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition12.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition12.SetValue(ColumnDefinition.MinWidthProperty, Double19);
        grid11.AppendChild(columnDefinition12);
        var columnDefinition13 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition13.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid11.AppendChild(columnDefinition13);
        var columnDefinition14 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition14.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid11.AppendChild(columnDefinition14);
        var itemsPresenter15 = new FrameworkElementFactory(typeof(ItemsPresenter), "ItemsHost");
        itemsPresenter15.SetValue(Grid.ColumnProperty, 1);
        itemsPresenter15.SetValue(Grid.ColumnSpanProperty, Int2);
        itemsPresenter15.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        grid11.AppendChild(itemsPresenter15);
        grid3.AppendChild(grid11);
    }
}
