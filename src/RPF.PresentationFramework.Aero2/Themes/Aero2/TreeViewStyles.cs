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
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>The styles of the Aero2 theme dictionary for <see cref="TreeView"/> and <see cref="TreeViewItem"/>, the toggle button that expands an item and their brushes.</summary>
internal static class TreeViewStyles
{
    /// <summary>The name of the border of the template of the tree view and of its items.</summary>
    internal const string BorderName = "Bd";

    /// <summary>The name of the scroll viewer of the template of the tree view.</summary>
    internal const string ScrollViewerName = "_tv_scrollviewer_";

    /// <summary>The name of the toggle button that expands a tree view item.</summary>
    internal const string ExpanderName = "Expander";

    /// <summary>The name of the presenter of the header of a tree view item.</summary>
    internal const string HeaderPartName = "PART_Header";

    /// <summary>The name of the presenter of the items of a tree view item.</summary>
    internal const string ItemsHostName = "ItemsHost";

    /// <summary>The name of the triangle of the toggle button.</summary>
    internal const string ExpandPathName = "ExpandPath";

    /// <summary>The side of the toggle button.</summary>
    internal const double ExpanderSize = 16;

    /// <summary>The width of the column of the toggle button of an item.</summary>
    internal const double ExpanderColumnWidth = 19;

    /// <summary>The geometry of the triangle (a right angled triangle with its corner at the origin).</summary>
    private const string TriangleData = "M 0,0 L 0,6 L 6,0 Z";

    /// <summary>The number of columns the items of an item span.</summary>
    private const int SpannedColumns = 2;

    /// <summary>The padding of the border of the toggle button.</summary>
    private const double ExpanderPadding = 5;

    /// <summary>The center of the rotation of the triangle.</summary>
    private const double RotationCenter = 3;

    /// <summary>The angle of the triangle of a collapsed item.</summary>
    private const double CollapsedAngle = 135;

    /// <summary>The angle of the triangle of an expanded item.</summary>
    private const double ExpandedAngle = 180;

    /// <summary>The padding of an item.</summary>
    private const string ItemPadding = "1,0,0,0";

    /// <summary>Gets the stroke of the triangle (U+01D5).</summary>
    internal static SolidColorBrush TriangleStroke { get; } = ThemeParts.CreateBrush("#FF818181");

    /// <summary>Gets the fill of the triangle (U+01D6).</summary>
    internal static SolidColorBrush TriangleFill { get; } = ThemeParts.CreateBrush("#FFFFFFFF");

    /// <summary>Gets the stroke of the triangle under the mouse (U+01D7).</summary>
    internal static SolidColorBrush MouseOverStroke { get; } = ThemeParts.CreateBrush("#FF27C7F7");

    /// <summary>Gets the fill of the triangle under the mouse (U+01D8).</summary>
    internal static SolidColorBrush MouseOverFill { get; } = ThemeParts.CreateBrush("#FFCCEEFB");

    /// <summary>Gets the stroke of the triangle of an expanded item (U+01D9).</summary>
    internal static SolidColorBrush CheckedStroke { get; } = ThemeParts.CreateBrush("#FF262626");

    /// <summary>Gets the fill of the triangle of an expanded item (U+01DA).</summary>
    internal static SolidColorBrush CheckedFill { get; } = ThemeParts.CreateBrush("#FF595959");

    /// <summary>Gets the stroke of the triangle of an expanded item under the mouse (U+01DB).</summary>
    internal static SolidColorBrush CheckedMouseOverStroke { get; } = ThemeParts.CreateBrush("#FF1CC4F7");

    /// <summary>Gets the fill of the triangle of an expanded item under the mouse (U+01DC).</summary>
    internal static SolidColorBrush CheckedMouseOverFill { get; } = ThemeParts.CreateBrush("#FF82DFFB");

