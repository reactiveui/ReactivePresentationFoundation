// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>
/// The style of the Aero2 theme dictionary for a <see cref="Menu"/> in a <see cref="ToolBar"/>. The menu has the separator style and the
/// menu item style of the tool bar as its own resources, and the menu item style has a template for each role of an item.
/// </summary>
internal static class ToolBarMenuStyles
{
    /// <summary>The name of the border of a menu item.</summary>
    private const string BorderName = "Border";

    /// <summary>The name of the dock panel of the template of a header of the menu.</summary>
    private const string HeaderName = "Header";

    /// <summary>The name of the group of the sizes of the icon columns of the items of a submenu.</summary>
    private const string IconColumnGroup = "MenuItemIconColumnGroup";

    /// <summary>The name of the group of the sizes of the gesture columns of the items of a submenu.</summary>
    private const string GestureColumnGroup = "MenuItemIGTColumnGroup";

    /// <summary>The thickness of the strokes of the check mark.</summary>
    private const double CheckThickness = 1.2;

    /// <summary>The minimum width of the icon column of a submenu.</summary>
    private const double IconColumnMinimum = 24;

    /// <summary>The margin of the icon and the check mark of a top level item.</summary>
    private const string TopLevelIconMargin = "4,0,6,0";

    /// <summary>The padding of the item of a top level header.</summary>
    private const string TopLevelHeaderPadding = "6,2,7,2";

    /// <summary>The padding of an item of the menu bar.</summary>
    private const string TopLevelItemPadding = "7,1,8,2";

    /// <summary>The padding of an item of a submenu.</summary>
    private const string SubmenuPadding = "8,3,8,3";

    /// <summary>The number of columns of the template of a submenu item.</summary>
    private const int SubmenuColumns = 4;

    /// <summary>The column of the header of a submenu item.</summary>
    private const int HeaderColumn = 1;

    /// <summary>The column of the gesture of a submenu item.</summary>
    private const int GestureColumn = 2;

    /// <summary>The column of the arrow of a submenu header.</summary>
    private const int ArrowColumn = 3;

    /// <summary>The number of columns that the items presenter of a submenu spans.</summary>
    private const int SpannedColumns = 2;

    /// <summary>The width of the column of the arrow of a submenu header.</summary>
    private const double ArrowColumnWidth = 14;

    /// <summary>The size of the box of the check mark of a submenu item.</summary>
    private const double CheckBoxSize = 20;

    /// <summary>Adds the style to the theme dictionary, with the key of the tool bar.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary) => dictionary.Add(ToolBar.MenuStyleKey, CreateMenuStyle(dictionary));

