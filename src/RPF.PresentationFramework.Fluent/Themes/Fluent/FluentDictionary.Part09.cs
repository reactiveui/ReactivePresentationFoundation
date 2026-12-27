// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Themes/Fluent.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Microsoft.Windows.Themes;

/// <summary>Part 9 of the theme dictionary themes/fluent: static methods that create its resources.</summary>
internal sealed partial class FluentDictionary
{
    /// <summary>Creates top level resource 128 of the dictionary (line 2970 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create273()
    {
        var style1 = new Style(typeof(Menu));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("MenuBarBackground")));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("MenuBarForeground")));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var itemsPresenter4 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter4.SetValue(UIElement.ClipToBoundsProperty, true);
        border3.AppendChild(itemsPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(Menu)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 130 of the dictionary (line 3932 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create275()
    {
        var style1 = new Style(typeof(ScrollViewer));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid3.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition7);
        var grid8 = new FrameworkElementFactory(typeof(Grid));
        grid8.SetValue(Grid.RowProperty, 0);
        grid8.SetValue(Grid.RowSpanProperty, Int2);
        grid8.SetValue(Grid.ColumnProperty, 0);
        grid8.SetValue(Grid.ColumnSpanProperty, Int2);
        grid8.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var scrollContentPresenter9 = new FrameworkElementFactory(typeof(ScrollContentPresenter), TextPART_ScrollContentPresenter);
        scrollContentPresenter9.SetValue(ScrollContentPresenter.CanContentScrollProperty, new TemplateBindingExtension(ScrollViewer.CanContentScrollProperty));
        grid8.AppendChild(scrollContentPresenter9);
        grid3.AppendChild(grid8);
        Create276(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ScrollViewer)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3952 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create276(FrameworkElementFactory grid3)
    {
        var scrollBar10 = new FrameworkElementFactory(typeof(ScrollBar), TextPART_VerticalScrollBar);
        scrollBar10.SetValue(Grid.RowProperty, 0);
        scrollBar10.SetValue(Grid.ColumnProperty, 1);
        scrollBar10.SetValue(RangeBase.MaximumProperty, new TemplateBindingExtension(ScrollViewer.ScrollableHeightProperty));
        scrollBar10.SetValue(ScrollBar.ViewportSizeProperty, new TemplateBindingExtension(ScrollViewer.ViewportHeightProperty));
        scrollBar10.SetValue(UIElement.VisibilityProperty, new TemplateBindingExtension(ScrollViewer.ComputedVerticalScrollBarVisibilityProperty));
        scrollBar10.SetValue(RangeBase.ValueProperty, new TemplateBindingExtension(ScrollViewer.VerticalOffsetProperty));
        grid3.AppendChild(scrollBar10);
        var scrollBar11 = new FrameworkElementFactory(typeof(ScrollBar), TextPART_HorizontalScrollBar);
        scrollBar11.SetValue(Grid.RowProperty, 1);
        scrollBar11.SetValue(Grid.ColumnProperty, 0);
        scrollBar11.SetValue(RangeBase.MaximumProperty, new TemplateBindingExtension(ScrollViewer.ScrollableWidthProperty));
        scrollBar11.SetValue(ScrollBar.OrientationProperty, Orientation.Horizontal);
        scrollBar11.SetValue(ScrollBar.ViewportSizeProperty, new TemplateBindingExtension(ScrollViewer.ViewportWidthProperty));
        scrollBar11.SetValue(UIElement.VisibilityProperty, new TemplateBindingExtension(ScrollViewer.ComputedHorizontalScrollBarVisibilityProperty));
        scrollBar11.SetValue(RangeBase.ValueProperty, new TemplateBindingExtension(ScrollViewer.HorizontalOffsetProperty));
        grid3.AppendChild(scrollBar11);
    }

    /// <summary>Creates top level resource 133 of the dictionary (line 2993 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create279()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("MenuBarItemBorderBrush")));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,1,0,1")));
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

    /// <summary>Adds more to an object of an earlier method (line 3022 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private static void Create281(FrameworkElementFactory grid6)
    {
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter), TextHeaderPresenter);
        contentPresenter10.SetValue(Grid.ColumnProperty, 1);
        contentPresenter10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter10.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter10.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter10.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter10.SetValue(TextElement.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        grid6.AppendChild(contentPresenter10);
    }

    /// <summary>Adds more to an object of an earlier method (line 3032 of the XAML).</summary>
    /// <param name="itemsPresenter15">The object to add to.</param>
    private static void Create284(FrameworkElementFactory itemsPresenter15)
    {
        itemsPresenter15.SetValue(Grid.IsSharedSizeScopeProperty, true);
        itemsPresenter15.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 3035 of the XAML).</summary>
    /// <param name="border12">The object to add to.</param>
    private static void Create285(FrameworkElementFactory border12)
    {
        var dropShadowEffect16 = new DropShadowEffect { BlurRadius = Double20, Direction = Double270, Opacity = Double0_25, ShadowDepth = Double6 };
        ThemeBuildSupport.Freeze(dropShadowEffect16);
        border12.SetValue(UIElement.EffectProperty, dropShadowEffect16);
    }

    /// <summary>Adds more to an object of an earlier method (line 3044 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create286(ControlTemplate controlTemplate1)
    {
        var trigger10 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = HeaderedItemsControl.HeaderProperty, Value = null };
        trigger11.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0), TextIcon));
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextHeaderPresenter));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger12.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.MenuBarItemBackgroundSelected), TextBorder));
        controlTemplate1.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger13.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextFillColorDisabledBrush)));
        controlTemplate1.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = MenuItem.IsSubmenuOpenProperty, Value = true };
        var circleEase18 = new CircleEase { EasingMode = EasingMode.EaseOut };
        ThemeBuildSupport.Freeze(circleEase18);
        var doubleAnimation17 = new DoubleAnimation { From = DoubleMinus90, To = 0.0, Duration = ThemeBuildSupport.DurationOf(Text000000167), EasingFunction = circleEase18 };
        doubleAnimation17.SetValue(Storyboard.TargetNameProperty, TextSubmenuBorder);
        doubleAnimation17.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, TranslateTransform.YProperty));
        var storyboard16 = new Storyboard();
        storyboard16.Children.Add(doubleAnimation17);
        var beginStoryboard15 = new BeginStoryboard { Storyboard = storyboard16 };
        trigger14.EnterActions.Add(beginStoryboard15);
        controlTemplate1.Triggers.Add(trigger14);
    }

    /// <summary>Creates top level resource 135 of the dictionary (line 3077 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create287()
    {
        var border2 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border2.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text6));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text10));
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid3.AppendChild(columnDefinition5);
        var contentPresenter6 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter6.SetValue(Grid.ColumnProperty, 0);
        contentPresenter6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0060));
        contentPresenter6.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter6.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter6.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(MenuItem.IconProperty));
        grid3.AppendChild(contentPresenter6);
        var contentPresenter7 = new FrameworkElementFactory(typeof(ContentPresenter), TextHeaderPresenter);
        contentPresenter7.SetValue(Grid.ColumnProperty, 1);
        contentPresenter7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter7.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter7.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter7.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter7.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        Create288(contentPresenter7);
        grid3.AppendChild(contentPresenter7);
        border2.AppendChild(grid3);
        var controlTemplate1 = new ControlTemplate(typeof(MenuItem)) { VisualTree = border2 };
        Create289(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3085 of the XAML).</summary>
    /// <param name="contentPresenter7">The object to add to.</param>
    private static void Create288(FrameworkElementFactory contentPresenter7)
    {
        contentPresenter7.SetValue(TextElement.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 3089 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create289(ControlTemplate controlTemplate1)
    {
        var trigger8 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger8.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.MenuBarItemBackgroundSelected), TextBorder));
        controlTemplate1.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger9.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = HeaderedItemsControl.HeaderProperty, Value = null };
        trigger10.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0), TextIcon));
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextHeaderPresenter));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextFillColorDisabledBrush)));
        controlTemplate1.Triggers.Add(trigger11);
    }

    /// <summary>Adds more to an object of an earlier method (line 3118 of the XAML).</summary>
    /// <param name="border8">The object to add to.</param>
    private static void Create291(FrameworkElementFactory border8)
    {
        border8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        border8.SetResourceReference(Border.BackgroundProperty, "CheckBoxBackground");
        border8.SetResourceReference(Border.BorderBrushProperty, "CheckBoxBorderBrush");
        border8.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border8.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text4));
        border8.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        var textBlock9 = new FrameworkElementFactory(typeof(TextBlock), "CheckBoxIcon");
        textBlock9.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        textBlock9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        textBlock9.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        textBlock9.SetValue(TextBlock.FontSizeProperty, Double16);
        textBlock9.SetValue(TextBlock.TextProperty, Text192);
        textBlock9.SetValue(TextBlock.TextAlignmentProperty, TextAlignment.Center);
        border8.AppendChild(textBlock9);
    }

    /// <summary>Adds more to an object of an earlier method (line 3121 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create292(FrameworkElementFactory grid3)
    {
        var contentPresenter9 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter9.SetValue(Grid.ColumnProperty, 1);
        contentPresenter9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0060));
        contentPresenter9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter9.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter9.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(MenuItem.IconProperty));
        grid3.AppendChild(contentPresenter9);
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter10.SetValue(Grid.ColumnProperty, Int2);
        contentPresenter10.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter10.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter10.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter10.SetValue(TextElement.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        grid3.AppendChild(contentPresenter10);
        var textBlock11 = new FrameworkElementFactory(typeof(TextBlock), "InputGestureText");
        textBlock11.SetValue(Grid.ColumnProperty, Int3);
        textBlock11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("25,0,0,0"));
        textBlock11.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        textBlock11.SetValue(DockPanel.DockProperty, Dock.Right);
        textBlock11.SetValue(TextBlock.FontSizeProperty, Double11);
        textBlock11.SetResourceReference(TextBlock.ForegroundProperty, ResourceKeys.TextFillColorDisabledBrush);
        textBlock11.SetValue(TextBlock.TextProperty, new TemplateBindingExtension(MenuItem.InputGestureTextProperty));
        grid3.AppendChild(textBlock11);
    }

    /// <summary>Adds more to an object of an earlier method (line 3165 of the XAML).</summary>
    /// <param name="contentPresenter10">The object to add to.</param>
    private static void Create295(FrameworkElementFactory contentPresenter10)
    {
        contentPresenter10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0060));
        contentPresenter10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter10.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(MenuItem.IconProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 3181 of the XAML).</summary>
    /// <param name="border13">The object to add to.</param>
    private static void Create299(FrameworkElementFactory border13)
    {
        var dropShadowEffect16 = new DropShadowEffect { BlurRadius = Double20, Direction = Double270, Opacity = Double0_5, ShadowDepth = Double6 };
        ThemeBuildSupport.Freeze(dropShadowEffect16);
        border13.SetValue(UIElement.EffectProperty, dropShadowEffect16);
    }

    /// <summary>Adds more to an object of an earlier method (line 3189 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create300(ControlTemplate controlTemplate1)
    {
        var trigger11 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        trigger11.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0), TextIcon));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger12.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.MenuBarItemBackgroundSelected), TextBorder));
        controlTemplate1.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger13.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextFillColorDisabledBrush)));
        trigger13.Setters.Add(new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextFillColorDisabledBrush), "Chevron"));
        controlTemplate1.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = MenuItem.IsSubmenuOpenProperty, Value = true };
        var circleEase18 = new CircleEase { EasingMode = EasingMode.EaseOut };
        ThemeBuildSupport.Freeze(circleEase18);
        var doubleAnimation17 = new DoubleAnimation { From = DoubleMinus90, To = 0.0, Duration = ThemeBuildSupport.DurationOf(Text000000167), EasingFunction = circleEase18 };
        doubleAnimation17.SetValue(Storyboard.TargetNameProperty, TextSubmenuBorder);
        doubleAnimation17.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, TranslateTransform.YProperty));
        var storyboard16 = new Storyboard();
        storyboard16.Children.Add(doubleAnimation17);
        var beginStoryboard15 = new BeginStoryboard { Storyboard = storyboard16 };
        trigger14.EnterActions.Add(beginStoryboard15);
        controlTemplate1.Triggers.Add(trigger14);
    }

    /// <summary>Adds more to an object of an earlier method (line 3278 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private static void Create306(FrameworkElementFactory dockPanel3)
    {
        var grid9 = new FrameworkElementFactory(typeof(Grid));
        var adornerDecorator10 = new FrameworkElementFactory(typeof(AdornerDecorator));
        var contentPresenter11 = new FrameworkElementFactory(typeof(ContentPresenter), "PART_NavWinCP");
        contentPresenter11.SetValue(UIElement.ClipToBoundsProperty, true);
        adornerDecorator10.AppendChild(contentPresenter11);
        grid9.AppendChild(adornerDecorator10);
        var resizeGrip12 = new FrameworkElementFactory(typeof(ResizeGrip), TextWindowResizeGrip);
        resizeGrip12.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        resizeGrip12.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        resizeGrip12.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        resizeGrip12.SetValue(Control.IsTabStopProperty, false);
        grid9.AppendChild(resizeGrip12);
        dockPanel3.AppendChild(grid9);
    }

    /// <summary>Adds more to an object of an earlier method (line 3287 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create307(ControlTemplate controlTemplate1)
    {
        var trigger9 = new Trigger { Property = NavigationWindow.ShowsNavigationUIProperty, Value = false };
        trigger9.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextNavMenu));
        controlTemplate1.Triggers.Add(trigger9);
        var multiTrigger10 = new MultiTrigger();
        multiTrigger10.Conditions.Add(new Condition { Property = Window.ResizeModeProperty, Value = ResizeMode.CanResizeWithGrip });
        multiTrigger10.Conditions.Add(new Condition { Property = Window.WindowStateProperty, Value = WindowState.Normal });
        multiTrigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextWindowResizeGrip));
        controlTemplate1.Triggers.Add(multiTrigger10);
        var multiTrigger11 = new MultiTrigger();
        multiTrigger11.Conditions.Add(new Condition { Property = NavigationWindow.CanGoForwardProperty, Value = false });
        multiTrigger11.Conditions.Add(new Condition { Property = NavigationWindow.CanGoBackProperty, Value = false });
        multiTrigger11.Setters.Add(new Setter(UIElement.IsEnabledProperty, false, TextNavMenu));
        controlTemplate1.Triggers.Add(multiTrigger11);
    }

    /// <summary>Creates top level resource 143 of the dictionary (line 3313 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create310()
    {
        var style1 = new Style(typeof(Page));
        style1.Setters.Add(new Setter(Page.ForegroundProperty, new DynamicResourceExtension("PageForeground")));
        style1.Setters.Add(new Setter(Page.BackgroundProperty, new DynamicResourceExtension("PageBackground")));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Page.BackgroundProperty));
        border3.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text8));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        contentPresenter4.SetValue(TextElement.ForegroundProperty, new TemplateBindingExtension(Page.ForegroundProperty));
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate { VisualTree = border3 };
        style1.Setters.Add(new Setter(Page.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 145 of the dictionary (line 3343 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ContextMenu Create312()
    {
        var menuItem2 = new MenuItem { Command = ApplicationCommands.Paste };
        var contextMenu1 = new ContextMenu();
        _ = contextMenu1.Items.Add(menuItem2);
        return contextMenu1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3373 of the XAML).</summary>
    /// <param name="border4">The object to add to.</param>
    private static void Create314(FrameworkElementFactory border4)
    {
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border4.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 3377 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create316(ControlTemplate controlTemplate2)
    {
        var trigger5 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger5.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("TextControlBackgroundPointerOver"), TextContentBorder));
        trigger5.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlBorderBrushPointerOver), TextContentBorder));
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlForegroundPointerOver), TextPART_ContentHost));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsFocusedProperty, Value = true };
        trigger6.Setters.Add(new Setter(Border.BorderThicknessProperty, new DynamicResourceExtension(ResourceKeys.TextControlBorderThemeThicknessFocused), TextContentBorder));
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlBackgroundFocused), TextContentBorder));
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlBorderBrushFocused), TextContentBorder));
        trigger6.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlForegroundFocused), TextPART_ContentHost));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlBackgroundDisabled), TextContentBorder));
        trigger7.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlBorderBrushDisabled), TextContentBorder));
        trigger7.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlForegroundDisabled), TextPART_ContentHost));
        controlTemplate2.Triggers.Add(trigger7);
    }

    /// <summary>Creates top level resource 148 of the dictionary (line 3399 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create318()
    {
        var style1 = new Style(typeof(ProgressBar));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("ProgressBarForeground")));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ProgressBarBackground")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("ProgressBarBorderBrush")));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double4));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var grid3 = new FrameworkElementFactory(typeof(Grid), "TemplateRoot");
        grid3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create319));
        var border4 = new FrameworkElementFactory(typeof(Border), "TrackBorder");
        border4.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1111));
        grid3.AppendChild(border4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle), TextPART_Track);
        grid3.AppendChild(rectangle5);
        var grid6 = new FrameworkElementFactory(typeof(Grid), "PART_Indicator");
        grid6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1111));
        grid6.SetValue(Panel.BackgroundProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        grid6.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        var rectangle7 = new FrameworkElementFactory(typeof(Rectangle), "Indicator");
        rectangle7.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        rectangle7.SetValue(Rectangle.RadiusXProperty, Double6);
        rectangle7.SetValue(Rectangle.RadiusYProperty, Double6);
        grid6.AppendChild(rectangle7);
        var rectangle8 = new FrameworkElementFactory(typeof(Rectangle), TextAnimation);
        rectangle8.SetValue(UIElement.RenderTransformOriginProperty, ThemeBuildSupport.PointOf(Text0505));
        Create320(rectangle8);
        grid6.AppendChild(rectangle8);
        grid3.AppendChild(grid6);
        var controlTemplate2 = new ControlTemplate(typeof(ProgressBar)) { VisualTree = grid3 };
        Create322(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 3410 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create319()
    {
        var visualState2 = new VisualState { Name = "Determinate" };
        var easingDoubleKeyFrame6 = new EasingDoubleKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = Double0_25 };
        ThemeBuildSupport.Freeze(easingDoubleKeyFrame6);
        var easingDoubleKeyFrame7 = new EasingDoubleKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf("0:0:0.45"), Value = Double0_25 };
        ThemeBuildSupport.Freeze(easingDoubleKeyFrame7);
        var easingDoubleKeyFrame8 = new EasingDoubleKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf("0:0:0.9"), Value = Double0_25 };
        ThemeBuildSupport.Freeze(easingDoubleKeyFrame8);
        var doubleAnimationUsingKeyFrames5 = new DoubleAnimationUsingKeyFrames();
        doubleAnimationUsingKeyFrames5.SetValue(
            Storyboard.TargetPropertyProperty,
            new PropertyPath("(0).(1)[0].(2)", UIElement.RenderTransformProperty, TransformGroup.ChildrenProperty, ScaleTransform.ScaleXProperty));
        doubleAnimationUsingKeyFrames5.SetValue(Storyboard.TargetNameProperty, TextAnimation);
        _ = doubleAnimationUsingKeyFrames5.KeyFrames.Add(easingDoubleKeyFrame6);
        _ = doubleAnimationUsingKeyFrames5.KeyFrames.Add(easingDoubleKeyFrame7);
        _ = doubleAnimationUsingKeyFrames5.KeyFrames.Add(easingDoubleKeyFrame8);
        var easingPointKeyFrame10 = new EasingPointKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = ThemeBuildSupport.PointOf("-0.5,0.5") };
        ThemeBuildSupport.Freeze(easingPointKeyFrame10);
        var easingPointKeyFrame11 = new EasingPointKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf("0:0:0.45"), Value = ThemeBuildSupport.PointOf(Text0505) };
        ThemeBuildSupport.Freeze(easingPointKeyFrame11);
        var easingPointKeyFrame12 = new EasingPointKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf("0:0:0.9"), Value = ThemeBuildSupport.PointOf("1.5,0.5") };
        ThemeBuildSupport.Freeze(easingPointKeyFrame12);
        var pointAnimationUsingKeyFrames9 = new PointAnimationUsingKeyFrames();
        pointAnimationUsingKeyFrames9.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text02, UIElement.RenderTransformOriginProperty));
        pointAnimationUsingKeyFrames9.SetValue(Storyboard.TargetNameProperty, TextAnimation);
        _ = pointAnimationUsingKeyFrames9.KeyFrames.Add(easingPointKeyFrame10);
        _ = pointAnimationUsingKeyFrames9.KeyFrames.Add(easingPointKeyFrame11);
        _ = pointAnimationUsingKeyFrames9.KeyFrames.Add(easingPointKeyFrame12);
        var storyboard4 = new Storyboard { RepeatBehavior = ThemeBuildSupport.RepeatBehaviorOf("Forever") };
        storyboard4.Children.Add(doubleAnimationUsingKeyFrames5);
        storyboard4.Children.Add(pointAnimationUsingKeyFrames9);
        var visualState3 = new VisualState { Name = "Indeterminate", Storyboard = storyboard4 };
        var visualStateGroup1 = new VisualStateGroup { Name = TextCommonStates };
        _ = visualStateGroup1.States.Add(visualState2);
        _ = visualStateGroup1.States.Add(visualState3);
        return [visualStateGroup1];
    }

    /// <summary>Adds more to an object of an earlier method (line 3433 of the XAML).</summary>
    /// <param name="rectangle8">The object to add to.</param>
    private static void Create320(FrameworkElementFactory rectangle8)
    {
        rectangle8.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        rectangle8.SetValue(Rectangle.RadiusXProperty, Double6);
        rectangle8.SetValue(Rectangle.RadiusYProperty, Double6);
        rectangle8.SetValue(UIElement.RenderTransformProperty, ThemeBuildSupport.Fresh(Create321));
    }

    /// <summary>Creates a value of a template that an animation changes or that refers to a resource (line 3434 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create321()
    {
        var scaleTransform2 = new ScaleTransform();
        ThemeBuildSupport.Freeze(scaleTransform2);
        var skewTransform3 = new SkewTransform();
        ThemeBuildSupport.Freeze(skewTransform3);
        var rotateTransform4 = new RotateTransform();
        ThemeBuildSupport.Freeze(rotateTransform4);
        var translateTransform5 = new TranslateTransform();
        ThemeBuildSupport.Freeze(translateTransform5);
        var transformGroup1 = new TransformGroup();
        transformGroup1.Children.Add(scaleTransform2);
        transformGroup1.Children.Add(skewTransform3);
        transformGroup1.Children.Add(rotateTransform4);
        transformGroup1.Children.Add(translateTransform5);
        return transformGroup1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3446 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create322(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = ProgressBar.OrientationProperty, Value = Orientation.Vertical };
        var rotateTransform10 = new RotateTransform { Angle = DoubleMinus90 };
        ThemeBuildSupport.Freeze(rotateTransform10);
        trigger9.Setters.Add(new Setter(FrameworkElement.LayoutTransformProperty, rotateTransform10, "TemplateRoot"));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger11 = new Trigger { Property = ProgressBar.IsIndeterminateProperty, Value = true };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, "Indicator"));
        trigger11.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("ProgressBarIndeterminateBorderBrush")));
        trigger11.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ProgressBarIndeterminateBackground")));
        controlTemplate2.Triggers.Add(trigger11);
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 3492 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create324()
    {
        var doubleAnimation4 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text00025) };
        doubleAnimation4.SetValue(Storyboard.TargetNameProperty, TextCheckGlyph);
        doubleAnimation4.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, ScaleTransform.ScaleXProperty));
        var doubleAnimation5 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text00025) };
        doubleAnimation5.SetValue(Storyboard.TargetNameProperty, TextCheckGlyph);
        doubleAnimation5.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, ScaleTransform.ScaleYProperty));
        var storyboard3 = new Storyboard();
        storyboard3.Children.Add(doubleAnimation4);
        storyboard3.Children.Add(doubleAnimation5);
        var visualState2 = new VisualState { Name = TextNormal, Storyboard = storyboard3 };
        var doubleAnimation8 = new DoubleAnimation { To = Double1_167, Duration = ThemeBuildSupport.DurationOf(Text00025) };
        doubleAnimation8.SetValue(Storyboard.TargetNameProperty, TextCheckGlyph);
        doubleAnimation8.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, ScaleTransform.ScaleXProperty));
        var doubleAnimation9 = new DoubleAnimation { To = Double1_167, Duration = ThemeBuildSupport.DurationOf(Text00025) };
        doubleAnimation9.SetValue(Storyboard.TargetNameProperty, TextCheckGlyph);
        doubleAnimation9.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, ScaleTransform.ScaleYProperty));
        var storyboard7 = new Storyboard();
        storyboard7.Children.Add(doubleAnimation8);
        storyboard7.Children.Add(doubleAnimation9);
        var visualState6 = new VisualState { Name = TextMouseOver, Storyboard = storyboard7 };
        var doubleAnimation12 = new DoubleAnimation { To = Double0_86, Duration = ThemeBuildSupport.DurationOf(Text00025) };
        doubleAnimation12.SetValue(Storyboard.TargetNameProperty, TextCheckGlyph);
        doubleAnimation12.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, ScaleTransform.ScaleXProperty));
        var doubleAnimation13 = new DoubleAnimation { To = Double0_86, Duration = ThemeBuildSupport.DurationOf(Text00025) };
        doubleAnimation13.SetValue(Storyboard.TargetNameProperty, TextCheckGlyph);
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

    /// <summary>Adds more to an object of an earlier method (line 3524 of the XAML).</summary>
    /// <param name="ellipse10">The object to add to.</param>
    private static void Create327(FrameworkElementFactory ellipse10)
    {
        ellipse10.SetValue(UIElement.RenderTransformProperty, ThemeBuildSupport.Fresh(Create328));
    }

    /// <summary>Creates a value of a template that an animation changes or that refers to a resource (line 3524 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create328()
    {
        return new ScaleTransform();
    }

    /// <summary>Adds more to an object of an earlier method (line 3529 of the XAML).</summary>
    /// <param name="grid7">The object to add to.</param>
    private static void Create329(FrameworkElementFactory grid7)
    {
        var border11 = new FrameworkElementFactory(typeof(Border), TextPressedCheckGlyph);
        border11.SetValue(FrameworkElement.WidthProperty, Double4);
        border11.SetValue(FrameworkElement.HeightProperty, Double4);
        border11.SetResourceReference(Border.BackgroundProperty, "RadioButtonCheckGlyphFill");
        border11.SetResourceReference(Border.BorderBrushProperty, "CircleElevationBorderBrush");
        border11.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text6));
        border11.SetValue(UIElement.OpacityProperty, 0.0);
        border11.SetValue(FrameworkElement.UseLayoutRoundingProperty, false);
        grid7.AppendChild(border11);
    }

    /// <summary>Adds more to an object of an earlier method (line 3531 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create330(FrameworkElementFactory grid4)
    {
        var contentPresenter11 = new FrameworkElementFactory(typeof(ContentPresenter), TextContentPresenter);
        contentPresenter11.SetValue(Grid.ColumnProperty, 1);
        contentPresenter11.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter11.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter11.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter11.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter11.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        contentPresenter11.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ContentControl.ContentTemplateProperty));
        contentPresenter11.SetValue(TextElement.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        grid4.AppendChild(contentPresenter11);
    }

    /// <summary>Adds more to an object of an earlier method (line 3535 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create331(ControlTemplate controlTemplate2)
    {
        var multiTrigger7 = new MultiTrigger();
        multiTrigger7.Conditions.Add(new Condition { Property = ButtonBase.IsPressedProperty, Value = true });
        multiTrigger7.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = false });
        multiTrigger7.Conditions.Add(new Condition { Property = UIElement.IsEnabledProperty, Value = true });
        multiTrigger7.Setters.Add(new Setter(UIElement.OpacityProperty, 1.0, TextCheckGlyph));
        multiTrigger7.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension("RadioButtonOuterEllipseFillPressed"), TextOuterEllipse));
        multiTrigger7.Setters.Add(new Setter(Shape.StrokeProperty, new DynamicResourceExtension("RadioButtonOuterEllipseStrokePressed"), TextOuterEllipse));
        multiTrigger7.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("RadioButtonBorderBrushPressed"), TextRootBorder));
        multiTrigger7.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("RadioButtonBackgroundPressed"), TextRootBorder));
        controlTemplate2.Triggers.Add(multiTrigger7);
        var trigger8 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger8.Setters.Add(new Setter(UIElement.OpacityProperty, 1.0, TextCheckGlyph));
        trigger8.Setters.Add(new Setter(UIElement.OpacityProperty, 0.0, TextOuterEllipse));
        trigger8.Setters.Add(new Setter(UIElement.OpacityProperty, 1.0, TextCheckOuterEllipse));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = FrameworkElement.FlowDirectionProperty, Value = FlowDirection.RightToLeft };
        trigger9.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right));
        controlTemplate2.Triggers.Add(trigger9);
        var multiTrigger10 = new MultiTrigger();
        multiTrigger10.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger10.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = false });
        multiTrigger10.Conditions.Add(new Condition { Property = UIElement.IsEnabledProperty, Value = true });
        multiTrigger10.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension("RadioButtonOuterEllipseFillPointerOver"), TextOuterEllipse));
        multiTrigger10.Setters.Add(new Setter(Shape.StrokeProperty, new DynamicResourceExtension("RadioButtonOuterEllipseStrokePointerOver"), TextOuterEllipse));
        multiTrigger10.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("RadioButtonBorderBrushPointerOver"), TextRootBorder));
        multiTrigger10.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("RadioButtonBackgroundPointerOver"), TextRootBorder));
        controlTemplate2.Triggers.Add(multiTrigger10);
        var multiTrigger11 = new MultiTrigger();
        multiTrigger11.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger11.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = true });
        multiTrigger11.Conditions.Add(new Condition { Property = UIElement.IsEnabledProperty, Value = true });
        Create332(multiTrigger11);
        controlTemplate2.Triggers.Add(multiTrigger11);
        Create333(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 3572 of the XAML).</summary>
    /// <param name="multiTrigger11">The object to add to.</param>
    private static void Create332(MultiTrigger multiTrigger11)
    {
        multiTrigger11.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension("RadioButtonOuterEllipseFillPointerOver"), TextOuterEllipse));
        multiTrigger11.Setters.Add(new Setter(Shape.StrokeProperty, new DynamicResourceExtension("RadioButtonOuterEllipseStrokePointerOver"), TextOuterEllipse));
        multiTrigger11.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension("RadioButtonCheckOuterEllipseCheckedFillPointerOver"), TextCheckOuterEllipse));
        multiTrigger11.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("RadioButtonOuterEllipseCheckedStrokePointerOver"), TextPressedCheckGlyph));
        multiTrigger11.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("RadioButtonBorderBrushPointerOver"), TextRootBorder));
        multiTrigger11.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("RadioButtonBackgroundPointerOver"), TextRootBorder));
    }

    /// <summary>Adds more to an object of an earlier method (line 3580 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create333(ControlTemplate controlTemplate2)
    {
        var multiTrigger12 = new MultiTrigger();
        multiTrigger12.Conditions.Add(new Condition { Property = ButtonBase.IsPressedProperty, Value = true });
        multiTrigger12.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = true });
        multiTrigger12.Conditions.Add(new Condition { Property = UIElement.IsEnabledProperty, Value = true });
        multiTrigger12.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension("RadioButtonCheckOuterEllipseCheckedFillPressed"), TextOuterEllipse));
        multiTrigger12.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension("RadioButtonCheckOuterEllipseCheckedFillPressed"), TextCheckOuterEllipse));
        multiTrigger12.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("RadioButtonBorderBrushPressed"), TextRootBorder));
        multiTrigger12.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("RadioButtonBackgroundPressed"), TextRootBorder));
        multiTrigger12.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("RadioButtonCheckOuterEllipseCheckedStrokePressed"), TextPressedCheckGlyph));
        controlTemplate2.Triggers.Add(multiTrigger12);
        var multiTrigger13 = new MultiTrigger();
        multiTrigger13.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = false });
        multiTrigger13.Conditions.Add(new Condition { Property = UIElement.IsEnabledProperty, Value = false });
        multiTrigger13.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("RadioButtonForegroundDisabled")));
        multiTrigger13.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("RadioButtonBackgroundDisabled")));
        multiTrigger13.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension("RadioButtonOuterEllipseFillDisabled"), TextOuterEllipse));
        multiTrigger13.Setters.Add(new Setter(Shape.StrokeProperty, new DynamicResourceExtension("RadioButtonOuterEllipseStrokeDisabled"), TextOuterEllipse));
        controlTemplate2.Triggers.Add(multiTrigger13);
        var multiTrigger14 = new MultiTrigger();
        multiTrigger14.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = true });
        multiTrigger14.Conditions.Add(new Condition { Property = UIElement.IsEnabledProperty, Value = false });
        multiTrigger14.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("RadioButtonForegroundDisabled")));
        multiTrigger14.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("RadioButtonBackgroundDisabled")));
        multiTrigger14.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension("RadioButtonOuterEllipseFillDisabled"), TextOuterEllipse));
        multiTrigger14.Setters.Add(new Setter(Shape.StrokeProperty, new DynamicResourceExtension("RadioButtonOuterEllipseCheckedStrokeDisabled"), TextOuterEllipse));
        multiTrigger14.Setters.Add(new Setter(Shape.StrokeProperty, new DynamicResourceExtension("RadioButtonOuterEllipseCheckedStrokeDisabled"), TextCheckOuterEllipse));
        multiTrigger14.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension("RadioButtonOuterEllipseCheckedFillDisabled"), TextCheckOuterEllipse));
        controlTemplate2.Triggers.Add(multiTrigger14);
    }

    /// <summary>Adds more to an object of an earlier method (line 3642 of the XAML).</summary>
    /// <param name="contentPresenter4">The object to add to.</param>
    private static void Create336(FrameworkElementFactory contentPresenter4)
    {
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter4.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter4.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        contentPresenter4.SetValue(TextElement.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        contentPresenter4.SetValue(TextElement.FontSizeProperty, new TemplateBindingExtension(Control.FontSizeProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 3645 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create337(ControlTemplate controlTemplate2)
    {
        var trigger5 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger5.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("RepeatButtonBackgroundDisabled")));
        trigger5.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("RepeatButtonBorderBrushDisabled")));
        trigger5.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("RepeatButtonForegroundDisabled"), TextContentPresenter));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger6.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("RepeatButtonBackgroundPointerOver")));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger7.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("RepeatButtonBackgroundPressed")));
        trigger7.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("RepeatButtonBorderBrushPressed")));
        trigger7.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("RepeatButtonForegroundPressed"), TextContentPresenter));
        controlTemplate2.Triggers.Add(trigger7);
    }

    /// <summary>Creates top level resource 155 of the dictionary (line 3686 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create341()
    {
        var style1 = new Style(typeof(RichTextBox));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(FrameworkElement.ContextMenuProperty, new DynamicResourceExtension(ResourceKeys.DefaultControlContextMenu)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlForeground)));
        style1.Setters.Add(new Setter(TextBoxBase.CaretBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlForeground)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlBackground)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("TextControlBorderBrush")));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, new DynamicResourceExtension(ResourceKeys.TextControlBorderThemeThickness)));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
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
        var controlTemplate2 = new ControlTemplate(typeof(RichTextBox)) { VisualTree = grid3 };
        Create316(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3712 of the XAML).</summary>
    /// <param name="border4">The object to add to.</param>
    private static void Create342(FrameworkElementFactory border4)
    {
        border4.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border4.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
    }

    /// <summary>Creates top level resource 158 of the dictionary (line 3784 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create348()
    {
        var style1 = new Style(typeof(RepeatButton));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var controlTemplate2 = new ControlTemplate(typeof(RepeatButton)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 159 of the dictionary (line 3797 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create349()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ScrollBarThumbFill")));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text4)));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border3.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 164 of the dictionary (line 3960 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create358()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("SeparatorBorderBrush")));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1100)));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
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

    /// <summary>Creates top level resource 166 of the dictionary (line 3977 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create360()
    {
        var style1 = new Style(typeof(RepeatButton));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var controlTemplate2 = new ControlTemplate(typeof(RepeatButton)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 167 of the dictionary (line 3990 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create361()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double20));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double20));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(ResourceKeys.ControlElevationBorderBrush)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.SliderThumbBackground)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetResourceReference(Border.BackgroundProperty, "SliderOuterThumbBackground");
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-2"));
        border3.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("16"));
        var ellipse4 = new FrameworkElementFactory(typeof(Ellipse), TextSliderInnerThumb);
        ellipse4.SetValue(UIElement.RenderTransformOriginProperty, ThemeBuildSupport.PointOf(Text05052));
        ellipse4.SetValue(FrameworkElement.WidthProperty, Double12);
        ellipse4.SetValue(FrameworkElement.HeightProperty, Double12);
        ellipse4.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        ellipse4.SetValue(UIElement.RenderTransformProperty, ThemeBuildSupport.Fresh(Create328));
        border3.AppendChild(ellipse4);
        border3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create363));
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }
}
