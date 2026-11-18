// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Microsoft.Windows.Themes;

/// <summary>
/// The styles of the Aero2 theme dictionary for a <see cref="ListView"/> that shows a <see cref="GridView"/>: the scroll viewer with the row
/// of the column headers, the column headers and their gripper, the list view and its items, and the brushes they use.
/// </summary>
internal static class ListViewStyles
{
    /// <summary>The name of the thumb of a column header that resizes the column.</summary>
    internal const string GripperName = "PART_HeaderGripper";

    /// <summary>The name of the canvas of a floating column header.</summary>
    internal const string FloatingCanvasName = "PART_FloatingHeaderCanvas";

    /// <summary>The name of the border of a column header.</summary>
    internal const string HeaderBorderName = "HeaderBorder";

    /// <summary>The name of the presenter of the content of a column header.</summary>
    internal const string HeaderContentName = "HeaderContent";

    /// <summary>The name of the border of the column header that lights up under the mouse.</summary>
    internal const string HoverBorderName = "HeaderHoverBorder";

    /// <summary>The name of the border of the column header that lights up while it is pressed.</summary>
    internal const string PressBorderName = "HeaderPressBorder";

    /// <summary>The name of the light rectangle on top of a column header and of an item.</summary>
    internal const string HighlightName = "UpperHighlight";

    /// <summary>The name of the border inside the border of an item.</summary>
    internal const string InnerBorderName = "InnerBorder";

    /// <summary>The name of the border of the template of the list view.</summary>
    internal const string ChromeName = "Bd";

    /// <summary>The key of the border brush of a column header (U+0151).</summary>
    internal const string HeaderBorderKey = "ő";

    /// <summary>The key of the background brush of a column header (U+0152).</summary>
    internal const string HeaderBackgroundKey = "Œ";

    /// <summary>The key of the background brush of a column header under the mouse (U+0153).</summary>
    internal const string HeaderHoverKey = "œ";

    /// <summary>The key of the background brush of a column header that is pressed (U+0154).</summary>
    internal const string HeaderPressKey = "Ŕ";

    /// <summary>The key of the style of the gripper of a column header (U+0155).</summary>
    internal const string GripperStyleKey = "ŕ";

    /// <summary>The key of the style of the focus visual of an item (U+0156).</summary>
    internal const string FocusVisualKey = "Ŗ";

    /// <summary>The key of the background brush of an item under the mouse (U+0157).</summary>
    internal const string ItemHoverKey = "ŗ";

    /// <summary>The key of the background brush of a selected item (U+0158).</summary>
    internal const string ItemSelectedKey = "Ř";

    /// <summary>The key of the background brush of a selected item under the mouse (U+0159).</summary>
    internal const string ItemSelectedHoverKey = "ř";

    /// <summary>The key of the background brush of a selected item while the selection is inactive (U+015A).</summary>
    internal const string ItemInactiveKey = "Ś";

    /// <summary>The path of the columns of the grid view of the list view that the template belongs to.</summary>
    private const string ColumnsPath = "TemplatedParent.View.Columns";

    /// <summary>The prefix of the path of the other properties of the grid view of the list view that the template belongs to.</summary>
    private const string ViewPathPrefix = "TemplatedParent.View.";

    /// <summary>The height of the rows of the highlights of a column header and of an item.</summary>
    private const double HeaderHighlightHeight = 7;

    /// <summary>The height of the highlight of an item.</summary>
    private const double ItemHighlightHeight = 11;

    /// <summary>The minimum height of a column header.</summary>
    private const double HeaderMinHeight = 20;

    /// <summary>The width of the gripper of a column header, and half of it is outside of the header.</summary>
    private const double GripperWidth = 18;

    /// <summary>The distance of the gripper from the right edge of the header.</summary>
    private const double GripperOffset = -9;

    /// <summary>The offset at which the gradient of the background of a column header starts to darken.</summary>
    private const double GradientMiddle = 0.4091;

    /// <summary>The number of rows that the content of a column header and of an item spans.</summary>
    private const int SpannedRows = 2;

