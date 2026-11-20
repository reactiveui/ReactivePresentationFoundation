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

namespace Microsoft.Windows.Themes;

/// <summary>Part 8 of the theme dictionary themes/royale.normalcolor: static methods that create its resources.</summary>
internal sealed partial class RoyaleNormalColorDictionary
{
    /// <summary>Creates top level resource 65 of the dictionary (line 2399 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create175()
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

    /// <summary>Creates top level resource 66 of the dictionary (line 2412 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create176()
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

    /// <summary>Creates top level resource 67 of the dictionary (line 2432 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create177()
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

    /// <summary>Creates top level resource 68 of the dictionary (line 2456 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create178()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#80000000"));
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 70 of the dictionary (line 2482 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create180()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#D6D5D9") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 71 of the dictionary (line 2485 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create181()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(Text335EA8) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 72 of the dictionary (line 2492 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static BorderGapMaskConverter Create182()
    {
        return new();
    }

    /// <summary>Adds more to an object of an earlier method (line 2558 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create186(FrameworkElementFactory grid3)
    {
        var contentPresenter19 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter19.SetValue(Grid.RowProperty, Int2);
        contentPresenter19.SetValue(Grid.ColumnProperty, 1);
        contentPresenter19.SetValue(Grid.ColumnSpanProperty, Int2);
        contentPresenter19.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter19.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid3.AppendChild(contentPresenter19);
    }

    /// <summary>Creates top level resource 74 of the dictionary (line 2573 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create187()
    {
        var style1 = new Style(typeof(GroupItem));
        var stackPanel3 = new FrameworkElementFactory(typeof(StackPanel));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter), "PART_Header");
        stackPanel3.AppendChild(contentPresenter4);
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,0,0,0"));
        stackPanel3.AppendChild(itemsPresenter5);
        var controlTemplate2 = new ControlTemplate(typeof(GroupItem)) { VisualTree = stackPanel3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 75 of the dictionary (line 2591 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create188()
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

    /// <summary>Creates top level resource 76 of the dictionary (line 2608 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create189()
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

    /// <summary>Creates top level resource 77 of the dictionary (line 2646 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create190()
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

    /// <summary>Creates top level resource 78 of the dictionary (line 2667 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create191()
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

    /// <summary>Creates top level resource 79 of the dictionary (line 2704 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create192()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFA7A6AA") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2755 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create194(ControlTemplate controlTemplate2)
    {
        var multiTrigger7 = new MultiTrigger();
        multiTrigger7.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger7.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        multiTrigger7.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        controlTemplate2.Triggers.Add(multiTrigger7);
    }

    /// <summary>Creates top level resource 83 of the dictionary (line 2857 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create199()
    {
        var style1 = new Style(typeof(ScrollViewer));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(Panel.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text33));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text33));
        grid3.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition7);
        var dockPanel8 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel8.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var scrollViewer9 = new FrameworkElementFactory(typeof(ScrollViewer));
        scrollViewer9.SetValue(DockPanel.DockProperty, Dock.Top);
        scrollViewer9.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        scrollViewer9.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        scrollViewer9.SetValue(UIElement.FocusableProperty, false);
        var gridViewHeaderRowPresenter10 = new FrameworkElementFactory(typeof(GridViewHeaderRowPresenter));
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewRowPresenterBase.ColumnsProperty,
            new Binding { Path = new("TemplatedParent.View.Columns"), RelativeSource = RelativeSource.TemplatedParent });
        Create200(gridViewHeaderRowPresenter10);
        scrollViewer9.AppendChild(gridViewHeaderRowPresenter10);
        dockPanel8.AppendChild(scrollViewer9);
        Create201(dockPanel8);
        grid3.AppendChild(dockPanel8);
        Create202(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ScrollViewer)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2881 of the XAML).</summary>
    /// <param name="gridViewHeaderRowPresenter10">The object to add to.</param>
    private static void Create200(FrameworkElementFactory gridViewHeaderRowPresenter10)
    {
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewHeaderRowPresenter.ColumnHeaderContainerStyleProperty,
            new Binding { Path = new("TemplatedParent.View.ColumnHeaderContainerStyle"), RelativeSource = RelativeSource.TemplatedParent });
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewHeaderRowPresenter.ColumnHeaderTemplateProperty,
            new Binding { Path = new("TemplatedParent.View.ColumnHeaderTemplate"), RelativeSource = RelativeSource.TemplatedParent });
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewHeaderRowPresenter.ColumnHeaderTemplateSelectorProperty,
            new Binding { Path = new("TemplatedParent.View.ColumnHeaderTemplateSelector"), RelativeSource = RelativeSource.TemplatedParent });
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewHeaderRowPresenter.ColumnHeaderStringFormatProperty,
            new Binding { Path = new("TemplatedParent.View.ColumnHeaderStringFormat"), RelativeSource = RelativeSource.TemplatedParent });
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewHeaderRowPresenter.AllowsColumnReorderProperty,
            new Binding { Path = new("TemplatedParent.View.AllowsColumnReorder"), RelativeSource = RelativeSource.TemplatedParent });
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewHeaderRowPresenter.ColumnHeaderContextMenuProperty,
            new Binding { Path = new("TemplatedParent.View.ColumnHeaderContextMenu"), RelativeSource = RelativeSource.TemplatedParent });
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewHeaderRowPresenter.ColumnHeaderToolTipProperty,
            new Binding { Path = new("TemplatedParent.View.ColumnHeaderToolTip"), RelativeSource = RelativeSource.TemplatedParent });
        gridViewHeaderRowPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 2892 of the XAML).</summary>
    /// <param name="dockPanel8">The object to add to.</param>
    private static void Create201(FrameworkElementFactory dockPanel8)
    {
        var scrollContentPresenter11 = new FrameworkElementFactory(typeof(ScrollContentPresenter), "PART_ScrollContentPresenter");
        scrollContentPresenter11.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Local);
        scrollContentPresenter11.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        scrollContentPresenter11.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ContentControl.ContentTemplateProperty));
        scrollContentPresenter11.SetValue(ScrollContentPresenter.CanContentScrollProperty, new TemplateBindingExtension(ScrollViewer.CanContentScrollProperty));
        scrollContentPresenter11.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        dockPanel8.AppendChild(scrollContentPresenter11);
    }

    /// <summary>Adds more to an object of an earlier method (line 2900 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create202(FrameworkElementFactory grid3)
    {
        var scrollBar11 = new FrameworkElementFactory(typeof(ScrollBar), "PART_HorizontalScrollBar");
        scrollBar11.SetValue(ScrollBar.OrientationProperty, Orientation.Horizontal);
        scrollBar11.SetValue(Grid.RowProperty, 1);
        scrollBar11.SetValue(RangeBase.MinimumProperty, 0.0);
        scrollBar11.SetValue(RangeBase.MaximumProperty, new TemplateBindingExtension(ScrollViewer.ScrollableWidthProperty));
        scrollBar11.SetValue(ScrollBar.ViewportSizeProperty, new TemplateBindingExtension(ScrollViewer.ViewportWidthProperty));
        scrollBar11.SetBinding(
            RangeBase.ValueProperty,
            new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.OneWay });
        scrollBar11.SetValue(UIElement.VisibilityProperty, new TemplateBindingExtension(ScrollViewer.ComputedHorizontalScrollBarVisibilityProperty));
        scrollBar11.SetValue(FrameworkElement.CursorProperty, Cursors.Arrow);
        grid3.AppendChild(scrollBar11);
        var scrollBar12 = new FrameworkElementFactory(typeof(ScrollBar), TextPART_VerticalScrollBar);
        scrollBar12.SetValue(ScrollBar.OrientationProperty, Orientation.Vertical);
        scrollBar12.SetValue(Grid.ColumnProperty, 1);
        scrollBar12.SetValue(RangeBase.MinimumProperty, 0.0);
        scrollBar12.SetValue(RangeBase.MaximumProperty, new TemplateBindingExtension(ScrollViewer.ScrollableHeightProperty));
        scrollBar12.SetValue(ScrollBar.ViewportSizeProperty, new TemplateBindingExtension(ScrollViewer.ViewportHeightProperty));
        scrollBar12.SetBinding(
            RangeBase.ValueProperty,
            new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.OneWay });
        scrollBar12.SetValue(UIElement.VisibilityProperty, new TemplateBindingExtension(ScrollViewer.ComputedVerticalScrollBarVisibilityProperty));
        scrollBar12.SetValue(FrameworkElement.CursorProperty, Cursors.Arrow);
        grid3.AppendChild(scrollBar12);
        var dockPanel13 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel13.SetValue(Grid.ColumnProperty, 1);
        dockPanel13.SetValue(Grid.RowProperty, 1);
        dockPanel13.SetBinding(Panel.BackgroundProperty, new Binding { Path = new(Control.BackgroundProperty), ElementName = TextPART_VerticalScrollBar });
        Create203(dockPanel13);
        grid3.AppendChild(dockPanel13);
    }

    /// <summary>Adds more to an object of an earlier method (line 2920 of the XAML).</summary>
    /// <param name="dockPanel13">The object to add to.</param>
    private static void Create203(FrameworkElementFactory dockPanel13)
    {
        dockPanel13.SetValue(DockPanel.LastChildFillProperty, false);
        var rectangle14 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle14.SetValue(DockPanel.DockProperty, Dock.Left);
        rectangle14.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle14.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite));
        rectangle14.SetValue(UIElement.VisibilityProperty, new TemplateBindingExtension(ScrollViewer.ComputedVerticalScrollBarVisibilityProperty));
        dockPanel13.AppendChild(rectangle14);
        var rectangle15 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle15.SetValue(DockPanel.DockProperty, Dock.Top);
        rectangle15.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle15.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite));
        rectangle15.SetValue(UIElement.VisibilityProperty, new TemplateBindingExtension(ScrollViewer.ComputedHorizontalScrollBarVisibilityProperty));
        dockPanel13.AppendChild(rectangle15);
    }

    /// <summary>Creates top level resource 84 of the dictionary (line 2940 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create204()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextFFFFFFFF) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 85 of the dictionary (line 2942 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create205()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFDEDEDE") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 86 of the dictionary (line 2944 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create206()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(Canvas.RightProperty, DoubleMinus9));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double18));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, new Binding { Path = new("ActualHeight"), RelativeSource = RelativeSource.TemplatedParent }));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("0,3,0,3")));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf("#FFC5C2C9")));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        rectangle4.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle4.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.AppendChild(rectangle4);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3051 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create210(Style style1)
    {
        var trigger9 = new Trigger { Property = FrameworkElement.HeightProperty, Value = double.NaN };
        trigger9.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double20));
        style1.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger10.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        style1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = GridViewColumnHeader.RoleProperty, Value = GridViewColumnHeaderRole.Floating };
        trigger11.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_7));
        var canvas13 = new FrameworkElementFactory(typeof(Canvas), "PART_FloatingHeaderCanvas");
        var controlTemplate12 = new ControlTemplate(typeof(GridViewColumnHeader)) { VisualTree = canvas13 };
        trigger11.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate12));
        style1.Triggers.Add(trigger11);
        var trigger14 = new Trigger { Property = GridViewColumnHeader.RoleProperty, Value = GridViewColumnHeaderRole.Padding };
        var border16 = new FrameworkElementFactory(typeof(Border));
        border16.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border16.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border16.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border16.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate15 = new ControlTemplate(typeof(GridViewColumnHeader)) { VisualTree = border16 };
        trigger14.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate15));
        style1.Triggers.Add(trigger14);
    }

    /// <summary>Adds more to an object of an earlier method (line 3135 of the XAML).</summary>
    /// <param name="multiTrigger7">The object to add to.</param>
    private static void Create212(MultiTrigger multiTrigger7)
    {
        multiTrigger7.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
    }

    /// <summary>Creates top level resource 89 of the dictionary (line 3147 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create213()
    {
        var style1 = new Style(typeof(ListViewItem));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var gridViewRowPresenter4 = new FrameworkElementFactory(typeof(GridViewRowPresenter));
        gridViewRowPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        gridViewRowPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(gridViewRowPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ListViewItem)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = ListBoxItem.IsSelectedProperty, Value = true };
        trigger5.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), TextBd));
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger5);
        var multiTrigger6 = new MultiTrigger();
        multiTrigger6.Conditions.Add(new Condition { Property = ListBoxItem.IsSelectedProperty, Value = true });
        multiTrigger6.Conditions.Add(new Condition { Property = Selector.IsSelectionActiveProperty, Value = false });
        multiTrigger6.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightBrushKey), TextBd));
        multiTrigger6.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightTextBrushKey)));
        controlTemplate2.Triggers.Add(multiTrigger6);
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger7);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 90 of the dictionary (line 3203 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create214()
    {
        var style1 = new Style(typeof(Menu));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBarBrushKey)));
        style1.Setters.Add(new Setter(Control.FontFamilyProperty, new DynamicResourceExtension(SystemFonts.MenuFontFamilyKey)));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, new DynamicResourceExtension(SystemFonts.MenuFontSizeKey)));
        style1.Setters.Add(new Setter(Control.FontStyleProperty, new DynamicResourceExtension(SystemFonts.MenuFontStyleKey)));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, new DynamicResourceExtension(SystemFonts.MenuFontWeightKey)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey)));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var itemsPresenter4 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(itemsPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(Menu)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 91 of the dictionary (line 3237 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static MenuScrollingVisibilityConverter Create215()
    {
        return new();
    }

    /// <summary>Creates top level resource 92 of the dictionary (line 3238 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create216()
    {
        return ThemeBuildSupport.GeometryOf("M 0,0 L 3.5,4 L 7,0 Z");
    }

    /// <summary>Creates top level resource 93 of the dictionary (line 3239 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create217()
    {
        return ThemeBuildSupport.GeometryOf("M 0,4 L 3.5,0 L 7,4 Z");
    }

    /// <summary>Creates top level resource 94 of the dictionary (line 3240 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create218()
    {
        return ThemeBuildSupport.GeometryOf("M 0,0 L 4,3.5 L 0,7 Z");
    }

    /// <summary>Creates top level resource 95 of the dictionary (line 3244 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static PathGeometry Create219()
    {
        var lineSegment3 = new LineSegment { Point = ThemeBuildSupport.PointOf("0 4.8") };
        ThemeBuildSupport.Freeze(lineSegment3);
        var lineSegment4 = new LineSegment { Point = ThemeBuildSupport.PointOf("2.5 7.4") };
        ThemeBuildSupport.Freeze(lineSegment4);
        var lineSegment5 = new LineSegment { Point = ThemeBuildSupport.PointOf("7.1 2.8") };
        ThemeBuildSupport.Freeze(lineSegment5);
        var lineSegment6 = new LineSegment { Point = ThemeBuildSupport.PointOf("7.1 0") };
        ThemeBuildSupport.Freeze(lineSegment6);
        var lineSegment7 = new LineSegment { Point = ThemeBuildSupport.PointOf("2.5 4.6") };
        ThemeBuildSupport.Freeze(lineSegment7);
        var pathFigure2 = new PathFigure { StartPoint = ThemeBuildSupport.PointOf("0 2"), IsClosed = true, IsFilled = true };
        pathFigure2.Segments.Add(lineSegment3);
        pathFigure2.Segments.Add(lineSegment4);
        pathFigure2.Segments.Add(lineSegment5);
        pathFigure2.Segments.Add(lineSegment6);
        pathFigure2.Segments.Add(lineSegment7);
        ThemeBuildSupport.Freeze(pathFigure2);
        var pathGeometry1 = new PathGeometry();
        pathGeometry1.Figures.Add(pathFigure2);
        ThemeBuildSupport.Freeze(pathGeometry1);
        return pathGeometry1;
    }

    /// <summary>Creates top level resource 96 of the dictionary (line 3272 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create220()
    {
        var style1 = new Style(typeof(RepeatButton));
        style1.Setters.Add(new Setter(ButtonBase.ClickModeProperty, ClickMode.Hover));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 0.0));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        dockPanel3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), TextR1);
        rectangle4.SetValue(DockPanel.DockProperty, Dock.Right);
        rectangle4.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle4.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        dockPanel3.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle), TextB1);
        rectangle5.SetValue(DockPanel.DockProperty, Dock.Bottom);
        rectangle5.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle5.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        dockPanel3.AppendChild(rectangle5);
        var rectangle6 = new FrameworkElementFactory(typeof(Rectangle), TextL1);
        rectangle6.SetValue(DockPanel.DockProperty, Dock.Left);
        rectangle6.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle6.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        dockPanel3.AppendChild(rectangle6);
        var rectangle7 = new FrameworkElementFactory(typeof(Rectangle), TextT1);
        rectangle7.SetValue(DockPanel.DockProperty, Dock.Top);
        rectangle7.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle7.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        dockPanel3.AppendChild(rectangle7);
        var contentPresenter8 = new FrameworkElementFactory(typeof(ContentPresenter), "ContentContainer");
        Create221(contentPresenter8);
        dockPanel3.AppendChild(contentPresenter8);
        var controlTemplate2 = new ControlTemplate(typeof(RepeatButton)) { VisualTree = dockPanel3 };
        Create222(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3306 of the XAML).</summary>
    /// <param name="contentPresenter8">The object to add to.</param>
    private static void Create221(FrameworkElementFactory contentPresenter8)
    {
        contentPresenter8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,2,2,2"));
        contentPresenter8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter8.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
    }

    /// <summary>Adds more to an object of an earlier method (line 3312 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create222(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger9.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey), TextR1));
        trigger9.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey), TextB1));
        trigger9.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.ControlDarkDarkBrushKey), TextL1));
        trigger9.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.ControlDarkDarkBrushKey), TextT1));
        trigger9.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,3,1,1"), "ContentContainer"));
        controlTemplate2.Triggers.Add(trigger9);
    }

    /// <summary>Creates top level resource 98 of the dictionary (line 3416 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create226()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey)));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 1.0));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate(typeof(Separator)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 99 of the dictionary (line 3435 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create227()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetResourceReference(Border.BackgroundProperty, SystemColors.MenuBrushKey);
        border2.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border2.SetResourceReference(Border.BorderBrushProperty, SystemColors.ActiveBorderBrushKey);
        var contentPresenter3 = new FrameworkElementFactory(typeof(ContentPresenter));
        border2.AppendChild(contentPresenter3);
        return new(typeof(ContentControl)) { VisualTree = border2 };
    }

    /// <summary>Adds more to an object of an earlier method (line 3471 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create229(ControlTemplate controlTemplate1)
    {
        var trigger7 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger7.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger8.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger8.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger8);
    }

    /// <summary>Adds more to an object of an earlier method (line 3514 of the XAML).</summary>
    /// <param name="popup7">The object to add to.</param>
    private static void Create231(FrameworkElementFactory popup7)
    {
        popup7.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup7.SetBinding(Popup.IsOpenProperty, new Binding { Path = new(MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent });
        popup7.SetValue(UIElement.FocusableProperty, false);
        popup7.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        var systemDropShadowChrome8 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome8.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent));
        var border9 = new FrameworkElementFactory(typeof(Border));
        border9.SetResourceReference(Border.BackgroundProperty, SystemColors.MenuBrushKey);
        border9.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border9.SetResourceReference(Border.BorderBrushProperty, SystemColors.ControlDarkBrushKey);
        var scrollViewer10 = new FrameworkElementFactory(typeof(ScrollViewer), TextSubMenuScrollViewer);
        scrollViewer10.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer));
        var grid11 = new FrameworkElementFactory(typeof(Grid));
        grid11.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas12 = new FrameworkElementFactory(typeof(Canvas));
        canvas12.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas12.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas12.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas12.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var rectangle13 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle13.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new("ActualHeight"), ElementName = TextSubMenuBorder });
        rectangle13.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new("ActualWidth"), ElementName = TextSubMenuBorder });
        rectangle13.SetBinding(Shape.FillProperty, new Binding { Path = new(TextBackground), ElementName = TextSubMenuBorder });
        canvas12.AppendChild(rectangle13);
        grid11.AppendChild(canvas12);
        var itemsPresenter14 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter14.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        itemsPresenter14.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        Create232(itemsPresenter14);
        grid11.AppendChild(itemsPresenter14);
        scrollViewer10.AppendChild(grid11);
        border9.AppendChild(scrollViewer10);
        systemDropShadowChrome8.AppendChild(border9);
        popup7.AppendChild(systemDropShadowChrome8);
    }

    /// <summary>Adds more to an object of an earlier method (line 3535 of the XAML).</summary>
    /// <param name="itemsPresenter14">The object to add to.</param>
    private static void Create232(FrameworkElementFactory itemsPresenter14)
    {
        itemsPresenter14.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter14.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        itemsPresenter14.SetValue(Grid.IsSharedSizeScopeProperty, true);
    }

    /// <summary>Adds more to an object of an earlier method (line 3548 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create233(ControlTemplate controlTemplate1)
    {
        var trigger8 = new Trigger { Property = MenuItem.IsSuspendingPopupAnimationProperty, Value = true };
        trigger8.Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, TextPART_Popup));
        controlTemplate1.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger9.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger11.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger11.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextSubMenuScrollViewer };
        trigger12.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        trigger12.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        controlTemplate1.Triggers.Add(trigger12);
    }

    /// <summary>Adds more to an object of an earlier method (line 3620 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create236(FrameworkElementFactory grid3)
    {
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter10.SetValue(Grid.ColumnProperty, 1);
        contentPresenter10.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter10.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter10.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid3.AppendChild(contentPresenter10);
        var textBlock11 = new FrameworkElementFactory(typeof(TextBlock));
        textBlock11.SetValue(Grid.ColumnProperty, Int2);
        textBlock11.SetValue(TextBlock.TextProperty, new TemplateBindingExtension(MenuItem.InputGestureTextProperty));
        textBlock11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,2,0,2"));
        textBlock11.SetValue(DockPanel.DockProperty, Dock.Right);
        grid3.AppendChild(textBlock11);
    }

    /// <summary>Adds more to an object of an earlier method (line 3632 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create237(ControlTemplate controlTemplate1)
    {
        var trigger10 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger11);
    }

    /// <summary>Adds more to an object of an earlier method (line 3703 of the XAML).</summary>
    /// <param name="border14">The object to add to.</param>
    private static void Create241(FrameworkElementFactory border14)
    {
        var scrollViewer15 = new FrameworkElementFactory(typeof(ScrollViewer), TextSubMenuScrollViewer);
        scrollViewer15.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer));
        var grid16 = new FrameworkElementFactory(typeof(Grid));
        grid16.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas17 = new FrameworkElementFactory(typeof(Canvas));
        canvas17.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas17.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas17.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas17.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var rectangle18 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle18.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextSubMenuBorder });
        rectangle18.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextSubMenuBorder });
        rectangle18.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextSubMenuBorder });
        canvas17.AppendChild(rectangle18);
        grid16.AppendChild(canvas17);
        var itemsPresenter19 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter19.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        itemsPresenter19.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter19.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter19.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        itemsPresenter19.SetValue(Grid.IsSharedSizeScopeProperty, true);
        grid16.AppendChild(itemsPresenter19);
        scrollViewer15.AppendChild(grid16);
        border14.AppendChild(scrollViewer15);
    }

    /// <summary>Adds more to an object of an earlier method (line 3727 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create242(ControlTemplate controlTemplate1)
    {
        var trigger10 = new Trigger { Property = MenuItem.IsSuspendingPopupAnimationProperty, Value = true };
        trigger10.Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, TextPART_Popup));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger13.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate1.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextSubMenuScrollViewer };
        trigger14.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        trigger14.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        controlTemplate1.Triggers.Add(trigger14);
    }

    /// <summary>Creates top level resource 104 of the dictionary (line 3770 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create243()
    {
        var style1 = new Style(typeof(MenuItem));
        style1.Setters.Add(
            new Setter(
                Control.HorizontalContentAlignmentProperty,
                new Binding
                {
                    Path = new(Control.HorizontalContentAlignmentProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ItemsControl) }
                }));
        style1.Setters.Add(
            new Setter(
                Control.VerticalContentAlignmentProperty,
                new Binding
                {
                    Path = new(Control.VerticalContentAlignmentProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ItemsControl) }
                }));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey)));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(new ComponentResourceKey(typeof(MenuItem), TextSubmenuItemTemplateKey))));
        var trigger2 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.TopLevelHeader };
        trigger2.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0101)));
        trigger2.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("6,3,6,3")));
        trigger2.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(new ComponentResourceKey(typeof(MenuItem), TextTopLevelHeaderTemplateKey))));
        style1.Triggers.Add(trigger2);
        var trigger3 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.TopLevelItem };
        Create244(trigger3);
        style1.Triggers.Add(trigger3);
        Create245(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3798 of the XAML).</summary>
    /// <param name="trigger3">The object to add to.</param>
    private static void Create244(Trigger trigger3)
    {
        trigger3.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0101)));
        trigger3.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("6,3,6,3")));
        trigger3.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(new ComponentResourceKey(typeof(MenuItem), TextTopLevelItemTemplateKey))));
    }

    /// <summary>Adds more to an object of an earlier method (line 3805 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create245(Style style1)
    {
        var trigger4 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.SubmenuHeader };
        trigger4.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Top));
        trigger4.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0202)));
        trigger4.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(new ComponentResourceKey(typeof(MenuItem), TextSubmenuHeaderTemplateKey))));
        style1.Triggers.Add(trigger4);
        var trigger5 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.SubmenuItem };
        trigger5.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Top));
        trigger5.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0202)));
        style1.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger6.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey)));
        trigger6.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        style1.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        style1.Triggers.Add(trigger7);
    }

    /// <summary>Creates top level resource 105 of the dictionary (line 3843 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static JournalEntryUnifiedViewConverter Create246()
    {
        return new();
    }

    /// <summary>Creates top level resource 106 of the dictionary (line 3845 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create247()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#CCD4E9"), Offset = Double0_1 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#4881D2"), Offset = Double0_47 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#001A5A"), Offset = Double0_47 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var gradientStop6 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#007BD6"), Offset = Double0_7 };
        ThemeBuildSupport.Freeze(gradientStop6);
        var gradientStop7 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#54DAFF"), Offset = Double0_85 };
        ThemeBuildSupport.Freeze(gradientStop7);
        var gradientStop8 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#86FFFF"), Offset = Double0_95 };
        ThemeBuildSupport.Freeze(gradientStop8);
        var gradientStop9 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop9);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text0500), EndPoint = ThemeBuildSupport.PointOf(Text0510) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        linearGradientBrush1.GradientStops.Add(gradientStop6);
        linearGradientBrush1.GradientStops.Add(gradientStop7);
        linearGradientBrush1.GradientStops.Add(gradientStop8);
        linearGradientBrush1.GradientStops.Add(gradientStop9);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 107 of the dictionary (line 3862 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create248()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#DFEDF9"), Offset = Double0_1 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#3086E1"), Offset = Double0_47 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#003B91"), Offset = Double0_47 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var gradientStop6 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#1793EF"), Offset = Double0_7 };
        ThemeBuildSupport.Freeze(gradientStop6);
        var gradientStop7 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#5AD4FF"), Offset = Double0_85 };
        ThemeBuildSupport.Freeze(gradientStop7);
        var gradientStop8 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#BDFFFF"), Offset = Double0_95 };
        ThemeBuildSupport.Freeze(gradientStop8);
        var gradientStop9 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop9);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text0500), EndPoint = ThemeBuildSupport.PointOf(Text0510) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        linearGradientBrush1.GradientStops.Add(gradientStop6);
        linearGradientBrush1.GradientStops.Add(gradientStop7);
        linearGradientBrush1.GradientStops.Add(gradientStop8);
        linearGradientBrush1.GradientStops.Add(gradientStop9);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }
}
