// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Builds the styles of the thumb that resizes the drop down of a ribbon control, and the brushes of the bar it is on.</summary>
internal static class RibbonResizeThumbStyles
{
    /// <summary>The width and height of the thumb.</summary>
    private const double ThumbSize = 11;

    /// <summary>The height of the grip of the thumb that resizes vertically only.</summary>
    private const double VerticalGripHeight = 3;

    /// <summary>The size of the dots of the pattern of the grip.</summary>
    private const double PatternSize = 3;

    /// <summary>The margin of the grip from the edge of the thumb.</summary>
    private const double GripMargin = 2;

    /// <summary>The grip of the thumb at the bottom right corner.</summary>
    private const string BottomRightGripData = "M 9,0 L 11,0 L 11,11 L 0,11 L 0,9 L 3,9 L 3,6 L 6,6 L 6,3 L 9,3 z";

    /// <summary>The grip of the thumb at the bottom left corner.</summary>
    private const string BottomLeftGripData = "M 0,0 L 2,0 L 2,3 L 5,3 L 5,6 L 8,6 L 8,9 L 11,9 L 11,11 L 0,11 z";

    /// <summary>The grip of the thumb at the top right corner.</summary>
    private const string TopRightGripData = "M 0,0 L 0,3 L 3,3 L 3,6 L 6,6 L 6,9 L 9,9 L 9,11 L 11,11 L 11,0 z";

    /// <summary>The key of the style of the thumb at the bottom right corner, which resizes in both directions.</summary>
    private static readonly ComponentResourceKey BottomRightKeyValue = new(typeof(Ribbon), "ResizeThumbBottomRightStyle");

    /// <summary>The key of the style of the thumb at the bottom left corner, which resizes in both directions.</summary>
    private static readonly ComponentResourceKey BottomLeftKeyValue = new(typeof(Ribbon), "ResizeThumbBottomLeftStyle");

    /// <summary>The key of the style of the thumb at the top right corner, which resizes in both directions.</summary>
    private static readonly ComponentResourceKey TopRightKeyValue = new(typeof(Ribbon), "ResizeThumbTopRightStyle");

    /// <summary>The key of the style of the thumb that resizes vertically only.</summary>
    private static readonly ComponentResourceKey VerticalKeyValue = new(typeof(Ribbon), "ResizeThumbVerticalStyle");

    /// <summary>The brush that tiles the dots of the grip.</summary>
    private static readonly Brush GripBrush = CreateGripBrush();

    /// <summary>Gets the key of the style of the thumb at the bottom right corner.</summary>
    internal static ComponentResourceKey BottomRightKey => BottomRightKeyValue;

    /// <summary>Gets the key of the style of the thumb at the bottom left corner.</summary>
    internal static ComponentResourceKey BottomLeftKey => BottomLeftKeyValue;

    /// <summary>Gets the key of the style of the thumb at the top right corner.</summary>
    internal static ComponentResourceKey TopRightKey => TopRightKeyValue;

    /// <summary>Gets the key of the style of the thumb that resizes vertically only.</summary>
    internal static ComponentResourceKey VerticalKey => VerticalKeyValue;