    /// <summary>The corner radius of the border of an item.</summary>
    private const double ItemRadius = 2;

    /// <summary>The opacity of a floating column header.</summary>
    private const double FloatingOpacity = 0.4082;

    /// <summary>The opacity of the shadow of a floating column header.</summary>
    private const double FloatingShadowOpacity = 0.4697;

    /// <summary>The thickness of the border of a column header.</summary>
    private const string HeaderBorderThickness = "0,1,0,1";

    /// <summary>The color of the text of the items of a grid view.</summary>
    private const string ItemForeground = "#FF042271";

    /// <summary>The light blue of the highlight of a column header under the mouse.</summary>
    private const string HoverHighlight = "#FFE3F7FF";

    /// <summary>The light blue of the highlight of a column header that is pressed.</summary>
    private const string PressHighlight = "#FFBCE4F9";

    /// <summary>The blue of the border of a selected item.</summary>
    private const string SelectedBorder = "#FF98DDFB";

    /// <summary>Adds the brushes and the styles to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add(GridView.GridViewScrollViewerStyleKey, CreateScrollViewerStyle());
        dictionary.Add(HeaderBorderKey, CreateGradient("#FFF2F2F2", "#FFD5D5D5"));
        dictionary.Add(HeaderBackgroundKey, CreateHeaderBackground());
        dictionary.Add(HeaderHoverKey, CreateGradient("#FFBDEDFF", "#FFB7E7FB"));
        dictionary.Add(HeaderPressKey, CreateGradient("#FF8DD6F7", "#FF8AD1F5"));
        var gripper = CreateGripperStyle(dictionary);
        dictionary.Add(GripperStyleKey, gripper);
        dictionary.Add(typeof(GridViewColumnHeader), CreateHeaderStyle(dictionary, gripper));
        dictionary.Add(GridView.GridViewStyleKey, CreateListViewStyle(dictionary));
        var focusVisual = CreateFocusVisualStyle();
        dictionary.Add(FocusVisualKey, focusVisual);
        dictionary.Add(ItemHoverKey, CreateGradient("#FFF1FBFF", "#FFD5F1FE"));
        dictionary.Add(ItemSelectedKey, CreateGradient("#FFD9F4FF", "#FF9BDDFB"));
        dictionary.Add(ItemSelectedHoverKey, CreateGradient("#FFEAF9FF", "#FFC9EDFD"));
        dictionary.Add(ItemInactiveKey, CreateGradient("#FFEEEDED", "#FFDDDDDD"));
        dictionary.Add(GridView.GridViewItemContainerStyleKey, CreateItemStyle(dictionary, focusVisual));
    }

    /// <summary>Creates a frozen vertical gradient brush from the color at the top to the color at the bottom.</summary>
    /// <param name="start">The color at the top.</param>
    /// <param name="end">The color at the bottom.</param>
    /// <returns>The brush.</returns>
    private static LinearGradientBrush CreateGradient(string start, string end) => ThemeParts.CreateGradient(start, end);

    /// <summary>Creates the background brush of a column header: white down to the lower edge, which is a little darker.</summary>
    /// <returns>The brush.</returns>
    private static LinearGradientBrush CreateHeaderBackground()
    {
        var brush = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(0, 1) };
        brush.GradientStops.Add(new((Color)ColorConverter.ConvertFromString("#FFFFFFFF")!, 0));
        brush.GradientStops.Add(new((Color)ColorConverter.ConvertFromString("#FFFFFFFF")!, GradientMiddle));
        brush.GradientStops.Add(new((Color)ColorConverter.ConvertFromString("#FFF7F8F9")!, 1));
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates a binding to a property of the grid view of the list view that the template belongs to.</summary>
    /// <param name="path">The path from the templated parent.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateViewBinding(string path) => new() { RelativeSource = RelativeSource.TemplatedParent, Path = new(path) };

    /// <summary>Binds a property of the header row presenter to the property of the same name of the grid view of the list view.</summary>
    /// <param name="presenter">The factory of the presenter.</param>
    /// <param name="property">The property of the presenter, which is also a property of the grid view.</param>
    private static void BindToView(FrameworkElementFactory presenter, DependencyProperty property) =>
        presenter.SetBinding(property, CreateViewBinding(ViewPathPrefix + property.Name));

    /// <summary>Creates the style of the scroll viewer of a grid view: the row of the column headers above the items.</summary>
    /// <returns>The style.</returns>
    private static Style CreateScrollViewerStyle()
    {
        var style = new Style(typeof(ScrollViewer));
        style.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateScrollViewerTemplate()));
        style.Seal();
        return style;
    }

    /// <summary>Creates the template of the scroll viewer of a grid view.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateScrollViewerTemplate()
    {
        var content = new FrameworkElementFactory(typeof(ScrollContentPresenter), "PART_ScrollContentPresenter");
        content.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Local);
        ThemeParts.TemplateBind(content, ContentControl.ContentProperty, ContentControl.ContentProperty);
        ThemeParts.TemplateBind(content, ContentControl.ContentTemplateProperty, ContentControl.ContentTemplateProperty);
        ThemeParts.TemplateBind(content, ScrollViewer.CanContentScrollProperty, ScrollViewer.CanContentScrollProperty);
        ThemeParts.TemplateBind(content, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        var dock = new FrameworkElementFactory(typeof(DockPanel));
        ThemeParts.TemplateBind(dock, FrameworkElement.MarginProperty, Control.PaddingProperty);
        dock.AppendChild(CreateHeaderViewer());
        dock.AppendChild(content);
        var root = new FrameworkElementFactory(typeof(Grid));
        ThemeParts.TemplateBind(root, Panel.BackgroundProperty, Control.BackgroundProperty);
        root.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        root.AppendChild(CreateStarColumn());
        root.AppendChild(CreateAutoColumn());
        root.AppendChild(CreateStarRow());
        root.AppendChild(CreateAutoRow());
        root.AppendChild(dock);
        root.AppendChild(CreateScrollBar(false));
        root.AppendChild(CreateScrollBar(true));
        root.AppendChild(CreateCorner());
        var template = new ControlTemplate(typeof(ScrollViewer)) { VisualTree = root };
        template.Seal();
        return template;
    }

    /// <summary>Creates the scroll viewer of the row of the column headers, which has no scroll bars and is scrolled along with the items.</summary>
    /// <returns>The factory of the scroll viewer.</returns>
    private static FrameworkElementFactory CreateHeaderViewer()
    {
        var presenter = new FrameworkElementFactory(typeof(GridViewHeaderRowPresenter));

        // The items have a border of 2, so the row of the headers is moved by the same distance to scroll with them.
        presenter.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("2,0,2,0"));
        presenter.SetBinding(GridViewRowPresenterBase.ColumnsProperty, CreateViewBinding(ColumnsPath));
        BindToView(presenter, GridViewHeaderRowPresenter.ColumnHeaderContainerStyleProperty);
        BindToView(presenter, GridViewHeaderRowPresenter.ColumnHeaderTemplateProperty);
        BindToView(presenter, GridViewHeaderRowPresenter.ColumnHeaderTemplateSelectorProperty);
        BindToView(presenter, GridViewHeaderRowPresenter.ColumnHeaderStringFormatProperty);
        BindToView(presenter, GridViewHeaderRowPresenter.AllowsColumnReorderProperty);
        BindToView(presenter, GridViewHeaderRowPresenter.ColumnHeaderContextMenuProperty);
        BindToView(presenter, GridViewHeaderRowPresenter.ColumnHeaderToolTipProperty);
        ThemeParts.TemplateBind(presenter, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        var viewer = new FrameworkElementFactory(typeof(ScrollViewer));
        viewer.SetValue(DockPanel.DockProperty, Dock.Top);
        viewer.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        viewer.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        viewer.SetValue(UIElement.FocusableProperty, false);
        viewer.AppendChild(presenter);
        return viewer;
    }

    /// <summary>Creates a column that takes the remaining width.</summary>
    /// <returns>The factory of the column.</returns>
    private static FrameworkElementFactory CreateStarColumn()
    {
        var column = new FrameworkElementFactory(typeof(ColumnDefinition));
        column.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        return column;
    }

    /// <summary>Creates a column that is as wide as its content.</summary>
    /// <returns>The factory of the column.</returns>
    private static FrameworkElementFactory CreateAutoColumn()
    {
        var column = new FrameworkElementFactory(typeof(ColumnDefinition));
        column.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        return column;
    }

    /// <summary>Creates a row that takes the remaining height.</summary>
    /// <returns>The factory of the row.</returns>
    private static FrameworkElementFactory CreateStarRow()
    {
        var row = new FrameworkElementFactory(typeof(RowDefinition));
        row.SetValue(RowDefinition.HeightProperty, new GridLength(1, GridUnitType.Star));
        return row;
    }

    /// <summary>Creates a row that is as high as its content.</summary>
    /// <returns>The factory of the row.</returns>
    private static FrameworkElementFactory CreateAutoRow()
    {
        var row = new FrameworkElementFactory(typeof(RowDefinition));
        row.SetValue(RowDefinition.HeightProperty, GridLength.Auto);
        return row;
    }

    /// <summary>Creates a scroll bar of the template of the scroll viewer.</summary>
    /// <param name="horizontal">Whether the scroll bar is the horizontal one.</param>
    /// <returns>The factory of the scroll bar.</returns>
    private static FrameworkElementFactory CreateScrollBar(bool horizontal)
    {
        var bar = new FrameworkElementFactory(typeof(ScrollBar), horizontal ? "PART_HorizontalScrollBar" : "PART_VerticalScrollBar");
        bar.SetValue(ScrollBar.OrientationProperty, horizontal ? Orientation.Horizontal : Orientation.Vertical);
        bar.SetValue(horizontal ? Grid.RowProperty : Grid.ColumnProperty, 1);
        bar.SetValue(RangeBase.MinimumProperty, 0.0);
        ThemeParts.TemplateBind(bar, RangeBase.MaximumProperty, horizontal ? ScrollViewer.ScrollableWidthProperty : ScrollViewer.ScrollableHeightProperty);
        ThemeParts.TemplateBind(bar, ScrollBar.ViewportSizeProperty, horizontal ? ScrollViewer.ViewportWidthProperty : ScrollViewer.ViewportHeightProperty);
        bar.SetBinding(
            RangeBase.ValueProperty,
            ThemeParts.CreateTemplatedParentBinding(horizontal ? ScrollViewer.HorizontalOffsetProperty : ScrollViewer.VerticalOffsetProperty, BindingMode.OneWay));
        ThemeParts.TemplateBind(
            bar,
            UIElement.VisibilityProperty,
            horizontal ? ScrollViewer.ComputedHorizontalScrollBarVisibilityProperty : ScrollViewer.ComputedVerticalScrollBarVisibilityProperty);
        bar.SetValue(FrameworkElement.CursorProperty, Cursors.Arrow);
        return bar;
    }

    /// <summary>Creates the corner between the scroll bars, which takes the background of the vertical scroll bar and has a white line on two sides.</summary>
    /// <returns>The factory of the corner.</returns>
    private static FrameworkElementFactory CreateCorner()
    {
        var left = new FrameworkElementFactory(typeof(Rectangle));
        left.SetValue(DockPanel.DockProperty, Dock.Left);
        left.SetValue(FrameworkElement.WidthProperty, 1.0);
        left.SetValue(Shape.FillProperty, Brushes.White);
        ThemeParts.TemplateBind(left, UIElement.VisibilityProperty, ScrollViewer.ComputedVerticalScrollBarVisibilityProperty);
        var top = new FrameworkElementFactory(typeof(Rectangle));
        top.SetValue(DockPanel.DockProperty, Dock.Top);
        top.SetValue(FrameworkElement.HeightProperty, 1.0);
        top.SetValue(Shape.FillProperty, Brushes.White);
        ThemeParts.TemplateBind(top, UIElement.VisibilityProperty, ScrollViewer.ComputedHorizontalScrollBarVisibilityProperty);
        var corner = new FrameworkElementFactory(typeof(DockPanel));
        corner.SetValue(Grid.ColumnProperty, 1);
        corner.SetValue(Grid.RowProperty, 1);
        corner.SetBinding(Panel.BackgroundProperty, new Binding { ElementName = "PART_VerticalScrollBar", Path = new(Control.BackgroundProperty) });
        corner.SetValue(DockPanel.LastChildFillProperty, false);
        corner.AppendChild(left);
        corner.AppendChild(top);
        return corner;
    }

    /// <summary>Creates the style of the gripper of a column header: a line at the right edge, in a thumb that reaches into the next header.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The style.</returns>
    private static Style CreateGripperStyle(ResourceDictionary dictionary)
    {
        var line = new FrameworkElementFactory(typeof(Rectangle));
        line.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        line.SetValue(FrameworkElement.WidthProperty, 1.0);
        ThemeParts.TemplateBind(line, Shape.FillProperty, Control.BackgroundProperty);
        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.PaddingProperty, Control.PaddingProperty);
        border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        border.AppendChild(line);
        var style = new Style(typeof(Thumb));
        style.Setters.Add(new Setter(Canvas.RightProperty, GripperOffset));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, GripperWidth));
        style.Setters.Add(new Setter(FrameworkElement.HeightProperty, ThemeParts.CreateTemplatedParentBinding(FrameworkElement.ActualHeightProperty)));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0)));
        style.Setters.Add(new Setter(Control.BackgroundProperty, dictionary[HeaderBorderKey]));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(Thumb)) { VisualTree = border }));
        style.Seal();
        return style;
    }

    /// <summary>Creates the style of a column header, with the templates of the roles of a header.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <param name="gripper">The style of the gripper.</param>
    /// <returns>The style.</returns>
    private static Style CreateHeaderStyle(ResourceDictionary dictionary, Style gripper)
    {
        var style = new Style(typeof(GridViewColumnHeader));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(Control.BackgroundProperty, dictionary[HeaderBackgroundKey]));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, dictionary[HeaderBorderKey]));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
        style.Setters.Add(new Setter(Control.PaddingProperty, ThemeParts.ParseThickness("2,0,2,0")));
        style.Setters.Add(new Setter(Control.ForegroundProperty, ThemeParts.ControlTextBrush));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateHeaderTemplate(dictionary, gripper)));
        style.Triggers.Add(ThemeParts.CreateTrigger(
            GridViewColumnHeader.RoleProperty,
            GridViewColumnHeaderRole.Floating,
            new Setter(UIElement.OpacityProperty, FloatingOpacity),
            new Setter(Control.TemplateProperty, CreateFloatingTemplate())));
        style.Triggers.Add(ThemeParts.CreateTrigger(
            GridViewColumnHeader.RoleProperty,
            GridViewColumnHeaderRole.Padding,
            new Setter(Control.TemplateProperty, CreatePaddingTemplate())));
        style.Seal();
        return style;
    }

    /// <summary>Creates the border of a column header, which takes the border, the background and the border brush of the control.</summary>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateHeaderBorder()
    {
        var border = new FrameworkElementFactory(typeof(Border), HeaderBorderName);
        border.SetValue(Border.BorderThicknessProperty, ThemeParts.ParseThickness(HeaderBorderThickness));
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        return border;
    }

    /// <summary>Creates the trigger that gives a column header a minimum height while its height is automatic.</summary>
    /// <returns>The trigger.</returns>
    private static Trigger CreateMinimumHeightTrigger() =>
        ThemeParts.CreateTrigger(FrameworkElement.HeightProperty, double.NaN, new Setter(FrameworkElement.MinHeightProperty, HeaderMinHeight));

    /// <summary>Creates the template of a normal column header: the content, the borders that light up, and the gripper.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <param name="gripper">The style of the gripper.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateHeaderTemplate(ResourceDictionary dictionary, Style gripper)
    {
        var highlight = new FrameworkElementFactory(typeof(Rectangle), HighlightName);
        highlight.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        highlight.SetValue(Shape.FillProperty, ThemeParts.CreateBrush(HoverHighlight));
        var content = new FrameworkElementFactory(typeof(ContentPresenter), HeaderContentName);
        content.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("0,0,0,1"));
        ThemeParts.TemplateBind(content, FrameworkElement.VerticalAlignmentProperty, Control.VerticalContentAlignmentProperty);
        ThemeParts.TemplateBind(content, FrameworkElement.HorizontalAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        content.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        ThemeParts.TemplateBind(content, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        var padded = new FrameworkElementFactory(typeof(Border));
        padded.SetValue(Grid.RowSpanProperty, SpannedRows);
        ThemeParts.TemplateBind(padded, Border.PaddingProperty, Control.PaddingProperty);
        padded.AppendChild(content);
        var top = new FrameworkElementFactory(typeof(RowDefinition));
        top.SetValue(RowDefinition.MaxHeightProperty, HeaderHighlightHeight);
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.AppendChild(top);
        grid.AppendChild(new(typeof(RowDefinition)));
        grid.AppendChild(highlight);
        grid.AppendChild(padded);
        var header = CreateHeaderBorder();
        header.AppendChild(grid);
        var hover = CreateStateBorder(HoverBorderName, "1,0,1,1", "1,1,0,0");
        var press = CreateStateBorder(PressBorderName, "1,1,1,0", "1,0,0,1");
        var thumb = new FrameworkElementFactory(typeof(Thumb), GripperName);
        thumb.SetValue(FrameworkElement.StyleProperty, gripper);
        var canvas = new FrameworkElementFactory(typeof(Canvas));
        canvas.AppendChild(thumb);
        var root = new FrameworkElementFactory(typeof(Grid));
        root.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        root.AppendChild(header);
        root.AppendChild(hover);
        root.AppendChild(press);
        root.AppendChild(canvas);
        var template = new ControlTemplate(typeof(GridViewColumnHeader)) { VisualTree = root };
        AddHeaderTriggers(template, dictionary);
        template.Seal();
        return template;
    }

    /// <summary>Creates a border of a column header that lights up with one of the states.</summary>
    /// <param name="name">The name of the border.</param>
    /// <param name="thickness">The thickness, in XAML notation.</param>
    /// <param name="margin">The margin, in XAML notation.</param>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateStateBorder(string name, string thickness, string margin)
    {
        var border = new FrameworkElementFactory(typeof(Border), name);
        border.SetValue(Border.BorderThicknessProperty, ThemeParts.ParseThickness(thickness));
        border.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(margin));
        return border;
    }

    /// <summary>Adds the triggers of the template of a normal column header.</summary>
    /// <param name="template">The template.</param>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    private static void AddHeaderTriggers(ControlTemplate template, ResourceDictionary dictionary)
    {
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsMouseOverProperty,
            true,
            new Setter(Border.BackgroundProperty, dictionary[HeaderHoverKey], HeaderBorderName),
            new Setter(Border.BorderBrushProperty, ThemeParts.CreateBrush("#FF88CBEB"), HoverBorderName),
            new Setter(UIElement.VisibilityProperty, Visibility.Visible, HighlightName),
            new Setter(Control.BackgroundProperty, Brushes.Transparent, GripperName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            ButtonBase.IsPressedProperty,
            true,
            new Setter(Border.BackgroundProperty, dictionary[HeaderPressKey], HeaderBorderName),
            new Setter(Border.BorderBrushProperty, ThemeParts.CreateBrush("#FF95DAF9"), HoverBorderName),
            new Setter(Border.BorderBrushProperty, ThemeParts.CreateBrush("#FF7A9EB1"), PressBorderName),
            new Setter(UIElement.VisibilityProperty, Visibility.Visible, HighlightName),
            new Setter(Shape.FillProperty, ThemeParts.CreateBrush(PressHighlight), HighlightName),
            new Setter(UIElement.VisibilityProperty, Visibility.Hidden, GripperName),
            new Setter(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("1,1,0,0"), HeaderContentName)));
        template.Triggers.Add(CreateMinimumHeightTrigger());
        template.Triggers.Add(ThemeParts.CreateTrigger(UIElement.IsEnabledProperty, false, new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey))));
    }

    /// <summary>Creates the template of a floating column header: a canvas with a dark rectangle of the size of the header, over the picture of the header.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateFloatingTemplate()
    {
        var shadow = new FrameworkElementFactory(typeof(Rectangle));
        shadow.SetValue(UIElement.OpacityProperty, FloatingShadowOpacity);
        shadow.SetValue(Shape.FillProperty, Brushes.Black);
        ThemeParts.TemplateBind(shadow, FrameworkElement.WidthProperty, FrameworkElement.ActualWidthProperty);
        ThemeParts.TemplateBind(shadow, FrameworkElement.HeightProperty, FrameworkElement.ActualHeightProperty);
        var canvas = new FrameworkElementFactory(typeof(Canvas), FloatingCanvasName);
        canvas.AppendChild(shadow);
        var template = new ControlTemplate(typeof(GridViewColumnHeader)) { VisualTree = canvas };
        template.Seal();
        return template;
    }

    /// <summary>Creates the template of the column header that fills the width after the last column: the border of a normal header without the content and the gripper.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreatePaddingTemplate()
    {
        var template = new ControlTemplate(typeof(GridViewColumnHeader)) { VisualTree = CreateHeaderBorder() };
        template.Triggers.Add(CreateMinimumHeightTrigger());
        template.Seal();
        return template;
    }

    /// <summary>Creates the style of a list view that shows a grid view: a chrome around a scroll viewer with the row of the column headers.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The style.</returns>
    private static Style CreateListViewStyle(ResourceDictionary dictionary)
    {
        var style = new Style(typeof(ListView));
        style.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, dictionary[ListBoxStyles.SharedBorderBrushKey]));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.ForegroundProperty, ThemeParts.CreateBrush(ItemForeground)));
        style.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateListViewTemplate()));
        style.Seal();
        return style;
    }

    /// <summary>Creates the template of a list view that shows a grid view.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateListViewTemplate()
    {
        var items = new FrameworkElementFactory(typeof(ItemsPresenter));
        ThemeParts.TemplateBind(items, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        var viewer = new FrameworkElementFactory(typeof(ScrollViewer));
        viewer.SetResourceReference(FrameworkElement.StyleProperty, GridView.GridViewScrollViewerStyleKey);
        ThemeParts.TemplateBind(viewer, Control.PaddingProperty, Control.PaddingProperty);
        viewer.AppendChild(items);
        var chrome = new FrameworkElementFactory(typeof(ListBoxChrome), ChromeName);
        ThemeParts.TemplateBind(chrome, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(chrome, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(chrome, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(chrome, ListBoxChrome.RenderMouseOverProperty, UIElement.IsMouseOverProperty);
        ThemeParts.TemplateBind(chrome, ListBoxChrome.RenderFocusedProperty, UIElement.IsKeyboardFocusWithinProperty);
        chrome.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        chrome.AppendChild(viewer);
        var template = new ControlTemplate(typeof(ListView)) { VisualTree = chrome };
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsEnabledProperty,
            false,
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), ChromeName)));
        template.Triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(ItemsControl.IsGroupingProperty, true), new(VirtualizingPanel.IsVirtualizingWhenGroupingProperty, false)],
            new Setter(ScrollViewer.CanContentScrollProperty, false)));
        template.Seal();
        return template;
    }

    /// <summary>Creates the style of the focus visual of an item: a rounded rectangle.</summary>
    /// <returns>The style.</returns>
    private static Style CreateFocusVisualStyle()
    {
        var outline = new FrameworkElementFactory(typeof(Rectangle));
        outline.SetValue(Shape.StrokeThicknessProperty, 1.0);
        outline.SetValue(Rectangle.RadiusXProperty, ItemRadius);
        outline.SetValue(Rectangle.RadiusYProperty, ItemRadius);
        outline.SetValue(Shape.StrokeProperty, ThemeParts.CreateBrush("#8E6EA6F5"));
        var style = new Style();
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate { VisualTree = outline }));
        style.Seal();
        return style;
    }

    /// <summary>Creates the style of an item of a grid view.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <param name="focusVisual">The style of the focus visual.</param>
    /// <returns>The style.</returns>
    private static Style CreateItemStyle(ResourceDictionary dictionary, Style focusVisual)
    {
        var style = new Style(typeof(ListViewItem));
        style.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, focusVisual));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("0,0,0,1")));
        style.Setters.Add(new Setter(Control.PaddingProperty, ThemeParts.ParseThickness("5,2,5,2")));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateItemTemplate(dictionary)));
        style.Seal();
        return style;
    }

    /// <summary>Creates the template of an item of a grid view: a border around a light rectangle and the row presenter.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateItemTemplate(ResourceDictionary dictionary)
    {
        var highlight = new FrameworkElementFactory(typeof(Rectangle), HighlightName);
        highlight.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        highlight.SetValue(Shape.FillProperty, ThemeParts.CreateBrush("#75FFFFFF"));
        var row = new FrameworkElementFactory(typeof(GridViewRowPresenter));
        row.SetValue(Grid.RowSpanProperty, SpannedRows);
        ThemeParts.TemplateBind(row, FrameworkElement.VerticalAlignmentProperty, Control.VerticalContentAlignmentProperty);
        ThemeParts.TemplateBind(row, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        var top = new FrameworkElementFactory(typeof(RowDefinition));
        top.SetValue(RowDefinition.MaxHeightProperty, ItemHighlightHeight);
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.AppendChild(top);
        grid.AppendChild(new(typeof(RowDefinition)));
        grid.AppendChild(highlight);
        grid.AppendChild(row);
        var inner = new FrameworkElementFactory(typeof(Border), InnerBorderName);
        inner.SetValue(Border.CornerRadiusProperty, new CornerRadius(1));
        inner.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        inner.AppendChild(grid);
        var outer = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(outer, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(outer, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(outer, Border.BackgroundProperty, Control.BackgroundProperty);
        outer.SetValue(Border.CornerRadiusProperty, new CornerRadius(ItemRadius));
        outer.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        outer.AppendChild(inner);
        var template = new ControlTemplate(typeof(ListViewItem)) { VisualTree = outer };
        AddItemTriggers(template, dictionary);
        template.Seal();
        return template;
    }

    /// <summary>Adds the triggers of the template of an item of a grid view.</summary>
    /// <param name="template">The template.</param>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    private static void AddItemTriggers(ControlTemplate template, ResourceDictionary dictionary)
    {
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsMouseOverProperty,
            true,
            new Setter(Control.BackgroundProperty, dictionary[ItemHoverKey]),
            new Setter(Control.BorderBrushProperty, ThemeParts.CreateBrush("#FFCCF0FF")),
            new Setter(UIElement.VisibilityProperty, Visibility.Visible, HighlightName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            ListBoxItem.IsSelectedProperty,
            true,
            new Setter(Control.BackgroundProperty, dictionary[ItemSelectedKey]),
            new Setter(Control.BorderBrushProperty, ThemeParts.CreateBrush(SelectedBorder)),
            new Setter(Border.BorderBrushProperty, ThemeParts.CreateBrush("#80FFFFFF"), InnerBorderName),
            new Setter(UIElement.VisibilityProperty, Visibility.Visible, HighlightName),
            new Setter(Shape.FillProperty, ThemeParts.CreateBrush("#40FFFFFF"), HighlightName)));
        template.Triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(ListBoxItem.IsSelectedProperty, true), new(Selector.IsSelectionActiveProperty, false)],
            new Setter(Control.BackgroundProperty, dictionary[ItemInactiveKey]),
            new Setter(Control.BorderBrushProperty, ThemeParts.CreateBrush("#FFCFCFCF"))));
        template.Triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(ListBoxItem.IsSelectedProperty, true), new(UIElement.IsMouseOverProperty, true)],
            new Setter(Control.BackgroundProperty, dictionary[ItemSelectedHoverKey]),
            new Setter(Control.BorderBrushProperty, ThemeParts.CreateBrush(SelectedBorder))));
        template.Triggers.Add(ThemeParts.CreateTrigger(UIElement.IsEnabledProperty, false, new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey))));
    }
}
