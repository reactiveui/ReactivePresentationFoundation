// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Microsoft.Windows.Themes;

/// <summary>
/// The styles of the Aero2 theme dictionary for <see cref="Menu"/> and <see cref="ContextMenu"/>, the template of the content of a submenu and the
/// brushes and geometries that the templates of <see cref="MenuItem"/> share with them.
/// </summary>
internal static class MenuStyles
{
    /// <summary>The key of the background of a menu and of its submenus (U+015B).</summary>
    internal const string BackgroundKey = "ś";

    /// <summary>The key of the border brush of a submenu (U+015C).</summary>
    internal const string SubmenuBorderKey = "Ŝ";

    /// <summary>The key of the text color of a menu (U+015D).</summary>
    internal const string ForegroundKey = "ŝ";

    /// <summary>The key of the brush of the separators (U+015E).</summary>
    internal const string SeparatorKey = "Ş";

    /// <summary>The key of the text color of a disabled item (U+0161).</summary>
    internal const string DisabledForegroundKey = "š";

    /// <summary>The key of the background of the check mark of a submenu item (U+0162).</summary>
    internal const string CheckBackgroundKey = "Ţ";

    /// <summary>The key of the border of the check mark of a submenu item (U+0163).</summary>
    internal const string CheckBorderKey = "ţ";

    /// <summary>The key of the background of a highlighted item (U+0164).</summary>
    internal const string HighlightBackgroundKey = "Ť";

    /// <summary>The key of the border of a highlighted item (U+0165).</summary>
    internal const string HighlightBorderKey = "ť";

    /// <summary>The key of the background of a highlighted item that is disabled (U+0166).</summary>
    internal const string DisabledHighlightBackgroundKey = "Ŧ";

    /// <summary>The key of the border of a highlighted item that is disabled (U+0167).</summary>
    internal const string DisabledHighlightBorderKey = "ŧ";

    /// <summary>The key of the arrow that points to a submenu (U+016A).</summary>
    internal const string ArrowKey = "Ū";

    /// <summary>The key of the check mark (U+016B).</summary>
    internal const string CheckKey = "ū";

    /// <summary>The name of the border around the content of a context menu.</summary>
    internal const string ContextMenuBorderName = "ContextMenuBorder";

    /// <summary>The name of the scroll viewer of a context menu.</summary>
    internal const string ContextMenuScrollViewerName = "ContextMenuScrollViewer";

    /// <summary>The name of the shadow of a context menu.</summary>
    internal const string ShadowName = "Shdw";

    /// <summary>The name of the rectangle that keeps the background of a scrolled menu opaque.</summary>
    internal const string OpaqueRectName = "OpaqueRect";

    /// <summary>The geometry of the arrow that points to a submenu.</summary>
    private const string ArrowData = "M 0,0 L 4,3.5 L 0,7 Z";

    /// <summary>The geometry of the check mark.</summary>
    private const string CheckData = "F1 M 10.0,1.2 L 4.7,9.1 L 4.5,9.1 L 0,5.2 L 1.3,3.5 L 4.3,6.1L 8.3,0 L 10.0,1.2 Z";

    /// <summary>The background of a context menu.</summary>
    private const string ContextMenuBackground = "#FFF5F5F5";

    /// <summary>The border of a context menu.</summary>
    private const string ContextMenuBorderColor = "#FF959595";

    /// <summary>The margin of the shadow of a context menu that has one.</summary>
    private const string ShadowMargin = "0,0,5,5";

    /// <summary>The color of the shadow of a context menu that has one.</summary>
    private const string ShadowColor = "#71000000";

    /// <summary>The margin of the scroll viewer of a context menu.</summary>
    private const string ScrollViewerMargin = "1,0";

    /// <summary>The padding of a context menu.</summary>
    private const double ContextMenuPadding = 2;

    /// <summary>The padding of the border of a submenu.</summary>
    private const double SubmenuPadding = 2;

    /// <summary>The number of columns the scroll viewer of a context menu spans.</summary>
    private const int SpannedColumns = 2;

    /// <summary>The width of the icon column that the gutter fills.</summary>
    private const double GutterWidth = 28;

    /// <summary>The corner radius of the gutter.</summary>
    private const double GutterRadius = 2;

    /// <summary>Gets the key of the scroll viewer style that menus share, which is built into the framework.</summary>
    internal static ComponentResourceKey ScrollViewerKey { get; } = new(typeof(FrameworkElement), "MenuScrollViewer");

    /// <summary>Gets the key of the template of the content of a submenu.</summary>
    internal static ComponentResourceKey SubmenuContentKey { get; } = new(typeof(FrameworkElement), "SubmenuContent");

