// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero/themes/Aero.NormalColor.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Microsoft.Windows.Themes;

/// <summary>Part 7 of the theme dictionary themes/aero.normalcolor: static methods that create its resources.</summary>
internal sealed partial class AeroNormalColorDictionary
{
    /// <summary>Creates top level resource 13 of the dictionary (line 698 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create55()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        rectangle3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle3.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlTextBrushKey);
        rectangle3.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text12));
        rectangle3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 14 of the dictionary (line 712 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create56()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("13,0,0,0"));
        rectangle3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle3.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlTextBrushKey);
        rectangle3.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text12));
        rectangle3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 16 of the dictionary (line 745 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create58()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextF4F4F4) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 17 of the dictionary (line 747 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create59()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#8E8F8F") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 787 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create61(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger7);
    }

    /// <summary>Creates top level resource 19 of the dictionary (line 803 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create62()
    {
        var contentPresenter2 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter2.SetBinding(ContentPresenter.ContentProperty, new Binding { Path = new("Name") });
        contentPresenter2.SetValue(ContentPresenter.ContentStringFormatProperty, new TemplateBindingExtension(ContentPresenter.ContentStringFormatProperty));
        return new() { DataType = typeof(CollectionViewGroup), VisualTree = contentPresenter2 };
    }

    /// <summary>Creates top level resource 20 of the dictionary (line 808 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create63()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0101));
        rectangle3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle3.SetResourceReference(Shape.StrokeProperty, SystemColors.HighlightTextBrushKey);
        rectangle3.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text12));
        rectangle3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 844 of the XAML).</summary>
    /// <param name="contentPresenter4">The object to add to.</param>
    private static void Create65(FrameworkElementFactory contentPresenter4)
    {
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Creates top level resource 22 of the dictionary (line 879 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create67()
    {
        var style1 = new Style(typeof(ContentControl));
        var contentPresenter3 = new FrameworkElementFactory(typeof(ContentPresenter));
        var controlTemplate2 = new ControlTemplate(typeof(ContentControl)) { VisualTree = contentPresenter3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 23 of the dictionary (line 896 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create68()
    {
        var style1 = new Style(typeof(ContextMenu));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf("#F5F5F5")));
        style1.Setters.Add(new Setter(Control.FontFamilyProperty, new DynamicResourceExtension(SystemFonts.MenuFontFamilyKey)));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, new DynamicResourceExtension(SystemFonts.MenuFontSizeKey)));
        style1.Setters.Add(new Setter(Control.FontStyleProperty, new DynamicResourceExtension(SystemFonts.MenuFontStyleKey)));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, new DynamicResourceExtension(SystemFonts.MenuFontWeightKey)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey)));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextFF959595)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        style1.Setters.Add(new Setter(Grid.IsSharedSizeScopeProperty, true));
        style1.Setters.Add(new Setter(ContextMenu.HasDropShadowProperty, new DynamicResourceExtension(SystemParameters.DropShadowKey)));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var systemDropShadowChrome3 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome3.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent));
        systemDropShadowChrome3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var border4 = new FrameworkElementFactory(typeof(Border), TextContextMenuBorder);
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var scrollViewer5 = new FrameworkElementFactory(typeof(ScrollViewer), TextContextMenuScrollViewer);
        scrollViewer5.SetValue(Grid.ColumnSpanProperty, Int2);
        scrollViewer5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text102));
        scrollViewer5.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer));
        var grid6 = new FrameworkElementFactory(typeof(Grid));
        grid6.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        Create69(grid6);
        scrollViewer5.AppendChild(grid6);
        border4.AppendChild(scrollViewer5);
        systemDropShadowChrome3.AppendChild(border4);
        var controlTemplate2 = new ControlTemplate(typeof(ContextMenu)) { VisualTree = systemDropShadowChrome3 };
        Create72(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 939 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private static void Create69(FrameworkElementFactory grid6)
    {
        var canvas7 = new FrameworkElementFactory(typeof(Canvas));
        canvas7.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas7.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas7.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var rectangle8 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle8.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextContextMenuBorder });
        rectangle8.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextContextMenuBorder });
        rectangle8.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextContextMenuBorder });
        canvas7.AppendChild(rectangle8);
        grid6.AppendChild(canvas7);
        var rectangle9 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle9.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextF1F1F1));
        rectangle9.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle9.SetValue(FrameworkElement.WidthProperty, Double28);
        rectangle9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text123));
        rectangle9.SetValue(Rectangle.RadiusXProperty, Double2);
        rectangle9.SetValue(Rectangle.RadiusYProperty, Double2);
        grid6.AppendChild(rectangle9);
        var rectangle10 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle10.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text29202));
        rectangle10.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextE2E3E3));
        grid6.AppendChild(rectangle10);
        var rectangle11 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle11.SetValue(FrameworkElement.WidthProperty, 1.0);
        Create70(rectangle11);
        grid6.AppendChild(rectangle11);
        Create71(grid6);
    }

    /// <summary>Adds more to an object of an earlier method (line 956 of the XAML).</summary>
    /// <param name="rectangle11">The object to add to.</param>
    private static void Create70(FrameworkElementFactory rectangle11)
    {
        rectangle11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text30202));
        rectangle11.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite));
    }

    /// <summary>Adds more to an object of an earlier method (line 960 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private static void Create71(FrameworkElementFactory grid6)
    {
        var itemsPresenter12 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter12.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        itemsPresenter12.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter12.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid6.AppendChild(itemsPresenter12);
    }

    /// <summary>Adds more to an object of an earlier method (line 968 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create72(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = ContextMenu.HasDropShadowProperty, Value = true };
        trigger7.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger7.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextContextMenuScrollViewer };
        trigger8.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextContextMenuScrollViewer }, TextOpaqueRect));
        trigger8.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextContextMenuScrollViewer }, TextOpaqueRect));
        controlTemplate2.Triggers.Add(trigger8);
    }

    /// <summary>Creates top level resource 24 of the dictionary (line 999 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create73()
    {
        var style1 = new Style(typeof(FlowDocument));
        style1.Setters.Add(new Setter(FlowDocument.TextAlignmentProperty, TextAlignment.Justify));
        style1.Setters.Add(new Setter(FlowDocument.FontFamilyProperty, ThemeBuildSupport.FontFamilyOf("Georgia")));
        style1.Setters.Add(new Setter(FlowDocument.FontSizeProperty, Double16));
        return style1;
    }

    /// <summary>Creates top level resource 25 of the dictionary (line 1011 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create74()
    {
        var style1 = new Style(typeof(TextBlock));
        style1.Setters.Add(new Setter(TextBlock.TextWrappingProperty, TextWrapping.NoWrap));
        style1.Setters.Add(new Setter(TextBlock.TextTrimmingProperty, TextTrimming.None));
        return style1;
    }

    /// <summary>Creates top level resource 26 of the dictionary (line 1021 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create75()
    {
        var style1 = new Style(typeof(Bold));
        style1.Setters.Add(new Setter(TextElement.FontWeightProperty, FontWeights.Bold));
        return style1;
    }

    /// <summary>Creates top level resource 27 of the dictionary (line 1029 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create76()
    {
        var style1 = new Style(typeof(Italic));
        style1.Setters.Add(new Setter(TextElement.FontStyleProperty, FontStyles.Italic));
        return style1;
    }

    /// <summary>Creates top level resource 28 of the dictionary (line 1037 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create77()
    {
        var style1 = new Style(typeof(Underline));
        style1.Setters.Add(new Setter(Inline.TextDecorationsProperty, TextDecorations.Underline));
        return style1;
    }

    /// <summary>Creates top level resource 29 of the dictionary (line 1045 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create78()
    {
        var style1 = new Style(typeof(Paragraph));
        style1.Setters.Add(new Setter(Block.MarginProperty, ThemeBuildSupport.ThicknessOf(TextAuto)));
        return style1;
    }

    /// <summary>Creates top level resource 30 of the dictionary (line 1053 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create79()
    {
        var style1 = new Style(typeof(List));
        style1.Setters.Add(new Setter(Block.MarginProperty, ThemeBuildSupport.ThicknessOf(TextAuto)));
        style1.Setters.Add(new Setter(Block.PaddingProperty, ThemeBuildSupport.ThicknessOf(TextAuto)));
        return style1;
    }

    /// <summary>Creates top level resource 31 of the dictionary (line 1063 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create80()
    {
        var style1 = new Style(typeof(Floater));
        style1.Setters.Add(new Setter(Floater.HorizontalAlignmentProperty, HorizontalAlignment.Right));
        return style1;
    }

    /// <summary>Creates top level resource 32 of the dictionary (line 1072 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create81()
    {
        var flowDocumentReader2 = new FrameworkElementFactory(typeof(FlowDocumentReader));
        flowDocumentReader2.SetBinding(FlowDocumentReader.DocumentProperty, new Binding());
        return new() { DataType = typeof(FlowDocument), VisualTree = flowDocumentReader2 };
    }

    /// <summary>Creates top level resource 33 of the dictionary (line 1078 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create82()
    {
        var documentViewer2 = new FrameworkElementFactory(typeof(DocumentViewer));
        documentViewer2.SetBinding(DocumentViewerBase.DocumentProperty, new Binding());
        return new() { DataType = typeof(FixedDocument), VisualTree = documentViewer2 };
    }

    /// <summary>Creates top level resource 34 of the dictionary (line 1084 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create83()
    {
        var documentViewer2 = new FrameworkElementFactory(typeof(DocumentViewer));
        documentViewer2.SetBinding(DocumentViewerBase.DocumentProperty, new Binding());
        return new() { DataType = typeof(FixedDocumentSequence), VisualTree = documentViewer2 };
    }

    /// <summary>Creates top level resource 35 of the dictionary (line 1090 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create84()
    {
        var gradientStop2 = new GradientStop { Color = SystemColors.InactiveCaptionTextColor, Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = SystemColors.InactiveCaptionColor, Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 36 of the dictionary (line 1100 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create85()
    {
        var gradientStop2 = new GradientStop { Color = SystemColors.InactiveCaptionTextColor, Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = SystemColors.InactiveCaptionColor, Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text102) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 37 of the dictionary (line 1111 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create86()
    {
        var style1 = new Style(typeof(DocumentViewer));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(
            new Setter(
                FrameworkElement.ContextMenuProperty,
                new DynamicResourceExtension(new ComponentResourceKey(typeof(PresentationUIStyleResources), "PUIDocumentViewerContextMenu"))));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(UIElement.FocusableProperty, false);
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(Panel.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid4.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid4.AppendChild(columnDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid4.AppendChild(rowDefinition7);
        var rowDefinition8 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition8.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(rowDefinition8);
        var contentControl9 = new FrameworkElementFactory(typeof(ContentControl));
        contentControl9.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(PresentationUIStyleResources), "PUIDocumentViewerToolBarStyleKey"));
        contentControl9.SetValue(Grid.RowProperty, 0);
        Create87(contentControl9);
        grid4.AppendChild(contentControl9);
        Create88(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(DocumentViewer)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1141 of the XAML).</summary>
    /// <param name="contentControl9">The object to add to.</param>
    private static void Create87(FrameworkElementFactory contentControl9)
    {
        contentControl9.SetValue(Grid.ColumnProperty, 0);
        contentControl9.SetValue(UIElement.FocusableProperty, new TemplateBindingExtension(UIElement.FocusableProperty));
        contentControl9.SetValue(Control.TabIndexProperty, 0);
    }

    /// <summary>Adds more to an object of an earlier method (line 1147 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create88(FrameworkElementFactory grid4)
    {
        var scrollViewer10 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer10.SetValue(Grid.RowProperty, 1);
        scrollViewer10.SetValue(Grid.ColumnProperty, 0);
        scrollViewer10.SetValue(ScrollViewer.CanContentScrollProperty, true);
        scrollViewer10.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
        scrollViewer10.SetValue(UIElement.FocusableProperty, new TemplateBindingExtension(UIElement.FocusableProperty));
        scrollViewer10.SetValue(Control.IsTabStopProperty, true);
        scrollViewer10.SetValue(Control.TabIndexProperty, 1);
        grid4.AppendChild(scrollViewer10);
        var dockPanel11 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel11.SetValue(Grid.RowProperty, 1);
        var frameworkElement12 = new FrameworkElementFactory(typeof(FrameworkElement));
        frameworkElement12.SetValue(DockPanel.DockProperty, Dock.Right);
        frameworkElement12.SetResourceReference(FrameworkElement.WidthProperty, SystemParameters.VerticalScrollBarWidthKey);
        dockPanel11.AppendChild(frameworkElement12);
        var rectangle13 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle13.SetValue(UIElement.VisibilityProperty, Visibility.Visible);
        rectangle13.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        rectangle13.SetValue(FrameworkElement.HeightProperty, Double10);
        var gradientStop15 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#66000000"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop15);
        var gradientStop16 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextTransparent), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop16);
        var linearGradientBrush14 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush14.GradientStops.Add(gradientStop15);
        linearGradientBrush14.GradientStops.Add(gradientStop16);
        ThemeBuildSupport.Freeze(linearGradientBrush14);
        rectangle13.SetValue(Shape.FillProperty, linearGradientBrush14);
        dockPanel11.AppendChild(rectangle13);
        grid4.AppendChild(dockPanel11);
        Create89(grid4);
    }

    /// <summary>Adds more to an object of an earlier method (line 1180 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create89(FrameworkElementFactory grid4)
    {
        var contentControl17 = new FrameworkElementFactory(typeof(ContentControl), "PART_FindToolBarHost");
        contentControl17.SetValue(Grid.RowProperty, Int2);
        contentControl17.SetValue(Grid.ColumnProperty, 0);
        contentControl17.SetValue(Control.TabIndexProperty, Int2);
        contentControl17.SetValue(UIElement.FocusableProperty, new TemplateBindingExtension(UIElement.FocusableProperty));
        grid4.AppendChild(contentControl17);
    }

    /// <summary>Creates top level resource 38 of the dictionary (line 1194 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create90()
    {
        var style1 = new Style(typeof(ContentControl));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var rowDefinition4 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition4.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text5));
        grid3.AppendChild(rowDefinition4);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid3.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text5));
        grid3.AppendChild(rowDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text5));
        grid3.AppendChild(columnDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid3.AppendChild(columnDefinition8);
        var columnDefinition9 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition9.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text5));
        grid3.AppendChild(columnDefinition9);
        var border10 = new FrameworkElementFactory(typeof(Border));
        border10.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextWhite));
        border10.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextBlack));
        border10.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border10.SetValue(Grid.RowSpanProperty, Int2);
        border10.SetValue(Grid.ColumnSpanProperty, Int2);
        var contentPresenter11 = new FrameworkElementFactory(typeof(ContentPresenter));
        border10.AppendChild(contentPresenter11);
        grid3.AppendChild(border10);
        Create91(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ContentControl)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1217 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create91(FrameworkElementFactory grid3)
    {
        var rectangle12 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle12.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextBlack));
        rectangle12.SetValue(UIElement.OpacityProperty, Double0_35);
        rectangle12.SetValue(Grid.ColumnProperty, Int2);
        rectangle12.SetValue(Grid.RowProperty, 1);
        grid3.AppendChild(rectangle12);
        var rectangle13 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle13.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextBlack));
        rectangle13.SetValue(UIElement.OpacityProperty, Double0_35);
        rectangle13.SetValue(Grid.ColumnProperty, 1);
        rectangle13.SetValue(Grid.ColumnSpanProperty, Int2);
        rectangle13.SetValue(Grid.RowProperty, Int2);
        grid3.AppendChild(rectangle13);
    }

    /// <summary>Creates top level resource 39 of the dictionary (line 1229 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create92()
    {
        var style1 = new Style();
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1111));
        rectangle4.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle4.SetResourceReference(Shape.StrokeProperty, SystemColors.HighlightTextBrushKey);
        rectangle4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1111));
        rectangle5.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle5.SetResourceReference(Shape.StrokeProperty, SystemColors.WindowTextBrushKey);
        rectangle5.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text22));
        rectangle5.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.AppendChild(rectangle5);
        var controlTemplate2 = new ControlTemplate { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 40 of the dictionary (line 1249 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static BooleanToVisibilityConverter Create93()
    {
        return new();
    }

    /// <summary>Creates top level resource 41 of the dictionary (line 1251 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create94()
    {
        var style1 = new Style(typeof(Button));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), TextBorder);
        rectangle4.SetResourceReference(Shape.FillProperty, SystemColors.ControlBrushKey);
        rectangle4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.AppendChild(rectangle4);
        var polygon5 = new FrameworkElementFactory(typeof(Polygon), TextArrow);
        polygon5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        polygon5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        polygon5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("8,8,3,3"));
        polygon5.SetValue(UIElement.OpacityProperty, Double0_15);
        polygon5.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextBlack));
        polygon5.SetValue(Shape.StretchProperty, Stretch.Uniform);
        polygon5.SetValue(Polygon.PointsProperty, ThemeBuildSupport.PointCollectionOf("0,10 10,10 10,0"));
        grid3.AppendChild(polygon5);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = grid3 };
        var trigger6 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), TextBorder));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger7.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), TextBorder));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger8.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextArrow));
        controlTemplate2.Triggers.Add(trigger8);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 42 of the dictionary (line 1285 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create95()
    {
        var style1 = new Style(typeof(DataGrid));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf("#FF688CAF")));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(DataGrid.RowDetailsVisibilityModeProperty, DataGridRowDetailsVisibilityMode.VisibleWhenSelected));
        style1.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer), "DG_ScrollViewer");
        scrollViewer4.SetValue(UIElement.FocusableProperty, false);
        var grid6 = new FrameworkElementFactory(typeof(Grid));
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid6.AppendChild(rowDefinition7);
        var rowDefinition8 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition8.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid6.AppendChild(rowDefinition8);
        var rowDefinition9 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition9.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid6.AppendChild(rowDefinition9);
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create96(columnDefinition10);
        grid6.AppendChild(columnDefinition10);
        var columnDefinition11 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create97(columnDefinition11);
        grid6.AppendChild(columnDefinition11);
        var columnDefinition12 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create98(columnDefinition12);
        grid6.AppendChild(columnDefinition12);
        Create99(grid6);
        var controlTemplate5 = new ControlTemplate(typeof(ScrollViewer)) { VisualTree = grid6 };
        scrollViewer4.SetValue(Control.TemplateProperty, controlTemplate5);
        Create103(scrollViewer4);
        border3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(DataGrid)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create104(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1320 of the XAML).</summary>
    /// <param name="columnDefinition10">The object to add to.</param>
    private static void Create96(FrameworkElementFactory columnDefinition10)
    {
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 1321 of the XAML).</summary>
    /// <param name="columnDefinition11">The object to add to.</param>
    private static void Create97(FrameworkElementFactory columnDefinition11)
    {
        columnDefinition11.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36));
    }

    /// <summary>Adds more to an object of an earlier method (line 1322 of the XAML).</summary>
    /// <param name="columnDefinition12">The object to add to.</param>
    private static void Create98(FrameworkElementFactory columnDefinition12)
    {
        columnDefinition12.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 1326 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private static void Create99(FrameworkElementFactory grid6)
    {
        var button13 = new FrameworkElementFactory(typeof(Button));
        button13.SetValue(ButtonBase.CommandProperty, DataGrid.SelectAllCommand);
        button13.SetBinding(
            FrameworkElement.WidthProperty,
            new Binding { Path = new(DataGrid.CellsPanelHorizontalOffsetProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGrid) } });
        button13.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(DataGrid), TextDataGridSelectAllButtonStyle));
        button13.SetValue(UIElement.FocusableProperty, false);
        button13.SetBinding(
            UIElement.VisibilityProperty,
            new Binding
            {
                Path = new(DataGrid.HeadersVisibilityProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGrid) },
                ConverterParameter = DataGridHeadersVisibility.All,
                Converter = DataGrid.HeadersVisibilityConverter
            });
        grid6.AppendChild(button13);
        var dataGridColumnHeadersPresenter14 = new FrameworkElementFactory(typeof(DataGridColumnHeadersPresenter), "PART_ColumnHeadersPresenter");
        dataGridColumnHeadersPresenter14.SetValue(Grid.ColumnProperty, 1);
        dataGridColumnHeadersPresenter14.SetBinding(
            UIElement.VisibilityProperty,
            new Binding
            {
                Path = new(DataGrid.HeadersVisibilityProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGrid) },
                ConverterParameter = DataGridHeadersVisibility.Column,
                Converter = DataGrid.HeadersVisibilityConverter
            });
        grid6.AppendChild(dataGridColumnHeadersPresenter14);
        Create100(grid6);
    }

    /// <summary>Adds more to an object of an earlier method (line 1337 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private static void Create100(FrameworkElementFactory grid6)
    {
        var scrollContentPresenter15 = new FrameworkElementFactory(typeof(ScrollContentPresenter), "PART_ScrollContentPresenter");
        scrollContentPresenter15.SetValue(Grid.RowProperty, 1);
        scrollContentPresenter15.SetValue(Grid.ColumnSpanProperty, Int2);
        scrollContentPresenter15.SetValue(ScrollContentPresenter.CanContentScrollProperty, new TemplateBindingExtension(ScrollViewer.CanContentScrollProperty));
        grid6.AppendChild(scrollContentPresenter15);
        var scrollBar16 = new FrameworkElementFactory(typeof(ScrollBar), TextPART_VerticalScrollBar);
        scrollBar16.SetValue(Grid.RowProperty, 1);
        scrollBar16.SetValue(Grid.ColumnProperty, Int2);
        scrollBar16.SetValue(ScrollBar.OrientationProperty, Orientation.Vertical);
        scrollBar16.SetValue(RangeBase.MaximumProperty, new TemplateBindingExtension(ScrollViewer.ScrollableHeightProperty));
        scrollBar16.SetValue(ScrollBar.ViewportSizeProperty, new TemplateBindingExtension(ScrollViewer.ViewportHeightProperty));
        scrollBar16.SetBinding(
            RangeBase.ValueProperty,
            new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.OneWay });
        scrollBar16.SetValue(UIElement.VisibilityProperty, new TemplateBindingExtension(ScrollViewer.ComputedVerticalScrollBarVisibilityProperty));
        grid6.AppendChild(scrollBar16);
        var grid17 = new FrameworkElementFactory(typeof(Grid));
        grid17.SetValue(Grid.RowProperty, Int2);
        grid17.SetValue(Grid.ColumnProperty, 1);
        var columnDefinition18 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition18.SetBinding(
            ColumnDefinition.WidthProperty,
            new Binding
            {
                Path = new(DataGrid.NonFrozenColumnsViewportHorizontalOffsetProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGrid) }
            });
        grid17.AppendChild(columnDefinition18);
        var columnDefinition19 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create101(columnDefinition19);
        grid17.AppendChild(columnDefinition19);
        Create102(grid17);
        grid6.AppendChild(grid17);
    }

    /// <summary>Adds more to an object of an earlier method (line 1349 of the XAML).</summary>
    /// <param name="columnDefinition19">The object to add to.</param>
    private static void Create101(FrameworkElementFactory columnDefinition19)
    {
        columnDefinition19.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36));
    }

    /// <summary>Adds more to an object of an earlier method (line 1351 of the XAML).</summary>
    /// <param name="grid17">The object to add to.</param>
    private static void Create102(FrameworkElementFactory grid17)
    {
        var scrollBar20 = new FrameworkElementFactory(typeof(ScrollBar), "PART_HorizontalScrollBar");
        scrollBar20.SetValue(Grid.ColumnProperty, 1);
        scrollBar20.SetValue(ScrollBar.OrientationProperty, Orientation.Horizontal);
        scrollBar20.SetValue(RangeBase.MaximumProperty, new TemplateBindingExtension(ScrollViewer.ScrollableWidthProperty));
        scrollBar20.SetValue(ScrollBar.ViewportSizeProperty, new TemplateBindingExtension(ScrollViewer.ViewportWidthProperty));
        scrollBar20.SetBinding(
            RangeBase.ValueProperty,
            new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.OneWay });
        scrollBar20.SetValue(UIElement.VisibilityProperty, new TemplateBindingExtension(ScrollViewer.ComputedHorizontalScrollBarVisibilityProperty));
        grid17.AppendChild(scrollBar20);
    }

    /// <summary>Adds more to an object of an earlier method (line 1363 of the XAML).</summary>
    /// <param name="scrollViewer4">The object to add to.</param>
    private static void Create103(FrameworkElementFactory scrollViewer4)
    {
        var itemsPresenter13 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter13.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        scrollViewer4.AppendChild(itemsPresenter13);
    }

    /// <summary>Adds more to an object of an earlier method (line 1370 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create104(Style style1)
    {
        var multiTrigger13 = new MultiTrigger();
        multiTrigger13.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger13.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        multiTrigger13.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        style1.Triggers.Add(multiTrigger13);
    }

    /// <summary>Creates top level resource 43 of the dictionary (line 1380 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create105()
    {
        var style1 = new Style(typeof(DataGridColumnHeadersPresenter));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var dataGridColumnHeader4 = new FrameworkElementFactory(typeof(DataGridColumnHeader), "PART_FillerColumnHeader");
        dataGridColumnHeader4.SetValue(UIElement.IsHitTestVisibleProperty, false);
        grid3.AppendChild(dataGridColumnHeader4);
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter));
        grid3.AppendChild(itemsPresenter5);
        var controlTemplate2 = new ControlTemplate(typeof(DataGridColumnHeadersPresenter)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 44 of the dictionary (line 1394 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create106()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double8));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.SizeWE));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 45 of the dictionary (line 1408 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create107()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double8));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.SizeNS));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 46 of the dictionary (line 1422 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create108()
    {
        var style1 = new Style(typeof(Control));
        style1.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_6));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf("#FF688CAF")));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        var canvas5 = new FrameworkElementFactory(typeof(Canvas), "PART_VisualBrushCanvas");
        canvas5.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(FrameworkElement.MarginProperty));
        grid4.AppendChild(canvas5);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(Control)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 47 of the dictionary (line 1442 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create109()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf("#FF000080")));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate(typeof(Separator)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 48 of the dictionary (line 1457 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create110()
    {
        var style1 = new Style(typeof(DataGridRow));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(Validation.ErrorTemplateProperty, null));
        var textBlock3 = new FrameworkElementFactory(typeof(TextBlock));
        textBlock3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2000));
        textBlock3.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        textBlock3.SetValue(TextBlock.ForegroundProperty, ThemeBuildSupport.BrushOf("Red"));
        textBlock3.SetValue(TextBlock.TextProperty, "!");
        var controlTemplate2 = new ControlTemplate { VisualTree = textBlock3 };
        style1.Setters.Add(new Setter(DataGridRow.ValidationErrorTemplateProperty, controlTemplate2));
        var border5 = new FrameworkElementFactory(typeof(Border), "DGR_Border");
        border5.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border5.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border5.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border5.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var selectiveScrollingGrid6 = new FrameworkElementFactory(typeof(SelectiveScrollingGrid));
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        selectiveScrollingGrid6.AppendChild(columnDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36));
        selectiveScrollingGrid6.AppendChild(columnDefinition8);
        var rowDefinition9 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition9.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text36));
        selectiveScrollingGrid6.AppendChild(rowDefinition9);
        var rowDefinition10 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition10.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        selectiveScrollingGrid6.AppendChild(rowDefinition10);
        Create111(selectiveScrollingGrid6);
        border5.AppendChild(selectiveScrollingGrid6);
        var controlTemplate4 = new ControlTemplate(typeof(DataGridRow)) { VisualTree = border5 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate4));
        Create112(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1487 of the XAML).</summary>
    /// <param name="selectiveScrollingGrid6">The object to add to.</param>
    private static void Create111(FrameworkElementFactory selectiveScrollingGrid6)
    {
        var dataGridCellsPresenter11 = new FrameworkElementFactory(typeof(DataGridCellsPresenter));
        dataGridCellsPresenter11.SetValue(Grid.ColumnProperty, 1);
        dataGridCellsPresenter11.SetValue(ItemsControl.ItemsPanelProperty, new TemplateBindingExtension(DataGridRow.ItemsPanelProperty));
        dataGridCellsPresenter11.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        selectiveScrollingGrid6.AppendChild(dataGridCellsPresenter11);
        var dataGridDetailsPresenter12 = new FrameworkElementFactory(typeof(DataGridDetailsPresenter));
        dataGridDetailsPresenter12.SetBinding(
            SelectiveScrollingGrid.SelectiveScrollingOrientationProperty,
            new Binding
            {
                Path = new(DataGrid.AreRowDetailsFrozenProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGrid) },
                ConverterParameter = SelectiveScrollingOrientation.Vertical,
                Converter = DataGrid.RowDetailsScrollingConverter
            });
        dataGridDetailsPresenter12.SetValue(Grid.ColumnProperty, 1);
        dataGridDetailsPresenter12.SetValue(Grid.RowProperty, 1);
        dataGridDetailsPresenter12.SetValue(UIElement.VisibilityProperty, new TemplateBindingExtension(DataGridRow.DetailsVisibilityProperty));
        selectiveScrollingGrid6.AppendChild(dataGridDetailsPresenter12);
        var dataGridRowHeader13 = new FrameworkElementFactory(typeof(DataGridRowHeader));
        dataGridRowHeader13.SetValue(SelectiveScrollingGrid.SelectiveScrollingOrientationProperty, SelectiveScrollingOrientation.Vertical);
        dataGridRowHeader13.SetValue(Grid.RowSpanProperty, Int2);
        dataGridRowHeader13.SetBinding(
            UIElement.VisibilityProperty,
            new Binding
            {
                Path = new(DataGrid.HeadersVisibilityProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGrid) },
                ConverterParameter = DataGridHeadersVisibility.Row,
                Converter = DataGrid.HeadersVisibilityConverter
            });
        selectiveScrollingGrid6.AppendChild(dataGridRowHeader13);
    }

    /// <summary>Adds more to an object of an earlier method (line 1503 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create112(Style style1)
    {
        var trigger11 = new Trigger { Property = DataGridRow.IsNewItemProperty, Value = true };
        trigger11.Setters.Add(
            new Setter(
                FrameworkElement.MarginProperty,
                new Binding { Path = new(DataGrid.NewItemMarginProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGrid) } }));
        style1.Triggers.Add(trigger11);
    }

    /// <summary>Creates top level resource 49 of the dictionary (line 1509 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create113()
    {
        var style1 = new Style(typeof(DataGridCellsPresenter));
        var itemsPresenter3 = new FrameworkElementFactory(typeof(ItemsPresenter));
        var controlTemplate2 = new ControlTemplate(typeof(DataGridCellsPresenter)) { VisualTree = itemsPresenter3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 50 of the dictionary (line 1519 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create114()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextFF000000) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 51 of the dictionary (line 1522 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Thickness Create115()
    {
        return ThemeBuildSupport.ThicknessOf("1.5");
    }

    /// <summary>Creates top level resource 53 of the dictionary (line 1583 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create118()
    {
        var style1 = new Style(typeof(ComboBox));
        var contentPresenter3 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1111));
        contentPresenter3.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemProperty));
        contentPresenter3.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemTemplateProperty));
        contentPresenter3.SetValue(ContentPresenter.ContentTemplateSelectorProperty, new TemplateBindingExtension(ItemsControl.ItemTemplateSelectorProperty));
        contentPresenter3.SetValue(ContentPresenter.ContentStringFormatProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemStringFormatProperty));
        contentPresenter3.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter3.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter3.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter3.SetValue(UIElement.IsHitTestVisibleProperty, false);
        var controlTemplate2 = new ControlTemplate(typeof(ComboBox)) { VisualTree = contentPresenter3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1656 of the XAML).</summary>
    /// <param name="control7">The object to add to.</param>
    private static void Create121(FrameworkElementFactory control7)
    {
        control7.SetBinding(
            Control.TemplateProperty,
            new Binding { Path = new(DataGridRow.ValidationErrorTemplateProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGridRow) } });
    }
}
