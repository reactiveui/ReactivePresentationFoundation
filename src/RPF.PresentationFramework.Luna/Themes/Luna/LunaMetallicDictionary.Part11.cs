// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Luna/Themes/Luna.Metallic.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>Part 11 of the theme dictionary themes/luna.metallic: static methods that create its resources.</summary>
internal sealed partial class LunaMetallicDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 8104 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create463(ControlTemplate controlTemplate1)
    {
        var trigger10 = new Trigger { Property = ItemsControl.HasItemsProperty, Value = false };
        trigger10.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double95, TextDropDownBorder));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        trigger11.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextBd));
        controlTemplate1.Triggers.Add(trigger11);
        var multiTrigger12 = new MultiTrigger();
        multiTrigger12.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger12.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        multiTrigger12.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        controlTemplate1.Triggers.Add(multiTrigger12);
        var trigger13 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger13.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate1.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextDropDownScrollViewer };
        trigger14.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextDropDownScrollViewer }, TextOpaqueRect));
        trigger14.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextDropDownScrollViewer }, TextOpaqueRect));
        controlTemplate1.Triggers.Add(trigger14);
    }

    /// <summary>Adds more to an object of an earlier method (line 8188 of the XAML).</summary>
    /// <param name="columnDefinition8">The object to add to.</param>
    private static void Create465(FrameworkElementFactory columnDefinition8)
    {
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition8.SetValue(DefinitionBase.SharedSizeGroupProperty, TextComboBoxButton);
    }

    /// <summary>Adds more to an object of an earlier method (line 8208 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create467(FrameworkElementFactory grid3)
    {
        var popup9 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup9.SetValue(Popup.AllowsTransparencyProperty, true);
        popup9.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup9.SetValue(UIElement.FocusableProperty, false);
        popup9.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.ComboBoxPopupAnimationKey);
        var systemDropShadowChrome10 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome10.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent));
        systemDropShadowChrome10.SetValue(FrameworkElement.MinWidthProperty, new TemplateBindingExtension(FrameworkElement.ActualWidthProperty));
        systemDropShadowChrome10.SetValue(FrameworkElement.MaxHeightProperty, new TemplateBindingExtension(ComboBox.MaxDropDownHeightProperty));
        var border11 = new FrameworkElementFactory(typeof(Border), TextDropDownBorder);
        border11.SetResourceReference(Border.BackgroundProperty, SystemColors.WindowBrushKey);
        border11.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border11.SetResourceReference(Border.BorderBrushProperty, SystemColors.WindowFrameBrushKey);
        var scrollViewer12 = new FrameworkElementFactory(typeof(ScrollViewer), TextDropDownScrollViewer);
        var grid13 = new FrameworkElementFactory(typeof(Grid));
        grid13.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas14 = new FrameworkElementFactory(typeof(Canvas));
        canvas14.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas14.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas14.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas14.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var rectangle15 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle15.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextDropDownBorder });
        rectangle15.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextDropDownBorder });
        rectangle15.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextDropDownBorder });
        canvas14.AppendChild(rectangle15);
        grid13.AppendChild(canvas14);
        var itemsPresenter16 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        Create468(itemsPresenter16);
        grid13.AppendChild(itemsPresenter16);
        scrollViewer12.AppendChild(grid13);
        border11.AppendChild(scrollViewer12);
        systemDropShadowChrome10.AppendChild(border11);
        popup9.AppendChild(systemDropShadowChrome10);
        grid3.AppendChild(popup9);
    }

    /// <summary>Adds more to an object of an earlier method (line 8231 of the XAML).</summary>
    /// <param name="itemsPresenter16">The object to add to.</param>
    private static void Create468(FrameworkElementFactory itemsPresenter16)
    {
        itemsPresenter16.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
        itemsPresenter16.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 8240 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create469(ControlTemplate controlTemplate2)
    {
        var multiTrigger9 = new MultiTrigger();
        multiTrigger9.Conditions.Add(new Condition { Property = ComboBox.IsSelectionBoxHighlightedProperty, Value = true });
        multiTrigger9.Conditions.Add(new Condition { Property = ComboBox.IsDropDownOpenProperty, Value = false });
        multiTrigger9.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        controlTemplate2.Triggers.Add(multiTrigger9);
        var trigger10 = new Trigger { Property = ComboBox.IsSelectionBoxHighlightedProperty, Value = true };
        trigger10.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), "SelectedItemBorder"));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger11.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger11.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = ItemsControl.HasItemsProperty, Value = false };
        trigger12.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double95, TextDropDownBorder));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger13.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        trigger13.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextBd));
        controlTemplate2.Triggers.Add(trigger13);
        var multiTrigger14 = new MultiTrigger();
        multiTrigger14.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger14.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        multiTrigger14.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        controlTemplate2.Triggers.Add(multiTrigger14);
        var trigger15 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextDropDownScrollViewer };
        trigger15.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextDropDownScrollViewer }, TextOpaqueRect));
        trigger15.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextDropDownScrollViewer }, TextOpaqueRect));
        controlTemplate2.Triggers.Add(trigger15);
    }

    /// <summary>Adds more to an object of an earlier method (line 8394 of the XAML).</summary>
    /// <param name="path10">The object to add to.</param>
    private static void Create474(FrameworkElementFactory path10)
    {
        var scaleTransform17 = new ScaleTransform { ScaleX = Double0_667, ScaleY = Double0_667 };
        ThemeBuildSupport.Freeze(scaleTransform17);
        path10.SetValue(FrameworkElement.LayoutTransformProperty, scaleTransform17);
    }

    /// <summary>Adds more to an object of an earlier method (line 8416 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private static void Create476(FrameworkElementFactory dockPanel3)
    {
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter), "PART_FrameCP");
        dockPanel3.AppendChild(contentPresenter10);
    }

    /// <summary>Adds more to an object of an earlier method (line 8420 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create477(ControlTemplate controlTemplate1)
    {
        var multiTrigger10 = new MultiTrigger();
        multiTrigger10.Conditions.Add(new Condition { Property = Frame.CanGoForwardProperty, Value = false });
        multiTrigger10.Conditions.Add(new Condition { Property = Frame.CanGoBackProperty, Value = false });
        multiTrigger10.Setters.Add(new Setter(UIElement.IsEnabledProperty, false, TextNavMenu));
        controlTemplate1.Triggers.Add(multiTrigger10);
    }

    /// <summary>Creates top level resource 237 of the dictionary (line 8472 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create479()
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
        Create480(gridViewHeaderRowPresenter10);
        scrollViewer9.AppendChild(gridViewHeaderRowPresenter10);
        dockPanel8.AppendChild(scrollViewer9);
        Create481(dockPanel8);
        grid3.AppendChild(dockPanel8);
        Create482(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ScrollViewer)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8496 of the XAML).</summary>
    /// <param name="gridViewHeaderRowPresenter10">The object to add to.</param>
    private static void Create480(FrameworkElementFactory gridViewHeaderRowPresenter10)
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

    /// <summary>Adds more to an object of an earlier method (line 8507 of the XAML).</summary>
    /// <param name="dockPanel8">The object to add to.</param>
    private static void Create481(FrameworkElementFactory dockPanel8)
    {
        var scrollContentPresenter11 = new FrameworkElementFactory(typeof(ScrollContentPresenter), "PART_ScrollContentPresenter");
        scrollContentPresenter11.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Local);
        scrollContentPresenter11.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        scrollContentPresenter11.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ContentControl.ContentTemplateProperty));
        scrollContentPresenter11.SetValue(ScrollContentPresenter.CanContentScrollProperty, new TemplateBindingExtension(ScrollViewer.CanContentScrollProperty));
        scrollContentPresenter11.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        dockPanel8.AppendChild(scrollContentPresenter11);
    }

    /// <summary>Adds more to an object of an earlier method (line 8515 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create482(FrameworkElementFactory grid3)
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
        Create483(dockPanel13);
        grid3.AppendChild(dockPanel13);
    }

    /// <summary>Adds more to an object of an earlier method (line 8535 of the XAML).</summary>
    /// <param name="dockPanel13">The object to add to.</param>
    private static void Create483(FrameworkElementFactory dockPanel13)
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

    /// <summary>Creates top level resource 238 of the dictionary (line 8555 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create484()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFF9FAFD"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFBDBECE"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 239 of the dictionary (line 8565 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create485()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFF9FAFD") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 240 of the dictionary (line 8567 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create486()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFBDBECE") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 242 of the dictionary (line 8571 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create488()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF808099") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 243 of the dictionary (line 8573 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create489()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFECECF3") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 245 of the dictionary (line 8577 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create491()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFB5B6C8") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8803 of the XAML).</summary>
    /// <param name="multiTrigger7">The object to add to.</param>
    private static void Create498(MultiTrigger multiTrigger7)
    {
        multiTrigger7.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
    }

    /// <summary>Creates top level resource 249 of the dictionary (line 8817 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create499()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextFE803E) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 250 of the dictionary (line 8819 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create500()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#E0DFE3") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 251 of the dictionary (line 8821 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create501()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#8D8D8D") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 252 of the dictionary (line 8823 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create502()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#6E6D8F") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 253 of the dictionary (line 8825 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create503()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFEEC2"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFE803E), Offset = Double3 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 254 of the dictionary (line 8835 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create504()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#4B4B6F") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 255 of the dictionary (line 8837 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create505()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFC06F), Offset = Double0_2 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFE803E), Offset = Double2 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 256 of the dictionary (line 8847 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create506()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFE803E), Offset = DoubleMinus0_4 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFC06F), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFEEC2"), Offset = Double1_5 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 258 of the dictionary (line 8861 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create508()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(Text7C7C94) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 259 of the dictionary (line 8863 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create509()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FDFAFF") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 260 of the dictionary (line 8865 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create510()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextFFC06F) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 261 of the dictionary (line 8867 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create511()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E8E9F1"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#BAB9CD"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 262 of the dictionary (line 8877 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create512()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#D7D7E5"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#F3F3F7"), Offset = 1.0 };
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

    /// <summary>Creates top level resource 263 of the dictionary (line 8888 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create513()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#F3F4FA"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E1E2EC"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#9997B5"), Offset = Double0_9 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text7C7C94), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 264 of the dictionary (line 8902 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create514()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#F3F4FA"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E1E2EC"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#9997B5"), Offset = Double0_9 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text7C7C94), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text10) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 265 of the dictionary (line 8916 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create515()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#545475") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 266 of the dictionary (line 8918 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create516()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#B3B2C8"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#9897B1"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#767492"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 267 of the dictionary (line 8930 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create517()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#B3B2C8"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#9897B1"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#767492"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text10) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 268 of the dictionary (line 8945 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create518()
    {
        return ThemeBuildSupport.GeometryOf("M 0,2.5 L 2.5,5 L 7,0.5");
    }

    /// <summary>Creates top level resource 269 of the dictionary (line 8947 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create519()
    {
        var style1 = new Style(typeof(Border));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text0000)));
        style1.Triggers.Add(dataTrigger2);
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,11,0")));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("3,3,3,3")));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 9284 of the XAML).</summary>
    /// <param name="border7">The object to add to.</param>
    private static void Create532(FrameworkElementFactory border7)
    {
        border7.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 9338 of the XAML).</summary>
    /// <param name="itemsPresenter15">The object to add to.</param>
    private static void Create536(FrameworkElementFactory itemsPresenter15)
    {
        itemsPresenter15.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
    }

    /// <summary>Adds more to an object of an earlier method (line 9413 of the XAML).</summary>
    /// <param name="trigger13">The object to add to.</param>
    private static void Create538(Trigger trigger13)
    {
        trigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger13.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true, TextShdw));
        trigger13.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
    }

    /// <summary>Adds more to an object of an earlier method (line 9423 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create539(ControlTemplate controlTemplate2)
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

    /// <summary>Adds more to an object of an earlier method (line 9665 of the XAML).</summary>
    /// <param name="textBlock13">The object to add to.</param>
    private static void Create547(FrameworkElementFactory textBlock13)
    {
        textBlock13.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
    }

    /// <summary>Adds more to an object of an earlier method (line 9741 of the XAML).</summary>
    /// <param name="contentPresenter10">The object to add to.</param>
    private static void Create550(FrameworkElementFactory contentPresenter10)
    {
        contentPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 9769 of the XAML).</summary>
    /// <param name="columnDefinition18">The object to add to.</param>
    private static void Create552(FrameworkElementFactory columnDefinition18)
    {
        columnDefinition18.SetValue(ColumnDefinition.MinWidthProperty, Double24);
        columnDefinition18.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition18.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIconColumnGroup);
    }

    /// <summary>Adds more to an object of an earlier method (line 9860 of the XAML).</summary>
    /// <param name="trigger18">The object to add to.</param>
    private static void Create556(Trigger trigger18)
    {
        trigger18.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
    }

    /// <summary>Adds more to an object of an earlier method (line 9899 of the XAML).</summary>
    /// <param name="contentPresenter17">The object to add to.</param>
    private static void Create558(FrameworkElementFactory contentPresenter17)
    {
        contentPresenter17.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 9989 of the XAML).</summary>
    /// <param name="contentPresenter29">The object to add to.</param>
    private static void Create562(FrameworkElementFactory contentPresenter29)
    {
        contentPresenter29.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 10016 of the XAML).</summary>
    /// <param name="columnDefinition36">The object to add to.</param>
    private static void Create564(FrameworkElementFactory columnDefinition36)
    {
        columnDefinition36.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIconColumnGroup);
    }

    /// <summary>Adds more to an object of an earlier method (line 10019 of the XAML).</summary>
    /// <param name="columnDefinition37">The object to add to.</param>
    private static void Create565(FrameworkElementFactory columnDefinition37)
    {
        columnDefinition37.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text33));
    }

    /// <summary>Adds more to an object of an earlier method (line 10151 of the XAML).</summary>
    /// <param name="trigger9">The object to add to.</param>
    private static void Create569(Trigger trigger9)
    {
        trigger9.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.SizeAll));
    }

    /// <summary>Adds more to an object of an earlier method (line 10191 of the XAML).</summary>
    /// <param name="path8">The object to add to.</param>
    private static void Create571(FrameworkElementFactory path8)
    {
        path8.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0.5 4 L 6.5 4 L 3.5 7 Z"));
    }

    /// <summary>Adds more to an object of an earlier method (line 10193 of the XAML).</summary>
    /// <param name="canvas5">The object to add to.</param>
    private static void Create572(FrameworkElementFactory canvas5)
    {
        var path9 = new FrameworkElementFactory(typeof(ShapePath));
        path9.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path9.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M -0.5 3 L 5.5 3 L 2.5 6 Z"));
        canvas5.AppendChild(path9);
    }

    /// <summary>Adds more to an object of an earlier method (line 10252 of the XAML).</summary>
    /// <param name="path8">The object to add to.</param>
    private static void Create575(FrameworkElementFactory path8)
    {
        path8.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 3.5 0.5 L 7 3.5 L 4 6.5 Z"));
    }

    /// <summary>Adds more to an object of an earlier method (line 10254 of the XAML).</summary>
    /// <param name="canvas5">The object to add to.</param>
    private static void Create576(FrameworkElementFactory canvas5)
    {
        var path9 = new FrameworkElementFactory(typeof(ShapePath));
        path9.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path9.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 3 -0.5 L 6 2.5 L 3 5.5 Z"));
        canvas5.AppendChild(path9);
    }

    /// <summary>Adds more to an object of an earlier method (line 10437 of the XAML).</summary>
    /// <param name="controlTemplate3">The object to add to.</param>
    private static void Create583(ControlTemplate controlTemplate3)
    {
        var trigger14 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger14.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate3.Triggers.Add(trigger14);
    }
}
