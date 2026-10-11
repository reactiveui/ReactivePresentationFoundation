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
using System.Windows.Navigation;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>
/// The parts that the styles of <see cref="Frame"/> and <see cref="NavigationWindow"/> share in the Aero2 theme dictionary: the chrome brushes, the
/// back and forward buttons, and the menu that drops down the journal.
/// </summary>
internal static class NavigationStyles
{
    /// <summary>The key of the converter that combines the back and forward stacks (U+013D).</summary>
    internal const string UnifiedViewConverterKey = "Ľ";

    /// <summary>The key of the brush of the navigation chrome (U+0139).</summary>
    internal const string ChromeBrushKey = "Ĺ";

    /// <summary>The key of the style of the menu that holds the journal menu item (U+013A).</summary>
    internal const string MenuStyleKey = "ĺ";

    /// <summary>The key of the style of the menu item that drops down the journal (U+013B).</summary>
    internal const string DropDownStyleKey = "Ļ";

    /// <summary>The key of the style of the items of the journal menu (U+013C).</summary>
    internal const string JournalItemStyleKey = "ļ";

    /// <summary>The key of the style of the back button (U+013E).</summary>
    internal const string BackButtonStyleKey = "ľ";

    /// <summary>The key of the style of the forward button (U+013F).</summary>
    internal const string ForwardButtonStyleKey = "Ŀ";

    /// <summary>The name of the menu in the templates of the frame and the navigation window.</summary>
    internal const string NavMenuName = "NavMenu";

    /// <summary>The key of the shiny fill of the circle of a button (U+016D).</summary>
    private const string CircleFillKey = "ŭ";

    /// <summary>The key of the fill of the circle of a button under the pointer (U+016E).</summary>
    private const string CircleHotKey = "Ů";

    /// <summary>The key of the fill of the circle of a pressed button (U+016F).</summary>
    private const string CirclePressedKey = "ů";

    /// <summary>The key of the fill of the circle of a disabled button (U+0170).</summary>
    private const string CircleDisabledKey = "Ű";

    /// <summary>The key of the stroke of the circle of a button (U+0171).</summary>
    private const string CircleStrokeKey = "ű";

    /// <summary>The key of the stroke of the arrow of a button (U+0172).</summary>
    private const string ArrowStrokeKey = "Ų";

    /// <summary>The key of the fill of the arrow of a button (U+0173).</summary>
    private const string ArrowFillKey = "ų";

    /// <summary>The key of the fill of the arrow of the drop down (U+0174).</summary>
    private const string DropDownArrowKey = "Ŵ";

    /// <summary>The key of the background of the current entry of the journal menu (U+0175).</summary>
    private const string CurrentEntryKey = "ŵ";

    /// <summary>The name of the panel of an item of the journal menu.</summary>
    private const string PanelName = "Panel";

    /// <summary>The name of the glyph of an item of the journal menu.</summary>
    private const string GlyphName = "Glyph";

    /// <summary>The name of the circle of a button.</summary>
    private const string CircleName = "Circle";

    /// <summary>The name of the arrow of a button.</summary>
    private const string ArrowName = "Arrow";

    /// <summary>The name of the popup of the drop down.</summary>
    private const string PopupName = "PART_Popup";

    /// <summary>The name of the shadow of the popup of the drop down.</summary>
    private const string ShadowName = "Shdw";

    /// <summary>The name of the border of the popup of the drop down.</summary>
    private const string SubMenuBorderName = "SubMenuBorder";

    /// <summary>The name of the scroll viewer of the popup of the drop down.</summary>
    private const string SubMenuScrollViewerName = "SubMenuScrollViewer";

    /// <summary>The name of the highlight of the drop down.</summary>
    private const string HighlightBorderName = "HighlightBorder";

    /// <summary>The path markup of the arrow of a back button.</summary>
    private const string ArrowShape =
        "M0.37,7.69 L5.74,14.20 A1.5,1.5,0,1,0,10.26,12.27 L8.42,10.42 14.90,10.39 A1.5,1.5,0,1,0,14.92,5.87 L8.44,5.90 10.31,4.03 A1.5,1.5,0,1,0,5.79,1.77 z";

