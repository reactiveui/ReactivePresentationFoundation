// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>Builds the parts and the triggers that the templates of the menu item roles of the Aero2 theme share.</summary>
internal static class MenuItemParts
{
    /// <summary>The padding of the border of a submenu.</summary>
    private const double SubmenuPadding = 2;

    /// <summary>The size of the icon.</summary>
    private const double IconSize = 16;

    /// <summary>The margin of the icon of a top level item.</summary>
    private const double IconMargin = 3;

    /// <summary>The minimum width of the icon column of a submenu item.</summary>
    private const double IconColumnMinimum = 22;

    /// <summary>The width of the column that holds the space between the icon and the header.</summary>
    private const double SpaceColumn = 13;

    /// <summary>The width of the gap before the gesture.</summary>
    private const double GestureGap = 30;

    /// <summary>The width of the column of the arrow.</summary>
    private const double ArrowColumn = 20;

    /// <summary>The opacity of the gesture text.</summary>
    private const double GestureOpacity = 0.7;

    /// <summary>The height of the check mark.</summary>
    private const double CheckHeight = 11;

    /// <summary>The margin of the vertical line of a submenu.</summary>
    private const string SubmenuLineMargin = "29,2,0,2";

    /// <summary>The name of the group of the sizes of the icon columns of the items of a submenu.</summary>
    private const string IconColumnGroup = "MenuItemIconColumnGroup";

    /// <summary>The name of the group of the sizes of the gesture columns of the items of a submenu.</summary>
    private const string GestureColumnGroup = "MenuItemIGTColumnGroup";

    /// <summary>The column of the header of a submenu item.</summary>
    private const int HeaderColumn = 2;

    /// <summary>The column of the gesture of a submenu item.</summary>
    private const int GestureColumn = 4;

    /// <summary>Creates the border that is the root of the templates of the roles.</summary>
    /// <returns>The factory of the border.</returns>
    internal static FrameworkElementFactory CreateRootBorder()
    {
        var border = new FrameworkElementFactory(typeof(Border), MenuItemStyles.TemplateRootName);
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        return border;
    }

    /// <summary>Creates a column whose width is the width of its content.</summary>
    /// <returns>The factory of the column.</returns>
    internal static FrameworkElementFactory CreateAutoColumn()
    {
        var column = new FrameworkElementFactory(typeof(ColumnDefinition));
        column.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        return column;
    }

