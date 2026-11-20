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
using System.Windows.Shapes;

namespace Microsoft.Windows.Themes;

/// <summary>Part 6 of the theme dictionary themes/royale.normalcolor: static methods that create its resources.</summary>
internal sealed partial class RoyaleNormalColorDictionary
{
    /// <summary>Creates top level resource 13 of the dictionary (line 696 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create54()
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

    /// <summary>Creates top level resource 14 of the dictionary (line 710 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create55()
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

    /// <summary>Creates top level resource 16 of the dictionary (line 744 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create57()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFD2D4D2"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFFFF), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush();
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 17 of the dictionary (line 752 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create58()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FF004C94"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FF003C74"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush();
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 19 of the dictionary (line 814 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create61()
    {
        var contentPresenter2 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter2.SetBinding(ContentPresenter.ContentProperty, new Binding { Path = new("Name") });
        contentPresenter2.SetValue(ContentPresenter.ContentStringFormatProperty, new TemplateBindingExtension(ContentPresenter.ContentStringFormatProperty));
        return new() { DataType = typeof(CollectionViewGroup), VisualTree = contentPresenter2 };
    }

    /// <summary>Creates top level resource 20 of the dictionary (line 819 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create62()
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

    /// <summary>Adds more to an object of an earlier method (line 855 of the XAML).</summary>
    /// <param name="contentPresenter4">The object to add to.</param>
    private static void Create64(FrameworkElementFactory contentPresenter4)
    {
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Creates top level resource 22 of the dictionary (line 890 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create66()
    {
        var style1 = new Style(typeof(ContentControl));
        var contentPresenter3 = new FrameworkElementFactory(typeof(ContentPresenter));
        var controlTemplate2 = new ControlTemplate(typeof(ContentControl)) { VisualTree = contentPresenter3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 23 of the dictionary (line 908 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create67()
    {
        var style1 = new Style(typeof(ContextMenu));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey)));
        style1.Setters.Add(new Setter(Control.FontFamilyProperty, new DynamicResourceExtension(SystemFonts.MenuFontFamilyKey)));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, new DynamicResourceExtension(SystemFonts.MenuFontSizeKey)));
        style1.Setters.Add(new Setter(Control.FontStyleProperty, new DynamicResourceExtension(SystemFonts.MenuFontStyleKey)));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, new DynamicResourceExtension(SystemFonts.MenuFontWeightKey)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey)));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey)));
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
        scrollViewer5.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer));
        var grid6 = new FrameworkElementFactory(typeof(Grid));
        grid6.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas7 = new FrameworkElementFactory(typeof(Canvas));
        canvas7.SetValue(FrameworkElement.HeightProperty, 0.0);
        Create68(canvas7);
        grid6.AppendChild(canvas7);
        Create69(grid6);
        scrollViewer5.AppendChild(grid6);
        border4.AppendChild(scrollViewer5);
        systemDropShadowChrome3.AppendChild(border4);
        var controlTemplate2 = new ControlTemplate(typeof(ContextMenu)) { VisualTree = systemDropShadowChrome3 };
        Create70(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 950 of the XAML).</summary>
    /// <param name="canvas7">The object to add to.</param>
    private static void Create68(FrameworkElementFactory canvas7)
    {
        canvas7.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas7.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var rectangle8 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle8.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextContextMenuBorder });
        rectangle8.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextContextMenuBorder });
        rectangle8.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextContextMenuBorder });
        canvas7.AppendChild(rectangle8);
    }

    /// <summary>Adds more to an object of an earlier method (line 957 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private static void Create69(FrameworkElementFactory grid6)
    {
        var itemsPresenter8 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter8.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        itemsPresenter8.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter8.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid6.AppendChild(itemsPresenter8);
    }

    /// <summary>Adds more to an object of an earlier method (line 965 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create70(ControlTemplate controlTemplate2)
    {
        var trigger8 = new Trigger { Property = ContextMenu.HasDropShadowProperty, Value = true };
        trigger8.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger8.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextContextMenuScrollViewer };
        trigger9.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextContextMenuScrollViewer }, TextOpaqueRect));
        trigger9.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextContextMenuScrollViewer }, TextOpaqueRect));
        controlTemplate2.Triggers.Add(trigger9);
    }

    /// <summary>Creates top level resource 24 of the dictionary (line 997 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create71()
    {
        var style1 = new Style(typeof(FlowDocument));
        style1.Setters.Add(new Setter(FlowDocument.TextAlignmentProperty, TextAlignment.Justify));
        style1.Setters.Add(new Setter(FlowDocument.FontFamilyProperty, ThemeBuildSupport.FontFamilyOf("Georgia")));
        style1.Setters.Add(new Setter(FlowDocument.FontSizeProperty, Double16));
        return style1;
    }

    /// <summary>Creates top level resource 25 of the dictionary (line 1009 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create72()
    {
        var style1 = new Style(typeof(TextBlock));
        style1.Setters.Add(new Setter(TextBlock.TextWrappingProperty, TextWrapping.NoWrap));
        style1.Setters.Add(new Setter(TextBlock.TextTrimmingProperty, TextTrimming.None));
        return style1;
    }

    /// <summary>Creates top level resource 26 of the dictionary (line 1019 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create73()
    {
        var style1 = new Style(typeof(Bold));
        style1.Setters.Add(new Setter(TextElement.FontWeightProperty, FontWeights.Bold));
        return style1;
    }

    /// <summary>Creates top level resource 27 of the dictionary (line 1027 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create74()
    {
        var style1 = new Style(typeof(Italic));
        style1.Setters.Add(new Setter(TextElement.FontStyleProperty, FontStyles.Italic));
        return style1;
    }

    /// <summary>Creates top level resource 28 of the dictionary (line 1035 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create75()
    {
        var style1 = new Style(typeof(Underline));
        style1.Setters.Add(new Setter(Inline.TextDecorationsProperty, TextDecorations.Underline));
        return style1;
    }

    /// <summary>Creates top level resource 29 of the dictionary (line 1043 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create76()
    {
        var style1 = new Style(typeof(Paragraph));
        style1.Setters.Add(new Setter(Block.MarginProperty, ThemeBuildSupport.ThicknessOf(TextAuto)));
        return style1;
    }

    /// <summary>Creates top level resource 30 of the dictionary (line 1051 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create77()
    {
        var style1 = new Style(typeof(List));
        style1.Setters.Add(new Setter(Block.MarginProperty, ThemeBuildSupport.ThicknessOf(TextAuto)));
        style1.Setters.Add(new Setter(Block.PaddingProperty, ThemeBuildSupport.ThicknessOf(TextAuto)));
        return style1;
    }

    /// <summary>Creates top level resource 31 of the dictionary (line 1061 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create78()
    {
        var style1 = new Style(typeof(Floater));
        style1.Setters.Add(new Setter(Floater.HorizontalAlignmentProperty, HorizontalAlignment.Right));
        return style1;
    }

    /// <summary>Creates top level resource 32 of the dictionary (line 1071 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create79()
    {
        var flowDocumentReader2 = new FrameworkElementFactory(typeof(FlowDocumentReader));
        flowDocumentReader2.SetBinding(FlowDocumentReader.DocumentProperty, new Binding());
        return new() { DataType = typeof(FlowDocument), VisualTree = flowDocumentReader2 };
    }

    /// <summary>Creates top level resource 33 of the dictionary (line 1077 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create80()
    {
        var documentViewer2 = new FrameworkElementFactory(typeof(DocumentViewer));
        documentViewer2.SetBinding(DocumentViewerBase.DocumentProperty, new Binding());
        return new() { DataType = typeof(FixedDocument), VisualTree = documentViewer2 };
    }

    /// <summary>Creates top level resource 34 of the dictionary (line 1083 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create81()
    {
        var documentViewer2 = new FrameworkElementFactory(typeof(DocumentViewer));
        documentViewer2.SetBinding(DocumentViewerBase.DocumentProperty, new Binding());
        return new() { DataType = typeof(FixedDocumentSequence), VisualTree = documentViewer2 };
    }

    /// <summary>Creates top level resource 35 of the dictionary (line 1089 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create82()
    {
        var gradientStop2 = new GradientStop { Color = SystemColors.InactiveCaptionTextColor, Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = SystemColors.InactiveCaptionColor, Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 36 of the dictionary (line 1099 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create83()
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

    /// <summary>Creates top level resource 37 of the dictionary (line 1110 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create84()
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
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text33));
        grid4.AppendChild(columnDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text33));
        grid4.AppendChild(rowDefinition7);
        var rowDefinition8 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition8.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(rowDefinition8);
        var contentControl9 = new FrameworkElementFactory(typeof(ContentControl));
        contentControl9.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(PresentationUIStyleResources), "PUIDocumentViewerToolBarStyleKey"));
        contentControl9.SetValue(Grid.RowProperty, 0);
        Create85(contentControl9);
        grid4.AppendChild(contentControl9);
        Create86(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(DocumentViewer)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1140 of the XAML).</summary>
    /// <param name="contentControl9">The object to add to.</param>
    private static void Create85(FrameworkElementFactory contentControl9)
    {
        contentControl9.SetValue(Grid.ColumnProperty, 0);
        contentControl9.SetValue(UIElement.FocusableProperty, new TemplateBindingExtension(UIElement.FocusableProperty));
        contentControl9.SetValue(Control.TabIndexProperty, 0);
    }

    /// <summary>Adds more to an object of an earlier method (line 1146 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create86(FrameworkElementFactory grid4)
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
        var rectangle13 = new FrameworkElementFactory(typeof(Rectangle), "ToolbarShadow");
        rectangle13.SetValue(UIElement.VisibilityProperty, Visibility.Visible);
        rectangle13.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        rectangle13.SetValue(FrameworkElement.HeightProperty, Double10);
        var gradientStop15 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#66000000"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop15);
        var gradientStop16 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextTransparent), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop16);
        var linearGradientBrush14 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush14.GradientStops.Add(gradientStop15);
        linearGradientBrush14.GradientStops.Add(gradientStop16);
        ThemeBuildSupport.Freeze(linearGradientBrush14);
        rectangle13.SetValue(Shape.FillProperty, linearGradientBrush14);
        dockPanel11.AppendChild(rectangle13);
        grid4.AppendChild(dockPanel11);
        Create87(grid4);
    }

    /// <summary>Adds more to an object of an earlier method (line 1179 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create87(FrameworkElementFactory grid4)
    {
        var contentControl17 = new FrameworkElementFactory(typeof(ContentControl), "PART_FindToolBarHost");
        contentControl17.SetValue(Grid.RowProperty, Int2);
        contentControl17.SetValue(Grid.ColumnProperty, 0);
        contentControl17.SetValue(Control.TabIndexProperty, Int2);
        contentControl17.SetValue(UIElement.FocusableProperty, new TemplateBindingExtension(UIElement.FocusableProperty));
        grid4.AppendChild(contentControl17);
    }

    /// <summary>Creates top level resource 38 of the dictionary (line 1192 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create88()
    {
        var style1 = new Style(typeof(ContentControl));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var rowDefinition4 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition4.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text5));
        grid3.AppendChild(rowDefinition4);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text33));
        grid3.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text5));
        grid3.AppendChild(rowDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text5));
        grid3.AppendChild(columnDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text33));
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
        Create89(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ContentControl)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1215 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create89(FrameworkElementFactory grid3)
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

    /// <summary>Creates top level resource 39 of the dictionary (line 1227 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create90()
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

    /// <summary>Creates top level resource 40 of the dictionary (line 1247 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static BooleanToVisibilityConverter Create91()
    {
        return new();
    }

    /// <summary>Creates top level resource 41 of the dictionary (line 1249 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create92()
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

    /// <summary>Creates top level resource 42 of the dictionary (line 1283 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create93()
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
        rowDefinition8.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text33));
        grid6.AppendChild(rowDefinition8);
        var rowDefinition9 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition9.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid6.AppendChild(rowDefinition9);
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create94(columnDefinition10);
        grid6.AppendChild(columnDefinition10);
        var columnDefinition11 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create95(columnDefinition11);
        grid6.AppendChild(columnDefinition11);
        var columnDefinition12 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create96(columnDefinition12);
        grid6.AppendChild(columnDefinition12);
        Create97(grid6);
        var controlTemplate5 = new ControlTemplate(typeof(ScrollViewer)) { VisualTree = grid6 };
        scrollViewer4.SetValue(Control.TemplateProperty, controlTemplate5);
        Create101(scrollViewer4);
        border3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(DataGrid)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create102(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1318 of the XAML).</summary>
    /// <param name="columnDefinition10">The object to add to.</param>
    private static void Create94(FrameworkElementFactory columnDefinition10)
    {
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 1319 of the XAML).</summary>
    /// <param name="columnDefinition11">The object to add to.</param>
    private static void Create95(FrameworkElementFactory columnDefinition11)
    {
        columnDefinition11.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text33));
    }

    /// <summary>Adds more to an object of an earlier method (line 1320 of the XAML).</summary>
    /// <param name="columnDefinition12">The object to add to.</param>
    private static void Create96(FrameworkElementFactory columnDefinition12)
    {
        columnDefinition12.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 1324 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private static void Create97(FrameworkElementFactory grid6)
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
        Create98(grid6);
    }

    /// <summary>Adds more to an object of an earlier method (line 1335 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private static void Create98(FrameworkElementFactory grid6)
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
        Create99(columnDefinition19);
        grid17.AppendChild(columnDefinition19);
        Create100(grid17);
        grid6.AppendChild(grid17);
    }

    /// <summary>Adds more to an object of an earlier method (line 1347 of the XAML).</summary>
    /// <param name="columnDefinition19">The object to add to.</param>
    private static void Create99(FrameworkElementFactory columnDefinition19)
    {
        columnDefinition19.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text33));
    }

    /// <summary>Adds more to an object of an earlier method (line 1349 of the XAML).</summary>
    /// <param name="grid17">The object to add to.</param>
    private static void Create100(FrameworkElementFactory grid17)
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

    /// <summary>Adds more to an object of an earlier method (line 1361 of the XAML).</summary>
    /// <param name="scrollViewer4">The object to add to.</param>
    private static void Create101(FrameworkElementFactory scrollViewer4)
    {
        var itemsPresenter13 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter13.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        scrollViewer4.AppendChild(itemsPresenter13);
    }

    /// <summary>Adds more to an object of an earlier method (line 1368 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create102(Style style1)
    {
        var multiTrigger13 = new MultiTrigger();
        multiTrigger13.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger13.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        multiTrigger13.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        style1.Triggers.Add(multiTrigger13);
    }

    /// <summary>Creates top level resource 43 of the dictionary (line 1378 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create103()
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

    /// <summary>Creates top level resource 44 of the dictionary (line 1392 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create104()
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

    /// <summary>Creates top level resource 45 of the dictionary (line 1406 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create105()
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

    /// <summary>Creates top level resource 46 of the dictionary (line 1420 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create106()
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

    /// <summary>Creates top level resource 47 of the dictionary (line 1440 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create107()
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

    /// <summary>Creates top level resource 48 of the dictionary (line 1455 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create108()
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
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text33));
        selectiveScrollingGrid6.AppendChild(columnDefinition8);
        var rowDefinition9 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition9.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text33));
        selectiveScrollingGrid6.AppendChild(rowDefinition9);
        var rowDefinition10 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition10.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        selectiveScrollingGrid6.AppendChild(rowDefinition10);
        Create109(selectiveScrollingGrid6);
        border5.AppendChild(selectiveScrollingGrid6);
        var controlTemplate4 = new ControlTemplate(typeof(DataGridRow)) { VisualTree = border5 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate4));
        Create110(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1485 of the XAML).</summary>
    /// <param name="selectiveScrollingGrid6">The object to add to.</param>
    private static void Create109(FrameworkElementFactory selectiveScrollingGrid6)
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

    /// <summary>Adds more to an object of an earlier method (line 1501 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create110(Style style1)
    {
        var trigger11 = new Trigger { Property = DataGridRow.IsNewItemProperty, Value = true };
        trigger11.Setters.Add(
            new Setter(
                FrameworkElement.MarginProperty,
                new Binding { Path = new(DataGrid.NewItemMarginProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGrid) } }));
        style1.Triggers.Add(trigger11);
    }

    /// <summary>Creates top level resource 49 of the dictionary (line 1507 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create111()
    {
        var style1 = new Style(typeof(DataGridCellsPresenter));
        var itemsPresenter3 = new FrameworkElementFactory(typeof(ItemsPresenter));
        var controlTemplate2 = new ControlTemplate(typeof(DataGridCellsPresenter)) { VisualTree = itemsPresenter3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 50 of the dictionary (line 1517 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create112()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF000000") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 51 of the dictionary (line 1520 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Thickness Create113()
    {
        return ThemeBuildSupport.ThicknessOf("1.5");
    }

    /// <summary>Creates top level resource 53 of the dictionary (line 1581 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create116()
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

    /// <summary>Adds more to an object of an earlier method (line 1654 of the XAML).</summary>
    /// <param name="control7">The object to add to.</param>
    private static void Create119(FrameworkElementFactory control7)
    {
        control7.SetBinding(
            Control.TemplateProperty,
            new Binding { Path = new(DataGridRow.ValidationErrorTemplateProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGridRow) } });
    }

    /// <summary>Creates top level resource 56 of the dictionary (line 1678 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create121()
    {
        var style1 = new Style(typeof(DatePicker));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextFF333333)));
        style1.Setters.Add(new Setter(DatePicker.IsTodayHighlightedProperty, true));
        style1.Setters.Add(new Setter(DatePicker.SelectedDateFormatProperty, DatePickerFormat.Short));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFA3AEB9"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FF8399A9"), Offset = Double0_375 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FF718597"), Offset = Double0_375 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var gradientStop6 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FF617584"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop6);
        var linearGradientBrush2 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(".5,0"), StartPoint = ThemeBuildSupport.PointOf(".5,1") };
        linearGradientBrush2.GradientStops.Add(gradientStop3);
        linearGradientBrush2.GradientStops.Add(gradientStop4);
        linearGradientBrush2.GradientStops.Add(gradientStop5);
        linearGradientBrush2.GradientStops.Add(gradientStop6);
        ThemeBuildSupport.Freeze(linearGradientBrush2);
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, linearGradientBrush2));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        var border8 = new FrameworkElementFactory(typeof(Border));
        border8.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border8.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border8.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border8.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        Create122(border8);
        var controlTemplate7 = new ControlTemplate(typeof(DatePicker)) { VisualTree = border8 };
        Create142(controlTemplate7);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate7));
        return style1;
    }
}
