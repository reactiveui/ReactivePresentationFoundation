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

/// <summary>
/// The styles of the Aero2 theme dictionary for <see cref="ToolBar"/> and <see cref="ToolBarTray"/>, the style of the grip and of the
/// overflow button of a tool bar, and the brushes that the styles of the items of a tool bar share. The item styles are in
/// <see cref="ToolBarItemStyles"/>, <see cref="ToolBarEditorStyles"/> and <see cref="ToolBarMenuStyles"/>.
/// </summary>
internal static class ToolBarStyles
{
    /// <summary>The key of the glyph background brush that a highlighted submenu item has (U+01B9).</summary>
    internal const string GlyphHighlightKey = "ƹ";

    /// <summary>The key of the background brush of a disabled editor (U+01BA).</summary>
    internal const string DisabledBackgroundKey = "ƺ";

    /// <summary>The key of the border brush of a disabled editor and of the arrow of a disabled combo box (U+01BB).</summary>
    internal const string DisabledBorderKey = "ƻ";

    /// <summary>The key of the brush of a separator and of the lines of a menu (U+01BC).</summary>
    internal const string SeparatorKey = "Ƽ";

    /// <summary>The key of the background brush of an item under the mouse (U+01BD).</summary>
    internal const string HoverBackgroundKey = "ƽ";

    /// <summary>The key of the border brush of an item under the mouse (U+01BE).</summary>
    internal const string HoverBorderKey = "ƾ";

    /// <summary>The key of the background brush of a checked item (U+01BF).</summary>
    internal const string CheckedBackgroundKey = "ƿ";

    /// <summary>The key of the background brush of a pressed item (U+01C0).</summary>
    internal const string PressedBackgroundKey = "ǀ";

    /// <summary>The key of the border brush of a pressed item (U+01C1).</summary>
    internal const string PressedBorderKey = "ǁ";

    /// <summary>The key of the border brush of a popup (U+01C2).</summary>
    internal const string PopupBorderKey = "ǂ";

    /// <summary>The key of the background brush of a popup (U+01C3).</summary>
    internal const string PopupBackgroundKey = "ǃ";

    /// <summary>The key of the background brush of the check mark of a submenu item (U+01C4).</summary>
    internal const string GlyphBackgroundKey = "Ǆ";

    /// <summary>The key of the background brush of a menu header whose submenu is open (U+01C5).</summary>
    internal const string OpenHeaderBackgroundKey = "ǅ";

    /// <summary>The key of the background brush of a tool bar tray (U+01C6).</summary>
    internal const string TrayBackgroundKey = "ǆ";

    /// <summary>The key of the background brush of a horizontal tool bar (U+01C7).</summary>
    internal const string BarBackgroundKey = "Ǉ";

    /// <summary>The key of the background brush of a vertical tool bar and of the strip of the icons of a submenu (U+01C8).</summary>
    internal const string VerticalBackgroundKey = "ǈ";

    /// <summary>The key of the brush of the dots of the grip and of the arrow of the disabled overflow button (U+01C9).</summary>
    internal const string GripKey = "ǉ";

    /// <summary>The key of the background brush of the overflow button of a horizontal tool bar (U+01CA).</summary>
    internal const string OverflowBackgroundKey = "Ǌ";

    /// <summary>The key of the background brush of the overflow button of a vertical tool bar (U+01CB).</summary>
    internal const string VerticalOverflowBackgroundKey = "ǋ";

    /// <summary>The key of the geometry of the check mark of the menu of a tool bar (U+01CC).</summary>
    internal const string CheckKey = "ǌ";

    /// <summary>The key of the style of the border that holds the items of a tool bar (U+01CD).</summary>
    internal const string BorderStyleKey = "Ǎ";

    /// <summary>The key of the style of the toggle button of the drop-down of a combo box of a tool bar (U+01CE).</summary>
    internal const string ComboToggleKey = "ǎ";

    /// <summary>The key of the style of the grip of a tool bar (U+01CF).</summary>
    internal const string GripStyleKey = "Ǐ";

    /// <summary>The key of the style of the overflow button of a horizontal tool bar (U+01D0).</summary>
    internal const string OverflowButtonKey = "ǐ";

    /// <summary>The key of the style of the overflow button of a vertical tool bar (U+01D1).</summary>
    internal const string VerticalOverflowButtonKey = "Ǒ";

    /// <summary>The name of the root grid of the template of a tool bar.</summary>
    internal const string GridName = "Grid";

