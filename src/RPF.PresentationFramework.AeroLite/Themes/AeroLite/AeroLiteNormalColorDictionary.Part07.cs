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
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Microsoft.Windows.Themes;

/// <summary>Part 7 of the theme dictionary themes/aerolite.normalcolor: static methods that create its resources.</summary>
internal sealed partial class AeroLiteNormalColorDictionary
{
    /// <summary>Creates top level resource 65 of the dictionary (line 1846 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create134()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFCCCCCC") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1897 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create136(ControlTemplate controlTemplate2)
    {
        var multiTrigger7 = new MultiTrigger();
        multiTrigger7.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger7.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        multiTrigger7.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        controlTemplate2.Triggers.Add(multiTrigger7);
    }

    /// <summary>Creates top level resource 67 of the dictionary (line 1913 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create137()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFFCFCFC") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 69 of the dictionary (line 1915 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create139()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFF2F7FD") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 70 of the dictionary (line 1916 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create140()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFB8D6FB") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 71 of the dictionary (line 1917 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create141()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFDCEBFE") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 72 of the dictionary (line 1918 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create142()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF84ACDD") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 73 of the dictionary (line 1919 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create143()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFF2F2F2") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 74 of the dictionary (line 1920 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create144()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFDADADA") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1934 of the XAML).</summary>
    /// <param name="border3">The object to add to.</param>
    private static void Create146(FrameworkElementFactory border3)
    {
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(contentPresenter4);
    }