    /// <summary>Creates the presenter of the icon of an item.</summary>
    /// <returns>The factory of the presenter.</returns>
    internal static FrameworkElementFactory CreateIconPresenter()
    {
        var icon = new FrameworkElementFactory(typeof(ContentPresenter), MenuItemStyles.IconName);
        icon.SetValue(ContentPresenter.ContentSourceProperty, "Icon");
        ThemeParts.TemplateBind(icon, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        icon.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        icon.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        icon.SetValue(FrameworkElement.WidthProperty, IconSize);
        icon.SetValue(FrameworkElement.HeightProperty, IconSize);
        icon.SetValue(FrameworkElement.MarginProperty, new Thickness(IconMargin));
        return icon;
    }

    /// <summary>Creates the check mark of a top level item, which is shown in place of the icon while the item is checked.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and the geometries.</param>
    /// <param name="header">Whether the item is a header, whose check mark takes the text color of the menu.</param>
    /// <returns>The factory of the check mark.</returns>
    internal static FrameworkElementFactory CreateTopLevelGlyph(ResourceDictionary dictionary, bool header)
    {
        var glyph = new FrameworkElementFactory(typeof(ShapePath), MenuItemStyles.GlyphPanelName);
        glyph.SetValue(ShapePath.DataProperty, dictionary[MenuStyles.CheckKey]);
        glyph.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        glyph.SetValue(FrameworkElement.MarginProperty, new Thickness(IconMargin));
        glyph.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        glyph.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        if (header)
        {
            ThemeParts.TemplateBind(glyph, Shape.FillProperty, Control.ForegroundProperty);
        }
        else
        {
            glyph.SetValue(Shape.FillProperty, dictionary[MenuStyles.ForegroundKey]);
        }

        return glyph;
    }

    /// <summary>Creates the presenter of the header of a top level item.</summary>
    /// <returns>The factory of the presenter.</returns>
    internal static FrameworkElementFactory CreateTopLevelHeaderPresenter()
    {
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(Grid.ColumnProperty, 1);
        presenter.SetValue(ContentPresenter.ContentSourceProperty, "Header");
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        ThemeParts.TemplateBind(presenter, FrameworkElement.MarginProperty, Control.PaddingProperty);
        ThemeParts.TemplateBind(presenter, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        return presenter;
    }

    /// <summary>Creates the grid of the icon, the check mark and the header of a top level item.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and the geometries.</param>
    /// <param name="header">Whether the item is a header.</param>
    /// <returns>The factory of the grid.</returns>
    internal static FrameworkElementFactory CreateTopLevelGrid(ResourceDictionary dictionary, bool header)
    {
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid.AppendChild(CreateAutoColumn());
        grid.AppendChild(CreateAutoColumn());
        grid.AppendChild(CreateIconPresenter());
        grid.AppendChild(CreateTopLevelGlyph(dictionary, header));
        grid.AppendChild(CreateTopLevelHeaderPresenter());
        return grid;
    }

    /// <summary>Creates the grid of the columns of a submenu item: the icon, the check mark, the header, the gesture and the arrow.</summary>
    /// <returns>The factory of the grid.</returns>
    internal static FrameworkElementFactory CreateSubmenuGrid()
    {
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.SetValue(FrameworkElement.MarginProperty, new Thickness(-1));
        var icon = CreateAutoColumn();
        icon.SetValue(ColumnDefinition.MinWidthProperty, IconColumnMinimum);
        icon.SetValue(DefinitionBase.SharedSizeGroupProperty, IconColumnGroup);
        grid.AppendChild(icon);
        grid.AppendChild(CreateFixedColumn(SpaceColumn));
        var header = new FrameworkElementFactory(typeof(ColumnDefinition));
        header.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        grid.AppendChild(header);
        grid.AppendChild(CreateFixedColumn(GestureGap));
        var gesture = CreateAutoColumn();
        gesture.SetValue(DefinitionBase.SharedSizeGroupProperty, GestureColumnGroup);
        grid.AppendChild(gesture);
        grid.AppendChild(CreateFixedColumn(ArrowColumn));
        return grid;
    }

    /// <summary>Creates a column of a width in pixels.</summary>
    /// <param name="width">The width.</param>
    /// <returns>The factory of the column.</returns>
    internal static FrameworkElementFactory CreateFixedColumn(double width)
    {
        var column = new FrameworkElementFactory(typeof(ColumnDefinition));
        column.SetValue(ColumnDefinition.WidthProperty, new GridLength(width));
        return column;
    }

    /// <summary>Creates the check mark that a submenu item shows inside a box.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and the geometries.</param>
    /// <param name="width">The width of the check mark.</param>
    /// <returns>The factory of the check mark.</returns>
    internal static FrameworkElementFactory CreateGlyph(ResourceDictionary dictionary, double width)
    {
        var glyph = new FrameworkElementFactory(typeof(ShapePath), MenuItemStyles.GlyphName);
        glyph.SetValue(ShapePath.DataProperty, dictionary[MenuStyles.CheckKey]);
        glyph.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        glyph.SetValue(FrameworkElement.HeightProperty, CheckHeight);
        glyph.SetValue(FrameworkElement.WidthProperty, width);
        glyph.SetValue(Shape.FillProperty, dictionary[MenuStyles.ForegroundKey]);
        return glyph;
    }

    /// <summary>Creates the presenter of the header of a submenu item.</summary>
    /// <param name="name">The name of the presenter, or null.</param>
    /// <returns>The factory of the presenter.</returns>
    internal static FrameworkElementFactory CreateSubmenuHeaderPresenter(string? name)
    {
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter), name);
        presenter.SetValue(Grid.ColumnProperty, HeaderColumn);
        presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        presenter.SetValue(ContentPresenter.ContentSourceProperty, "Header");
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        ThemeParts.TemplateBind(presenter, FrameworkElement.MarginProperty, Control.PaddingProperty);
        ThemeParts.TemplateBind(presenter, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        return presenter;
    }

    /// <summary>Creates the text of the keyboard gesture of a submenu item.</summary>
    /// <param name="name">The name of the text, or null.</param>
    /// <returns>The factory of the text.</returns>
    internal static FrameworkElementFactory CreateGestureText(string? name)
    {
        var text = new FrameworkElementFactory(typeof(TextBlock), name);
        text.SetValue(Grid.ColumnProperty, GestureColumn);
        ThemeParts.TemplateBind(text, TextBlock.TextProperty, MenuItem.InputGestureTextProperty);
        ThemeParts.TemplateBind(text, FrameworkElement.MarginProperty, Control.PaddingProperty);
        text.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        text.SetValue(UIElement.OpacityProperty, GestureOpacity);
        return text;
    }

    /// <summary>Creates the popup that shows the submenu: a border around a scroll viewer around the items.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <param name="placement">Where the popup is placed.</param>
    /// <param name="lineFill">The brush, or the reference to a resource, of the vertical line that ends the column of the icons.</param>
    /// <returns>The factory of the popup.</returns>
    internal static FrameworkElementFactory CreatePopup(ResourceDictionary dictionary, PlacementMode placement, object lineFill)
    {
        var items = new FrameworkElementFactory(typeof(ItemsPresenter), MenuItemStyles.ItemsPresenterName);
        items.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        items.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        items.SetValue(Grid.IsSharedSizeScopeProperty, true);
        ThemeParts.TemplateBind(items, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        var line = new FrameworkElementFactory(typeof(Rectangle));
        line.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        line.SetValue(FrameworkElement.WidthProperty, 1.0);
        line.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(SubmenuLineMargin));
        line.SetValue(Shape.FillProperty, lineFill);
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        grid.AppendChild(MenuStyles.CreateOpaqueCanvas(MenuItemStyles.SubMenuBorderName));
        grid.AppendChild(line);
        grid.AppendChild(items);
        var viewer = new FrameworkElementFactory(typeof(ScrollViewer), MenuItemStyles.SubMenuScrollViewerName);
        viewer.SetResourceReference(FrameworkElement.StyleProperty, MenuStyles.ScrollViewerKey);
        viewer.AppendChild(grid);
        var border = new FrameworkElementFactory(typeof(Border), MenuItemStyles.SubMenuBorderName);
        border.SetValue(Border.BackgroundProperty, dictionary[MenuStyles.BackgroundKey]);
        border.SetValue(Border.BorderBrushProperty, dictionary[MenuStyles.SubmenuBorderKey]);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        border.SetValue(Border.PaddingProperty, new Thickness(SubmenuPadding));
        border.AppendChild(viewer);
        var popup = new FrameworkElementFactory(typeof(Popup), MenuItemStyles.PopupName);
        popup.SetValue(Popup.AllowsTransparencyProperty, true);
        popup.SetValue(UIElement.FocusableProperty, false);

        // The sources bind IsOpen of the popup to IsSubmenuOpen of the menu item. The menu item of this assembly opens and closes the popup itself.
        popup.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        popup.SetValue(Popup.PlacementProperty, placement);
        popup.AppendChild(border);
        return popup;
    }

    /// <summary>Creates the trigger that hides the icon of an item that has none.</summary>
    /// <returns>The trigger.</returns>
    internal static Trigger CreateNoIconTrigger() =>
        ThemeParts.CreateTrigger(MenuItem.IconProperty, null, new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, MenuItemStyles.IconName));