    /// <summary>The name of the grid of the overflow button and the overflow popup.</summary>
    internal const string OverflowGridName = "OverflowGrid";

    /// <summary>The name of the toggle button that opens the overflow.</summary>
    internal const string OverflowButtonName = "OverflowButton";

    /// <summary>The name of the popup of the overflow.</summary>
    internal const string OverflowPopupName = "OverflowPopup";

    /// <summary>The name of the shadow around a popup.</summary>
    internal const string ShadowName = "Shdw";

    /// <summary>The name of the border around the overflow panel.</summary>
    internal const string SubMenuBorderName = "ToolBarSubMenuBorder";

    /// <summary>The name of the panel of the overflow items.</summary>
    internal const string OverflowPanelName = "PART_ToolBarOverflowPanel";

    /// <summary>The name of the border around the grip, the header and the items.</summary>
    internal const string MainPanelBorderName = "MainPanelBorder";

    /// <summary>The name of the grip.</summary>
    internal const string ThumbName = "ToolBarThumb";

    /// <summary>The name of the presenter of the header.</summary>
    internal const string HeaderName = "ToolBarHeader";

    /// <summary>The name of the panel of the items.</summary>
    internal const string PanelName = "PART_ToolBarPanel";

    /// <summary>The name of the border of the template of an overflow button.</summary>
    internal const string BorderName = "Bd";

    /// <summary>The light blue of the backgrounds of the tool bars and the popups.</summary>
    private const string LightBlue = "#FFEEF5FD";

    /// <summary>The radius of the rounded corners.</summary>
    private const double Radius = 3;

    /// <summary>The size of a tile of the dots of the grip.</summary>
    private const double TileSize = 4;

    /// <summary>The long side of the glyph of the overflow button.</summary>
    private const double GlyphLong = 7;

    /// <summary>The short side of the glyph of the overflow button.</summary>
    private const double GlyphShort = 6;

    /// <summary>The color of the shadow of a popup.</summary>
    private const string ShadowColor = "#71000000";

    /// <summary>The margin of the shadow of a popup.</summary>
    private const string ShadowMargin = "0,0,5,5";

    /// <summary>The width at which the overflow panel wraps its rows.</summary>
    private const double OverflowWrapWidth = 200;

    /// <summary>The size of the grip of a tool bar along its orientation.</summary>
    private const double GripSize = 10;

