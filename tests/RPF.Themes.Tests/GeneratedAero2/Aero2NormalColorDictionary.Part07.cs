// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
extern alias aero2;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Shapes;
using Microsoft.Windows.Themes;
using SystemDropShadowChrome = aero2::Microsoft.Windows.Themes.SystemDropShadowChrome;

namespace RPF.Themes.Tests.GeneratedAero2;

/// <summary>Part 7 of the theme dictionary themes/aero2.normalcolor: static methods that create its resources.</summary>
internal sealed partial class Aero2NormalColorDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 627 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private static void Create48(FrameworkElementFactory grid6)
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
        rectangle9.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#F1F1F1"));
        rectangle9.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle9.SetValue(FrameworkElement.WidthProperty, Double28);
        rectangle9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("1,2"));
        rectangle9.SetValue(Rectangle.RadiusXProperty, Double2);
        rectangle9.SetValue(Rectangle.RadiusYProperty, Double2);
        grid6.AppendChild(rectangle9);
        var rectangle10 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle10.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text29202));
        rectangle10.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#E2E3E3"));
        grid6.AppendChild(rectangle10);
        var rectangle11 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle11.SetValue(FrameworkElement.WidthProperty, 1.0);
        Create49(rectangle11);
        grid6.AppendChild(rectangle11);
        Create50(grid6);
    }

    /// <summary>Adds more to an object of an earlier method (line 644 of the XAML).</summary>
    /// <param name="rectangle11">The object to add to.</param>
    private static void Create49(FrameworkElementFactory rectangle11)
    {
        rectangle11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("30,2,0,2"));
        rectangle11.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite));
    }

    /// <summary>Adds more to an object of an earlier method (line 648 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private static void Create50(FrameworkElementFactory grid6)
    {
        var itemsPresenter12 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter12.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        itemsPresenter12.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter12.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid6.AppendChild(itemsPresenter12);
    }

    /// <summary>Adds more to an object of an earlier method (line 656 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create51(ControlTemplate controlTemplate2)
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

    /// <summary>Creates top level resource 8 of the dictionary (line 687 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create52()
    {
        var style1 = new Style(typeof(FlowDocument));
        style1.Setters.Add(new Setter(FlowDocument.TextAlignmentProperty, TextAlignment.Justify));
        style1.Setters.Add(new Setter(FlowDocument.FontFamilyProperty, ThemeBuildSupport.FontFamilyOf("Georgia")));
        style1.Setters.Add(new Setter(FlowDocument.FontSizeProperty, Double16));
        return style1;
    }

    /// <summary>Creates top level resource 9 of the dictionary (line 699 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create53()
    {
        var style1 = new Style(typeof(TextBlock));
        style1.Setters.Add(new Setter(TextBlock.TextWrappingProperty, TextWrapping.NoWrap));
        style1.Setters.Add(new Setter(TextBlock.TextTrimmingProperty, TextTrimming.None));
        return style1;
    }

    /// <summary>Creates top level resource 10 of the dictionary (line 709 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create54()
    {
        var style1 = new Style(typeof(Bold));
        style1.Setters.Add(new Setter(TextElement.FontWeightProperty, FontWeights.Bold));
        return style1;
    }

    /// <summary>Creates top level resource 11 of the dictionary (line 717 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create55()
    {
        var style1 = new Style(typeof(Italic));
        style1.Setters.Add(new Setter(TextElement.FontStyleProperty, FontStyles.Italic));
        return style1;
    }

    /// <summary>Creates top level resource 12 of the dictionary (line 725 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create56()
    {
        var style1 = new Style(typeof(Underline));
        style1.Setters.Add(new Setter(Inline.TextDecorationsProperty, TextDecorations.Underline));
        return style1;
    }

    /// <summary>Creates top level resource 13 of the dictionary (line 733 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create57()
    {
        var style1 = new Style(typeof(Paragraph));
        style1.Setters.Add(new Setter(Block.MarginProperty, ThemeBuildSupport.ThicknessOf(TextAuto)));
        return style1;
    }

    /// <summary>Creates top level resource 14 of the dictionary (line 741 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create58()
    {
        var style1 = new Style(typeof(List));
        style1.Setters.Add(new Setter(Block.MarginProperty, ThemeBuildSupport.ThicknessOf(TextAuto)));
        style1.Setters.Add(new Setter(Block.PaddingProperty, ThemeBuildSupport.ThicknessOf(TextAuto)));
        return style1;
    }

    /// <summary>Creates top level resource 15 of the dictionary (line 751 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create59()
    {
        var style1 = new Style(typeof(Floater));
        style1.Setters.Add(new Setter(Floater.HorizontalAlignmentProperty, HorizontalAlignment.Right));
        return style1;
    }

    /// <summary>Creates top level resource 16 of the dictionary (line 760 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create60()
    {
        var flowDocumentReader2 = new FrameworkElementFactory(typeof(FlowDocumentReader));
        flowDocumentReader2.SetBinding(FlowDocumentReader.DocumentProperty, new Binding());
        return new() { DataType = typeof(FlowDocument), VisualTree = flowDocumentReader2 };
    }

    /// <summary>Creates top level resource 17 of the dictionary (line 766 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create61()
    {
        var documentViewer2 = new FrameworkElementFactory(typeof(DocumentViewer));
        documentViewer2.SetBinding(DocumentViewerBase.DocumentProperty, new Binding());
        return new() { DataType = typeof(FixedDocument), VisualTree = documentViewer2 };
    }

    /// <summary>Creates top level resource 18 of the dictionary (line 772 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create62()
    {
        var documentViewer2 = new FrameworkElementFactory(typeof(DocumentViewer));
        documentViewer2.SetBinding(DocumentViewerBase.DocumentProperty, new Binding());
        return new() { DataType = typeof(FixedDocumentSequence), VisualTree = documentViewer2 };
    }

    /// <summary>Creates top level resource 19 of the dictionary (line 778 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create63()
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

    /// <summary>Creates top level resource 20 of the dictionary (line 788 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create64()
    {
        var gradientStop2 = new GradientStop { Color = SystemColors.InactiveCaptionTextColor, Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = SystemColors.InactiveCaptionColor, Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text10) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 21 of the dictionary (line 799 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create65()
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
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid4.AppendChild(columnDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid4.AppendChild(rowDefinition7);
        var rowDefinition8 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition8.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(rowDefinition8);
        var contentControl9 = new FrameworkElementFactory(typeof(ContentControl));
        contentControl9.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(PresentationUIStyleResources), "PUIDocumentViewerToolBarStyleKey"));
        contentControl9.SetValue(Grid.RowProperty, 0);
        Create66(contentControl9);
        grid4.AppendChild(contentControl9);
        Create67(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(DocumentViewer)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 829 of the XAML).</summary>
    /// <param name="contentControl9">The object to add to.</param>
    private static void Create66(FrameworkElementFactory contentControl9)
    {
        contentControl9.SetValue(Grid.ColumnProperty, 0);
        contentControl9.SetValue(UIElement.FocusableProperty, new TemplateBindingExtension(UIElement.FocusableProperty));
        contentControl9.SetValue(Control.TabIndexProperty, 0);
    }

    /// <summary>Adds more to an object of an earlier method (line 835 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create67(FrameworkElementFactory grid4)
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
        var linearGradientBrush14 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush14.GradientStops.Add(gradientStop15);
        linearGradientBrush14.GradientStops.Add(gradientStop16);
        ThemeBuildSupport.Freeze(linearGradientBrush14);
        rectangle13.SetValue(Shape.FillProperty, linearGradientBrush14);
        dockPanel11.AppendChild(rectangle13);
        grid4.AppendChild(dockPanel11);
        Create68(grid4);
    }

    /// <summary>Adds more to an object of an earlier method (line 868 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create68(FrameworkElementFactory grid4)
    {
        var contentControl17 = new FrameworkElementFactory(typeof(ContentControl), "PART_FindToolBarHost");
        contentControl17.SetValue(Grid.RowProperty, Int2);
        contentControl17.SetValue(Grid.ColumnProperty, 0);
        contentControl17.SetValue(Control.TabIndexProperty, Int2);
        contentControl17.SetValue(UIElement.FocusableProperty, new TemplateBindingExtension(UIElement.FocusableProperty));
        grid4.AppendChild(contentControl17);
    }

    /// <summary>Creates top level resource 22 of the dictionary (line 882 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create69()
    {
        var style1 = new Style(typeof(ContentControl));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var rowDefinition4 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition4.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text5));
        grid3.AppendChild(rowDefinition4);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid3.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text5));
        grid3.AppendChild(rowDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text5));
        grid3.AppendChild(columnDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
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
        Create70(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ContentControl)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 905 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create70(FrameworkElementFactory grid3)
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

    /// <summary>Creates top level resource 23 of the dictionary (line 917 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create71()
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
        rectangle5.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text222));
        rectangle5.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.AppendChild(rectangle5);
        var controlTemplate2 = new ControlTemplate { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 24 of the dictionary (line 937 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static BooleanToVisibilityConverter Create72()
    {
        return new();
    }

    /// <summary>Creates top level resource 25 of the dictionary (line 939 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create73()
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

    /// <summary>Creates top level resource 26 of the dictionary (line 973 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create74()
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
        rowDefinition8.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid6.AppendChild(rowDefinition8);
        var rowDefinition9 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition9.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid6.AppendChild(rowDefinition9);
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create75(columnDefinition10);
        grid6.AppendChild(columnDefinition10);
        var columnDefinition11 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create76(columnDefinition11);
        grid6.AppendChild(columnDefinition11);
        var columnDefinition12 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create77(columnDefinition12);
        grid6.AppendChild(columnDefinition12);
        Create78(grid6);
        var controlTemplate5 = new ControlTemplate(typeof(ScrollViewer)) { VisualTree = grid6 };
        scrollViewer4.SetValue(Control.TemplateProperty, controlTemplate5);
        Create82(scrollViewer4);
        border3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(DataGrid)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create83(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1008 of the XAML).</summary>
    /// <param name="columnDefinition10">The object to add to.</param>
    private static void Create75(FrameworkElementFactory columnDefinition10)
    {
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 1009 of the XAML).</summary>
    /// <param name="columnDefinition11">The object to add to.</param>
    private static void Create76(FrameworkElementFactory columnDefinition11)
    {
        columnDefinition11.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
    }

    /// <summary>Adds more to an object of an earlier method (line 1010 of the XAML).</summary>
    /// <param name="columnDefinition12">The object to add to.</param>
    private static void Create77(FrameworkElementFactory columnDefinition12)
    {
        columnDefinition12.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 1014 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private static void Create78(FrameworkElementFactory grid6)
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
        Create79(grid6);
    }

    /// <summary>Adds more to an object of an earlier method (line 1025 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private static void Create79(FrameworkElementFactory grid6)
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
        Create80(columnDefinition19);
        grid17.AppendChild(columnDefinition19);
        Create81(grid17);
        grid6.AppendChild(grid17);
    }

    /// <summary>Adds more to an object of an earlier method (line 1037 of the XAML).</summary>
    /// <param name="columnDefinition19">The object to add to.</param>
    private static void Create80(FrameworkElementFactory columnDefinition19)
    {
        columnDefinition19.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
    }

    /// <summary>Adds more to an object of an earlier method (line 1039 of the XAML).</summary>
    /// <param name="grid17">The object to add to.</param>
    private static void Create81(FrameworkElementFactory grid17)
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

    /// <summary>Adds more to an object of an earlier method (line 1051 of the XAML).</summary>
    /// <param name="scrollViewer4">The object to add to.</param>
    private static void Create82(FrameworkElementFactory scrollViewer4)
    {
        var itemsPresenter13 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter13.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        scrollViewer4.AppendChild(itemsPresenter13);
    }

    /// <summary>Adds more to an object of an earlier method (line 1058 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create83(Style style1)
    {
        var multiTrigger13 = new MultiTrigger();
        multiTrigger13.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger13.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        multiTrigger13.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        style1.Triggers.Add(multiTrigger13);
    }

    /// <summary>Creates top level resource 27 of the dictionary (line 1068 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create84()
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

    /// <summary>Creates top level resource 28 of the dictionary (line 1082 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create85()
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

    /// <summary>Creates top level resource 29 of the dictionary (line 1096 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create86()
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

    /// <summary>Creates top level resource 30 of the dictionary (line 1110 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create87()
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

    /// <summary>Creates top level resource 31 of the dictionary (line 1130 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create88()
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

    /// <summary>Creates top level resource 32 of the dictionary (line 1145 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create89()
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
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
        selectiveScrollingGrid6.AppendChild(columnDefinition8);
        var rowDefinition9 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition9.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text22));
        selectiveScrollingGrid6.AppendChild(rowDefinition9);
        var rowDefinition10 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition10.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        selectiveScrollingGrid6.AppendChild(rowDefinition10);
        Create90(selectiveScrollingGrid6);
        border5.AppendChild(selectiveScrollingGrid6);
        var controlTemplate4 = new ControlTemplate(typeof(DataGridRow)) { VisualTree = border5 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate4));
        Create91(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1175 of the XAML).</summary>
    /// <param name="selectiveScrollingGrid6">The object to add to.</param>
    private static void Create90(FrameworkElementFactory selectiveScrollingGrid6)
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

    /// <summary>Adds more to an object of an earlier method (line 1191 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create91(Style style1)
    {
        var trigger11 = new Trigger { Property = DataGridRow.IsNewItemProperty, Value = true };
        trigger11.Setters.Add(
            new Setter(
                FrameworkElement.MarginProperty,
                new Binding { Path = new(DataGrid.NewItemMarginProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGrid) } }));
        style1.Triggers.Add(trigger11);
    }

    /// <summary>Creates top level resource 33 of the dictionary (line 1197 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create92()
    {
        var style1 = new Style(typeof(DataGridCellsPresenter));
        var itemsPresenter3 = new FrameworkElementFactory(typeof(ItemsPresenter));
        var controlTemplate2 = new ControlTemplate(typeof(DataGridCellsPresenter)) { VisualTree = itemsPresenter3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 34 of the dictionary (line 1207 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create93()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextFF000000) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 35 of the dictionary (line 1210 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Thickness Create94()
    {
        return ThemeBuildSupport.ThicknessOf("1.5");
    }

    /// <summary>Creates top level resource 37 of the dictionary (line 1271 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create97()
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

    /// <summary>Adds more to an object of an earlier method (line 1344 of the XAML).</summary>
    /// <param name="control7">The object to add to.</param>
    private static void Create100(FrameworkElementFactory control7)
    {
        control7.SetBinding(
            Control.TemplateProperty,
            new Binding { Path = new(DataGridRow.ValidationErrorTemplateProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGridRow) } });
    }

    /// <summary>Creates top level resource 40 of the dictionary (line 1368 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create102()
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
        Create103(border8);
        var controlTemplate7 = new ControlTemplate(typeof(DatePicker)) { VisualTree = border8 };
        Create123(controlTemplate7);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate7));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1393 of the XAML).</summary>
    /// <param name="border8">The object to add to.</param>
    private static void Create103(FrameworkElementFactory border8)
    {
        border8.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create4));
        var grid9 = new FrameworkElementFactory(typeof(Grid), TextPART_Root);
        grid9.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        grid9.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid9.AppendChild(columnDefinition10);
        var columnDefinition11 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition11.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid9.AppendChild(columnDefinition11);
        var button12 = new FrameworkElementFactory(typeof(Button), "PART_Button");
        button12.SetValue(Grid.RowProperty, 0);
        button12.SetValue(Grid.ColumnProperty, 1);
        button12.SetValue(Control.TemplateProperty, Create105());
        button12.SetValue(Control.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        button12.SetValue(FrameworkElement.WidthProperty, Double20);
        button12.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,0,3,0"));
        button12.SetValue(UIElement.FocusableProperty, false);
        button12.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        button12.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        grid9.AppendChild(button12);
        var datePickerTextBox13 = new FrameworkElementFactory(typeof(DatePickerTextBox), TextPART_TextBox);
        datePickerTextBox13.SetValue(Grid.RowProperty, 0);
        datePickerTextBox13.SetValue(Grid.ColumnProperty, 0);
        datePickerTextBox13.SetValue(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch);
        datePickerTextBox13.SetValue(Control.VerticalContentAlignmentProperty, VerticalAlignment.Stretch);
        datePickerTextBox13.SetValue(UIElement.FocusableProperty, new TemplateBindingExtension(UIElement.FocusableProperty));
        grid9.AppendChild(datePickerTextBox13);
        Create121(grid9);
        border8.AppendChild(grid9);
    }

    /// <summary>Creates a resource of a local dictionary (line 1412 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create105()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create106));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(FrameworkElement.HeightProperty, Double18);
        grid3.SetValue(FrameworkElement.WidthProperty, Double19);
        grid3.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        grid3.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        grid3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf("#11FFFFFF"));
        grid3.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text20));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text20));
        grid3.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text20));
        grid3.AppendChild(columnDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text20));
        grid3.AppendChild(columnDefinition7);
        var rowDefinition8 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition8.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf("23*"));
        grid3.AppendChild(rowDefinition8);
        var rowDefinition9 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition9.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text19));
        grid3.AppendChild(rowDefinition9);
        var rowDefinition10 = new FrameworkElementFactory(typeof(RowDefinition));
        Create112(rowDefinition10);
        grid3.AppendChild(rowDefinition10);
        var rowDefinition11 = new FrameworkElementFactory(typeof(RowDefinition));
        Create113(rowDefinition11);
        grid3.AppendChild(rowDefinition11);
        Create114(grid3);
        grid2.AppendChild(grid3);
        return new(typeof(Button)) { VisualTree = grid2 };
    }
}
