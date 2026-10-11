// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>The styles of the Aero2 theme dictionary for <see cref="Window"/>, <see cref="ResizeGrip"/> and <see cref="Page"/>.</summary>
internal static class WindowStyles
{
    /// <summary>The key of the brush of the pattern of the resize grip (U+0186).</summary>
    internal const string GripBrushKey = "Ɔ";

    /// <summary>The key of the template of a window that has a resize grip (U+01E0).</summary>
    internal const string GripTemplateKey = "Ǡ";

    /// <summary>The name of the resize grip of the template of a window.</summary>
    internal const string ResizeGripName = "WindowResizeGrip";

    /// <summary>The markup of the geometry of the grip: the stepped corner.</summary>
    private const string GripShape = "M 9,0 L 11,0 L 11,11 L 0,11 L 0,9 L 3,9 L 3,6 L 6,6 L 6,3 L 9,3 z";

    /// <summary>The markup of the geometry of one dot of the pattern of the grip.</summary>
    private const string DotShape = "M 0,0 L 2,0 L 2,2 L 0,2 z ";

    /// <summary>The size of the tile of the pattern of the grip.</summary>
    private const double TileSize = 3;

    /// <summary>The margin of the stepped corner inside the grip.</summary>
    private const string GripMargin = "0,0,2,2";

    /// <summary>Adds the styles to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        var pattern = ThemeParts.CreateStopsGradient("0,0.25", "1,0.75", "#FFFFFF 0.3; #BBC5D7 0.75; #6D83A9 1");
        dictionary.Add(GripBrushKey, pattern);
        dictionary.Add(typeof(ResizeGrip), CreateResizeGripStyle(pattern));
        var gripTemplate = CreateWindowTemplate(true);
        dictionary.Add(GripTemplateKey, gripTemplate);
        dictionary.Add(typeof(Window), CreateWindowStyle(gripTemplate));
        dictionary.Add(typeof(Page), CreatePageStyle());
    }

    /// <summary>Creates the style of a resize grip: a transparent area with the stepped corner filled by a tiled pattern.</summary>
    /// <param name="pattern">The brush of the dots.</param>
    /// <returns>The style.</returns>
    private static Style CreateResizeGripStyle(Brush pattern)
    {
        var style = new Style(typeof(ResizeGrip));
        style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, new DynamicResourceExtension(SystemParameters.VerticalScrollBarWidthKey)));
        style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension(SystemParameters.HorizontalScrollBarHeightKey)));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(pattern, null, ThemeParts.CreateGeometry(DotShape)));
        group.Freeze();
        var fill = new DrawingBrush(group)
        {
            Viewbox = new(0, 0, TileSize, TileSize),
            Viewport = new(0, 0, TileSize, TileSize),
            TileMode = TileMode.Tile,
            ViewportUnits = BrushMappingMode.Absolute,
            ViewboxUnits = BrushMappingMode.Absolute,
        };
        fill.Freeze();
        var corner = new FrameworkElementFactory(typeof(ShapePath));
        corner.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        corner.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        corner.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(GripMargin));
        corner.SetValue(ShapePath.DataProperty, ThemeParts.CreateGeometry(GripShape));
        corner.SetValue(Shape.FillProperty, fill);
        var root = new FrameworkElementFactory(typeof(Grid));
        root.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        ThemeParts.TemplateBind(root, Panel.BackgroundProperty, Control.BackgroundProperty);
        root.AppendChild(corner);
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(ResizeGrip)) { VisualTree = root }));
        return style;
    }

    /// <summary>Creates the style of a window: the system colors, and the template with the resize grip while the resize mode asks for one.</summary>
    /// <param name="gripTemplate">The template of a window with a resize grip.</param>
    /// <returns>The style.</returns>
    private static Style CreateWindowStyle(ControlTemplate gripTemplate)
    {
        var style = new Style(typeof(Window));
        style.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateWindowTemplate(false)));
        style.Triggers.Add(ThemeParts.CreateTrigger(Window.ResizeModeProperty, ResizeMode.CanResizeWithGrip, new Setter(Control.TemplateProperty, gripTemplate)));
        return style;
    }

    /// <summary>Creates a template of a window: a border around the content in an adorner decorator, with a grip that shows while the window can be resized with it.</summary>
    /// <param name="withGrip">Whether the template has the resize grip.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateWindowTemplate(bool withGrip)
    {
        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        var decorator = new FrameworkElementFactory(typeof(AdornerDecorator));
        decorator.AppendChild(new(typeof(ContentPresenter)));
        var template = new ControlTemplate(typeof(Window)) { VisualTree = border };
        if (!withGrip)
        {
            border.AppendChild(decorator);
            return template;
        }

        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.AppendChild(decorator);
        var grip = new FrameworkElementFactory(typeof(ResizeGrip), ResizeGripName);
        grip.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        grip.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        grip.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        grip.SetValue(Control.IsTabStopProperty, false);
        grid.AppendChild(grip);
        border.AppendChild(grid);
        template.Triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(Window.ResizeModeProperty, ResizeMode.CanResizeWithGrip), new(Window.WindowStateProperty, WindowState.Normal)],
            new Setter(UIElement.VisibilityProperty, Visibility.Visible, ResizeGripName)));
        return template;
    }

    /// <summary>Creates the style of a page: a border that takes the background around the content of the page.</summary>
    /// <returns>The style.</returns>
    private static Style CreatePageStyle()
    {
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(Page.ContentProperty));
        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Page.BackgroundProperty);
        border.AppendChild(presenter);
        var style = new Style(typeof(Page));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate { VisualTree = border }));
        return style;
    }
}
