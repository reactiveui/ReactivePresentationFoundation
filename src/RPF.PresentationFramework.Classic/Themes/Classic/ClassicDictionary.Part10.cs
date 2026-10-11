// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Classic/Themes/Classic.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>Part 10 of the theme dictionary themes/classic: static methods that create its resources.</summary>
internal sealed partial class ClassicDictionary
{
    /// <summary>Creates top level resource 138 of the dictionary (line 5946 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create319()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, null));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double21));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double11));
        var classicBorderDecorator3 = new FrameworkElementFactory(typeof(ClassicBorderDecorator));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.Raised);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text32));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle4.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        rectangle4.SetValue(UIElement.OpacityProperty, Double0_5);
        rectangle4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text14));
        classicBorderDecorator3.AppendChild(rectangle4);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = classicBorderDecorator3 };
        var trigger5 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey)));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey)));
        controlTemplate2.Triggers.Add(trigger6);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 139 of the dictionary (line 5986 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create320()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, null));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double21));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double11));
        var canvas3 = new FrameworkElementFactory(typeof(Canvas));
        canvas3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var path4 = new FrameworkElementFactory(typeof(ShapePath));
        path4.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        path4.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 21 11 L 21 0 L 6 0 L 0 5 L 0 6 L 6 11 z"));
        canvas3.AppendChild(path4);
        var path5 = new FrameworkElementFactory(typeof(ShapePath));
        path5.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlLightLightBrushKey);
        path5.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path5.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 20 0.5 L 5.5 0.5 L 0.5 5 L 0.5 5.5"));
        canvas3.AppendChild(path5);
        var path6 = new FrameworkElementFactory(typeof(ShapePath));
        path6.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlDarkDarkBrushKey);
        path6.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path6.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0.5 5.5 L 0.5 6 L 5.5 10.5 L 20.5 10.5 L 20.5 0"));
        canvas3.AppendChild(path6);
        var path7 = new FrameworkElementFactory(typeof(ShapePath));
        path7.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlLightBrushKey);
        path7.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path7.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 19 1.5 L 5.5 1.5 L 1.5 5 L 1.5 5.5"));
        canvas3.AppendChild(path7);
        var path8 = new FrameworkElementFactory(typeof(ShapePath));
        Create321(path8);
        canvas3.AppendChild(path8);
        Create322(canvas3);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = canvas3 };
        Create314(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6018 of the XAML).</summary>
    /// <param name="path8">The object to add to.</param>
    private static void Create321(FrameworkElementFactory path8)
    {
        path8.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlDarkBrushKey);
        path8.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path8.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 1.5 5.5 L 1.5 6 L 5.5 9.5 L 19.5 9.5 L 19.5 1.0"));
    }

    /// <summary>Adds more to an object of an earlier method (line 6022 of the XAML).</summary>
    /// <param name="canvas3">The object to add to.</param>
    private static void Create322(FrameworkElementFactory canvas3)
    {
        var path9 = new FrameworkElementFactory(typeof(ShapePath));
        path9.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path9.SetValue(UIElement.OpacityProperty, Double0_5);
        path9.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 19 9 L 19 2 L 6 2 L 2 5.5 L 6 9 z"));
        canvas3.AppendChild(path9);
    }

    /// <summary>Creates top level resource 140 of the dictionary (line 6042 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create324()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0000)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, null));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double21));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double11));
        var canvas3 = new FrameworkElementFactory(typeof(Canvas));
        canvas3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var path4 = new FrameworkElementFactory(typeof(ShapePath));
        path4.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        path4.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0 11 L 0 0 L 15 0 L 21 5 L 21 6 L 15 11 z"));
        canvas3.AppendChild(path4);
        var path5 = new FrameworkElementFactory(typeof(ShapePath));
        path5.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlLightLightBrushKey);
        path5.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path5.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0.5 10 L 0.5 0.5 L 15.5 0.5 L 20.5 5 L 20.5 5.5"));
        canvas3.AppendChild(path5);
        var path6 = new FrameworkElementFactory(typeof(ShapePath));
        path6.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlDarkDarkBrushKey);
        path6.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path6.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 20.5 5.5 L 20.5 6 L 15.5 10.5 L 0 10.5"));
        canvas3.AppendChild(path6);
        var path7 = new FrameworkElementFactory(typeof(ShapePath));
        path7.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlLightBrushKey);
        path7.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path7.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 1.5 9 L 1.5 1.5 L 15.5 1.5 L 19.5 5 L 19.5 5.5"));
        canvas3.AppendChild(path7);
        Create325(canvas3);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = canvas3 };
        Create326(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6076 of the XAML).</summary>
    /// <param name="canvas3">The object to add to.</param>
    private static void Create325(FrameworkElementFactory canvas3)
    {
        var path8 = new FrameworkElementFactory(typeof(ShapePath));
        path8.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlDarkBrushKey);
        path8.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path8.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 19.5 5.5 L 19.5 6 L 15.5 9.5 L 1 9.5"));
        canvas3.AppendChild(path8);
        var path9 = new FrameworkElementFactory(typeof(ShapePath));
        path9.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path9.SetValue(UIElement.OpacityProperty, Double0_5);
        path9.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 2 9 L 2 2 L 15 2 L 19 5.5 L 15 9"));
        canvas3.AppendChild(path9);
    }

    /// <summary>Adds more to an object of an earlier method (line 6085 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create326(ControlTemplate controlTemplate2)
    {
        var trigger8 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger8.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey)));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger9.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey)));
        controlTemplate2.Triggers.Add(trigger9);
    }

    /// <summary>Adds more to an object of an earlier method (line 6196 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create329(FrameworkElementFactory grid4)
    {
        var tickBar17 = new FrameworkElementFactory(typeof(TickBar), TextBottomTick);
        tickBar17.SetValue(TickBar.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        tickBar17.SetValue(TickBar.PlacementProperty, TickBarPlacement.Bottom);
        tickBar17.SetValue(FrameworkElement.HeightProperty, Double4);
        tickBar17.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        tickBar17.SetValue(Grid.RowProperty, Int2);
        grid4.AppendChild(tickBar17);
    }

    /// <summary>Adds more to an object of an earlier method (line 6288 of the XAML).</summary>
    /// <param name="classicBorderDecorator19">The object to add to.</param>
    private static void Create332(FrameworkElementFactory classicBorderDecorator19)
    {
        classicBorderDecorator19.SetValue(FrameworkElement.WidthProperty, Double4);
        classicBorderDecorator19.SetValue(Grid.ColumnProperty, 1);
        classicBorderDecorator19.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.Sunken);
        classicBorderDecorator19.SetValue(ClassicBorderDecorator.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush);
        classicBorderDecorator19.SetValue(ClassicBorderDecorator.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text2));
        var canvas20 = new FrameworkElementFactory(typeof(Canvas));
        canvas20.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text23));
        var rectangle21 = new FrameworkElementFactory(typeof(Rectangle), TextPART_SelectionRange);
        rectangle21.SetResourceReference(Shape.FillProperty, SystemColors.HighlightBrushKey);
        rectangle21.SetValue(FrameworkElement.WidthProperty, Double4);
        rectangle21.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        canvas20.AppendChild(rectangle21);
        classicBorderDecorator19.AppendChild(canvas20);
    }

    /// <summary>Creates top level resource 142 of the dictionary (line 6401 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create335()
    {
        var style1 = new Style(typeof(StatusBar));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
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

    /// <summary>Creates top level resource 143 of the dictionary (line 6429 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create336()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey)));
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

    /// <summary>Creates top level resource 144 of the dictionary (line 6450 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create337()
    {
        var style1 = new Style(typeof(StatusBarItem));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text32)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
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

    /// <summary>Creates top level resource 145 of the dictionary (line 6490 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create338()
    {
        var style1 = new Style(typeof(TabControl));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text32)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text02)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text13)));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double10));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double10));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.SetValue(UIElement.ClipToBoundsProperty, true);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition), TextColumnDefinition0);
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition), TextColumnDefinition1);
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text02));
        grid3.AppendChild(columnDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition), TextRowDefinition0);
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition), TextRowDefinition1);
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid3.AppendChild(rowDefinition7);
        var tabPanel8 = new FrameworkElementFactory(typeof(TabPanel), TextHeaderPanel);
        tabPanel8.SetValue(Panel.ZIndexProperty, 1);
        Create339(tabPanel8);
        grid3.AppendChild(tabPanel8);
        Create340(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(TabControl)) { VisualTree = grid3 };
        Create341(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6529 of the XAML).</summary>
    /// <param name="tabPanel8">The object to add to.</param>
    private static void Create339(FrameworkElementFactory tabPanel8)
    {
        tabPanel8.SetValue(KeyboardNavigation.TabIndexProperty, 1);
        tabPanel8.SetValue(Grid.ColumnProperty, 0);
        tabPanel8.SetValue(Grid.RowProperty, 0);
        tabPanel8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,2,2,0"));
        tabPanel8.SetValue(Panel.IsItemsHostProperty, true);
        tabPanel8.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
    }

    /// <summary>Adds more to an object of an earlier method (line 6537 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create340(FrameworkElementFactory grid3)
    {
        var grid9 = new FrameworkElementFactory(typeof(Grid), TextContentPanel);
        grid9.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        grid9.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
        grid9.SetValue(KeyboardNavigation.TabIndexProperty, Int2);
        grid9.SetValue(Grid.ColumnProperty, 0);
        grid9.SetValue(Grid.RowProperty, 1);
        var classicBorderDecorator10 = new FrameworkElementFactory(typeof(ClassicBorderDecorator));
        classicBorderDecorator10.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.Raised);
        classicBorderDecorator10.SetValue(ClassicBorderDecorator.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        classicBorderDecorator10.SetValue(ClassicBorderDecorator.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        classicBorderDecorator10.SetValue(ClassicBorderDecorator.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        var contentPresenter11 = new FrameworkElementFactory(typeof(ContentPresenter), "PART_SelectedContentHost");
        contentPresenter11.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,2,2,2"));
        contentPresenter11.SetValue(ContentPresenter.ContentSourceProperty, "SelectedContent");
        classicBorderDecorator10.AppendChild(contentPresenter11);
        grid9.AppendChild(classicBorderDecorator10);
        grid3.AppendChild(grid9);
    }

    /// <summary>Adds more to an object of an earlier method (line 6555 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create341(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = TabControl.TabStripPlacementProperty, Value = Dock.Bottom };
        trigger9.Setters.Add(new Setter(Grid.RowProperty, 1, TextHeaderPanel));
        trigger9.Setters.Add(new Setter(Grid.RowProperty, 0, TextContentPanel));
        trigger9.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text9), TextRowDefinition0));
        trigger9.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto), TextRowDefinition1));
        trigger9.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,0,2,2"), TextHeaderPanel));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = TabControl.TabStripPlacementProperty, Value = Dock.Left };
        trigger10.Setters.Add(new Setter(Grid.RowProperty, 0, TextHeaderPanel));
        trigger10.Setters.Add(new Setter(Grid.RowProperty, 0, TextContentPanel));
        trigger10.Setters.Add(new Setter(Grid.ColumnProperty, 0, TextHeaderPanel));
        trigger10.Setters.Add(new Setter(Grid.ColumnProperty, 1, TextContentPanel));
        trigger10.Setters.Add(new Setter(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto), TextColumnDefinition0));
        trigger10.Setters.Add(new Setter(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text9), TextColumnDefinition1));
        trigger10.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text9), TextRowDefinition0));
        trigger10.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text02), TextRowDefinition1));
        trigger10.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,2,0,2"), TextHeaderPanel));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = TabControl.TabStripPlacementProperty, Value = Dock.Right };
        trigger11.Setters.Add(new Setter(Grid.RowProperty, 0, TextHeaderPanel));
        trigger11.Setters.Add(new Setter(Grid.RowProperty, 0, TextContentPanel));
        trigger11.Setters.Add(new Setter(Grid.ColumnProperty, 1, TextHeaderPanel));
        trigger11.Setters.Add(new Setter(Grid.ColumnProperty, 0, TextContentPanel));
        trigger11.Setters.Add(new Setter(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text9), TextColumnDefinition0));
        trigger11.Setters.Add(new Setter(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto), TextColumnDefinition1));
        trigger11.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text9), TextRowDefinition0));
        trigger11.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text02), TextRowDefinition1));
        trigger11.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,2,2,2"), TextHeaderPanel));
        controlTemplate2.Triggers.Add(trigger11);
        Create342(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 6633 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create342(ControlTemplate controlTemplate2)
    {
        var trigger12 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger12.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger12);
    }

    /// <summary>Creates top level resource 146 of the dictionary (line 6645 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create343()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("4,4,4,2"));
        rectangle3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle3.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlTextBrushKey);
        rectangle3.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text12));
        rectangle3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6702 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create345(ControlTemplate controlTemplate2)
    {
        var trigger6 = new Trigger { Property = TabItem.TabStripPlacementProperty, Value = Dock.Bottom };
        trigger6.Setters.Add(new Setter(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.TabBottom, TextClassicBorder));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = TabItem.TabStripPlacementProperty, Value = Dock.Left };
        trigger7.Setters.Add(new Setter(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.TabLeft, TextClassicBorder));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = TabItem.TabStripPlacementProperty, Value = Dock.Right };
        trigger8.Setters.Add(new Setter(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.TabRight, TextClassicBorder));
        controlTemplate2.Triggers.Add(trigger8);
        var multiTrigger9 = new MultiTrigger();
        multiTrigger9.Conditions.Add(new Condition { Property = TabItem.IsSelectedProperty, Value = true });
        multiTrigger9.Conditions.Add(new Condition { Property = TabItem.TabStripPlacementProperty, Value = Dock.Top });
        multiTrigger9.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text23)));
        controlTemplate2.Triggers.Add(multiTrigger9);
        var multiTrigger10 = new MultiTrigger();
        multiTrigger10.Conditions.Add(new Condition { Property = TabItem.IsSelectedProperty, Value = true });
        multiTrigger10.Conditions.Add(new Condition { Property = TabItem.TabStripPlacementProperty, Value = Dock.Bottom });
        multiTrigger10.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text23)));
        controlTemplate2.Triggers.Add(multiTrigger10);
        var multiTrigger11 = new MultiTrigger();
        multiTrigger11.Conditions.Add(new Condition { Property = TabItem.IsSelectedProperty, Value = true });
        multiTrigger11.Conditions.Add(new Condition { Property = TabItem.TabStripPlacementProperty, Value = Dock.Left });
        multiTrigger11.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("11,2,14,2")));
        multiTrigger11.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text23)));
        controlTemplate2.Triggers.Add(multiTrigger11);
        var multiTrigger12 = new MultiTrigger();
        multiTrigger12.Conditions.Add(new Condition { Property = TabItem.IsSelectedProperty, Value = true });
        multiTrigger12.Conditions.Add(new Condition { Property = TabItem.TabStripPlacementProperty, Value = Dock.Right });
        Create346(multiTrigger12);
        controlTemplate2.Triggers.Add(multiTrigger12);
        Create347(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 6763 of the XAML).</summary>
    /// <param name="multiTrigger12">The object to add to.</param>
    private static void Create346(MultiTrigger multiTrigger12)
    {
        multiTrigger12.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("14,2,11,2")));
        multiTrigger12.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text23)));
    }

    /// <summary>Adds more to an object of an earlier method (line 6768 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create347(ControlTemplate controlTemplate2)
    {
        var trigger13 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger13.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger13);
    }

    /// <summary>Creates top level resource 148 of the dictionary (line 6780 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Thickness Create348()
    {
        return ThemeBuildSupport.ThicknessOf(Text5);
    }

    /// <summary>Adds more to an object of an earlier method (line 6836 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create351(ControlTemplate controlTemplate2)
    {
        var multiDataTrigger7 = new MultiDataTrigger();
        multiDataTrigger7.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger7.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger7.Setters.Add(new Setter(ClassicBorderDecorator.BorderBrushProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), TextBd));
        controlTemplate2.Triggers.Add(multiDataTrigger7);
    }

    /// <summary>Adds more to an object of an earlier method (line 6849 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create352(Style style1)
    {
        var multiTrigger7 = new MultiTrigger();
        multiTrigger7.Conditions.Add(new Condition { Property = TextBoxBase.IsInactiveSelectionHighlightEnabledProperty, Value = true });
        multiTrigger7.Conditions.Add(new Condition { Property = TextBoxBase.IsSelectionActiveProperty, Value = false });
        multiTrigger7.Setters.Add(new Setter(TextBoxBase.SelectionBrushProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightBrushKey)));
        multiTrigger7.Setters.Add(new Setter(TextBoxBase.SelectionTextBrushProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightTextBrushKey)));
        style1.Triggers.Add(multiTrigger7);
    }

    /// <summary>Adds more to an object of an earlier method (line 6941 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create355(Style style1)
    {
        var multiTrigger6 = new MultiTrigger();
        multiTrigger6.Conditions.Add(new Condition { Property = PasswordBox.IsInactiveSelectionHighlightEnabledProperty, Value = true });
        multiTrigger6.Conditions.Add(new Condition { Property = PasswordBox.IsSelectionActiveProperty, Value = false });
        multiTrigger6.Setters.Add(new Setter(PasswordBox.SelectionBrushProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightBrushKey)));
        multiTrigger6.Setters.Add(new Setter(PasswordBox.SelectionTextBrushProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightTextBrushKey)));
        style1.Triggers.Add(multiTrigger6);
    }

    /// <summary>Creates a resource of a local dictionary (line 6975 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create358()
    {
        var style1 = new Style(typeof(FlowDocument));
        style1.Setters.Add(new Setter(FrameworkContentElement.OverridesDefaultStyleProperty, true));
        return style1;
    }

    /// <summary>Creates top level resource 153 of the dictionary (line 7010 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create360()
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
        border6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text13));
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

    /// <summary>Creates top level resource 154 of the dictionary (line 7048 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create361()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#8592B5") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 155 of the dictionary (line 7050 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create362()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#D4D0C8") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 156 of the dictionary (line 7052 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create363()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#8D8D8D") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 157 of the dictionary (line 7054 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create364()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#A6A6A6") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 158 of the dictionary (line 7056 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create365()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#B6BDD2") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 159 of the dictionary (line 7058 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create366()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#0A246A") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 160 of the dictionary (line 7060 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create367()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#D4D5D8") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 163 of the dictionary (line 7066 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create370()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#666666") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 164 of the dictionary (line 7068 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create371()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#F9F8F7") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 166 of the dictionary (line 7072 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create373()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#F9F7F6"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#EDEBE8"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 167 of the dictionary (line 7082 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create374()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#D4D0C8"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#F5F5F4"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush
        {
            StartPoint = ThemeBuildSupport.PointOf(Text00),
            EndPoint = ThemeBuildSupport.PointOf("688,0"),
            MappingMode = BrushMappingMode.Absolute
        };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 168 of the dictionary (line 7093 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create375()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E2E0DB"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#EAE8E4"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#D5D2CA"), Offset = Double0_9 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#DBD8D1"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 169 of the dictionary (line 7107 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create376()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E2E0DB"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#EAE8E4"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#D5D2CA"), Offset = Double0_9 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#DBD8D1"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text10) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 170 of the dictionary (line 7121 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create377()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#A0A0A0") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 171 of the dictionary (line 7123 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create378()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E6E6E6"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#D2D2D2"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#808080"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 172 of the dictionary (line 7135 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create379()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E6E6E6"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#D2D2D2"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#808080"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text10) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 173 of the dictionary (line 7149 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create380()
    {
        return ThemeBuildSupport.GeometryOf("M 0,2.5 L 2.5,5 L 7,0.5");
    }

    /// <summary>Creates top level resource 174 of the dictionary (line 7151 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create381()
    {
        var style1 = new Style(typeof(Border));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text0000)));
        style1.Triggers.Add(dataTrigger2);
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,11,0")));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("3,3,3,3")));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7488 of the XAML).</summary>
    /// <param name="border7">The object to add to.</param>
    private static void Create394(FrameworkElementFactory border7)
    {
        border7.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 7542 of the XAML).</summary>
    /// <param name="itemsPresenter15">The object to add to.</param>
    private static void Create398(FrameworkElementFactory itemsPresenter15)
    {
        itemsPresenter15.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
    }

    /// <summary>Adds more to an object of an earlier method (line 7617 of the XAML).</summary>
    /// <param name="trigger13">The object to add to.</param>
    private static void Create400(Trigger trigger13)
    {
        trigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger13.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true, TextShdw));
        trigger13.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
    }

    /// <summary>Adds more to an object of an earlier method (line 7627 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create401(ControlTemplate controlTemplate2)
    {
        var trigger14 = new Trigger { Property = ItemsControl.HasItemsProperty, Value = false };
        trigger14.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double95, TextDropDownBorder));
        controlTemplate2.Triggers.Add(trigger14);
        var multiTrigger15 = new MultiTrigger();
        multiTrigger15.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger15.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        multiTrigger15.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        controlTemplate2.Triggers.Add(multiTrigger15);
        var multiTrigger16 = new MultiTrigger();
        multiTrigger16.Conditions.Add(new Condition { Property = UIElement.IsKeyboardFocusWithinProperty, Value = true });
        multiTrigger16.Conditions.Add(new Condition { Property = ComboBox.IsDropDownOpenProperty, Value = false });
        multiTrigger16.Conditions.Add(new Condition { Property = ComboBox.IsEditableProperty, Value = false });
        multiTrigger16.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        controlTemplate2.Triggers.Add(multiTrigger16);
        var trigger17 = new Trigger { Property = ComboBox.IsEditableProperty, Value = true };
        trigger17.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        trigger17.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        controlTemplate2.Triggers.Add(trigger17);
        var trigger18 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextDropDownScrollViewer };
        trigger18.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextDropDownScrollViewer }, TextOpaqueRect));
        trigger18.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextDropDownScrollViewer }, TextOpaqueRect));
        controlTemplate2.Triggers.Add(trigger18);
    }

    /// <summary>Adds more to an object of an earlier method (line 7869 of the XAML).</summary>
    /// <param name="textBlock13">The object to add to.</param>
    private static void Create409(FrameworkElementFactory textBlock13)
    {
        textBlock13.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
    }

    /// <summary>Adds more to an object of an earlier method (line 7945 of the XAML).</summary>
    /// <param name="contentPresenter10">The object to add to.</param>
    private static void Create412(FrameworkElementFactory contentPresenter10)
    {
        contentPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 7973 of the XAML).</summary>
    /// <param name="columnDefinition18">The object to add to.</param>
    private static void Create414(FrameworkElementFactory columnDefinition18)
    {
        columnDefinition18.SetValue(ColumnDefinition.MinWidthProperty, Double24);
        columnDefinition18.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition18.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIconColumnGroup);
    }

    /// <summary>Adds more to an object of an earlier method (line 8064 of the XAML).</summary>
    /// <param name="trigger18">The object to add to.</param>
    private static void Create418(Trigger trigger18)
    {
        trigger18.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
    }

    /// <summary>Adds more to an object of an earlier method (line 8103 of the XAML).</summary>
    /// <param name="contentPresenter17">The object to add to.</param>
    private static void Create420(FrameworkElementFactory contentPresenter17)
    {
        contentPresenter17.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 8193 of the XAML).</summary>
    /// <param name="contentPresenter29">The object to add to.</param>
    private static void Create424(FrameworkElementFactory contentPresenter29)
    {
        contentPresenter29.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 8220 of the XAML).</summary>
    /// <param name="columnDefinition36">The object to add to.</param>
    private static void Create426(FrameworkElementFactory columnDefinition36)
    {
        columnDefinition36.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIconColumnGroup);
    }

    /// <summary>Adds more to an object of an earlier method (line 8223 of the XAML).</summary>
    /// <param name="columnDefinition37">The object to add to.</param>
    private static void Create427(FrameworkElementFactory columnDefinition37)
    {
        columnDefinition37.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text9));
    }

    /// <summary>Adds more to an object of an earlier method (line 8355 of the XAML).</summary>
    /// <param name="trigger9">The object to add to.</param>
    private static void Create431(Trigger trigger9)
    {
        trigger9.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.SizeAll));
    }

    /// <summary>Adds more to an object of an earlier method (line 8395 of the XAML).</summary>
    /// <param name="path8">The object to add to.</param>
    private static void Create433(FrameworkElementFactory path8)
    {
        path8.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0.5 4 L 6.5 4 L 3.5 7 Z"));
    }

    /// <summary>Adds more to an object of an earlier method (line 8397 of the XAML).</summary>
    /// <param name="canvas5">The object to add to.</param>
    private static void Create434(FrameworkElementFactory canvas5)
    {
        var path9 = new FrameworkElementFactory(typeof(ShapePath));
        path9.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path9.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M -0.5 3 L 5.5 3 L 2.5 6 Z"));
        canvas5.AppendChild(path9);
    }

    /// <summary>Adds more to an object of an earlier method (line 8456 of the XAML).</summary>
    /// <param name="path8">The object to add to.</param>
    private static void Create437(FrameworkElementFactory path8)
    {
        path8.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 3.5 0.5 L 7 3.5 L 4 6.5 Z"));
    }

    /// <summary>Adds more to an object of an earlier method (line 8458 of the XAML).</summary>
    /// <param name="canvas5">The object to add to.</param>
    private static void Create438(FrameworkElementFactory canvas5)
    {
        var path9 = new FrameworkElementFactory(typeof(ShapePath));
        path9.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path9.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 3 -0.5 L 6 2.5 L 3 5.5 Z"));
        canvas5.AppendChild(path9);
    }

    /// <summary>Adds more to an object of an earlier method (line 8641 of the XAML).</summary>
    /// <param name="controlTemplate3">The object to add to.</param>
    private static void Create445(ControlTemplate controlTemplate3)
    {
        var trigger14 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger14.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate3.Triggers.Add(trigger14);
    }

    /// <summary>Creates top level resource 189 of the dictionary (line 8667 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create447()
    {
        var style1 = new Style(typeof(ToolTip));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13)));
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
        systemDropShadowChrome3.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent2));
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
        Create448(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8710 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create448(ControlTemplate controlTemplate2)
    {
        var trigger6 = new Trigger { Property = ToolTip.HasDropShadowProperty, Value = true };
        trigger6.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger6.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate2.Triggers.Add(trigger6);
    }
}