    /// <summary>The size of a button.</summary>
    private const double ButtonSize = 24;

    /// <summary>The thickness of the stroke of the arrow of a button.</summary>
    private const double ArrowThickness = 0.75;

    /// <summary>The size of the glyph of an item of the journal menu.</summary>
    private const double GlyphSize = 10;

    /// <summary>The width of the drop down.</summary>
    private const double DropDownWidth = 26;

    /// <summary>The radius of the inner border of the highlight of the drop down.</summary>
    private const double InnerRadius = 1.5;

    /// <summary>The middle of the unit square.</summary>
    private const double Half = 0.5;

    /// <summary>The number of columns that the menu and the flare span.</summary>
    private const int BarSpan = 3;

    /// <summary>The height of the menu of the bar of a frame.</summary>
    private const double FrameMenuHeight = 16;

    /// <summary>The height of the menu of the bar of a window.</summary>
    private const double WindowMenuHeight = 23;

    /// <summary>The scale of the chrome of a frame.</summary>
    private const double FrameScale = 0.667;

    /// <summary>The offset of the popup of the drop down.</summary>
    private const double PopupOffset = 2;

    /// <summary>The thickness of the stroke of the glyph.</summary>
    private const double GlyphThickness = 2;

    /// <summary>The opacity of the current entry.</summary>
    private const double CurrentOpacity = 0.25;