    /// <summary>Creates the style of a menu of a tool bar.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The style.</returns>
    private static Style CreateMenuStyle(ResourceDictionary dictionary)
    {
        var style = new Style(typeof(Menu));
        MenuStyles.AddFontSetters(style);
        style.Setters.Add(new Setter(Control.ForegroundProperty, ToolBarStyles.System(SystemColors.MenuTextBrushKey)));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Continue));
        var items = new FrameworkElementFactory(typeof(ItemsPresenter));
        ThemeParts.TemplateBind(items, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        var border = ThemeParts.CreateContentBorder();
        border.AppendChild(items);
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(Menu)) { VisualTree = border }));
        style.Resources.Add(MenuItem.SeparatorStyleKey, CreateSeparatorStyle(dictionary));
        style.Resources.Add(typeof(MenuItem), CreateItemStyle(dictionary));
        style.Seal();
        return style;
    }

    /// <summary>Creates the style of the separators between menu items: a line that starts after the column of the icons.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The style.</returns>
    private static Style CreateSeparatorStyle(ResourceDictionary dictionary)
    {
        var style = new Style(typeof(Separator));
        style.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style.Setters.Add(new Setter(Control.BackgroundProperty, dictionary[ToolBarStyles.SeparatorKey]));
        style.Setters.Add(new Setter(FrameworkElement.HeightProperty, 1.0));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(0, 1, 0, 0)));
        var line = new FrameworkElementFactory(typeof(Border));
        line.SetValue(Grid.ColumnProperty, 1);
        line.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("8,0,0,0"));
        ThemeParts.TemplateBind(line, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(line, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(line, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid.AppendChild(CreateIconColumn());
        grid.AppendChild(CreateStarColumn());
        grid.AppendChild(line);
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(Separator)) { VisualTree = grid }));
        style.Seal();
        return style;
    }

    /// <summary>Creates the style of a menu item, which gives an item of each role its template.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The style.</returns>
    private static Style CreateItemStyle(ResourceDictionary dictionary)
    {
        var style = new Style(typeof(MenuItem));
        style.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, ThemeParts.CreateAncestorBinding(typeof(ItemsControl), Control.HorizontalContentAlignmentProperty)));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, ThemeParts.CreateAncestorBinding(typeof(ItemsControl), Control.VerticalContentAlignmentProperty)));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.ForegroundProperty, ToolBarStyles.System(SystemColors.MenuTextBrushKey)));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(0, 1, 0, 0)));
        style.Setters.Add(new Setter(Control.PaddingProperty, ThemeParts.ParseThickness(SubmenuPadding)));
        style.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Top));
        style.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateSubmenuItemTemplate(dictionary)));
        style.Triggers.Add(ThemeParts.CreateTrigger(
            MenuItem.RoleProperty,
            MenuItemRole.TopLevelHeader,
            new Setter(Control.PaddingProperty, ThemeParts.ParseThickness(TopLevelHeaderPadding)),
            new Setter(Grid.IsSharedSizeScopeProperty, true),
            new Setter(Control.TemplateProperty, CreateTopLevelHeaderTemplate(dictionary))));
        style.Triggers.Add(ThemeParts.CreateTrigger(
            MenuItem.RoleProperty,
            MenuItemRole.TopLevelItem,
            new Setter(FrameworkElement.MarginProperty, new Thickness(0, 1, 0, 1)),
            new Setter(Control.PaddingProperty, ThemeParts.ParseThickness(TopLevelItemPadding)),
            new Setter(Control.TemplateProperty, CreateTopLevelItemTemplate(dictionary))));
        style.Triggers.Add(ThemeParts.CreateTrigger(
            MenuItem.RoleProperty,
            MenuItemRole.SubmenuHeader,
            new Setter(DockPanel.DockProperty, Dock.Top),
            new Setter(Control.PaddingProperty, ThemeParts.ParseThickness(SubmenuPadding)),
            new Setter(Grid.IsSharedSizeScopeProperty, true),
            new Setter(Control.TemplateProperty, CreateSubmenuHeaderTemplate(dictionary))));
        return style;
    }

    /// <summary>Creates the column of the icons of a submenu, which has the same width in every item of the submenu.</summary>
    /// <returns>The factory of the column.</returns>
    private static FrameworkElementFactory CreateIconColumn()
    {
        var column = new FrameworkElementFactory(typeof(ColumnDefinition));
        column.SetValue(ColumnDefinition.MinWidthProperty, IconColumnMinimum);
        column.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        column.SetValue(DefinitionBase.SharedSizeGroupProperty, IconColumnGroup);
        return column;
    }

    /// <summary>Creates a column that takes the remaining width.</summary>
    /// <returns>The factory of the column.</returns>
    private static FrameworkElementFactory CreateStarColumn()
    {
        var column = new FrameworkElementFactory(typeof(ColumnDefinition));
        column.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        return column;
    }

    /// <summary>Creates the presenter of the icon of an item.</summary>
    /// <param name="margin">The margin of the presenter, in XAML notation.</param>
    /// <returns>The factory of the presenter.</returns>
    private static FrameworkElementFactory CreateIcon(string margin)
    {
        var icon = new FrameworkElementFactory(typeof(ContentPresenter), MenuItemStyles.IconName);
        icon.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(margin));
        icon.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        icon.SetValue(ContentPresenter.ContentSourceProperty, "Icon");
        ThemeParts.TemplateBind(icon, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        return icon;
    }

    /// <summary>Creates the presenter of the header of an item.</summary>
    /// <param name="inGrid">Whether the presenter is in the second column of the grid of a submenu item.</param>
    /// <returns>The factory of the presenter.</returns>
    private static FrameworkElementFactory CreateHeaderPresenter(bool inGrid)
    {
        var header = new FrameworkElementFactory(typeof(ContentPresenter));
        if (inGrid)
        {
            header.SetValue(Grid.ColumnProperty, HeaderColumn);
        }

        header.SetValue(ContentPresenter.ContentSourceProperty, "Header");
        ThemeParts.TemplateBind(header, FrameworkElement.MarginProperty, Control.PaddingProperty);
        header.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        ThemeParts.TemplateBind(header, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        return header;
    }

    /// <summary>Creates the check mark that a top level item shows in place of its icon while it is checked.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the geometry.</param>
    /// <returns>The factory of the path.</returns>
    private static FrameworkElementFactory CreateTopLevelGlyph(ResourceDictionary dictionary)
    {
        var glyph = new FrameworkElementFactory(typeof(ShapePath), MenuItemStyles.GlyphPanelName);
        glyph.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(TopLevelIconMargin));
        glyph.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        glyph.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        glyph.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        ThemeParts.TemplateBind(glyph, Shape.StrokeProperty, Control.ForegroundProperty);
        glyph.SetValue(Shape.StrokeThicknessProperty, CheckThickness);
        glyph.SetValue(ShapePath.DataProperty, dictionary[ToolBarStyles.CheckKey]);
        return glyph;
    }

    /// <summary>Creates the box with the check mark of a submenu item.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and the geometry.</param>
    /// <param name="margin">The margin of the box, in XAML notation.</param>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateGlyphBox(ResourceDictionary dictionary, string margin)
    {
        var mark = new FrameworkElementFactory(typeof(ShapePath));
        mark.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        mark.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        mark.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        ThemeParts.TemplateBind(mark, Shape.StrokeProperty, Control.ForegroundProperty);
        mark.SetValue(Shape.StrokeThicknessProperty, CheckThickness);
        mark.SetValue(ShapePath.DataProperty, dictionary[ToolBarStyles.CheckKey]);
        var box = new FrameworkElementFactory(typeof(Border), MenuItemStyles.GlyphPanelName);
        box.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(margin));
        box.SetValue(FrameworkElement.WidthProperty, CheckBoxSize);
        box.SetValue(FrameworkElement.HeightProperty, CheckBoxSize);
        box.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        box.SetValue(Border.BorderBrushProperty, dictionary[ToolBarStyles.HoverBorderKey]);
        box.SetValue(Border.BackgroundProperty, dictionary[ToolBarStyles.GlyphBackgroundKey]);
        box.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        box.AppendChild(mark);
        return box;
    }

    /// <summary>Creates the grid of the template of a submenu item or header: the border, the icon, the check box and the header.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and the geometry.</param>
    /// <param name="iconMargin">The margin of the icon, in XAML notation.</param>
    /// <returns>The factory of the grid.</returns>
    private static FrameworkElementFactory CreateSubmenuGrid(ResourceDictionary dictionary, string iconMargin)
    {
        var gesture = new FrameworkElementFactory(typeof(ColumnDefinition));
        gesture.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        gesture.SetValue(DefinitionBase.SharedSizeGroupProperty, GestureColumnGroup);
        var arrow = new FrameworkElementFactory(typeof(ColumnDefinition));
        arrow.SetValue(ColumnDefinition.WidthProperty, new GridLength(ArrowColumnWidth));
        var border = new FrameworkElementFactory(typeof(Border), BorderName);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        border.SetValue(Grid.ColumnSpanProperty, SubmenuColumns);
        border.SetValue(FrameworkElement.MarginProperty, new Thickness(1, 0, 1, 0));
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.SetValue(Panel.BackgroundProperty, Brushes.Transparent);
        grid.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid.AppendChild(CreateIconColumn());
        grid.AppendChild(CreateStarColumn());
        grid.AppendChild(gesture);
        grid.AppendChild(arrow);
        grid.AppendChild(border);
        grid.AppendChild(CreateIcon(iconMargin));
        grid.AppendChild(CreateGlyphBox(dictionary, "0,1"));
        grid.AppendChild(CreateHeaderPresenter(true));
        return grid;
    }

    /// <summary>Creates the trigger that highlights an item.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <param name="glyph">Whether the box of the check mark is highlighted too.</param>
    /// <returns>The trigger.</returns>
    private static Trigger CreateHighlightTrigger(ResourceDictionary dictionary, bool glyph)
    {
        var trigger = ThemeParts.CreateTrigger(
            MenuItem.IsHighlightedProperty,
            true,
            new Setter(Border.BorderBrushProperty, dictionary[ToolBarStyles.HoverBorderKey], BorderName),
            new Setter(Border.BackgroundProperty, dictionary[ToolBarStyles.HoverBackgroundKey], BorderName));
        if (glyph)
        {
            trigger.Setters.Add(new Setter(Border.BorderBrushProperty, dictionary[ToolBarStyles.PressedBorderKey], MenuItemStyles.GlyphPanelName));
            trigger.Setters.Add(new Setter(Border.BackgroundProperty, dictionary[ToolBarStyles.GlyphHighlightKey], MenuItemStyles.GlyphPanelName));
        }

        return trigger;
    }

    /// <summary>Creates the trigger that grays the foreground of a disabled item.</summary>
    /// <returns>The trigger.</returns>
    private static Trigger CreateDisabledTrigger() =>
        ThemeParts.CreateTrigger(UIElement.IsEnabledProperty, false, new Setter(Control.ForegroundProperty, ToolBarStyles.System(SystemColors.GrayTextBrushKey)));

    /// <summary>Creates the border that is the root of the template of a top level item or header.</summary>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateTopLevelBorder()
    {
        var border = new FrameworkElementFactory(typeof(Border), BorderName);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        return border;
    }

    /// <summary>Creates the template of an item of a submenu.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateSubmenuItemTemplate(ResourceDictionary dictionary)
    {
        var grid = CreateSubmenuGrid(dictionary, "0");
        var gesture = new FrameworkElementFactory(typeof(TextBlock));
        gesture.SetValue(Grid.ColumnProperty, GestureColumn);
        ThemeParts.TemplateBind(gesture, TextBlock.TextProperty, MenuItem.InputGestureTextProperty);
        gesture.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("4,3,2,3"));
        gesture.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        grid.AppendChild(gesture);
        var template = new ControlTemplate(typeof(MenuItem)) { VisualTree = grid };
        template.Triggers.Add(MenuItemParts.CreateNoIconTrigger());
        template.Triggers.Add(MenuItemParts.CreateCheckedTrigger());
        template.Triggers.Add(CreateHighlightTrigger(dictionary, true));
        template.Triggers.Add(CreateDisabledTrigger());
        template.Seal();
        return template;
    }

    /// <summary>Creates the template of a top level item: a border around an icon, a check mark and the header.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and the geometry.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTopLevelItemTemplate(ResourceDictionary dictionary)
    {
        var dock = new FrameworkElementFactory(typeof(DockPanel));
        dock.AppendChild(CreateIcon(TopLevelIconMargin));
        dock.AppendChild(CreateTopLevelGlyph(dictionary));
        dock.AppendChild(CreateHeaderPresenter(false));
        var border = CreateTopLevelBorder();
        border.AppendChild(dock);
        var template = new ControlTemplate(typeof(MenuItem)) { VisualTree = border };
        template.Triggers.Add(MenuItemParts.CreateNoIconTrigger());
        template.Triggers.Add(MenuItemParts.CreateCheckedTrigger());
        template.Triggers.Add(CreateHighlightTrigger(dictionary, false));
        template.Triggers.Add(CreateDisabledTrigger());
        template.Seal();
        return template;
    }

    /// <summary>Creates the template of a top level header: that of a top level item, and a popup that shows the submenu below it.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and the geometry.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTopLevelHeaderTemplate(ResourceDictionary dictionary)
    {
        var dock = new FrameworkElementFactory(typeof(DockPanel), HeaderName);
        dock.AppendChild(CreateIcon(TopLevelIconMargin));
        dock.AppendChild(CreateTopLevelGlyph(dictionary));
        dock.AppendChild(CreateHeaderPresenter(false));
        var popup = CreatePopup(dictionary, PlacementMode.Bottom, true);
        popup.SetValue(Popup.HorizontalOffsetProperty, -1.0);
        dock.AppendChild(popup);
        var border = CreateTopLevelBorder();
        border.AppendChild(dock);
        var template = new ControlTemplate(typeof(MenuItem)) { VisualTree = border };
        template.Triggers.Add(MenuItemParts.CreateSuspendedAnimationTrigger());
        template.Triggers.Add(MenuItemParts.CreateNoIconTrigger());
        template.Triggers.Add(MenuItemParts.CreateCheckedTrigger());
        template.Triggers.Add(CreateHighlightTrigger(dictionary, false));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            MenuItem.IsSubmenuOpenProperty,
            true,
            new Setter(Border.BorderBrushProperty, dictionary[ToolBarStyles.PopupBorderKey], BorderName),
            new Setter(Border.BackgroundProperty, dictionary[ToolBarStyles.OpenHeaderBackgroundKey], BorderName)));
        template.Triggers.Add(ToolBarStyles.CreateShadowTrigger(MenuItemStyles.PopupName));
        template.Triggers.Add(CreateDisabledTrigger());
        template.Triggers.Add(MenuStyles.CreateScrollingTrigger(MenuItemStyles.SubMenuScrollViewerName));
        template.Seal();
        return template;
    }

    /// <summary>Creates the template of a submenu header: that of a submenu item, an arrow, and a popup that shows the submenu beside it.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and the geometry.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateSubmenuHeaderTemplate(ResourceDictionary dictionary)
    {
        var grid = CreateSubmenuGrid(dictionary, "3");
        var arrow = new FrameworkElementFactory(typeof(ShapePath));
        arrow.SetValue(Grid.ColumnProperty, ArrowColumn);
        arrow.SetValue(DockPanel.DockProperty, Dock.Right);
        arrow.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        arrow.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(TopLevelIconMargin));
        ThemeParts.TemplateBind(arrow, Shape.FillProperty, Control.ForegroundProperty);
        arrow.SetValue(ShapePath.DataProperty, dictionary[MenuStyles.ArrowKey]);
        grid.AppendChild(arrow);
        grid.AppendChild(CreatePopup(dictionary, PlacementMode.Right, false));
        var template = new ControlTemplate(typeof(MenuItem)) { VisualTree = grid };
        template.Triggers.Add(MenuItemParts.CreateSuspendedAnimationTrigger());
        template.Triggers.Add(MenuItemParts.CreateNoIconTrigger());
        template.Triggers.Add(MenuItemParts.CreateCheckedTrigger());
        template.Triggers.Add(CreateHighlightTrigger(dictionary, true));
        template.Triggers.Add(ToolBarStyles.CreateShadowTrigger(MenuItemStyles.PopupName));
        template.Triggers.Add(CreateDisabledTrigger());
        template.Triggers.Add(MenuStyles.CreateScrollingTrigger(MenuItemStyles.SubMenuScrollViewerName));
        template.Seal();
        return template;
    }

    /// <summary>Creates the popup that shows the submenu of a header: a shadow around a border around a scroll viewer around the items.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <param name="placement">Where the popup is placed.</param>
    /// <param name="belowHeader">Whether the popup is the one of a top level header, which covers the border of the header with a line.</param>
    /// <returns>The factory of the popup.</returns>
    private static FrameworkElementFactory CreatePopup(ResourceDictionary dictionary, PlacementMode placement, bool belowHeader)
    {
        var items = new FrameworkElementFactory(typeof(ItemsPresenter), MenuItemStyles.ItemsPresenterName);
        items.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        items.SetValue(Grid.ColumnSpanProperty, SpannedColumns);
        items.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        items.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 0, 1));
        ThemeParts.TemplateBind(items, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        var strip = new FrameworkElementFactory(typeof(Rectangle));
        strip.SetValue(Shape.FillProperty, dictionary[ToolBarStyles.VerticalBackgroundKey]);
        strip.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 1, 0, 1));
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        if (belowHeader)
        {
            grid.SetValue(Grid.IsSharedSizeScopeProperty, true);
        }

        grid.AppendChild(CreateIconColumn());
        grid.AppendChild(CreateStarColumn());
        grid.AppendChild(MenuStyles.CreateOpaqueCanvas(MenuItemStyles.SubMenuBorderName));
        grid.AppendChild(strip);
        grid.AppendChild(items);
        var viewer = new FrameworkElementFactory(typeof(ScrollViewer), MenuItemStyles.SubMenuScrollViewerName);
        viewer.SetResourceReference(FrameworkElement.StyleProperty, MenuStyles.ScrollViewerKey);
        viewer.AppendChild(grid);
        var border = new FrameworkElementFactory(typeof(Border), MenuItemStyles.SubMenuBorderName);
        border.SetValue(Border.BackgroundProperty, dictionary[ToolBarStyles.PopupBackgroundKey]);
        border.SetValue(Border.BorderBrushProperty, dictionary[ToolBarStyles.PopupBorderKey]);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        if (belowHeader)
        {
            // The line hides the border of the header where the popup touches it.
            var cover = new FrameworkElementFactory(typeof(Rectangle));
            cover.SetValue(Shape.FillProperty, dictionary[ToolBarStyles.PopupBackgroundKey]);
            cover.SetValue(FrameworkElement.MarginProperty, new Thickness(0, -1, 0, 0));
            cover.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
            cover.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            cover.SetValue(FrameworkElement.HeightProperty, 1.0);
            cover.SetBinding(FrameworkElement.WidthProperty, MenuStyles.CreateElementBinding(HeaderName, FrameworkElement.ActualWidthProperty));
            var stack = new FrameworkElementFactory(typeof(Grid));
            stack.AppendChild(cover);
            stack.AppendChild(viewer);
            border.AppendChild(stack);
        }
        else
        {
            border.SetValue(Grid.IsSharedSizeScopeProperty, true);
            border.AppendChild(viewer);
        }

        var shadow = new FrameworkElementFactory(typeof(SystemDropShadowChrome), ToolBarStyles.ShadowName);
        shadow.SetValue(SystemDropShadowChrome.ColorProperty, Colors.Transparent);
        shadow.AppendChild(border);

        // The sources bind IsOpen of the popup to IsSubmenuOpen of the menu item. The menu item of this assembly opens and closes the popup itself.
        var popup = new FrameworkElementFactory(typeof(Popup), MenuItemStyles.PopupName);
        popup.SetValue(Popup.PlacementProperty, placement);
        popup.SetValue(UIElement.FocusableProperty, false);
        popup.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        popup.SetValue(Popup.AllowsTransparencyProperty, true);
        popup.AppendChild(shadow);
        return popup;
    }
}
