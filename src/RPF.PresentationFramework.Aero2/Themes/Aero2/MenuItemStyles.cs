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
/// The styles of the Aero2 theme dictionary for <see cref="MenuItem"/>: the style of a separator inside a menu, the four templates of the roles
/// of an item, and the style that selects the template by the role.
/// </summary>
internal static class MenuItemStyles
{
    /// <summary>The name of the root of the templates of a menu item.</summary>
    internal const string TemplateRootName = "templateRoot";

    /// <summary>The name of the presenter of the icon.</summary>
    internal const string IconName = "Icon";

    /// <summary>The name of the element that shows the check mark.</summary>
    internal const string GlyphPanelName = "GlyphPanel";

    /// <summary>The name of the check mark inside the border of a submenu item.</summary>
    internal const string GlyphName = "Glyph";

    /// <summary>The name of the popup that shows the submenu.</summary>
    internal const string PopupName = "PART_Popup";

    /// <summary>The name of the border around the content of a submenu.</summary>
    internal const string SubMenuBorderName = "SubMenuBorder";

    /// <summary>The name of the scroll viewer of a submenu.</summary>
    internal const string SubMenuScrollViewerName = "SubMenuScrollViewer";

    /// <summary>The name of the arrow that points to the submenu.</summary>
    internal const string RightArrowName = "RightArrow";

    /// <summary>The name of the presenter of the items of a submenu.</summary>
    internal const string ItemsPresenterName = "ItemsPresenter";

    /// <summary>The name of the presenter of the header of a submenu item.</summary>
    internal const string HeaderContainerName = "menuHeaderContainer";

    /// <summary>The name of the text of the gesture of a submenu item.</summary>
    internal const string GestureTextName = "menuGestureText";

    /// <summary>The width of the box of the check mark of a submenu item.</summary>
    private const double CheckBoxSize = 22;

    /// <summary>The width of the check mark of a submenu item.</summary>
    private const double CheckWidth = 10;

    /// <summary>The width of the check mark of a submenu item that opens a submenu.</summary>
    private const double HeaderCheckWidth = 9;

    /// <summary>The horizontal padding of a top level item.</summary>
    private const string TopLevelPadding = "6,0";

    /// <summary>The margin of the box of the check mark.</summary>
    private const string CheckBoxMargin = "-1,0,0,0";

    /// <summary>The margin of the arrow of a submenu header.</summary>
    private const string ArrowMargin = "10,0,0,0";

    /// <summary>The column of the arrow of a submenu header.</summary>
    private const int ArrowColumnIndex = 5;

    /// <summary>The horizontal offset of the popup of a submenu header.</summary>
    private const double SubmenuOffsetX = -2;

    /// <summary>The vertical offset of the popup of a submenu header.</summary>
    private const double SubmenuOffsetY = -3;

    /// <summary>Gets the key of the template of a top level item.</summary>
    internal static ComponentResourceKey TopLevelItemKey { get; } = new(typeof(MenuItem), "TopLevelItemTemplateKey");

    /// <summary>Gets the key of the template of a top level header.</summary>
    internal static ComponentResourceKey TopLevelHeaderKey { get; } = new(typeof(MenuItem), "TopLevelHeaderTemplateKey");

    /// <summary>Gets the key of the template of a submenu item.</summary>
    internal static ComponentResourceKey SubmenuItemKey { get; } = new(typeof(MenuItem), "SubmenuItemTemplateKey");

    /// <summary>Gets the key of the template of a submenu header.</summary>
    internal static ComponentResourceKey SubmenuHeaderKey { get; } = new(typeof(MenuItem), "SubmenuHeaderTemplateKey");