    /// <summary>Adds the brushes and the styles to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        AddBrushes(dictionary);
        dictionary.Add(CheckKey, ThemeParts.CreateGeometry("M 0,2.5 L 2.5,5 L 7,0.5"));
        dictionary.Add(BorderStyleKey, CreateBorderStyle());
        ToolBarItemStyles.AddTo(dictionary);
        ToolBarEditorStyles.AddTo(dictionary);
        ToolBarMenuStyles.AddTo(dictionary);
        dictionary.Add(GripStyleKey, CreateGripStyle(dictionary));
        dictionary.Add(OverflowButtonKey, CreateOverflowButtonStyle(dictionary, false));
        dictionary.Add(VerticalOverflowButtonKey, CreateOverflowButtonStyle(dictionary, true));
        dictionary.Add(typeof(ToolBar), CreateToolBarStyle(dictionary));
        dictionary.Add(typeof(ToolBarTray), CreateTrayStyle(dictionary));
    }

    /// <summary>Creates a dynamic reference to a system color.</summary>
    /// <param name="key">The key of the system brush.</param>
    /// <returns>The reference.</returns>
    internal static DynamicResourceExtension System(ResourceKey key) => new(key);

    /// <summary>Creates the trigger that gives an element the brush of the system while the high contrast setting is on.</summary>
    /// <param name="property">The property that takes the brush.</param>
    /// <param name="key">The key of the system brush.</param>
    /// <returns>The trigger.</returns>
    internal static DataTrigger CreateHighContrastTrigger(DependencyProperty property, ResourceKey key)
    {
        var trigger = new DataTrigger { Binding = SystemParametersProxy.CreateHighContrastBinding(), Value = true };
        trigger.Setters.Add(new Setter(property, System(key)));
        return trigger;
    }

    /// <summary>Creates the trigger of a toolbar element that sets the border and the background of the states of the mouse and the keyboard.</summary>
    /// <param name="property">The property that activates the trigger.</param>
    /// <param name="borderKey">The key of the border brush.</param>
    /// <param name="backgroundKey">The key of the background brush.</param>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <param name="target">The name of the part that takes the brushes, or null for the control itself.</param>
    /// <returns>The trigger.</returns>
    internal static Trigger CreateStateTrigger(DependencyProperty property, string borderKey, string backgroundKey, ResourceDictionary dictionary, string? target) =>
        ThemeParts.CreateTrigger(
            property,
            true,
            new Setter(target is null ? Control.BorderBrushProperty : Border.BorderBrushProperty, dictionary[borderKey], target),
            new Setter(target is null ? Control.BackgroundProperty : Border.BackgroundProperty, dictionary[backgroundKey], target));

    /// <summary>Creates a popup shadow with the setters that a drop shadow of the system gives it.</summary>
    /// <param name="sourceName">The name of the popup whose drop shadow setting the trigger follows.</param>
    /// <returns>The trigger.</returns>
    internal static Trigger CreateShadowTrigger(string sourceName)
    {
        var trigger = new Trigger { SourceName = sourceName, Property = Popup.HasDropShadowProperty, Value = true };
        trigger.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(ShadowMargin), ShadowName));
        trigger.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true, ShadowName));
        trigger.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, (Color)ColorConverter.ConvertFromString(ShadowColor)!, ShadowName));
        return trigger;
    }

    /// <summary>Adds the brushes of the tool bars to the theme dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    private static void AddBrushes(ResourceDictionary dictionary)
    {
        dictionary.Add(GlyphHighlightKey, ThemeParts.CreateBrush(LightBlue));
        dictionary.Add(DisabledBackgroundKey, ThemeParts.CreateBrush("#FFDADADA"));
        dictionary.Add(DisabledBorderKey, ThemeParts.CreateBrush("#FFDADADA"));
        dictionary.Add(SeparatorKey, ThemeParts.CreateBrush("#FFB6BDC5"));
        dictionary.Add(HoverBackgroundKey, ThemeParts.CreateBrush("#210080FF"));
        dictionary.Add(HoverBorderKey, ThemeParts.CreateBrush("#80DADADA"));
        dictionary.Add(CheckedBackgroundKey, ThemeParts.CreateBrush("#400080FF"));
        dictionary.Add(PressedBackgroundKey, ThemeParts.CreateBrush("#400080FF"));
        dictionary.Add(PressedBorderKey, ThemeParts.CreateBrush("#90006CD9"));
        dictionary.Add(PopupBorderKey, ThemeParts.CreateBrush("#FFB6BDC5"));
        dictionary.Add(PopupBackgroundKey, ThemeParts.CreateBrush(LightBlue));
        dictionary.Add(GlyphBackgroundKey, ThemeParts.CreateBrush("#FF212121"));
        dictionary.Add(OpenHeaderBackgroundKey, ThemeParts.CreateBrush(LightBlue));
        dictionary.Add(TrayBackgroundKey, ThemeParts.CreateBrush(LightBlue));
        dictionary.Add(BarBackgroundKey, ThemeParts.CreateBrush(LightBlue));
        dictionary.Add(VerticalBackgroundKey, ThemeParts.CreateBrush(LightBlue));
        dictionary.Add(GripKey, ThemeParts.CreateBrush("#FF6D6D6D"));
        dictionary.Add(OverflowBackgroundKey, ThemeParts.CreateBrush(LightBlue));
        dictionary.Add(VerticalOverflowBackgroundKey, ThemeParts.CreateBrush(LightBlue));
    }

    /// <summary>Creates the style of the border around the items of a tool bar: rounded corners and room for the overflow button.</summary>
    /// <returns>The style.</returns>
    private static Style CreateBorderStyle()
    {
        var style = new Style(typeof(Border));
        var highContrast = new DataTrigger { Binding = SystemParametersProxy.CreateHighContrastBinding(), Value = true };
        highContrast.Setters.Add(new Setter(Border.CornerRadiusProperty, new CornerRadius(0)));
        style.Triggers.Add(highContrast);
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("0,0,11,0")));
        style.Setters.Add(new Setter(Border.CornerRadiusProperty, new CornerRadius(Radius)));
        style.Seal();
        return style;
    }

    /// <summary>Creates the style of the grip of a tool bar: a field of dots, with the cursor that moves the tool bar.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The style.</returns>
    private static Style CreateGripStyle(ResourceDictionary dictionary)
    {
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(Brushes.White, null, ThemeParts.CreateGeometry("M 1 1 L 1 3 L 3 3 L 3 1 z")));
        group.Children.Add(new GeometryDrawing((Brush)dictionary[GripKey]!, null, ThemeParts.CreateGeometry("M 0 0 L 0 2 L 2 2 L 2 0 z")));
        group.Freeze();
        var dots = new DrawingBrush(group)
        {
            Viewbox = new(0, 0, TileSize, TileSize),
            Viewport = new(0, 0, TileSize, TileSize),
            TileMode = TileMode.Tile,
            ViewportUnits = BrushMappingMode.Absolute,
            ViewboxUnits = BrushMappingMode.Absolute,
        };
        dots.Freeze();
        var field = new FrameworkElementFactory(typeof(Rectangle));
        field.SetValue(Shape.FillProperty, dots);
        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.PaddingProperty, Control.PaddingProperty);
        border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border.AppendChild(field);
        var template = new ControlTemplate(typeof(Thumb)) { VisualTree = border };
        template.Triggers.Add(ThemeParts.CreateTrigger(UIElement.IsMouseOverProperty, true, new Setter(FrameworkElement.CursorProperty, Cursors.SizeAll)));
        var style = new Style(typeof(Thumb));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        style.Seal();
        return style;
    }

    /// <summary>Creates the style of the overflow button: an arrow below, or beside, two lines, in a border with rounded corners on the side of the edge.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <param name="vertical">Whether the style is the one of a vertical tool bar.</param>
    /// <returns>The style.</returns>
    private static Style CreateOverflowButtonStyle(ResourceDictionary dictionary, bool vertical)
    {
        var style = new Style(typeof(ToggleButton));
        style.Triggers.Add(CreateHighContrastTrigger(Control.BackgroundProperty, SystemColors.ControlBrushKey));
        style.Setters.Add(new Setter(Control.BackgroundProperty, dictionary[vertical ? VerticalOverflowBackgroundKey : OverflowBackgroundKey]));
        style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 0.0));
        style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
        var canvas = CreateOverflowGlyph(vertical);
        var border = new FrameworkElementFactory(typeof(Border), BorderName);
        border.SetValue(Border.CornerRadiusProperty, vertical ? new CornerRadius(0, 0, Radius, Radius) : new CornerRadius(0, Radius, Radius, 0));
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border.AppendChild(canvas);
        var template = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border };
        template.Triggers.Add(ThemeParts.CreateTrigger(UIElement.IsMouseOverProperty, true, new Setter(Border.BackgroundProperty, dictionary[HoverBackgroundKey], BorderName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(UIElement.IsKeyboardFocusedProperty, true, new Setter(Border.BackgroundProperty, dictionary[HoverBackgroundKey], BorderName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(UIElement.IsEnabledProperty, false, new Setter(Control.ForegroundProperty, dictionary[GripKey])));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        style.Seal();
        return style;
    }

    /// <summary>Creates the canvas that draws the glyph of an overflow button: two lines and an arrow, each white and then in the foreground.</summary>
    /// <param name="vertical">Whether the glyph is the one of a vertical tool bar, which points to the right.</param>
    /// <returns>The factory of the canvas.</returns>
    private static FrameworkElementFactory CreateOverflowGlyph(bool vertical)
    {
        var canvas = new FrameworkElementFactory(typeof(Canvas));
        canvas.SetValue(FrameworkElement.WidthProperty, vertical ? GlyphLong : GlyphShort);
        canvas.SetValue(FrameworkElement.HeightProperty, vertical ? GlyphShort : GlyphLong);
        canvas.SetValue(FrameworkElement.MarginProperty, vertical ? ThemeParts.ParseThickness("2,7,2,2") : ThemeParts.ParseThickness("7,2,2,2"));
        canvas.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        canvas.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        canvas.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        canvas.AppendChild(CreateGlyphPath(true, false, vertical ? "M 1.5 1 L 1.5 6" : "M 1 1.5 L 6 1.5"));
        canvas.AppendChild(CreateGlyphPath(false, false, vertical ? "M 0.5 0 L 0.5 5" : "M 0 0.5 L 5 0.5"));
        canvas.AppendChild(CreateGlyphPath(true, true, vertical ? "M 3.5 0.5 L 7 3.5 L 4 6.5 Z" : "M 0.5 4 L 6.5 4 L 3.5 7 Z"));
        canvas.AppendChild(CreateGlyphPath(false, true, vertical ? "M 3 -0.5 L 6 2.5 L 3 5.5 Z" : "M -0.5 3 L 5.5 3 L 2.5 6 Z"));
        return canvas;
    }

    /// <summary>Creates a path of the glyph of an overflow button.</summary>
    /// <param name="white">Whether the path is white, otherwise it takes the foreground of the button.</param>
    /// <param name="filled">Whether the path is filled, otherwise it is stroked.</param>
    /// <param name="data">The data of the path.</param>
    /// <returns>The factory of the path.</returns>
    private static FrameworkElementFactory CreateGlyphPath(bool white, bool filled, string data)
    {
        var path = new FrameworkElementFactory(typeof(ShapePath));
        var property = filled ? Shape.FillProperty : Shape.StrokeProperty;
        if (white)
        {
            path.SetValue(property, Brushes.White);
        }
        else
        {
            ThemeParts.TemplateBind(path, property, Control.ForegroundProperty);
        }

        path.SetValue(ShapePath.DataProperty, ThemeParts.CreateGeometry(data));
        return path;
    }

    /// <summary>Creates the style of a tool bar.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and the styles.</param>
    /// <returns>The style.</returns>
    private static Style CreateToolBarStyle(ResourceDictionary dictionary)
    {
        var style = new Style(typeof(ToolBar));
        style.Triggers.Add(CreateHighContrastTrigger(Control.BackgroundProperty, SystemColors.ControlBrushKey));
        style.Setters.Add(new Setter(Control.BackgroundProperty, dictionary[BarBackgroundKey]));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateToolBarTemplate(dictionary)));
        return style;
    }

    /// <summary>Creates the template of a tool bar.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and the styles.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateToolBarTemplate(ResourceDictionary dictionary)
    {
        var root = new FrameworkElementFactory(typeof(Grid), GridName);
        root.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("3,1,1,1"));
        root.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        root.AppendChild(CreateOverflowGrid(dictionary));
        root.AppendChild(CreateMainBorder(dictionary));
        var template = new ControlTemplate(typeof(ToolBar)) { VisualTree = root };
        template.Triggers.Add(ThemeParts.CreateTrigger(ToolBar.IsOverflowOpenProperty, true, new Setter(UIElement.IsEnabledProperty, false, ThumbName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(HeaderedItemsControl.HeaderProperty, null, new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, HeaderName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(ToolBarTray.IsLockedProperty, true, new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, ThumbName)));
        template.Triggers.Add(CreateShadowTrigger(OverflowPopupName));
        template.Triggers.Add(CreateVerticalTrigger(dictionary));
        template.Triggers.Add(ThemeParts.CreateTrigger(UIElement.IsEnabledProperty, false, new Setter(Control.ForegroundProperty, System(SystemColors.GrayTextBrushKey))));
        template.Seal();
        return template;
    }

    /// <summary>Creates the grid of the overflow button and the popup of the overflow.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and the styles.</param>
    /// <returns>The factory of the grid.</returns>
    private static FrameworkElementFactory CreateOverflowGrid(ResourceDictionary dictionary)
    {
        var button = new FrameworkElementFactory(typeof(ToggleButton), OverflowButtonName);
        button.SetValue(FrameworkElement.FocusVisualStyleProperty, null);
        ThemeParts.TemplateBind(button, UIElement.IsEnabledProperty, ToolBar.HasOverflowItemsProperty);
        button.SetValue(FrameworkElement.StyleProperty, dictionary[OverflowButtonKey]);
        button.SetBinding(ToggleButton.IsCheckedProperty, ThemeParts.CreateTemplatedParentBinding(ToolBar.IsOverflowOpenProperty, BindingMode.TwoWay));
        button.SetValue(ButtonBase.ClickModeProperty, ClickMode.Press);
        var panel = new FrameworkElementFactory(typeof(ToolBarOverflowPanel), OverflowPanelName);
        panel.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("2,2,2,2"));
        panel.SetValue(ToolBarOverflowPanel.WrapWidthProperty, OverflowWrapWidth);
        panel.SetValue(UIElement.FocusableProperty, true);
        panel.SetValue(FrameworkElement.FocusVisualStyleProperty, null);
        panel.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        panel.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        ThemeParts.TemplateBind(panel, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        var border = new FrameworkElementFactory(typeof(Border), SubMenuBorderName);
        border.SetValue(Border.BackgroundProperty, dictionary[PopupBackgroundKey]);
        border.SetValue(Border.BorderBrushProperty, dictionary[PopupBorderKey]);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        border.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        border.AppendChild(panel);
        var shadow = new FrameworkElementFactory(typeof(SystemDropShadowChrome), ShadowName);
        shadow.SetValue(SystemDropShadowChrome.ColorProperty, Colors.Transparent);
        shadow.AppendChild(border);
        var popup = new FrameworkElementFactory(typeof(Popup), OverflowPopupName);
        popup.SetValue(Popup.AllowsTransparencyProperty, true);
        popup.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup.SetBinding(Popup.IsOpenProperty, ThemeParts.CreateTemplatedParentBinding(ToolBar.IsOverflowOpenProperty));
        popup.SetValue(Popup.StaysOpenProperty, false);
        popup.SetValue(UIElement.FocusableProperty, false);
        popup.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.ComboBoxPopupAnimationKey);
        popup.AppendChild(shadow);
        var grid = new FrameworkElementFactory(typeof(Grid), OverflowGridName);
        grid.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        grid.AppendChild(button);
        grid.AppendChild(popup);
        return grid;
    }

    /// <summary>Creates the border around the grip, the header and the panel of the items.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and the styles.</param>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateMainBorder(ResourceDictionary dictionary)
    {
        var thumb = new FrameworkElementFactory(typeof(Thumb), ThumbName);
        thumb.SetValue(FrameworkElement.StyleProperty, dictionary[GripStyleKey]);
        thumb.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("-3,-1,0,0"));
        thumb.SetValue(FrameworkElement.WidthProperty, GripSize);
        thumb.SetValue(Control.PaddingProperty, ThemeParts.ParseThickness("6,5,1,6"));
        var header = new FrameworkElementFactory(typeof(ContentPresenter), HeaderName);
        header.SetValue(ContentPresenter.ContentSourceProperty, "Header");
        header.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        header.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        header.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("4,0,4,0"));
        ThemeParts.TemplateBind(header, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        var items = new FrameworkElementFactory(typeof(ToolBarPanel), PanelName);
        items.SetValue(Panel.IsItemsHostProperty, true);
        items.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("0,1,2,2"));
        ThemeParts.TemplateBind(items, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        var dock = new FrameworkElementFactory(typeof(DockPanel));
        dock.SetValue(KeyboardNavigation.TabIndexProperty, 1);
        dock.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        dock.AppendChild(thumb);
        dock.AppendChild(header);
        dock.AppendChild(items);
        var border = new FrameworkElementFactory(typeof(Border), MainPanelBorderName);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(border, Border.PaddingProperty, Control.PaddingProperty);
        border.SetValue(FrameworkElement.StyleProperty, dictionary[BorderStyleKey]);
        border.AppendChild(dock);
        return border;
    }

    /// <summary>Creates the trigger that turns the template of a tool bar to the vertical orientation.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and the styles.</param>
    /// <returns>The trigger.</returns>
    private static Trigger CreateVerticalTrigger(ResourceDictionary dictionary)
    {
        var trigger = new Trigger { Property = ToolBar.OrientationProperty, Value = Orientation.Vertical };
        var setters = trigger.Setters;
        setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("1,3,1,1"), GridName));
        setters.Add(new Setter(FrameworkElement.StyleProperty, dictionary[VerticalOverflowButtonKey], OverflowButtonName));
        setters.Add(new Setter(FrameworkElement.HeightProperty, GripSize, ThumbName));
        setters.Add(new Setter(FrameworkElement.WidthProperty, double.NaN, ThumbName));
        setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("-1,-3,0,0"), ThumbName));
        setters.Add(new Setter(Control.PaddingProperty, ThemeParts.ParseThickness("5,6,6,1"), ThumbName));
        setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("0,0,0,4"), HeaderName));
        setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("1,0,2,2"), PanelName));
        setters.Add(new Setter(DockPanel.DockProperty, Dock.Top, ThumbName));
        setters.Add(new Setter(DockPanel.DockProperty, Dock.Top, HeaderName));
        setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch, OverflowGridName));
        setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom, OverflowGridName));
        setters.Add(new Setter(Popup.PlacementProperty, PlacementMode.Right, OverflowPopupName));
        setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("0,0,0,11"), MainPanelBorderName));
        setters.Add(new Setter(Control.BackgroundProperty, dictionary[VerticalBackgroundKey]));
        return trigger;
    }

    /// <summary>Creates the style of a tool bar tray, which gives it its background.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The style.</returns>
    private static Style CreateTrayStyle(ResourceDictionary dictionary)
    {
        var style = new Style(typeof(ToolBarTray));
        style.Setters.Add(new Setter(ToolBarTray.BackgroundProperty, dictionary[TrayBackgroundKey]));
        style.Triggers.Add(CreateHighContrastTrigger(ToolBarTray.BackgroundProperty, SystemColors.ControlBrushKey));
        return style;
    }
}