    /// <summary>Adds the brushes and the styles to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add("Ǖ", TriangleStroke);
        dictionary.Add("ǖ", TriangleFill);
        dictionary.Add("Ǘ", MouseOverStroke);
        dictionary.Add("ǘ", MouseOverFill);
        dictionary.Add("Ǚ", CheckedStroke);
        dictionary.Add("ǚ", CheckedFill);
        dictionary.Add("Ǜ", CheckedMouseOverStroke);
        dictionary.Add("ǜ", CheckedMouseOverFill);
        var triangle = ThemeParts.CreateGeometry(TriangleData);
        dictionary.Add("ǝ", triangle);
        var expander = CreateExpanderStyle(triangle);
        dictionary.Add("Ǟ", expander);
        var focusVisual = CreateFocusVisual();
        dictionary.Add("ǟ", focusVisual);
        dictionary.Add(typeof(TreeView), CreateTreeViewStyle());
        dictionary.Add(typeof(TreeViewItem), CreateItemStyle(expander, focusVisual));
    }

    /// <summary>Creates the trigger that gives a virtualizing tree view or tree view item a virtualizing stack panel as its items panel.</summary>
    /// <returns>The trigger.</returns>
    private static Trigger CreateVirtualizingTrigger()
    {
        var panel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(VirtualizingStackPanel)));
        panel.Seal();
        return ThemeParts.CreateTrigger(VirtualizingPanel.IsVirtualizingProperty, true, new Setter(ItemsControl.ItemsPanelProperty, panel));
    }

    /// <summary>Creates the focus visual of a tree view item: an empty rectangle.</summary>
    /// <returns>The style.</returns>
    private static Style CreateFocusVisual()
    {
        var template = new ControlTemplate { VisualTree = new(typeof(Rectangle)) };
        template.Seal();
        var style = new Style();
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        style.Seal();
        return style;
    }

    /// <summary>Creates the style of the toggle button that expands an item: a triangle in a border, turned while the item is expanded.</summary>
    /// <param name="triangle">The geometry of the triangle.</param>
    /// <returns>The style.</returns>
    private static Style CreateExpanderStyle(Geometry triangle)
    {
        var path = new FrameworkElementFactory(typeof(ShapePath), ExpandPathName);
        path.SetValue(Shape.FillProperty, TriangleFill);
        path.SetValue(Shape.StrokeProperty, TriangleStroke);
        path.SetValue(ShapePath.DataProperty, triangle);
        path.SetValue(UIElement.RenderTransformProperty, CreateRotation(CollapsedAngle));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(FrameworkElement.WidthProperty, ExpanderSize);
        border.SetValue(FrameworkElement.HeightProperty, ExpanderSize);
        border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        border.SetValue(Border.PaddingProperty, new Thickness(ExpanderPadding));
        border.AppendChild(path);
        var template = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border };
        template.Triggers.Add(ThemeParts.CreateTrigger(
            ToggleButton.IsCheckedProperty,
            true,
            new Setter(UIElement.RenderTransformProperty, CreateRotation(ExpandedAngle), ExpandPathName),
            new Setter(Shape.FillProperty, CheckedFill, ExpandPathName),
            new Setter(Shape.StrokeProperty, CheckedStroke, ExpandPathName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsMouseOverProperty,
            true,
            new Setter(Shape.StrokeProperty, MouseOverStroke, ExpandPathName),
            new Setter(Shape.FillProperty, MouseOverFill, ExpandPathName)));
        template.Triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(UIElement.IsMouseOverProperty, true), new(ToggleButton.IsCheckedProperty, true)],
            new Setter(Shape.StrokeProperty, CheckedMouseOverStroke, ExpandPathName),
            new Setter(Shape.FillProperty, CheckedMouseOverFill, ExpandPathName)));
        template.Seal();
        var style = new Style(typeof(ToggleButton));
        style.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, ExpanderSize));
        style.Setters.Add(new Setter(FrameworkElement.HeightProperty, ExpanderSize));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        style.Seal();
        return style;
    }

    /// <summary>Creates a rotation of the triangle of the toggle button around its center.</summary>
    /// <param name="angle">The angle in degrees.</param>
    /// <returns>The frozen transform.</returns>
    private static RotateTransform CreateRotation(double angle)
    {
        var transform = new RotateTransform(angle, RotationCenter, RotationCenter);
        transform.Freeze();
        return transform;
    }

    /// <summary>Creates the style of a tree view: its items in a scroll viewer, in a border.</summary>
    /// <returns>The style.</returns>
    private static Style CreateTreeViewStyle()
    {
        var style = new Style(typeof(TreeView));
        style.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, ListBoxStyles.SharedBorderBrush));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.ForegroundProperty, ThemeParts.ControlTextBrush));
        style.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateTreeViewTemplate()));
        style.Triggers.Add(CreateVirtualizingTrigger());
        return style;
    }

    /// <summary>Creates the template of a tree view: a border around a scroll viewer that scrolls by pixel unless the items are virtualized.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTreeViewTemplate()
    {
        var viewer = new FrameworkElementFactory(typeof(ScrollViewer), ScrollViewerName);
        ThemeParts.TemplateBind(viewer, Control.BackgroundProperty, Control.BackgroundProperty);
        viewer.SetValue(UIElement.FocusableProperty, false);
        viewer.SetValue(ScrollViewer.CanContentScrollProperty, false);
        ThemeParts.TemplateBind(viewer, ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollViewer.HorizontalScrollBarVisibilityProperty);
        ThemeParts.TemplateBind(viewer, ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollViewer.VerticalScrollBarVisibilityProperty);
        ThemeParts.TemplateBind(viewer, Control.PaddingProperty, Control.PaddingProperty);
        ThemeParts.TemplateBind(viewer, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        viewer.AppendChild(new(typeof(ItemsPresenter)));
        var border = new FrameworkElementFactory(typeof(Border), BorderName);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border.AppendChild(viewer);
        var template = new ControlTemplate(typeof(TreeView)) { VisualTree = border };
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsEnabledProperty,
            false,
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), BorderName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            VirtualizingPanel.IsVirtualizingProperty,
            true,
            new Setter(ScrollViewer.CanContentScrollProperty, true, ScrollViewerName)));
        return template;
    }

    /// <summary>Creates the style of a tree view item: the toggle button, the header and the items, in a grid.</summary>
    /// <param name="expander">The style of the toggle button.</param>
    /// <param name="focusVisual">The focus visual style.</param>
    /// <returns>The style.</returns>
    private static Style CreateItemStyle(Style expander, Style focusVisual)
    {
        var style = new Style(typeof(TreeViewItem));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(
            Control.HorizontalContentAlignmentProperty,
            ThemeParts.CreateAncestorBinding(typeof(ItemsControl), Control.HorizontalContentAlignmentProperty)));
        style.Setters.Add(new Setter(
            Control.VerticalContentAlignmentProperty,
            ThemeParts.CreateAncestorBinding(typeof(ItemsControl), Control.VerticalContentAlignmentProperty)));
        style.Setters.Add(new Setter(Control.PaddingProperty, ThemeParts.ParseThickness(ItemPadding)));
        style.Setters.Add(new Setter(Control.ForegroundProperty, ThemeParts.ControlTextBrush));
        style.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, focusVisual));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateItemTemplate(expander)));
        style.Triggers.Add(CreateVirtualizingTrigger());
        return style;
    }

    /// <summary>Creates the template of a tree view item.</summary>
    /// <param name="expander">The style of the toggle button.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateItemTemplate(Style expander)
    {
        var grid = new FrameworkElementFactory(typeof(Grid));
        var toggle = CreateToggle(expander);
        var header = CreateHeader();
        var items = new FrameworkElementFactory(typeof(ItemsPresenter), ItemsHostName);
        items.SetValue(Grid.RowProperty, 1);
        items.SetValue(Grid.ColumnProperty, 1);
        items.SetValue(Grid.ColumnSpanProperty, SpannedColumns);
        AddDefinitions(grid);
        grid.AppendChild(toggle);
        grid.AppendChild(header);
        grid.AppendChild(items);
        var template = new ControlTemplate(typeof(TreeViewItem)) { VisualTree = grid };
        template.Triggers.Add(ThemeParts.CreateTrigger(
            TreeViewItem.IsExpandedProperty,
            false,
            new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, ItemsHostName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            ItemsControl.HasItemsProperty,
            false,
            new Setter(UIElement.VisibilityProperty, Visibility.Hidden, ExpanderName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            TreeViewItem.IsSelectedProperty,
            true,
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), BorderName),
            new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey))));
        template.Triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(TreeViewItem.IsSelectedProperty, true), new(TreeViewItem.IsSelectionActiveProperty, false)],
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightBrushKey), BorderName),
            new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightTextBrushKey))));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsEnabledProperty,
            false,
            new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey))));
        return template;
    }

    /// <summary>Adds the three columns and two rows of the grid of an item.</summary>
    /// <param name="grid">The factory of the grid.</param>
    private static void AddDefinitions(FrameworkElementFactory grid)
    {
        var first = new FrameworkElementFactory(typeof(ColumnDefinition));
        first.SetValue(ColumnDefinition.MinWidthProperty, ExpanderColumnWidth);
        first.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        var second = new FrameworkElementFactory(typeof(ColumnDefinition));
        second.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        var third = new FrameworkElementFactory(typeof(ColumnDefinition));
        third.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        grid.AppendChild(first);
        grid.AppendChild(second);
        grid.AppendChild(third);
        var row = new FrameworkElementFactory(typeof(RowDefinition));
        row.SetValue(RowDefinition.HeightProperty, GridLength.Auto);
        grid.AppendChild(row);
        grid.AppendChild(new(typeof(RowDefinition)));
    }

    /// <summary>Creates the toggle button that expands the item, which follows <see cref="TreeViewItem.IsExpanded"/> of the item.</summary>
    /// <param name="expander">The style of the toggle button.</param>
    /// <returns>The factory of the toggle button.</returns>
    private static FrameworkElementFactory CreateToggle(Style expander)
    {
        var toggle = new FrameworkElementFactory(typeof(ToggleButton), ExpanderName);
        toggle.SetValue(FrameworkElement.StyleProperty, expander);
        toggle.SetBinding(ToggleButton.IsCheckedProperty, new Binding { RelativeSource = RelativeSource.TemplatedParent, Path = new(TreeViewItem.IsExpandedProperty) });
        toggle.SetValue(ButtonBase.ClickModeProperty, ClickMode.Press);
        return toggle;
    }

    /// <summary>Creates the border of the header, which holds the presenter of the header.</summary>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateHeader()
    {
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter), HeaderPartName);
        presenter.SetValue(ContentPresenter.ContentSourceProperty, nameof(HeaderedItemsControl.Header));
        ThemeParts.TemplateBind(presenter, FrameworkElement.HorizontalAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        ThemeParts.TemplateBind(presenter, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        var border = new FrameworkElementFactory(typeof(Border), BorderName);
        border.SetValue(Grid.ColumnProperty, 1);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(border, Border.PaddingProperty, Control.PaddingProperty);
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border.AppendChild(presenter);
        return border;
    }
}
