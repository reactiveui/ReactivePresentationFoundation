// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.AeroLite/Themes/AeroLite.NormalColor.xaml.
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

/// <summary>Part 6 of the theme dictionary themes/aerolite.normalcolor: static methods that create its resources.</summary>
internal sealed partial class AeroLiteNormalColorDictionary
{
    /// <summary>Creates top level resource 20 of the dictionary (line 668 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create58()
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

    /// <summary>Creates top level resource 21 of the dictionary (line 679 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create59()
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
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid4.AppendChild(columnDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid4.AppendChild(rowDefinition7);
        var rowDefinition8 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition8.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(rowDefinition8);
        var contentControl9 = new FrameworkElementFactory(typeof(ContentControl));
        contentControl9.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(PresentationUIStyleResources), "PUIDocumentViewerToolBarStyleKey"));
        contentControl9.SetValue(Grid.RowProperty, 0);
        Create60(contentControl9);
        grid4.AppendChild(contentControl9);
        Create61(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(DocumentViewer)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 709 of the XAML).</summary>
    /// <param name="contentControl9">The object to add to.</param>
    private static void Create60(FrameworkElementFactory contentControl9)
    {
        contentControl9.SetValue(Grid.ColumnProperty, 0);
        contentControl9.SetValue(UIElement.FocusableProperty, new TemplateBindingExtension(UIElement.FocusableProperty));
        contentControl9.SetValue(Control.TabIndexProperty, 0);
    }

    /// <summary>Adds more to an object of an earlier method (line 715 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create61(FrameworkElementFactory grid4)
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
        Create62(grid4);
    }

    /// <summary>Adds more to an object of an earlier method (line 748 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create62(FrameworkElementFactory grid4)
    {
        var contentControl17 = new FrameworkElementFactory(typeof(ContentControl), "PART_FindToolBarHost");
        contentControl17.SetValue(Grid.RowProperty, Int2);
        contentControl17.SetValue(Grid.ColumnProperty, 0);
        contentControl17.SetValue(Control.TabIndexProperty, Int2);
        contentControl17.SetValue(UIElement.FocusableProperty, new TemplateBindingExtension(UIElement.FocusableProperty));
        grid4.AppendChild(contentControl17);
    }

    /// <summary>Creates top level resource 22 of the dictionary (line 762 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create63()
    {
        var style1 = new Style(typeof(ContentControl));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var rowDefinition4 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition4.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text5));
        grid3.AppendChild(rowDefinition4);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid3.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text5));
        grid3.AppendChild(rowDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text5));
        grid3.AppendChild(columnDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14));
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
        Create64(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ContentControl)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 785 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create64(FrameworkElementFactory grid3)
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

    /// <summary>Creates top level resource 23 of the dictionary (line 797 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create65()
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

    /// <summary>Creates top level resource 24 of the dictionary (line 817 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static BooleanToVisibilityConverter Create66()
    {
        return new();
    }

    /// <summary>Creates top level resource 25 of the dictionary (line 819 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create67()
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

    /// <summary>Creates top level resource 26 of the dictionary (line 853 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create68()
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
        rowDefinition8.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid6.AppendChild(rowDefinition8);
        var rowDefinition9 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition9.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid6.AppendChild(rowDefinition9);
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create69(columnDefinition10);
        grid6.AppendChild(columnDefinition10);
        var columnDefinition11 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create70(columnDefinition11);
        grid6.AppendChild(columnDefinition11);
        var columnDefinition12 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create71(columnDefinition12);
        grid6.AppendChild(columnDefinition12);
        Create72(grid6);
        var controlTemplate5 = new ControlTemplate(typeof(ScrollViewer)) { VisualTree = grid6 };
        scrollViewer4.SetValue(Control.TemplateProperty, controlTemplate5);
        Create76(scrollViewer4);
        border3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(DataGrid)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create77(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 888 of the XAML).</summary>
    /// <param name="columnDefinition10">The object to add to.</param>
    private static void Create69(FrameworkElementFactory columnDefinition10)
    {
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 889 of the XAML).</summary>
    /// <param name="columnDefinition11">The object to add to.</param>
    private static void Create70(FrameworkElementFactory columnDefinition11)
    {
        columnDefinition11.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14));
    }

    /// <summary>Adds more to an object of an earlier method (line 890 of the XAML).</summary>
    /// <param name="columnDefinition12">The object to add to.</param>
    private static void Create71(FrameworkElementFactory columnDefinition12)
    {
        columnDefinition12.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 894 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private static void Create72(FrameworkElementFactory grid6)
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
        Create73(grid6);
    }

    /// <summary>Adds more to an object of an earlier method (line 905 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private static void Create73(FrameworkElementFactory grid6)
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
        Create74(columnDefinition19);
        grid17.AppendChild(columnDefinition19);
        Create75(grid17);
        grid6.AppendChild(grid17);
    }

    /// <summary>Adds more to an object of an earlier method (line 917 of the XAML).</summary>
    /// <param name="columnDefinition19">The object to add to.</param>
    private static void Create74(FrameworkElementFactory columnDefinition19)
    {
        columnDefinition19.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14));
    }

    /// <summary>Adds more to an object of an earlier method (line 919 of the XAML).</summary>
    /// <param name="grid17">The object to add to.</param>
    private static void Create75(FrameworkElementFactory grid17)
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

    /// <summary>Adds more to an object of an earlier method (line 931 of the XAML).</summary>
    /// <param name="scrollViewer4">The object to add to.</param>
    private static void Create76(FrameworkElementFactory scrollViewer4)
    {
        var itemsPresenter13 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter13.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        scrollViewer4.AppendChild(itemsPresenter13);
    }

    /// <summary>Adds more to an object of an earlier method (line 938 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create77(Style style1)
    {
        var multiTrigger13 = new MultiTrigger();
        multiTrigger13.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger13.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        multiTrigger13.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        style1.Triggers.Add(multiTrigger13);
    }

    /// <summary>Creates top level resource 27 of the dictionary (line 948 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create78()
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

    /// <summary>Creates top level resource 28 of the dictionary (line 962 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create79()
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

    /// <summary>Creates top level resource 29 of the dictionary (line 976 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create80()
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

    /// <summary>Creates top level resource 30 of the dictionary (line 990 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create81()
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

    /// <summary>Creates top level resource 31 of the dictionary (line 1010 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create82()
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

    /// <summary>Creates top level resource 32 of the dictionary (line 1025 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create83()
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
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14));
        selectiveScrollingGrid6.AppendChild(columnDefinition8);
        var rowDefinition9 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition9.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text14));
        selectiveScrollingGrid6.AppendChild(rowDefinition9);
        var rowDefinition10 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition10.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        selectiveScrollingGrid6.AppendChild(rowDefinition10);
        Create84(selectiveScrollingGrid6);
        border5.AppendChild(selectiveScrollingGrid6);
        var controlTemplate4 = new ControlTemplate(typeof(DataGridRow)) { VisualTree = border5 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate4));
        Create85(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1055 of the XAML).</summary>
    /// <param name="selectiveScrollingGrid6">The object to add to.</param>
    private static void Create84(FrameworkElementFactory selectiveScrollingGrid6)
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

    /// <summary>Adds more to an object of an earlier method (line 1071 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create85(Style style1)
    {
        var trigger11 = new Trigger { Property = DataGridRow.IsNewItemProperty, Value = true };
        trigger11.Setters.Add(
            new Setter(
                FrameworkElement.MarginProperty,
                new Binding { Path = new(DataGrid.NewItemMarginProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGrid) } }));
        style1.Triggers.Add(trigger11);
    }

    /// <summary>Creates top level resource 33 of the dictionary (line 1077 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create86()
    {
        var style1 = new Style(typeof(DataGridCellsPresenter));
        var itemsPresenter3 = new FrameworkElementFactory(typeof(ItemsPresenter));
        var controlTemplate2 = new ControlTemplate(typeof(DataGridCellsPresenter)) { VisualTree = itemsPresenter3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 34 of the dictionary (line 1087 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create87()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextFF000000) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 35 of the dictionary (line 1090 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Thickness Create88()
    {
        return ThemeBuildSupport.ThicknessOf("1.5");
    }

    /// <summary>Creates top level resource 37 of the dictionary (line 1151 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create91()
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

    /// <summary>Adds more to an object of an earlier method (line 1224 of the XAML).</summary>
    /// <param name="control7">The object to add to.</param>
    private static void Create94(FrameworkElementFactory control7)
    {
        control7.SetBinding(
            Control.TemplateProperty,
            new Binding { Path = new(DataGridRow.ValidationErrorTemplateProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGridRow) } });
    }

    /// <summary>Creates top level resource 41 of the dictionary (line 1244 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create97()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF282828") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 42 of the dictionary (line 1245 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create98()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF3C7FB1") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 43 of the dictionary (line 1246 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create99()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF2C628B") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 44 of the dictionary (line 1248 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create100()
    {
        var style1 = new Style();
        var border3 = new FrameworkElementFactory(typeof(Border));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        rectangle4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        rectangle4.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextBlack));
        rectangle4.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle4.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text12));
        border3.AppendChild(rectangle4);
        var controlTemplate2 = new ControlTemplate { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1287 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create102(FrameworkElementFactory grid4)
    {
        var contentPresenter11 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter11.SetValue(Grid.RowProperty, 1);
        contentPresenter11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        contentPresenter11.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        contentPresenter11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,4,0,0"));
        contentPresenter11.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter11.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid4.AppendChild(contentPresenter11);
    }

    /// <summary>Adds more to an object of an earlier method (line 1339 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create105(FrameworkElementFactory grid4)
    {
        var contentPresenter11 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter11.SetValue(Grid.ColumnProperty, 1);
        contentPresenter11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        contentPresenter11.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("4,0,0,0"));
        contentPresenter11.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter11.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid4.AppendChild(contentPresenter11);
    }

    /// <summary>Adds more to an object of an earlier method (line 1469 of the XAML).</summary>
    /// <param name="toggleButton4">The object to add to.</param>
    private static void Create113(FrameworkElementFactory toggleButton4)
    {
        toggleButton4.SetValue(Control.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 1487 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private static void Create114(FrameworkElementFactory dockPanel3)
    {
        var border5 = new FrameworkElementFactory(typeof(Border), TextExpandSiteBorder);
        border5.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border5.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border5.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border5.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border5.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        border5.SetValue(DockPanel.DockProperty, Dock.Bottom);
        var contentPresenter6 = new FrameworkElementFactory(typeof(ContentPresenter), "ExpandSite");
        contentPresenter6.SetValue(UIElement.FocusableProperty, false);
        contentPresenter6.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter6.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        border5.AppendChild(contentPresenter6);
        dockPanel3.AppendChild(border5);
    }

    /// <summary>Creates top level resource 50 of the dictionary (line 1534 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create116()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle3.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlTextBrushKey);
        rectangle3.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text12));
        rectangle3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 51 of the dictionary (line 1547 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create117()
    {
        var style1 = new Style();
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("13,0,1,1"));
        rectangle4.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle4.SetResourceReference(Shape.StrokeProperty, SystemColors.HighlightTextBrushKey);
        rectangle4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("13,0,1,1"));
        rectangle5.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle5.SetResourceReference(Shape.StrokeProperty, SystemColors.WindowTextBrushKey);
        rectangle5.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text22));
        rectangle5.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.AppendChild(rectangle5);
        var controlTemplate2 = new ControlTemplate { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 52 of the dictionary (line 1567 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create118()
    {
        var style1 = new Style();
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1011));
        rectangle4.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle4.SetResourceReference(Shape.StrokeProperty, SystemColors.HighlightTextBrushKey);
        rectangle4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1011));
        rectangle5.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle5.SetResourceReference(Shape.StrokeProperty, SystemColors.WindowTextBrushKey);
        rectangle5.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text22));
        rectangle5.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.AppendChild(rectangle5);
        var controlTemplate2 = new ControlTemplate { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 53 of the dictionary (line 1589 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create119()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        rectangle3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        rectangle3.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlTextBrushKey);
        rectangle3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle3.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text12));
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 54 of the dictionary (line 1599 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create120()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("14,0,0,0"));
        rectangle3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        rectangle3.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlTextBrushKey);
        rectangle3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle3.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text12));
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 55 of the dictionary (line 1613 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create121()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#80000000"));
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 57 of the dictionary (line 1639 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create123()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFA3A3A3") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 58 of the dictionary (line 1641 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static BorderGapMaskConverter Create124()
    {
        return new();
    }

    /// <summary>Adds more to an object of an earlier method (line 1690 of the XAML).</summary>
    /// <param name="border18">The object to add to.</param>
    private static void Create127(FrameworkElementFactory border18)
    {
        border18.SetValue(Grid.ColumnProperty, 1);
        var contentPresenter19 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter19.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter19.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter19.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border18.AppendChild(contentPresenter19);
    }

    /// <summary>Adds more to an object of an earlier method (line 1700 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create128(FrameworkElementFactory grid3)
    {
        var contentPresenter19 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter19.SetValue(Grid.RowProperty, Int2);
        contentPresenter19.SetValue(Grid.ColumnProperty, 1);
        contentPresenter19.SetValue(Grid.ColumnSpanProperty, Int2);
        contentPresenter19.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter19.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid3.AppendChild(contentPresenter19);
    }

    /// <summary>Creates top level resource 60 of the dictionary (line 1715 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create129()
    {
        var style1 = new Style(typeof(GroupItem));
        var stackPanel3 = new FrameworkElementFactory(typeof(StackPanel));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter), TextPART_Header);
        stackPanel3.AppendChild(contentPresenter4);
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,0,0,0"));
        stackPanel3.AppendChild(itemsPresenter5);
        var controlTemplate2 = new ControlTemplate(typeof(GroupItem)) { VisualTree = stackPanel3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 61 of the dictionary (line 1733 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create130()
    {
        var style1 = new Style(typeof(HeaderedContentControl));
        var stackPanel3 = new FrameworkElementFactory(typeof(StackPanel));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        stackPanel3.AppendChild(contentPresenter4);
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter));
        stackPanel3.AppendChild(contentPresenter5);
        var controlTemplate2 = new ControlTemplate(typeof(HeaderedContentControl)) { VisualTree = stackPanel3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 62 of the dictionary (line 1750 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create131()
    {
        var style1 = new Style(typeof(Hyperlink));
        style1.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HotTrackBrushKey)));
        style1.Setters.Add(new Setter(Inline.TextDecorationsProperty, TextDecorations.Underline));
        var multiDataTrigger2 = new MultiDataTrigger();
        multiDataTrigger2.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = false });
        multiDataTrigger2.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(ContentElement.IsMouseOverProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger2.Setters.Add(new Setter(TextElement.ForegroundProperty, ThemeBuildSupport.BrushOf("Red")));
        style1.Triggers.Add(multiDataTrigger2);
        var trigger3 = new Trigger { Property = ContentElement.IsEnabledProperty, Value = false };
        trigger3.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        style1.Triggers.Add(trigger3);
        var trigger4 = new Trigger { Property = ContentElement.IsEnabledProperty, Value = true };
        trigger4.Setters.Add(new Setter(FrameworkContentElement.CursorProperty, Cursors.Hand));
        style1.Triggers.Add(trigger4);
        return style1;
    }

    /// <summary>Creates top level resource 63 of the dictionary (line 1788 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create132()
    {
        var style1 = new Style(typeof(ItemsControl));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var itemsPresenter4 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(itemsPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ItemsControl)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 64 of the dictionary (line 1809 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create133()
    {
        var style1 = new Style(typeof(Label));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text5)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Top));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter4.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(Label)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger5);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }
}