    /// <summary>Creates the trigger that shows the check mark in place of the icon of an item that is checked.</summary>
    /// <returns>The trigger.</returns>
    internal static Trigger CreateCheckedTrigger() =>
        ThemeParts.CreateTrigger(
            MenuItem.IsCheckedProperty,
            true,
            new Setter(UIElement.VisibilityProperty, Visibility.Visible, MenuItemStyles.GlyphPanelName),
            new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, MenuItemStyles.IconName));

    /// <summary>Creates the trigger that highlights an item.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <param name="transparent">Whether the background stays transparent, as that of an item that opens a submenu.</param>
    /// <returns>The trigger.</returns>
    internal static Trigger CreateHighlightTrigger(ResourceDictionary dictionary, bool transparent) =>
        ThemeParts.CreateTrigger(
            MenuItem.IsHighlightedProperty,
            true,
            new Setter(Border.BackgroundProperty, transparent ? Brushes.Transparent : dictionary[MenuStyles.HighlightBackgroundKey], MenuItemStyles.TemplateRootName),
            new Setter(Border.BorderBrushProperty, dictionary[MenuStyles.HighlightBorderKey], MenuItemStyles.TemplateRootName));

    /// <summary>Creates the trigger that grays an item that is disabled.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <param name="fills">The names of the shapes that take the gray color as their fill.</param>
    /// <returns>The trigger.</returns>
    internal static Trigger CreateDisabledTrigger(ResourceDictionary dictionary, params string[] fills)
    {
        var gray = dictionary[MenuStyles.DisabledForegroundKey];
        var trigger = ThemeParts.CreateTrigger(
            UIElement.IsEnabledProperty,
            false,
            new Setter(TextElement.ForegroundProperty, gray, MenuItemStyles.TemplateRootName));
        foreach (var fill in fills)
        {
            trigger.Setters.Add(new Setter(Shape.FillProperty, gray, fill));
        }

        return trigger;
    }

    /// <summary>Creates the trigger that dims the highlight of an item that is disabled.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The trigger.</returns>
    internal static MultiTrigger CreateDisabledHighlightTrigger(ResourceDictionary dictionary) =>
        ThemeParts.CreateMultiTrigger(
            [new(MenuItem.IsHighlightedProperty, true), new(UIElement.IsEnabledProperty, false)],
            new Setter(Border.BackgroundProperty, dictionary[MenuStyles.DisabledHighlightBackgroundKey], MenuItemStyles.TemplateRootName),
            new Setter(Border.BorderBrushProperty, dictionary[MenuStyles.DisabledHighlightBorderKey], MenuItemStyles.TemplateRootName));

    /// <summary>Creates the trigger that shows a submenu without the animation of its popup while the animation is suspended.</summary>
    /// <returns>The trigger.</returns>
    internal static Trigger CreateSuspendedAnimationTrigger() =>
        ThemeParts.CreateTrigger(
            MenuItem.IsSuspendingPopupAnimationProperty,
            true,
            new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, MenuItemStyles.PopupName));

    /// <summary>Creates the binding of the placement target of the popup of a header to the root of the template.</summary>
    /// <returns>The binding.</returns>
    internal static Binding CreateRootBinding() => new() { ElementName = MenuItemStyles.TemplateRootName };
}