    /// <summary>Adds the brushes, geometries and styles to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add(BackgroundKey, ThemeParts.CreateBrush("#FFF0F0F0"));
        dictionary.Add(SubmenuBorderKey, ThemeParts.CreateBrush("#FF999999"));
        dictionary.Add(ForegroundKey, ThemeParts.CreateBrush("#FF212121"));
        dictionary.Add(SeparatorKey, ThemeParts.CreateBrush("#FFD7D7D7"));
        dictionary.Add("ş", ThemeParts.CreateBrush("#3DDADADA"));
        dictionary.Add("Š", ThemeParts.CreateBrush("#FFDADADA"));
        dictionary.Add(DisabledForegroundKey, ThemeParts.CreateBrush("#FF707070"));
        dictionary.Add(CheckBackgroundKey, ThemeParts.CreateBrush("#3D26A0DA"));
        dictionary.Add(CheckBorderKey, ThemeParts.CreateBrush("#FF26A0DA"));
        dictionary.Add(HighlightBackgroundKey, ThemeParts.CreateBrush("#3D26A0DA"));
        dictionary.Add(HighlightBorderKey, ThemeParts.CreateBrush("#FF26A0DA"));
        dictionary.Add(DisabledHighlightBackgroundKey, ThemeParts.CreateBrush("#0A000000"));
        dictionary.Add(DisabledHighlightBorderKey, ThemeParts.CreateBrush("#21000000"));
        dictionary.Add(ArrowKey, ThemeParts.CreateGeometry(ArrowData));
        dictionary.Add(CheckKey, ThemeParts.CreateGeometry(CheckData));
        dictionary.Add(typeof(Menu), CreateMenuStyle(dictionary));
        dictionary.Add(typeof(ContextMenu), CreateContextMenuStyle());
        dictionary.Add(SubmenuContentKey, CreateSubmenuContentTemplate(dictionary));
    }

    /// <summary>Creates the canvas that holds an opaque rectangle the size of a border, so that the background of a scrolled menu does not show through.</summary>
    /// <param name="borderName">The name of the border.</param>
    /// <returns>The factory of the canvas.</returns>
    internal static FrameworkElementFactory CreateOpaqueCanvas(string borderName)
    {
        var rectangle = new FrameworkElementFactory(typeof(Rectangle), OpaqueRectName);
        rectangle.SetBinding(FrameworkElement.HeightProperty, CreateElementBinding(borderName, FrameworkElement.ActualHeightProperty));
        rectangle.SetBinding(FrameworkElement.WidthProperty, CreateElementBinding(borderName, FrameworkElement.ActualWidthProperty));
        rectangle.SetBinding(Shape.FillProperty, CreateElementBinding(borderName, Border.BackgroundProperty));
        var canvas = new FrameworkElementFactory(typeof(Canvas));
        canvas.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        canvas.AppendChild(rectangle);
        return canvas;
    }

    /// <summary>Creates the trigger that moves the opaque rectangle with the scroll offsets while the content is scrolled by pixel.</summary>
    /// <param name="viewerName">The name of the scroll viewer.</param>
    /// <returns>The trigger.</returns>
    internal static Trigger CreateScrollingTrigger(string viewerName)
    {
        var trigger = new Trigger { SourceName = viewerName, Property = ScrollViewer.CanContentScrollProperty, Value = false };
        trigger.Setters.Add(new Setter(Canvas.TopProperty, CreateElementBinding(viewerName, ScrollViewer.VerticalOffsetProperty), OpaqueRectName));
        trigger.Setters.Add(new Setter(Canvas.LeftProperty, CreateElementBinding(viewerName, ScrollViewer.HorizontalOffsetProperty), OpaqueRectName));
        return trigger;
    }

    /// <summary>Creates a binding to a property of a named element of the template.</summary>
    /// <param name="elementName">The name of the element.</param>
    /// <param name="property">The property of the element.</param>
    /// <returns>The binding.</returns>
    internal static Binding CreateElementBinding(string elementName, DependencyProperty property) =>
        new() { ElementName = elementName, Path = new(property) };

    /// <summary>Adds the setters of the font of the menus of the system.</summary>
    /// <param name="style">The style.</param>
    internal static void AddFontSetters(Style style)
    {
        style.Setters.Add(new Setter(Control.FontFamilyProperty, new DynamicResourceExtension(SystemFonts.MenuFontFamilyKey)));
        style.Setters.Add(new Setter(Control.FontSizeProperty, new DynamicResourceExtension(SystemFonts.MenuFontSizeKey)));
        style.Setters.Add(new Setter(Control.FontStyleProperty, new DynamicResourceExtension(SystemFonts.MenuFontStyleKey)));
        style.Setters.Add(new Setter(Control.FontWeightProperty, new DynamicResourceExtension(SystemFonts.MenuFontWeightKey)));
    }

    /// <summary>Creates the style of a menu: the text of the system menu font, and a border around the items.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The style.</returns>
    private static Style CreateMenuStyle(ResourceDictionary dictionary)
    {
        var style = new Style(typeof(Menu));
        style.Setters.Add(new Setter(Control.BackgroundProperty, dictionary[BackgroundKey]));
        AddFontSetters(style);
        style.Setters.Add(new Setter(Control.ForegroundProperty, dictionary[ForegroundKey]));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var items = new FrameworkElementFactory(typeof(ItemsPresenter));
        ThemeParts.TemplateBind(items, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(border, Border.PaddingProperty, Control.PaddingProperty);
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border.AppendChild(items);
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(Menu)) { VisualTree = border }));
        return style;
    }

    /// <summary>Creates the style of a context menu.</summary>
    /// <returns>The style.</returns>
    private static Style CreateContextMenuStyle()
    {
        var style = new Style(typeof(ContextMenu));
        style.Setters.Add(new Setter(Control.BackgroundProperty, ThemeParts.CreateBrush(ContextMenuBackground)));
        AddFontSetters(style);
        style.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey)));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeParts.CreateBrush(ContextMenuBorderColor)));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(ContextMenuPadding)));
        style.Setters.Add(new Setter(Grid.IsSharedSizeScopeProperty, true));
        style.Setters.Add(new Setter(ContextMenu.HasDropShadowProperty, new DynamicResourceExtension(SystemParameters.DropShadowKey)));
        style.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateContextMenuTemplate()));
        return style;
    }

    /// <summary>
    /// Creates the template of a context menu: a shadow around a border around a scroll viewer that holds an opaque rectangle, the gutter
    /// of the icons with its two lines, and the items.
    /// </summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateContextMenuTemplate()
    {
        var items = new FrameworkElementFactory(typeof(ItemsPresenter), MenuItemStyles.ItemsPresenterName);
        ThemeParts.TemplateBind(items, FrameworkElement.MarginProperty, Control.PaddingProperty);
        items.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        ThemeParts.TemplateBind(items, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        grid.AppendChild(CreateOpaqueCanvas(ContextMenuBorderName));
        grid.AppendChild(CreateGutter());
        grid.AppendChild(CreateGutterLine("29,2,0,2", ThemeParts.CreateBrush("#FFE2E3E3")));
        grid.AppendChild(CreateGutterLine("30,2,0,2", Brushes.White));
        grid.AppendChild(items);
        var viewer = new FrameworkElementFactory(typeof(ScrollViewer), ContextMenuScrollViewerName);
        viewer.SetValue(Grid.ColumnSpanProperty, SpannedColumns);
        viewer.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(ScrollViewerMargin));
        viewer.SetResourceReference(FrameworkElement.StyleProperty, ScrollViewerKey);
        viewer.AppendChild(grid);
        var border = new FrameworkElementFactory(typeof(Border), ContextMenuBorderName);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        border.AppendChild(viewer);
        var shadow = new FrameworkElementFactory(typeof(SystemDropShadowChrome), ShadowName);
        shadow.SetValue(SystemDropShadowChrome.ColorProperty, Colors.Transparent);
        shadow.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        shadow.AppendChild(border);
        var template = new ControlTemplate(typeof(ContextMenu)) { VisualTree = shadow };
        var withShadow = ThemeParts.CreateTrigger(
            ContextMenu.HasDropShadowProperty,
            true,
            new Setter(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(ShadowMargin), ShadowName),
            new Setter(SystemDropShadowChrome.ColorProperty, (Color)ColorConverter.ConvertFromString(ShadowColor)!, ShadowName));
        template.Triggers.Add(withShadow);
        template.Triggers.Add(CreateScrollingTrigger(ContextMenuScrollViewerName));
        return template;
    }

    /// <summary>Creates the gray rounded strip behind the icons of a context menu.</summary>
    /// <returns>The factory of the rectangle.</returns>
    private static FrameworkElementFactory CreateGutter()
    {
        var gutter = new FrameworkElementFactory(typeof(Rectangle));
        gutter.SetValue(Shape.FillProperty, ThemeParts.CreateBrush("#FFF1F1F1"));
        gutter.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        gutter.SetValue(FrameworkElement.WidthProperty, GutterWidth);
        gutter.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("1,2"));
        gutter.SetValue(Rectangle.RadiusXProperty, GutterRadius);
        gutter.SetValue(Rectangle.RadiusYProperty, GutterRadius);
        return gutter;
    }

    /// <summary>Creates one of the two lines beside the strip of the icons of a context menu.</summary>
    /// <param name="margin">The margin of the line, in XAML notation.</param>
    /// <param name="fill">The color of the line.</param>
    /// <returns>The factory of the rectangle.</returns>
    private static FrameworkElementFactory CreateGutterLine(string margin, Brush fill)
    {
        var line = new FrameworkElementFactory(typeof(Rectangle));
        line.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        line.SetValue(FrameworkElement.WidthProperty, 1.0);
        line.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(margin));
        line.SetValue(Shape.FillProperty, fill);
        return line;
    }

    /// <summary>Creates the template of the content of a submenu: a border that takes the background and border of the menu around a lighter one.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateSubmenuContentTemplate(ResourceDictionary dictionary)
    {
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        var inner = new FrameworkElementFactory(typeof(Border));
        inner.SetValue(Border.BackgroundProperty, dictionary[BackgroundKey]);
        inner.AppendChild(presenter);
        var outer = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(outer, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(outer, Border.BorderBrushProperty, Control.BorderBrushProperty);
        outer.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        outer.SetValue(Border.PaddingProperty, new Thickness(SubmenuPadding));
        outer.AppendChild(inner);
        return new(typeof(ContentControl)) { VisualTree = outer };
    }
}