    /// <summary>Adds the shared parts to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add(UnifiedViewConverterKey, new JournalEntryUnifiedViewConverter());
        AddBrushes(dictionary);
        dictionary.Add(JournalItemStyleKey, CreateJournalItemStyle(dictionary));
        dictionary.Add(DropDownStyleKey, CreateDropDownStyle(dictionary));
        dictionary.Add(MenuStyleKey, CreateMenuStyle());
        dictionary.Add(BackButtonStyleKey, CreateButtonStyle(dictionary, NavigationCommands.BrowseBack, false));
        dictionary.Add(ForwardButtonStyleKey, CreateButtonStyle(dictionary, NavigationCommands.BrowseForward, true));
    }

    /// <summary>Creates the grid of the navigation bar of a frame or a navigation window: the menu with the journal, the flare and the two buttons.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and styles.</param>
    /// <param name="name">The name of the grid, or null.</param>
    /// <param name="height">The height of the bar.</param>
    /// <param name="columns">The widths of the columns.</param>
    /// <param name="frame">Whether the bar is the one of a frame, which is smaller and scaled.</param>
    /// <returns>The factory of the grid.</returns>
    internal static FrameworkElementFactory CreateNavigationBar(ResourceDictionary dictionary, string? name, double height, GridLength[] columns, bool frame)
    {
        var bar = new FrameworkElementFactory(typeof(Grid), name);
        bar.SetValue(Panel.BackgroundProperty, dictionary[ChromeBrushKey]);
        bar.SetValue(DockPanel.DockProperty, Dock.Top);
        bar.SetValue(FrameworkElement.HeightProperty, height);
        foreach (var width in columns)
        {
            var column = new FrameworkElementFactory(typeof(ColumnDefinition));
            column.SetValue(ColumnDefinition.WidthProperty, width);
            bar.AppendChild(column);
        }

        bar.AppendChild(CreateMenu(dictionary, frame));
        bar.AppendChild(CreateFlare(frame));
        bar.AppendChild(CreateButton(dictionary, BackButtonStyleKey, frame ? "3,0,1,0" : "3,0,2,0", 0, frame));
        bar.AppendChild(CreateButton(dictionary, ForwardButtonStyleKey, frame ? "1,0,0,0" : "2,0,0,0", 1, frame));
        return bar;
    }

    /// <summary>Adds the brushes of the chrome and of the buttons.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    private static void AddBrushes(ResourceDictionary dictionary)
    {
        const string vertical = "0.5,0";
        const string verticalEnd = "0.5,1";
        dictionary.Add(
            CircleFillKey,
            ThemeParts.CreateStopsGradient(vertical, verticalEnd, "#FFFFFF 0; #CCD4E9 0.1; #4881D2 0.47; #001A5A 0.47; #007BD6 0.7; #54DAFF 0.85; #86FFFF 0.95; #FFFFFF 1"));
        dictionary.Add(
            CircleHotKey,
            ThemeParts.CreateStopsGradient(vertical, verticalEnd, "#FFFFFF 0; #DFEDF9 0.1; #3086E1 0.47; #003B91 0.47; #1793EF 0.7; #5AD4FF 0.85; #BDFFFF 0.95; #FFFFFF 1"));
        dictionary.Add(
            CirclePressedKey,
            ThemeParts.CreateStopsGradient(vertical, verticalEnd, "#C0D2F5 0; #5E7A9C 0.47; #00062D 0.47; #005F9F 0.7; #1FA4E2 0.85; #61DAFF 0.95; #48CFFF 1"));
        dictionary.Add(CircleDisabledKey, ThemeParts.CreateStopsGradient(vertical, verticalEnd, "#FFFFFF 0; #EBEEF5 0.5; #D8DDEB 0.5; #DFE2F0 1"));
        dictionary.Add(CircleStrokeKey, ThemeParts.CreateStopsGradient("0,0", "0,1", "#6C90C4 0; #315BB4 0.5; #002091 0.5; #08377C 1"));
        dictionary.Add(ArrowStrokeKey, ThemeParts.CreateStopsGradient("0,0", "0,1", "#8AB1FB 0; #002874 1"));
        dictionary.Add(ArrowFillKey, ThemeParts.CreateStopsGradient("0,0", "0,1", "#FFFFFF 0.5; #EEEEEE 0.5; #B0B0B0 1"));
        dictionary.Add(DropDownArrowKey, ThemeParts.CreateStopsGradient("0,0", "0,1", "#33B5DA 0; #335799 1"));
        dictionary.Add(ChromeBrushKey, ThemeParts.CreateStopsGradient("0,0", "0,1", "#FFFFFF 0; #E3E8F4 0.5; #CFD7EB 0.5; #E9ECFA 1"));
        var current = new SolidColorBrush(SystemColors.HighlightColor) { Opacity = CurrentOpacity };
        current.Freeze();
        dictionary.Add(CurrentEntryKey, current);
    }

    /// <summary>Creates the style of an item of the journal menu: the name of the entry, with a glyph that shows its place around the current page.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The style.</returns>
    private static Style CreateJournalItemStyle(ResourceDictionary dictionary)
    {
        var style = new Style(typeof(MenuItem));
        style.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style.Setters.Add(new Setter(HeaderedItemsControl.HeaderProperty, new Binding { Path = new(JournalEntry.NameProperty) }));
        style.Setters.Add(new Setter(MenuItem.CommandProperty, NavigationCommands.NavigateJournal));

        // The target is the frame or the navigation window that holds the menu, so that the command does not depend on the focused element.
        style.Setters.Add(new Setter(
            MenuItem.CommandTargetProperty,
            new Binding
            {
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(Menu) },
                Path = new(nameof(FrameworkElement.TemplatedParent)),
            }));
        style.Setters.Add(new Setter(MenuItem.CommandParameterProperty, new Binding { RelativeSource = new(RelativeSourceMode.Self) }));
        style.Setters.Add(new Setter(
            JournalEntryUnifiedViewConverter.JournalEntryPositionProperty,
            new Binding { Path = new(JournalEntryUnifiedViewConverter.JournalEntryPositionProperty) }));

        var glyph = new FrameworkElementFactory(typeof(ShapePath), GlyphName);
        glyph.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        glyph.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("7,5"));
        glyph.SetValue(FrameworkElement.WidthProperty, GlyphSize);
        glyph.SetValue(FrameworkElement.HeightProperty, GlyphSize);
        glyph.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        glyph.SetValue(Shape.StrokeStartLineCapProperty, PenLineCap.Triangle);
        glyph.SetValue(Shape.StrokeEndLineCapProperty, PenLineCap.Triangle);
        glyph.SetValue(Shape.StrokeThicknessProperty, GlyphThickness);
        ThemeParts.TemplateBind(glyph, Shape.StrokeProperty, Control.ForegroundProperty);
        var header = new FrameworkElementFactory(typeof(ContentPresenter));
        header.SetValue(ContentPresenter.ContentSourceProperty, nameof(HeaderedItemsControl.Header));
        header.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("24,5,21,5"));
        var panel = new FrameworkElementFactory(typeof(Grid), PanelName);
        panel.SetValue(Panel.BackgroundProperty, Brushes.Transparent);
        panel.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        panel.AppendChild(glyph);
        panel.AppendChild(header);
        var template = new ControlTemplate(typeof(MenuItem)) { VisualTree = panel };
        template.Triggers.Add(ThemeParts.CreateTrigger(
            JournalEntryUnifiedViewConverter.JournalEntryPositionProperty,
            JournalEntryPosition.Current,
            new Setter(Panel.BackgroundProperty, dictionary[CurrentEntryKey], PanelName),
            new Setter(ShapePath.DataProperty, ThemeParts.CreateGeometry("M 0,5 L 2.5,8 L 7,3 "), GlyphName),
            new Setter(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight, GlyphName),
            new Setter(Shape.StrokeLineJoinProperty, PenLineJoin.Miter, GlyphName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            MenuItem.IsHighlightedProperty,
            true,
            new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)),
            new Setter(Panel.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), PanelName)));
        template.Triggers.Add(CreateHighlightedGlyph(JournalEntryPosition.Forward, "M 1,5 L 7,5 M 5,1 L 9,5 L 5,9"));
        template.Triggers.Add(CreateHighlightedGlyph(JournalEntryPosition.Back, "M 9,5 L 3,5 M 5,1 L 1,5 L 5,9"));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    /// <summary>Creates the trigger that draws a white arrow for a highlighted item before or after the current page.</summary>
    /// <param name="position">The position of the entry.</param>
    /// <param name="data">The path markup of the arrow.</param>
    /// <returns>The trigger.</returns>
    private static MultiTrigger CreateHighlightedGlyph(JournalEntryPosition position, string data) =>
        ThemeParts.CreateMultiTrigger(
            [new(MenuItem.IsHighlightedProperty, true), new(JournalEntryUnifiedViewConverter.JournalEntryPositionProperty, position)],
            new Setter(Shape.StrokeProperty, Brushes.White, GlyphName),
            new Setter(ShapePath.DataProperty, ThemeParts.CreateGeometry(data), GlyphName));

    /// <summary>
    /// Creates the style of the menu item that drops down the journal: a small arrow that highlights under the pointer and opens a popup with the
    /// entries.
    /// </summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The style.</returns>
    private static Style CreateDropDownStyle(ResourceDictionary dictionary)
    {
        var style = new Style(typeof(MenuItem));
        style.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var panel = new FrameworkElementFactory(typeof(Grid), PanelName);
        panel.SetValue(FrameworkElement.WidthProperty, DropDownWidth);
        panel.SetValue(Panel.BackgroundProperty, Brushes.Transparent);
        panel.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        panel.AppendChild(CreateHighlight());
        panel.AppendChild(CreateDropDownArrow(dictionary));
        var root = new FrameworkElementFactory(typeof(Grid));
        root.AppendChild(CreatePopup());
        root.AppendChild(panel);
        var template = new ControlTemplate(typeof(MenuItem)) { VisualTree = root };
        template.Triggers.Add(ThemeParts.CreateTrigger(
            MenuItem.IsHighlightedProperty,
            true,
            new Setter(UIElement.VisibilityProperty, Visibility.Visible, HighlightBorderName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsEnabledProperty,
            false,
            new Setter(Shape.FillProperty, ThemeParts.CreateBrush("#FFA5AABE"), ArrowName)));
        var shadow = new Trigger { SourceName = PopupName, Property = Popup.HasDropShadowProperty, Value = true };
        shadow.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("0,0,5,5"), ShadowName));
        shadow.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true, ShadowName));
        shadow.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, (Color)ColorConverter.ConvertFromString("#71000000")!, ShadowName));
        template.Triggers.Add(shadow);
        template.Triggers.Add(MenuStyles.CreateScrollingTrigger(SubMenuScrollViewerName));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    /// <summary>Creates the highlight that shows behind the arrow of the drop down while the item is highlighted.</summary>
    /// <returns>The factory of the highlight.</returns>
    private static FrameworkElementFactory CreateHighlight()
    {
        var inner = new FrameworkElementFactory(typeof(Border));
        inner.SetValue(Border.BorderBrushProperty, ThemeParts.CreateBrush("#A0FFFFFF"));
        inner.SetValue(Border.CornerRadiusProperty, new CornerRadius(InnerRadius));
        inner.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        var highlight = new FrameworkElementFactory(typeof(Border), HighlightBorderName);
        highlight.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        highlight.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        highlight.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        highlight.SetValue(Border.BorderBrushProperty, ThemeParts.CreateBrush("#B0B5BACE"));
        highlight.SetValue(Border.CornerRadiusProperty, new CornerRadius(PopupOffset));
        highlight.SetValue(Border.BackgroundProperty, ThemeParts.CreateStopsGradient("0,0", "0,1", "#20DDDDDD 0; #80FFFFFF 1"));
        highlight.AppendChild(inner);
        return highlight;
    }

    /// <summary>Creates the small arrow of the drop down.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The factory of the arrow.</returns>
    private static FrameworkElementFactory CreateDropDownArrow(ResourceDictionary dictionary)
    {
        var arrow = new FrameworkElementFactory(typeof(ShapePath), ArrowName);
        arrow.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        arrow.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        arrow.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        ThemeParts.TemplateBind(arrow, FrameworkElement.MarginProperty, Control.PaddingProperty);
        arrow.SetValue(Shape.FillProperty, dictionary[DropDownArrowKey]);
        arrow.SetValue(Shape.StrokeProperty, Brushes.White);
        arrow.SetValue(Shape.StrokeThicknessProperty, 1.0);
        arrow.SetValue(Shape.StrokeLineJoinProperty, PenLineJoin.Round);
        arrow.SetValue(ShapePath.DataProperty, ThemeParts.CreateGeometry("M 0 0 L 4.5 5 L 9 0 Z"));
        return arrow;
    }

    /// <summary>Creates the popup of the drop down: a shadow around a border around a scroll viewer around the entries.</summary>
    /// <returns>The factory of the popup.</returns>
    private static FrameworkElementFactory CreatePopup()
    {
        var items = new FrameworkElementFactory(typeof(ItemsPresenter), nameof(ItemsPresenter));
        items.SetValue(FrameworkElement.MarginProperty, new Thickness(PopupOffset));
        items.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        items.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        grid.AppendChild(MenuStyles.CreateOpaqueCanvas(SubMenuBorderName));
        grid.AppendChild(items);
        var viewer = new FrameworkElementFactory(typeof(ScrollViewer), SubMenuScrollViewerName);
        viewer.SetResourceReference(FrameworkElement.StyleProperty, MenuStyles.ScrollViewerKey);
        viewer.AppendChild(grid);
        var border = new FrameworkElementFactory(typeof(Border), SubMenuBorderName);
        border.SetResourceReference(Border.BackgroundProperty, SystemColors.MenuBrushKey);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        border.SetResourceReference(Border.BorderBrushProperty, SystemColors.ActiveBorderBrushKey);
        border.AppendChild(viewer);
        var shadow = new FrameworkElementFactory(typeof(SystemDropShadowChrome), ShadowName);
        shadow.SetValue(SystemDropShadowChrome.ColorProperty, Colors.Transparent);
        shadow.AppendChild(border);
        var popup = new FrameworkElementFactory(typeof(Popup), PopupName);
        popup.SetValue(Popup.AllowsTransparencyProperty, true);
        popup.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup.SetValue(Popup.VerticalOffsetProperty, PopupOffset);
        popup.SetValue(UIElement.FocusableProperty, false);
        popup.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        popup.AppendChild(shadow);
        return popup;
    }

    /// <summary>Creates the style of the menu that holds the drop down: no chrome of its own, the items in a dock panel.</summary>
    /// <returns>The style.</returns>
    private static Style CreateMenuStyle()
    {
        var style = new Style(typeof(Menu));
        var panel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(DockPanel)));
        panel.Seal();
        style.Setters.Add(new Setter(ItemsControl.ItemsPanelProperty, panel));
        style.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.None));
        style.Setters.Add(new Setter(Menu.IsMainMenuProperty, false));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(Menu)) { VisualTree = new(typeof(ItemsPresenter)) }));
        return style;
    }

    /// <summary>Creates the style of the back or the forward button: a glossy circle with an arrow.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <param name="command">The command of the button.</param>
    /// <param name="forward">Whether the arrow points forward, which mirrors it.</param>
    /// <returns>The style.</returns>
    private static Style CreateButtonStyle(ResourceDictionary dictionary, RoutedUICommand command, bool forward)
    {
        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style.Setters.Add(new Setter(ButtonBase.CommandProperty, command));
        style.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var circle = new FrameworkElementFactory(typeof(Ellipse), CircleName);
        circle.SetValue(Shape.StrokeThicknessProperty, 1.0);
        circle.SetValue(Shape.FillProperty, dictionary[CircleFillKey]);
        circle.SetValue(Shape.StrokeProperty, dictionary[CircleStrokeKey]);
        var arrow = new FrameworkElementFactory(typeof(ShapePath), ArrowName);
        arrow.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        arrow.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        arrow.SetValue(Shape.StrokeThicknessProperty, ArrowThickness);
        arrow.SetValue(ShapePath.DataProperty, ThemeParts.CreateGeometry(ArrowShape));
        arrow.SetValue(Shape.StrokeProperty, dictionary[ArrowStrokeKey]);
        arrow.SetValue(Shape.FillProperty, dictionary[ArrowFillKey]);
        if (forward)
        {
            arrow.SetValue(UIElement.RenderTransformOriginProperty, new Point(Half, 0));
            arrow.SetValue(UIElement.RenderTransformProperty, new ScaleTransform { ScaleX = -1 });
        }

        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.SetValue(FrameworkElement.WidthProperty, ButtonSize);
        grid.SetValue(FrameworkElement.HeightProperty, ButtonSize);
        grid.SetValue(Panel.BackgroundProperty, Brushes.Transparent);
        grid.AppendChild(circle);
        grid.AppendChild(arrow);
        var template = new ControlTemplate(typeof(Button)) { VisualTree = grid };
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsEnabledProperty,
            false,
            new Setter(Shape.FillProperty, dictionary[CircleDisabledKey], CircleName),
            new Setter(Shape.StrokeProperty, ThemeParts.CreateBrush("#FFB5BACE"), CircleName),
            new Setter(Shape.StrokeProperty, ThemeParts.CreateBrush("#B0B5BACE"), ArrowName),
            new Setter(Shape.FillProperty, ThemeParts.CreateBrush("#D0FFFFFF"), ArrowName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsMouseOverProperty,
            true,
            new Setter(Shape.FillProperty, dictionary[CircleHotKey], CircleName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            ButtonBase.IsPressedProperty,
            true,
            new Setter(Shape.FillProperty, dictionary[CirclePressedKey], CircleName)));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    /// <summary>Creates the menu of the bar: the drop down of the journal, bound to the back and forward stacks of the frame or the window.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and styles.</param>
    /// <param name="frame">Whether the bar is the one of a frame, which is smaller.</param>
    /// <returns>The factory of the menu.</returns>
    private static FrameworkElementFactory CreateMenu(ResourceDictionary dictionary, bool frame)
    {
        var dropDown = new FrameworkElementFactory(typeof(MenuItem));
        dropDown.SetValue(Control.PaddingProperty, ThemeParts.ParseThickness(frame ? "0,2,4,0" : "0,2,5,0"));
        dropDown.SetValue(FrameworkElement.StyleProperty, dictionary[DropDownStyleKey]);
        dropDown.SetValue(ItemsControl.ItemContainerStyleProperty, dictionary[JournalItemStyleKey]);
        dropDown.SetBinding(MenuItem.IsSubmenuOpenProperty, ThemeParts.CreateTemplatedParentBinding(MenuItem.IsSubmenuOpenProperty, BindingMode.TwoWay));
        var stacks = new MultiBinding { Converter = (IMultiValueConverter)dictionary[UnifiedViewConverterKey] };
        stacks.Bindings.Add(ThemeParts.CreateTemplatedParentBinding(frame ? Frame.BackStackProperty : NavigationWindow.BackStackProperty));
        stacks.Bindings.Add(ThemeParts.CreateTemplatedParentBinding(frame ? Frame.ForwardStackProperty : NavigationWindow.ForwardStackProperty));
        dropDown.SetBinding(ItemsControl.ItemsSourceProperty, stacks);
        var menu = new FrameworkElementFactory(typeof(Menu), NavMenuName);
        menu.SetValue(Grid.ColumnSpanProperty, BarSpan);
        menu.SetValue(FrameworkElement.HeightProperty, frame ? FrameMenuHeight : WindowMenuHeight);
        menu.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(frame ? "1,0,0,0" : "1,0,0,1"));
        menu.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        menu.SetValue(FrameworkElement.StyleProperty, dictionary[MenuStyleKey]);
        menu.AppendChild(dropDown);
        return menu;
    }

    /// <summary>Creates the glossy flare behind the two buttons.</summary>
    /// <param name="frame">Whether the bar is the one of a frame, which scales the flare.</param>
    /// <returns>The factory of the flare.</returns>
    private static FrameworkElementFactory CreateFlare(bool frame)
    {
        var flare = new FrameworkElementFactory(typeof(ShapePath));
        flare.SetValue(Grid.ColumnProperty, 0);
        flare.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        flare.SetValue(UIElement.IsHitTestVisibleProperty, false);
        flare.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("2,0,0,0"));
        flare.SetValue(Grid.ColumnSpanProperty, BarSpan);
        flare.SetValue(Shape.StrokeThicknessProperty, 1.0);
        flare.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        flare.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        flare.SetValue(
            ShapePath.DataProperty,
            ThemeParts.CreateGeometry(
                "M22.5767,21.035 Q27,19.37 31.424,21.035 A12.5,12.5,0,0,0,53.5,13 A12.5,12.5,0,0,0,37.765,0.926 Q27,4.93 16.235,0.926 A12.5,12.5,0,0,0,0.5,13 A12.5,12.5,0,0,0,22.5767,21.035 z"));
        flare.SetValue(Shape.FillProperty, ThemeParts.CreateStopsGradient("0,0", "0,1", "#A0C2CCE7 0; #60FFFFFF 1"));
        flare.SetValue(Shape.StrokeProperty, ThemeParts.CreateStopsGradient("0,0", "0,1", "#FFB7C2E3 0.2; #A0FFFFFF 0.9"));
        if (frame)
        {
            flare.SetValue(FrameworkElement.LayoutTransformProperty, CreateSmallScale());
        }

        return flare;
    }

    /// <summary>Creates a button of the bar.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the styles.</param>
    /// <param name="styleKey">The key of the style of the button.</param>
    /// <param name="margin">The margin in XAML notation.</param>
    /// <param name="column">The column.</param>
    /// <param name="frame">Whether the bar is the one of a frame, which scales the button.</param>
    /// <returns>The factory of the button.</returns>
    private static FrameworkElementFactory CreateButton(ResourceDictionary dictionary, string styleKey, string margin, int column, bool frame)
    {
        var button = new FrameworkElementFactory(typeof(Button));
        button.SetValue(FrameworkElement.StyleProperty, dictionary[styleKey]);
        button.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(margin));
        button.SetValue(Grid.ColumnProperty, column);
        if (frame)
        {
            button.SetValue(FrameworkElement.LayoutTransformProperty, CreateSmallScale());
        }

        return button;
    }

    /// <summary>Creates the scale that makes the chrome of a frame smaller than that of a window.</summary>
    /// <returns>The frozen transform.</returns>
    private static ScaleTransform CreateSmallScale()
    {
        var scale = new ScaleTransform(FrameScale, FrameScale);
        scale.Freeze();
        return scale;
    }
}