    /// <summary>Gets the brush of the bar the thumb is on.</summary>
    internal static Brush BarBackground { get; } = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xFF, 0xE5, 0xEF, 0xF9));

    /// <summary>Adds the styles of the thumbs to the resources of the default style of a control.</summary>
    /// <param name="resources">The resources.</param>
    internal static void AddTo(ResourceDictionary resources)
    {
        resources.Add(
            BottomRightKeyValue,
            CreateCornerStyle(VerticalAlignment.Bottom, HorizontalAlignment.Right, (Cursors.SizeNWSE, Cursors.SizeNESW), BottomRightGripData, new(0, 0, GripMargin, GripMargin)));
        resources.Add(
            BottomLeftKeyValue,
            CreateCornerStyle(VerticalAlignment.Bottom, HorizontalAlignment.Left, (Cursors.SizeNESW, Cursors.SizeNWSE), BottomLeftGripData, new(GripMargin, 0, 0, GripMargin)));
        resources.Add(
            TopRightKeyValue,
            CreateCornerStyle(VerticalAlignment.Top, HorizontalAlignment.Right, (Cursors.SizeNESW, Cursors.SizeNWSE), TopRightGripData, new(0, GripMargin, GripMargin, 0)));
        resources.Add(VerticalKeyValue, CreateVerticalStyle());
    }

    /// <summary>Creates the brush that tiles the dots of the grip.</summary>
    /// <returns>The frozen brush.</returns>
    private static DrawingBrush CreateGripBrush()
    {
        var drawing = new DrawingGroup();
        var dotGeometry = Geometry.Parse("M 0,0 L 2,0 L 2,2 L 0,2 z ");
        drawing.Children.Add(new GeometryDrawing(TemplateTree.CreateFrozenBrush(Color.FromArgb(0xFF, 0x6C, 0x74, 0x7D)), null, dotGeometry));
        var brush = new DrawingBrush
        {
            Drawing = drawing,
            Viewbox = new(0, 0, PatternSize, PatternSize),
            Viewport = new(0, 0, PatternSize, PatternSize),
            TileMode = TileMode.Tile,
            ViewportUnits = BrushMappingMode.Absolute,
            ViewboxUnits = BrushMappingMode.Absolute,
        };
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates the style of a thumb at a corner of the drop down, which resizes in both directions.</summary>
    /// <param name="vertical">The vertical alignment of the thumb.</param>
    /// <param name="horizontal">The horizontal alignment of the thumb.</param>
    /// <param name="cursors">The cursor over the thumb, and the cursor over it when the flow direction is right to left.</param>
    /// <param name="gripData">The path data of the grip.</param>
    /// <param name="gripMargin">The margin of the grip.</param>
    /// <returns>The style.</returns>
    private static Style CreateCornerStyle(VerticalAlignment vertical, HorizontalAlignment horizontal, (Cursor Normal, Cursor Mirrored) cursors, string gripData, Thickness gripMargin)
    {
        var style = new Style(typeof(Thumb));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, ThumbSize));
        style.Setters.Add(new Setter(FrameworkElement.HeightProperty, ThumbSize));
        style.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, vertical));
        style.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, horizontal));
        style.Setters.Add(new Setter(FrameworkElement.CursorProperty, cursors.Normal));
        var geometry = Geometry.Parse(gripData);
        geometry.Freeze();
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateGripTemplate(geometry, gripMargin, HorizontalAlignment.Stretch, VerticalAlignment.Stretch)));
        style.Triggers.Add(TemplateTree.CreateTrigger(FrameworkElement.FlowDirectionProperty, FlowDirection.RightToLeft, new Setter(FrameworkElement.CursorProperty, cursors.Mirrored)));
        return style;
    }

    /// <summary>Creates the style of the thumb that resizes vertically only.</summary>
    /// <returns>The style.</returns>
    private static Style CreateVerticalStyle()
    {
        var style = new Style(typeof(Thumb));
        style.Setters.Add(new Setter(FrameworkElement.HeightProperty, ThumbSize));
        style.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.SizeNS));
        var geometry = new RectangleGeometry(new(0, 0, ThumbSize, VerticalGripHeight));
        geometry.Freeze();
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateGripTemplate(geometry, new(0, 0, GripMargin, GripMargin), HorizontalAlignment.Center, VerticalAlignment.Bottom)));
        return style;
    }

    /// <summary>Creates the template of a thumb: a transparent border around the grip.</summary>
    /// <param name="geometry">The geometry of the grip.</param>
    /// <param name="margin">The margin of the grip.</param>
    /// <param name="horizontal">The horizontal alignment of the grip.</param>
    /// <param name="vertical">The vertical alignment of the grip.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateGripTemplate(Geometry geometry, Thickness margin, HorizontalAlignment horizontal, VerticalAlignment vertical) =>
        new(typeof(Thumb)) { Factory = _ => CreateGripTree(geometry, margin, horizontal, vertical) };

    /// <summary>Builds the tree of the template of a thumb: a transparent border around the grip.</summary>
    /// <param name="geometry">The geometry of the grip.</param>
    /// <param name="margin">The margin of the grip.</param>
    /// <param name="horizontal">The horizontal alignment of the grip.</param>
    /// <param name="vertical">The vertical alignment of the grip.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateGripTree(Geometry geometry, Thickness margin, HorizontalAlignment horizontal, VerticalAlignment vertical)
    {
        var border = new Border();
        border.SetTemplateValue(Border.BackgroundProperty, Brushes.Transparent);
        border.Child = new Shapes.Path { Margin = margin, Data = geometry, Fill = GripBrush, HorizontalAlignment = horizontal, VerticalAlignment = vertical };
        return border;
    }
}