    /// <summary>Creates top level resource 76 of the dictionary (line 1986 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create148()
    {
        var style1 = new Style(typeof(ScrollViewer));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(Panel.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text14));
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
        Create149(gridViewHeaderRowPresenter10);
        scrollViewer9.AppendChild(gridViewHeaderRowPresenter10);
        dockPanel8.AppendChild(scrollViewer9);
        Create150(dockPanel8);
        grid3.AppendChild(dockPanel8);
        Create151(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ScrollViewer)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2010 of the XAML).</summary>
    /// <param name="gridViewHeaderRowPresenter10">The object to add to.</param>
    private static void Create149(FrameworkElementFactory gridViewHeaderRowPresenter10)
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

    /// <summary>Adds more to an object of an earlier method (line 2021 of the XAML).</summary>
    /// <param name="dockPanel8">The object to add to.</param>
    private static void Create150(FrameworkElementFactory dockPanel8)
    {
        var scrollContentPresenter11 = new FrameworkElementFactory(typeof(ScrollContentPresenter), "PART_ScrollContentPresenter");
        scrollContentPresenter11.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Local);
        scrollContentPresenter11.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        scrollContentPresenter11.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ContentControl.ContentTemplateProperty));
        scrollContentPresenter11.SetValue(ScrollContentPresenter.CanContentScrollProperty, new TemplateBindingExtension(ScrollViewer.CanContentScrollProperty));
        scrollContentPresenter11.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        dockPanel8.AppendChild(scrollContentPresenter11);
    }

    /// <summary>Adds more to an object of an earlier method (line 2029 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create151(FrameworkElementFactory grid3)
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
        Create152(dockPanel13);
        grid3.AppendChild(dockPanel13);
    }

    /// <summary>Adds more to an object of an earlier method (line 2049 of the XAML).</summary>
    /// <param name="dockPanel13">The object to add to.</param>
    private static void Create152(FrameworkElementFactory dockPanel13)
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

    /// <summary>Creates top level resource 77 of the dictionary (line 2069 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create153()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(Canvas.RightProperty, DoubleMinus9));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double18));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, new Binding { Path = new("ActualHeight"), RelativeSource = RelativeSource.TemplatedParent }));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("0,3,0,4")));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextFF000000)));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        rectangle4.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle4.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.AppendChild(rectangle4);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2125 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create155(ControlTemplate controlTemplate2)
    {
        var trigger8 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger8.Setters.Add(new Setter(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#FF69BBE3"), TextContentContainer));
        trigger8.Setters.Add(new Setter(Border.BackgroundProperty, ThemeBuildSupport.BrushOf("#FFBCECFC"), TextContentContainer));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger9.Setters.Add(new Setter(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#FF4F90AE"), TextContentContainer));
        trigger9.Setters.Add(new Setter(Border.BackgroundProperty, ThemeBuildSupport.BrushOf("#FF85D2F5"), TextContentContainer));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = FrameworkElement.HeightProperty, Value = double.NaN };
        trigger10.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double20));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), TextContentContainer));
        controlTemplate2.Triggers.Add(trigger11);
    }

    /// <summary>Adds more to an object of an earlier method (line 2144 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create156(Style style1)
    {
        var trigger8 = new Trigger { Property = GridViewColumnHeader.RoleProperty, Value = GridViewColumnHeaderRole.Padding };
        var border10 = new FrameworkElementFactory(typeof(Border));
        border10.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border10.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border10.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        var controlTemplate9 = new ControlTemplate(typeof(GridViewColumnHeader)) { VisualTree = border10 };
        var trigger11 = new Trigger { Property = FrameworkElement.HeightProperty, Value = double.NaN };
        trigger11.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double20));
        controlTemplate9.Triggers.Add(trigger11);
        trigger8.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate9));
        style1.Triggers.Add(trigger8);
        var trigger12 = new Trigger { Property = GridViewColumnHeader.RoleProperty, Value = GridViewColumnHeaderRole.Floating };
        trigger12.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_5056));
        var canvas14 = new FrameworkElementFactory(typeof(Canvas), "PART_FloatingHeaderCanvas");
        var rectangle15 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle15.SetValue(UIElement.OpacityProperty, Double0_3034);
        rectangle15.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFF000000));
        rectangle15.SetValue(FrameworkElement.WidthProperty, new TemplateBindingExtension(FrameworkElement.ActualWidthProperty));
        rectangle15.SetValue(FrameworkElement.HeightProperty, new TemplateBindingExtension(FrameworkElement.ActualHeightProperty));
        canvas14.AppendChild(rectangle15);
        var controlTemplate13 = new ControlTemplate(typeof(GridViewColumnHeader)) { VisualTree = canvas14 };
        trigger12.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate13));
        style1.Triggers.Add(trigger12);
    }

    /// <summary>Adds more to an object of an earlier method (line 2236 of the XAML).</summary>
    /// <param name="border3">The object to add to.</param>
    private static void Create160(FrameworkElementFactory border3)
    {
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var gridViewRowPresenter4 = new FrameworkElementFactory(typeof(GridViewRowPresenter));
        gridViewRowPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        gridViewRowPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(gridViewRowPresenter4);
    }

    /// <summary>Creates top level resource 81 of the dictionary (line 2280 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create162()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFF5F5F5") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 82 of the dictionary (line 2281 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create163()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF979797") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 83 of the dictionary (line 2282 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create164()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFEAF1FB") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 86 of the dictionary (line 2285 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create167()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextFFFFFFFF) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 89 of the dictionary (line 2288 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create170()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF9A9A9A") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 90 of the dictionary (line 2289 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create171()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFD7EFFC") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 93 of the dictionary (line 2292 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create174()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFC2E4F6") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 95 of the dictionary (line 2294 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create176()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF1E395B") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 96 of the dictionary (line 2295 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create177()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF0C12A1") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 98 of the dictionary (line 2327 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static MenuScrollingVisibilityConverter Create179()
    {
        return new();
    }

    /// <summary>Creates top level resource 99 of the dictionary (line 2328 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create180()
    {
        return ThemeBuildSupport.GeometryOf("M 0,0 L 3.5,4 L 7,0 Z");
    }

    /// <summary>Creates top level resource 100 of the dictionary (line 2329 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create181()
    {
        return ThemeBuildSupport.GeometryOf("M 0,4 L 3.5,0 L 7,4 Z");
    }

    /// <summary>Creates top level resource 101 of the dictionary (line 2330 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create182()
    {
        return ThemeBuildSupport.GeometryOf("M 0,0 L 4,3.5 L 0,7 Z");
    }

    /// <summary>Creates top level resource 102 of the dictionary (line 2333 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create183()
    {
        return ThemeBuildSupport.GeometryOf("M 0,5.1 L 1.7,5.2 L 3.4,7.1 L 8,0.4 L 9.2,0 L 3.3,10.8 Z");
    }

    /// <summary>Creates top level resource 106 of the dictionary (line 2450 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create189()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey)));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 1.0));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("30,0,0,0"));
        var controlTemplate2 = new ControlTemplate(typeof(Separator)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2489 of the XAML).</summary>
    /// <param name="path7">The object to add to.</param>
    private static void Create191(FrameworkElementFactory path7)
    {
        path7.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 2496 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create192(FrameworkElementFactory grid3)
    {
        var contentPresenter8 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter8.SetValue(Grid.ColumnProperty, 1);
        contentPresenter8.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter8.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter8.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter8.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid3.AppendChild(contentPresenter8);
    }

    /// <summary>Adds more to an object of an earlier method (line 2578 of the XAML).</summary>
    /// <param name="canvas13">The object to add to.</param>
    private static void Create197(FrameworkElementFactory canvas13)
    {
        var rectangle14 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle14.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextSubMenuBorder });
        rectangle14.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextSubMenuBorder });
        rectangle14.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextSubMenuBorder });
        canvas13.AppendChild(rectangle14);
    }

    /// <summary>Adds more to an object of an earlier method (line 2584 of the XAML).</summary>
    /// <param name="grid12">The object to add to.</param>
    private static void Create198(FrameworkElementFactory grid12)
    {
        var rectangle14 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle14.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle14.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle14.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text29202));
        rectangle14.SetResourceReference(Shape.FillProperty, SystemColors.ControlDarkBrushKey);
        grid12.AppendChild(rectangle14);
        var itemsPresenter15 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter15.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter15.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter15.SetValue(Grid.IsSharedSizeScopeProperty, true);
        itemsPresenter15.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid12.AppendChild(itemsPresenter15);
    }

    /// <summary>Adds more to an object of an earlier method (line 2672 of the XAML).</summary>
    /// <param name="contentPresenter13">The object to add to.</param>
    private static void Create202(FrameworkElementFactory contentPresenter13)
    {
        contentPresenter13.SetValue(Grid.ColumnProperty, Int2);
        contentPresenter13.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        contentPresenter13.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter13.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter13.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter13.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter13.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 2680 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create203(FrameworkElementFactory grid3)
    {
        var textBlock14 = new FrameworkElementFactory(typeof(TextBlock), "menuGestureText");
        textBlock14.SetValue(Grid.ColumnProperty, Int4);
        textBlock14.SetValue(TextBlock.TextProperty, new TemplateBindingExtension(MenuItem.InputGestureTextProperty));
        textBlock14.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        textBlock14.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        textBlock14.SetValue(UIElement.OpacityProperty, Double0_7);
        grid3.AppendChild(textBlock14);
    }

    /// <summary>Adds more to an object of an earlier method (line 2747 of the XAML).</summary>
    /// <param name="contentPresenter13">The object to add to.</param>
    private static void Create207(FrameworkElementFactory contentPresenter13)
    {
        contentPresenter13.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        contentPresenter13.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter13.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter13.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter13.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter13.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 2781 of the XAML).</summary>
    /// <param name="border17">The object to add to.</param>
    private static void Create209(FrameworkElementFactory border17)
    {
        var scrollViewer18 = new FrameworkElementFactory(typeof(ScrollViewer), TextSubMenuScrollViewer);
        scrollViewer18.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer));
        var grid19 = new FrameworkElementFactory(typeof(Grid));
        grid19.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas20 = new FrameworkElementFactory(typeof(Canvas));
        canvas20.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas20.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas20.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas20.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var rectangle21 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle21.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextSubMenuBorder });
        rectangle21.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextSubMenuBorder });
        rectangle21.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextSubMenuBorder });
        canvas20.AppendChild(rectangle21);
        grid19.AppendChild(canvas20);
        var rectangle22 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle22.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle22.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle22.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text29202));
        rectangle22.SetResourceReference(Shape.FillProperty, SystemColors.ControlDarkBrushKey);
        grid19.AppendChild(rectangle22);
        var itemsPresenter23 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter23.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter23.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter23.SetValue(Grid.IsSharedSizeScopeProperty, true);
        itemsPresenter23.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid19.AppendChild(itemsPresenter23);
        scrollViewer18.AppendChild(grid19);
        border17.AppendChild(scrollViewer18);
    }

    /// <summary>Creates top level resource 111 of the dictionary (line 2834 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create211()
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
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(new ComponentResourceKey(typeof(MenuItem), TextSubmenuItemTemplateKey))));
        var trigger2 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.TopLevelHeader };
        trigger2.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(new ComponentResourceKey(typeof(MenuItem), TextTopLevelHeaderTemplateKey))));
        trigger2.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("6,0")));
        style1.Triggers.Add(trigger2);
        var trigger3 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.TopLevelItem };
        Create212(trigger3);
        style1.Triggers.Add(trigger3);
        Create213(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2849 of the XAML).</summary>
    /// <param name="trigger3">The object to add to.</param>
    private static void Create212(Trigger trigger3)
    {
        trigger3.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(new ComponentResourceKey(typeof(MenuItem), TextTopLevelItemTemplateKey))));
        trigger3.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("6,0")));
    }

    /// <summary>Adds more to an object of an earlier method (line 2852 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create213(Style style1)
    {
        var trigger4 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.SubmenuHeader };
        trigger4.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(new ComponentResourceKey(typeof(MenuItem), TextSubmenuHeaderTemplateKey))));
        style1.Triggers.Add(trigger4);
    }

    /// <summary>Creates top level resource 112 of the dictionary (line 2864 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static JournalEntryUnifiedViewConverter Create214()
    {
        return new();
    }

    /// <summary>Creates top level resource 113 of the dictionary (line 2866 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create215()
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

    /// <summary>Creates top level resource 114 of the dictionary (line 2883 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create216()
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

    /// <summary>Creates top level resource 115 of the dictionary (line 2900 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create217()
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

    /// <summary>Creates top level resource 116 of the dictionary (line 2916 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create218()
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

    /// <summary>Creates top level resource 117 of the dictionary (line 2929 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create219()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#6C90C4"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#315BB4"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#002091"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#08377C"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 118 of the dictionary (line 2942 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create220()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#8AB1FB"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#002874"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 119 of the dictionary (line 2951 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create221()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#EEEEEE"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#B0B0B0"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 120 of the dictionary (line 2963 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create222()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#33B5DA"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#335799"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 121 of the dictionary (line 2974 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create223()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E3E8F4"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#CFD7EB"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E9ECFA"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 122 of the dictionary (line 2985 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create224()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = SystemColors.HighlightColor, Opacity = Double0_25 };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3022 of the XAML).</summary>
    /// <param name="contentPresenter5">The object to add to.</param>
    private static void Create226(FrameworkElementFactory contentPresenter5)
    {
        contentPresenter5.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("24,5,21,5"));
    }

    /// <summary>Adds more to an object of an earlier method (line 3114 of the XAML).</summary>
    /// <param name="rectangle10">The object to add to.</param>
    private static void Create229(FrameworkElementFactory rectangle10)
    {
        rectangle10.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextSubMenuBorder });
        rectangle10.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextSubMenuBorder });
        rectangle10.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextSubMenuBorder });
    }

    /// <summary>Adds more to an object of an earlier method (line 3120 of the XAML).</summary>
    /// <param name="grid8">The object to add to.</param>
    private static void Create230(FrameworkElementFactory grid8)
    {
        var itemsPresenter11 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        itemsPresenter11.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter11.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        grid8.AppendChild(itemsPresenter11);
    }

    /// <summary>Adds more to an object of an earlier method (line 3165 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create233(ControlTemplate controlTemplate2)
    {
        var trigger11 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, "HighlightBorder"));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger12.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf("#A5AABE"), TextArrow));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger13.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true, TextShdw));
        trigger13.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate2.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextSubMenuScrollViewer };
        trigger14.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        trigger14.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        controlTemplate2.Triggers.Add(trigger14);
    }

    /// <summary>Creates top level resource 125 of the dictionary (line 3204 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create234()
    {
        var style1 = new Style(typeof(Menu));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var itemsPanelTemplate2 = new ItemsPanelTemplate { VisualTree = dockPanel3 };
        style1.Setters.Add(new Setter(ItemsControl.ItemsPanelProperty, itemsPanelTemplate2));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.None));
        style1.Setters.Add(new Setter(Menu.IsMainMenuProperty, false));
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter));
        var controlTemplate4 = new ControlTemplate(typeof(Menu)) { VisualTree = itemsPresenter5 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate4));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3457 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private static void Create243(FrameworkElementFactory dockPanel3)
    {
        var grid11 = new FrameworkElementFactory(typeof(Grid));
        var adornerDecorator12 = new FrameworkElementFactory(typeof(AdornerDecorator));
        var contentPresenter13 = new FrameworkElementFactory(typeof(ContentPresenter), TextPART_NavWinCP);
        contentPresenter13.SetValue(UIElement.ClipToBoundsProperty, true);
        adornerDecorator12.AppendChild(contentPresenter13);
        grid11.AppendChild(adornerDecorator12);
        var resizeGrip14 = new FrameworkElementFactory(typeof(ResizeGrip), TextWindowResizeGrip);
        resizeGrip14.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        resizeGrip14.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        resizeGrip14.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        resizeGrip14.SetValue(Control.IsTabStopProperty, false);
        grid11.AppendChild(resizeGrip14);
        dockPanel3.AppendChild(grid11);
    }

    /// <summary>Adds more to an object of an earlier method (line 3474 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create244(ControlTemplate controlTemplate1)
    {
        var trigger11 = new Trigger { Property = NavigationWindow.ShowsNavigationUIProperty, Value = false };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, "NavChrome"));
        controlTemplate1.Triggers.Add(trigger11);
        var multiTrigger12 = new MultiTrigger();
        multiTrigger12.Conditions.Add(new Condition { Property = Window.ResizeModeProperty, Value = ResizeMode.CanResizeWithGrip });
        multiTrigger12.Conditions.Add(new Condition { Property = Window.WindowStateProperty, Value = WindowState.Normal });
        multiTrigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextWindowResizeGrip));
        controlTemplate1.Triggers.Add(multiTrigger12);
        var multiTrigger13 = new MultiTrigger();
        multiTrigger13.Conditions.Add(new Condition { Property = NavigationWindow.CanGoForwardProperty, Value = false });
        multiTrigger13.Conditions.Add(new Condition { Property = NavigationWindow.CanGoBackProperty, Value = false });
        multiTrigger13.Setters.Add(new Setter(UIElement.IsEnabledProperty, false, TextNavMenu));
        controlTemplate1.Triggers.Add(multiTrigger13);
    }

    /// <summary>Creates top level resource 130 of the dictionary (line 3525 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create246()
    {
        var style1 = new Style(typeof(Page));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Page.BackgroundProperty));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(Page.ContentProperty));
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate { VisualTree = border3 };
        style1.Setters.Add(new Setter(Page.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 131 of the dictionary (line 3539 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create247()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF00D228") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 132 of the dictionary (line 3540 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create248()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFDBDBDB") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 133 of the dictionary (line 3541 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create249()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFA1A1A1") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }
}
