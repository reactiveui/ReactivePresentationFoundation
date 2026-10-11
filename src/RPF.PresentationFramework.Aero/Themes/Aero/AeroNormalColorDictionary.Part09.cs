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
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Microsoft.Windows.Themes;

/// <summary>Part 9 of the theme dictionary themes/aero.normalcolor: static methods that create its resources.</summary>
internal sealed partial class AeroNormalColorDictionary
{
    /// <summary>Creates top level resource 87 of the dictionary (line 2727 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create198()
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

    /// <summary>Creates top level resource 88 of the dictionary (line 2744 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create199()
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

    /// <summary>Creates top level resource 89 of the dictionary (line 2782 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create200()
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

    /// <summary>Creates top level resource 90 of the dictionary (line 2803 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create201()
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

    /// <summary>Creates top level resource 91 of the dictionary (line 2840 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create202()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#828790") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2891 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create204(ControlTemplate controlTemplate2)
    {
        var multiTrigger7 = new MultiTrigger();
        multiTrigger7.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger7.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        multiTrigger7.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        controlTemplate2.Triggers.Add(multiTrigger7);
    }

    /// <summary>Creates top level resource 95 of the dictionary (line 2993 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create209()
    {
        var style1 = new Style(typeof(ScrollViewer));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(Panel.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text36));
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
        gridViewHeaderRowPresenter10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,0,2,0"));
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewRowPresenterBase.ColumnsProperty,
            new Binding { Path = new("TemplatedParent.View.Columns"), RelativeSource = RelativeSource.TemplatedParent });
        Create210(gridViewHeaderRowPresenter10);
        scrollViewer9.AppendChild(gridViewHeaderRowPresenter10);
        dockPanel8.AppendChild(scrollViewer9);
        Create211(dockPanel8);
        grid3.AppendChild(dockPanel8);
        Create212(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ScrollViewer)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3018 of the XAML).</summary>
    /// <param name="gridViewHeaderRowPresenter10">The object to add to.</param>
    private static void Create210(FrameworkElementFactory gridViewHeaderRowPresenter10)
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

    /// <summary>Adds more to an object of an earlier method (line 3030 of the XAML).</summary>
    /// <param name="dockPanel8">The object to add to.</param>
    private static void Create211(FrameworkElementFactory dockPanel8)
    {
        var scrollContentPresenter11 = new FrameworkElementFactory(typeof(ScrollContentPresenter), "PART_ScrollContentPresenter");
        scrollContentPresenter11.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Local);
        scrollContentPresenter11.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        scrollContentPresenter11.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ContentControl.ContentTemplateProperty));
        scrollContentPresenter11.SetValue(ScrollContentPresenter.CanContentScrollProperty, new TemplateBindingExtension(ScrollViewer.CanContentScrollProperty));
        scrollContentPresenter11.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        dockPanel8.AppendChild(scrollContentPresenter11);
    }

    /// <summary>Adds more to an object of an earlier method (line 3038 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create212(FrameworkElementFactory grid3)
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
        Create213(dockPanel13);
        grid3.AppendChild(dockPanel13);
    }

    /// <summary>Adds more to an object of an earlier method (line 3058 of the XAML).</summary>
    /// <param name="dockPanel13">The object to add to.</param>
    private static void Create213(FrameworkElementFactory dockPanel13)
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

    /// <summary>Creates top level resource 96 of the dictionary (line 3077 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create214()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFF2F2F2"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFD5D5D5"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 97 of the dictionary (line 3088 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create215()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFFFF), Offset = Double0_4091 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFF7F8F9"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 98 of the dictionary (line 3101 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create216()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFBDEDFF"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFB7E7FB"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 99 of the dictionary (line 3112 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create217()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FF8DD6F7"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FF8AD1F5"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3183 of the XAML).</summary>
    /// <param name="contentPresenter10">The object to add to.</param>
    private static void Create220(FrameworkElementFactory contentPresenter10)
    {
        contentPresenter10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text00012));
        contentPresenter10.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter10.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter10.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 3258 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create223(Style style1)
    {
        var trigger11 = new Trigger { Property = GridViewColumnHeader.RoleProperty, Value = GridViewColumnHeaderRole.Floating };
        trigger11.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_4082));
        var canvas13 = new FrameworkElementFactory(typeof(Canvas), "PART_FloatingHeaderCanvas");
        var rectangle14 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle14.SetValue(UIElement.OpacityProperty, Double0_4697);
        rectangle14.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFF000000));
        rectangle14.SetValue(FrameworkElement.WidthProperty, new TemplateBindingExtension(FrameworkElement.ActualWidthProperty));
        rectangle14.SetValue(FrameworkElement.HeightProperty, new TemplateBindingExtension(FrameworkElement.ActualHeightProperty));
        canvas13.AppendChild(rectangle14);
        var controlTemplate12 = new ControlTemplate(typeof(GridViewColumnHeader)) { VisualTree = canvas13 };
        trigger11.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate12));
        style1.Triggers.Add(trigger11);
        var trigger15 = new Trigger { Property = GridViewColumnHeader.RoleProperty, Value = GridViewColumnHeaderRole.Padding };
        var border17 = new FrameworkElementFactory(typeof(Border), TextHeaderBorder);
        border17.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0101));
        border17.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border17.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var controlTemplate16 = new ControlTemplate(typeof(GridViewColumnHeader)) { VisualTree = border17 };
        var trigger18 = new Trigger { Property = FrameworkElement.HeightProperty, Value = double.NaN };
        trigger18.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double20));
        controlTemplate16.Triggers.Add(trigger18);
        trigger15.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate16));
        style1.Triggers.Add(trigger15);
    }

    /// <summary>Creates top level resource 103 of the dictionary (line 3357 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create226()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle3.SetValue(Rectangle.RadiusXProperty, Double2);
        rectangle3.SetValue(Rectangle.RadiusYProperty, Double2);
        rectangle3.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf("#8E6EA6F5"));
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 104 of the dictionary (line 3370 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create227()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFF1FBFF"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFD5F1FE"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 105 of the dictionary (line 3380 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create228()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFD9F4FF"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FF9BDDFB"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 106 of the dictionary (line 3390 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create229()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFEAF9FF"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFC9EDFD"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 107 of the dictionary (line 3400 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create230()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFEEEDED"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFDDDDDD"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3451 of the XAML).</summary>
    /// <param name="gridViewRowPresenter9">The object to add to.</param>
    private static void Create232(FrameworkElementFactory gridViewRowPresenter9)
    {
        gridViewRowPresenter9.SetValue(Grid.RowSpanProperty, Int2);
        gridViewRowPresenter9.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        gridViewRowPresenter9.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Creates top level resource 109 of the dictionary (line 3524 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create234()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#F6F6F6"), Offset = Double0_25 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#EAE8E8"), Offset = Double0_25 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#DCD9D9"), Offset = Double0_8 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 111 of the dictionary (line 3569 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static MenuScrollingVisibilityConverter Create236()
    {
        return new();
    }

    /// <summary>Creates top level resource 112 of the dictionary (line 3570 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create237()
    {
        return ThemeBuildSupport.GeometryOf("M 0,0 L 3.5,4 L 7,0 Z");
    }

    /// <summary>Creates top level resource 113 of the dictionary (line 3571 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create238()
    {
        return ThemeBuildSupport.GeometryOf("M 0,4 L 3.5,0 L 7,4 Z");
    }

    /// <summary>Creates top level resource 114 of the dictionary (line 3572 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create239()
    {
        return ThemeBuildSupport.GeometryOf("M 0,0 L 4,3.5 L 0,7 Z");
    }

    /// <summary>Creates top level resource 115 of the dictionary (line 3575 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create240()
    {
        return ThemeBuildSupport.GeometryOf("M 0,5.1 L 1.7,5.2 L 3.4,7.1 L 8,0.4 L 9.2,0 L 3.3,10.8 Z");
    }

    /// <summary>Creates top level resource 116 of the dictionary (line 3578 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create241()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFF5F5F5") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 118 of the dictionary (line 3608 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create243()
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
        Create244(contentPresenter8);
        dockPanel3.AppendChild(contentPresenter8);
        var controlTemplate2 = new ControlTemplate(typeof(RepeatButton)) { VisualTree = dockPanel3 };
        Create245(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3642 of the XAML).</summary>
    /// <param name="contentPresenter8">The object to add to.</param>
    private static void Create244(FrameworkElementFactory contentPresenter8)
    {
        contentPresenter8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,2,2,2"));
        contentPresenter8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter8.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
    }

    /// <summary>Adds more to an object of an earlier method (line 3648 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create245(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger9.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey), TextR1));
        trigger9.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey), TextB1));
        trigger9.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.ControlDarkDarkBrushKey), TextL1));
        trigger9.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.ControlDarkDarkBrushKey), TextT1));
        trigger9.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,3,1,1"), "ContentContainer"));
        controlTemplate2.Triggers.Add(trigger9);
    }

    /// <summary>Creates top level resource 120 of the dictionary (line 3755 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create249()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#34C5EBFF"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#3481D8FF"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 121 of the dictionary (line 3765 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create250()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#28717070"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#50717070"), Offset = Double0_75 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text90717070), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 122 of the dictionary (line 3777 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create251()
    {
        var style1 = new Style(typeof(Separator));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.SetValue(FrameworkElement.UseLayoutRoundingProperty, false);
        grid3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,6,0,4"));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle4.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("30,0,1,1"));
        rectangle4.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#E0E0E0"));
        grid3.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle5.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("30,1,1,0"));
        rectangle5.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite));
        grid3.AppendChild(rectangle5);
        var controlTemplate2 = new ControlTemplate(typeof(Separator)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3824 of the XAML).</summary>
    /// <param name="dockPanel6">The object to add to.</param>
    private static void Create254(FrameworkElementFactory dockPanel6)
    {
        var contentPresenter9 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter9.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter9.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter9.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter9.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        dockPanel6.AppendChild(contentPresenter9);
    }

    /// <summary>Adds more to an object of an earlier method (line 3942 of the XAML).</summary>
    /// <param name="grid13">The object to add to.</param>
    private static void Create260(FrameworkElementFactory grid13)
    {
        var rectangle16 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle16.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextF1F1F1));
        rectangle16.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle16.SetValue(FrameworkElement.WidthProperty, Double28);
        rectangle16.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text123));
        rectangle16.SetValue(Rectangle.RadiusXProperty, Double2);
        rectangle16.SetValue(Rectangle.RadiusYProperty, Double2);
        grid13.AppendChild(rectangle16);
        var rectangle17 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle17.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle17.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle17.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text29202));
        rectangle17.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextE2E3E3));
        grid13.AppendChild(rectangle17);
        var rectangle18 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle18.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle18.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle18.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text30202));
        rectangle18.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite));
        grid13.AppendChild(rectangle18);
        var itemsPresenter19 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter19.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        itemsPresenter19.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter19.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter19.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        itemsPresenter19.SetValue(Grid.IsSharedSizeScopeProperty, true);
        grid13.AppendChild(itemsPresenter19);
    }

    /// <summary>Adds more to an object of an earlier method (line 4036 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create262(ControlTemplate controlTemplate1)
    {
        var trigger16 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger16.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextFF9A9A9A)));
        trigger16.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(Text848589), TextGlyphPanel));
        controlTemplate1.Triggers.Add(trigger16);
        var trigger17 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextSubMenuScrollViewer };
        trigger17.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        trigger17.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        controlTemplate1.Triggers.Add(trigger17);
    }

    /// <summary>Adds more to an object of an earlier method (line 4077 of the XAML).</summary>
    /// <param name="columnDefinition10">The object to add to.</param>
    private static void Create264(FrameworkElementFactory columnDefinition10)
    {
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition10.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIGTColumnGroup);
    }

    /// <summary>Adds more to an object of an earlier method (line 4079 of the XAML).</summary>
    /// <param name="columnDefinition11">The object to add to.</param>
    private static void Create265(FrameworkElementFactory columnDefinition11)
    {
        columnDefinition11.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("17"));
    }

    /// <summary>Adds more to an object of an earlier method (line 4103 of the XAML).</summary>
    /// <param name="contentPresenter15">The object to add to.</param>
    private static void Create267(FrameworkElementFactory contentPresenter15)
    {
        contentPresenter15.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 4108 of the XAML).</summary>
    /// <param name="grid5">The object to add to.</param>
    private static void Create268(FrameworkElementFactory grid5)
    {
        var textBlock16 = new FrameworkElementFactory(typeof(TextBlock));
        textBlock16.SetValue(Grid.ColumnProperty, Int4);
        textBlock16.SetValue(TextBlock.TextProperty, new TemplateBindingExtension(MenuItem.InputGestureTextProperty));
        textBlock16.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        grid5.AppendChild(textBlock16);
    }

    /// <summary>Adds more to an object of an earlier method (line 4179 of the XAML).</summary>
    /// <param name="columnDefinition9">The object to add to.</param>
    private static void Create271(FrameworkElementFactory columnDefinition9)
    {
        columnDefinition9.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("37"));
    }

    /// <summary>Adds more to an object of an earlier method (line 4246 of the XAML).</summary>
    /// <param name="grid16">The object to add to.</param>
    private static void Create278(FrameworkElementFactory grid16)
    {
        var rectangle19 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle19.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextF1F1F1));
        rectangle19.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle19.SetValue(FrameworkElement.WidthProperty, Double28);
        rectangle19.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text123));
        rectangle19.SetValue(Rectangle.RadiusXProperty, Double2);
        rectangle19.SetValue(Rectangle.RadiusYProperty, Double2);
        grid16.AppendChild(rectangle19);
        var rectangle20 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle20.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle20.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle20.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text29202));
        rectangle20.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextE2E3E3));
        grid16.AppendChild(rectangle20);
        var rectangle21 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle21.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle21.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle21.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text30202));
        rectangle21.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite));
        grid16.AppendChild(rectangle21);
        var itemsPresenter22 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter22.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        itemsPresenter22.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter22.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter22.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        itemsPresenter22.SetValue(Grid.IsSharedSizeScopeProperty, true);
        grid16.AppendChild(itemsPresenter22);
    }

    /// <summary>Adds more to an object of an earlier method (line 4335 of the XAML).</summary>
    /// <param name="trigger19">The object to add to.</param>
    private static void Create280(Trigger trigger19)
    {
        trigger19.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        trigger19.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
    }

    /// <summary>Creates top level resource 127 of the dictionary (line 4344 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create281()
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
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(new ComponentResourceKey(typeof(MenuItem), TextSubmenuItemTemplateKey))));
        var trigger2 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.TopLevelHeader };
        trigger2.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("7,2,8,3")));
        trigger2.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(new ComponentResourceKey(typeof(MenuItem), TextTopLevelHeaderTemplateKey))));
        style1.Triggers.Add(trigger2);
        var trigger3 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.TopLevelItem };
        trigger3.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("7,2,8,3")));
        trigger3.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(new ComponentResourceKey(typeof(MenuItem), TextTopLevelItemTemplateKey))));
        style1.Triggers.Add(trigger3);
        Create282(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4373 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create282(Style style1)
    {
        var trigger4 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.SubmenuHeader };
        trigger4.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("2,3,2,3")));
        trigger4.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(new ComponentResourceKey(typeof(MenuItem), TextSubmenuHeaderTemplateKey))));
        style1.Triggers.Add(trigger4);
        var trigger5 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.SubmenuItem };
        trigger5.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("2,3,2,3")));
        style1.Triggers.Add(trigger5);
    }

    /// <summary>Creates top level resource 128 of the dictionary (line 4395 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static JournalEntryUnifiedViewConverter Create283()
    {
        return new();
    }

    /// <summary>Creates top level resource 129 of the dictionary (line 4397 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create284()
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

    /// <summary>Creates top level resource 130 of the dictionary (line 4414 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create285()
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

    /// <summary>Creates top level resource 131 of the dictionary (line 4431 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create286()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#C0D2F5"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#5E7A9C"), Offset = Double0_47 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#00062D"), Offset = Double0_47 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#005F9F"), Offset = Double0_7 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var gradientStop6 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#1FA4E2"), Offset = Double0_85 };
        ThemeBuildSupport.Freeze(gradientStop6);
        var gradientStop7 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#61DAFF"), Offset = Double0_95 };
        ThemeBuildSupport.Freeze(gradientStop7);
        var gradientStop8 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#48CFFF"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop8);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text0500), EndPoint = ThemeBuildSupport.PointOf(Text0510) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        linearGradientBrush1.GradientStops.Add(gradientStop6);
        linearGradientBrush1.GradientStops.Add(gradientStop7);
        linearGradientBrush1.GradientStops.Add(gradientStop8);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 132 of the dictionary (line 4447 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create287()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#EBEEF5"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#D8DDEB"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#DFE2F0"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text0500), EndPoint = ThemeBuildSupport.PointOf(Text0510) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 133 of the dictionary (line 4460 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create288()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#6C90C4"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#315BB4"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#002091"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#08377C"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 134 of the dictionary (line 4473 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create289()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#8AB1FB"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#002874"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 135 of the dictionary (line 4482 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create290()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#EEEEEE"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#B0B0B0"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }
}