    /// <summary>Adds the styles and the templates to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add(MenuItem.SeparatorStyleKey, CreateSeparatorStyle(dictionary));
        dictionary.Add(TopLevelItemKey, CreateTopLevelItemTemplate(dictionary));
        dictionary.Add(TopLevelHeaderKey, CreateTopLevelHeaderTemplate(dictionary));
        dictionary.Add(SubmenuItemKey, CreateSubmenuItemTemplate(dictionary));
        dictionary.Add(SubmenuHeaderKey, CreateSubmenuHeaderTemplate(dictionary));
        dictionary.Add(typeof(MenuItem), CreateItemStyle());
    }

    /// <summary>Creates the style of the separator between the items of a submenu: a line that starts after the column of the icons.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The style.</returns>
    private static Style CreateSeparatorStyle(ResourceDictionary dictionary)
    {
        var style = new Style(typeof(Separator));
        style.Setters.Add(new Setter(Control.BackgroundProperty, dictionary[MenuStyles.SeparatorKey]));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, dictionary[MenuStyles.SeparatorKey]));
        style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 1.0));
        style.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        border.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("30,0,0,0"));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(Separator)) { VisualTree = border }));
        return style;
    }

    /// <summary>Creates the style of a menu item, which selects the template by the role of the item.</summary>
    /// <returns>The style.</returns>
    private static Style CreateItemStyle()
    {
        var style = new Style(typeof(MenuItem));
        style.Setters.Add(new Setter(
            Control.HorizontalContentAlignmentProperty,
            ThemeParts.CreateAncestorBinding(typeof(ItemsControl), Control.HorizontalContentAlignmentProperty)));
        style.Setters.Add(new Setter(
            Control.VerticalContentAlignmentProperty,
            ThemeParts.CreateAncestorBinding(typeof(ItemsControl), Control.VerticalContentAlignmentProperty)));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(SubmenuItemKey)));
        style.Triggers.Add(CreateRoleTrigger(MenuItemRole.TopLevelHeader, TopLevelHeaderKey, true));
        style.Triggers.Add(CreateRoleTrigger(MenuItemRole.TopLevelItem, TopLevelItemKey, true));
        style.Triggers.Add(CreateRoleTrigger(MenuItemRole.SubmenuHeader, SubmenuHeaderKey, false));
        return style;
    }

    /// <summary>Creates the trigger that gives an item of a role its template, and the padding of a top level item.</summary>
    /// <param name="role">The role.</param>
    /// <param name="templateKey">The key of the template of the role.</param>
    /// <param name="padding">Whether the item takes the padding of a top level item.</param>
    /// <returns>The trigger.</returns>
    private static Trigger CreateRoleTrigger(MenuItemRole role, ComponentResourceKey templateKey, bool padding)
    {
        var trigger = ThemeParts.CreateTrigger(MenuItem.RoleProperty, role, new Setter(Control.TemplateProperty, new DynamicResourceExtension(templateKey)));
        if (padding)
        {
            trigger.Setters.Add(new Setter(Control.PaddingProperty, ThemeParts.ParseThickness(TopLevelPadding)));
        }

        return trigger;
    }

    /// <summary>Creates the template of a top level item: a border around an icon, a check mark and the header.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and the geometries.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTopLevelItemTemplate(ResourceDictionary dictionary)
    {
        var root = MenuItemParts.CreateRootBorder();
        root.AppendChild(MenuItemParts.CreateTopLevelGrid(dictionary, false));
        var template = new ControlTemplate(typeof(MenuItem)) { VisualTree = root };
        template.Triggers.Add(MenuItemParts.CreateNoIconTrigger());
        template.Triggers.Add(MenuItemParts.CreateCheckedTrigger());
        template.Triggers.Add(MenuItemParts.CreateHighlightTrigger(dictionary, false));
        template.Triggers.Add(MenuItemParts.CreateDisabledTrigger(dictionary, GlyphPanelName));
        template.Triggers.Add(MenuItemParts.CreateDisabledHighlightTrigger(dictionary));
        return template;
    }

    /// <summary>Creates the template of a top level header: that of a top level item, and a popup that shows the submenu below it.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and the geometries.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTopLevelHeaderTemplate(ResourceDictionary dictionary)
    {
        var grid = MenuItemParts.CreateTopLevelGrid(dictionary, true);
        var popup = MenuItemParts.CreatePopup(dictionary, PlacementMode.Bottom, dictionary[MenuStyles.SeparatorKey]!);
        popup.SetBinding(Popup.PlacementTargetProperty, MenuItemParts.CreateRootBinding());
        grid.AppendChild(popup);
        var root = MenuItemParts.CreateRootBorder();
        root.AppendChild(grid);
        var template = new ControlTemplate(typeof(MenuItem)) { VisualTree = root };
        template.Triggers.Add(MenuItemParts.CreateSuspendedAnimationTrigger());
        template.Triggers.Add(MenuItemParts.CreateNoIconTrigger());
        template.Triggers.Add(MenuItemParts.CreateCheckedTrigger());
        template.Triggers.Add(MenuItemParts.CreateHighlightTrigger(dictionary, false));
        template.Triggers.Add(MenuItemParts.CreateDisabledTrigger(dictionary, GlyphPanelName));
        template.Triggers.Add(MenuStyles.CreateScrollingTrigger(SubMenuScrollViewerName));
        return template;
    }

    /// <summary>Creates the template of a submenu item: columns for the icon, the check mark, the header and the gesture.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and the geometries.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateSubmenuItemTemplate(ResourceDictionary dictionary)
    {
        var grid = MenuItemParts.CreateSubmenuGrid();
        grid.AppendChild(MenuItemParts.CreateIconPresenter());
        var box = CreateCheckBox(dictionary, true);
        box.AppendChild(MenuItemParts.CreateGlyph(dictionary, CheckWidth));
        grid.AppendChild(box);
        grid.AppendChild(MenuItemParts.CreateSubmenuHeaderPresenter(HeaderContainerName));
        grid.AppendChild(MenuItemParts.CreateGestureText(GestureTextName));
        var root = MenuItemParts.CreateRootBorder();
        root.AppendChild(grid);
        var template = new ControlTemplate(typeof(MenuItem)) { VisualTree = root };
        template.Triggers.Add(MenuItemParts.CreateNoIconTrigger());
        template.Triggers.Add(MenuItemParts.CreateCheckedTrigger());
        template.Triggers.Add(MenuItemParts.CreateHighlightTrigger(dictionary, false));
        template.Triggers.Add(MenuItemParts.CreateDisabledTrigger(dictionary, GlyphName));
        template.Triggers.Add(MenuItemParts.CreateDisabledHighlightTrigger(dictionary));
        return template;
    }

    /// <summary>Creates the template of a submenu header: that of a submenu item, an arrow, and a popup that shows the submenu beside it.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and the geometries.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateSubmenuHeaderTemplate(ResourceDictionary dictionary)
    {
        var grid = MenuItemParts.CreateSubmenuGrid();
        grid.AppendChild(MenuItemParts.CreateIconPresenter());
        var box = CreateCheckBox(dictionary, false);
        box.AppendChild(MenuItemParts.CreateGlyph(dictionary, HeaderCheckWidth));
        grid.AppendChild(box);
        grid.AppendChild(MenuItemParts.CreateSubmenuHeaderPresenter(null));
        grid.AppendChild(MenuItemParts.CreateGestureText(null));
        grid.AppendChild(CreateArrow(dictionary));
        var popup = MenuItemParts.CreatePopup(dictionary, PlacementMode.Right, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey));
        popup.SetValue(Popup.HorizontalOffsetProperty, SubmenuOffsetX);
        popup.SetValue(Popup.VerticalOffsetProperty, SubmenuOffsetY);
        grid.AppendChild(popup);
        var root = MenuItemParts.CreateRootBorder();
        root.AppendChild(grid);
        var template = new ControlTemplate(typeof(MenuItem)) { VisualTree = root };
        template.Triggers.Add(MenuItemParts.CreateSuspendedAnimationTrigger());
        template.Triggers.Add(MenuItemParts.CreateNoIconTrigger());
        template.Triggers.Add(MenuItemParts.CreateCheckedTrigger());
        template.Triggers.Add(MenuItemParts.CreateHighlightTrigger(dictionary, true));
        template.Triggers.Add(MenuItemParts.CreateDisabledTrigger(dictionary, GlyphName, RightArrowName));
        template.Triggers.Add(MenuStyles.CreateScrollingTrigger(SubMenuScrollViewerName));
        return template;
    }

    /// <summary>Creates the box that holds the check mark of a submenu item, which is hidden while the item is not checked.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <param name="item">Whether the box is that of an item, which is centered and has the blue of the check, rather than that of a header.</param>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateCheckBox(ResourceDictionary dictionary, bool item)
    {
        var box = new FrameworkElementFactory(typeof(Border), GlyphPanelName);
        box.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        box.SetValue(FrameworkElement.HeightProperty, CheckBoxSize);
        box.SetValue(FrameworkElement.WidthProperty, CheckBoxSize);
        box.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        box.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        box.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(CheckBoxMargin));
        if (item)
        {
            box.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            box.SetValue(Border.BackgroundProperty, dictionary[MenuStyles.CheckBackgroundKey]);
            box.SetValue(Border.BorderBrushProperty, dictionary[MenuStyles.CheckBorderKey]);
            box.SetValue(UIElement.ClipToBoundsProperty, false);
            return box;
        }

        box.SetValue(Border.BorderBrushProperty, dictionary[MenuStyles.HighlightBorderKey]);
        box.SetValue(Border.BackgroundProperty, dictionary[MenuStyles.HighlightBackgroundKey]);
        return box;
    }

    /// <summary>Creates the arrow that points to the submenu of a submenu header.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and the geometries.</param>
    /// <returns>The factory of the arrow.</returns>
    private static FrameworkElementFactory CreateArrow(ResourceDictionary dictionary)
    {
        var arrow = new FrameworkElementFactory(typeof(ShapePath), RightArrowName);
        arrow.SetValue(Grid.ColumnProperty, ArrowColumnIndex);
        arrow.SetValue(ShapePath.DataProperty, dictionary[MenuStyles.ArrowKey]);
        arrow.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(ArrowMargin));
        arrow.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        arrow.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        arrow.SetValue(Shape.FillProperty, dictionary[MenuStyles.ForegroundKey]);
        return arrow;
    }
}
