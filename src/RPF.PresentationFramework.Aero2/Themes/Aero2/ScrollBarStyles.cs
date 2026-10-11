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
/// The styles of the Aero2 theme dictionary for <see cref="ScrollBar"/> and <see cref="ScrollViewer"/>, with the styles of the line buttons,
/// page buttons and thumbs of a scroll bar and the brushes of their states.
/// </summary>
internal static class ScrollBarStyles
{
    /// <summary>The name of the root grid of a scroll bar template.</summary>
    internal const string BackgroundName = "Bg";

    /// <summary>The name of the track part.</summary>
    internal const string TrackName = "PART_Track";

    /// <summary>The name of the border of a line button template.</summary>
    internal const string BorderName = "border";

    /// <summary>The name of the rectangle of a thumb template.</summary>
    internal const string RectangleName = "rectangle";

    /// <summary>The key of the transparent page button style (RepeatButtonTransparent in the theme sources).</summary>
    internal const string TransparentRepeatButtonKey = "Ɨ";

    /// <summary>The key of the line button style (ScrollBarButton in the theme sources).</summary>
    internal const string LineButtonKey = "Ƙ";

    /// <summary>The key of the vertical thumb style (ScrollBarThumbVertical in the theme sources).</summary>
    internal const string VerticalThumbKey = "ƙ";

    /// <summary>The key of the horizontal thumb style (ScrollBarThumbHorizontal in the theme sources).</summary>
    internal const string HorizontalThumbKey = "ƚ";

    /// <summary>The opacity of the content of a disabled line button.</summary>
    private const double DisabledContentOpacity = 0.56;

    /// <summary>The star height of the middle row of the template, which takes the room the buttons leave.</summary>
    private const double TrackStar = 0.00001;

    /// <summary>The arrow of the line up button.</summary>
    private const string ArrowTopData = "M 0,4 C0,4 0,6 0,6 0,6 3.5,2.5 3.5,2.5 3.5,2.5 7,6 7,6 7,6 7,4 7,4 7,4 3.5,0.5 3.5,0.5 3.5,0.5 0,4 0,4 z";

    /// <summary>The arrow of the line down button.</summary>
    private const string ArrowBottomData = "M 0,2.5 C0,2.5 0,0.5 0,0.5 0,0.5 3.5,4 3.5,4 3.5,4 7,0.5 7,0.5 7,0.5 7,2.5 7,2.5 7,2.5 3.5,6 3.5,6 3.5,6 0,2.5 0,2.5 z";

    /// <summary>The arrow of the line left button.</summary>
    private const string ArrowLeftData = "M 3.18,7 C3.18,7 5,7 5,7 5,7 1.81,3.5 1.81,3.5 1.81,3.5 5,0 5,0 5,0 3.18,0 3.18,0 3.18,0 0,3.5 0,3.5 0,3.5 3.18,7 3.18,7 z";

    /// <summary>The arrow of the line right button.</summary>
    private const string ArrowRightData = "M 1.81,7 C1.81,7 0,7 0,7 0,7 3.18,3.5 3.18,3.5 3.18,3.5 0,0 0,0 0,0 1.81,0 1.81,0 1.81,0 5,3.5 5,3.5 5,3.5 1.81,7 1.81,7 z";

    /// <summary>The margin of the vertical arrows.</summary>
    private const string VerticalArrowMargin = "3,4,3,3";

    /// <summary>The margin of the horizontal arrows.</summary>
    private const double HorizontalArrowMargin = 3;

    /// <summary>The color of the face and borders of a scroll bar and of a disabled thumb.</summary>
    private const string LightGray = "#F0F0F0";

    /// <summary>The color of the arrows and of a pressed line button and thumb.</summary>
    private const string DarkGray = "#606060";

    /// <summary>The margin of the face of a thumb inside its two edges.</summary>
    private const double ThumbFaceMargin = 2;

    /// <summary>The third row or column of the template, which holds the second line button.</summary>
    private const int LastCell = 2;

    /// <summary>Gets the background of a scroll bar and its line buttons (ScrollBar.Static.Background).</summary>
    internal static SolidColorBrush StaticBackground { get; } = ThemeParts.CreateBrush(LightGray);

    /// <summary>Gets the border of a scroll bar and its line buttons (ScrollBar.Static.Border).</summary>
    internal static SolidColorBrush StaticBorder { get; } = ThemeParts.CreateBrush(LightGray);

    /// <summary>Gets the color of the arrows (ScrollBar.Static.Glyph).</summary>
    internal static SolidColorBrush StaticGlyph { get; } = ThemeParts.CreateBrush(DarkGray);

    /// <summary>Gets the color of the thumb (ScrollBar.Static.Thumb).</summary>
    internal static SolidColorBrush StaticThumb { get; } = ThemeParts.CreateBrush("#CDCDCD");

    /// <summary>Gets the background of a line button under the mouse (ScrollBar.MouseOver.Background).</summary>
    internal static SolidColorBrush MouseOverBackground { get; } = ThemeParts.CreateBrush("#DADADA");

    /// <summary>Gets the border of a line button under the mouse (ScrollBar.MouseOver.Border).</summary>
    internal static SolidColorBrush MouseOverBorder { get; } = ThemeParts.CreateBrush("#DADADA");

    /// <summary>Gets the color of an arrow under the mouse (ScrollBar.MouseOver.Glyph).</summary>
    internal static SolidColorBrush MouseOverGlyph { get; } = ThemeParts.CreateBrush("#000000");

    /// <summary>Gets the color of the thumb under the mouse (ScrollBar.MouseOver.Thumb).</summary>
    internal static SolidColorBrush MouseOverThumb { get; } = ThemeParts.CreateBrush("#A6A6A6");

    /// <summary>Gets the background of a pressed line button (ScrollBar.Pressed.Background).</summary>
    internal static SolidColorBrush PressedBackground { get; } = ThemeParts.CreateBrush(DarkGray);

    /// <summary>Gets the border of a pressed line button (ScrollBar.Pressed.Border).</summary>
    internal static SolidColorBrush PressedBorder { get; } = ThemeParts.CreateBrush(DarkGray);

    /// <summary>Gets the color of a dragged thumb (ScrollBar.Pressed.Thumb).</summary>
    internal static SolidColorBrush PressedThumb { get; } = ThemeParts.CreateBrush(DarkGray);

    /// <summary>Gets the color of the arrow of a pressed line button (ScrollBar.Pressed.Glyph).</summary>
    internal static SolidColorBrush PressedGlyph { get; } = ThemeParts.CreateBrush("#FFFFFF");

    /// <summary>Gets the background of a disabled line button (ScrollBar.Disabled.Background).</summary>
    internal static SolidColorBrush DisabledBackground { get; } = ThemeParts.CreateBrush(LightGray);

    /// <summary>Gets the border of a disabled line button (ScrollBar.Disabled.Border).</summary>
    internal static SolidColorBrush DisabledBorder { get; } = ThemeParts.CreateBrush(LightGray);

    /// <summary>Gets the color of the arrows of a disabled scroll bar (ScrollBar.Disabled.Glyph).</summary>
    internal static SolidColorBrush DisabledGlyph { get; } = ThemeParts.CreateBrush("#BFBFBF");

    /// <summary>Gets the color of the thumb of a disabled scroll bar (ScrollBar.Disabled.Thumb).</summary>
    internal static SolidColorBrush DisabledThumb { get; } = ThemeParts.CreateBrush(LightGray);

    /// <summary>Adds the brushes and the styles to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add("Ƈ", StaticBackground);
        dictionary.Add("ƈ", StaticBorder);
        dictionary.Add("Ɖ", StaticGlyph);
        dictionary.Add("Ɗ", StaticThumb);
        dictionary.Add("Ƌ", MouseOverBackground);
        dictionary.Add("ƌ", MouseOverBorder);
        dictionary.Add("ƍ", MouseOverGlyph);
        dictionary.Add("Ǝ", MouseOverThumb);
        dictionary.Add("Ə", PressedBackground);
        dictionary.Add("Ɛ", PressedBorder);
        dictionary.Add("Ƒ", PressedThumb);
        dictionary.Add("ƒ", PressedGlyph);
        dictionary.Add("Ɠ", DisabledBackground);
        dictionary.Add("Ɣ", DisabledBorder);
        dictionary.Add("ƕ", DisabledGlyph);
        dictionary.Add("Ɩ", DisabledThumb);
        var transparentButton = CreateTransparentRepeatButtonStyle();
        var lineButton = CreateLineButtonStyle();
        var verticalThumb = CreateScrollBarThumbStyle();
        var horizontalThumb = CreateScrollBarThumbStyle();
        dictionary.Add(TransparentRepeatButtonKey, transparentButton);
        dictionary.Add(LineButtonKey, lineButton);
        dictionary.Add(VerticalThumbKey, verticalThumb);
        dictionary.Add(HorizontalThumbKey, horizontalThumb);
        dictionary.Add(typeof(ScrollBar), CreateScrollBarStyle(new(transparentButton, lineButton, verticalThumb, horizontalThumb)));
        dictionary.Add(typeof(ScrollViewer), CreateScrollViewerStyle());
        dictionary.Add(typeof(Thumb), CreateThumbStyle());
    }

    /// <summary>Creates the style of the page buttons of the track: a transparent rectangle that cannot take the focus.</summary>
    /// <returns>The style.</returns>
    private static Style CreateTransparentRepeatButtonStyle()
    {
        var style = new Style(typeof(RepeatButton));
        style.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        var rectangle = new FrameworkElementFactory(typeof(Rectangle));
        ThemeParts.TemplateBind(rectangle, Shape.FillProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(rectangle, FrameworkElement.HeightProperty, FrameworkElement.HeightProperty);
        ThemeParts.TemplateBind(rectangle, FrameworkElement.WidthProperty, FrameworkElement.WidthProperty);
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(RepeatButton)) { VisualTree = rectangle }));
        return style;
    }

    /// <summary>Creates the style of the line buttons: the arrow in a border with the brushes of the states.</summary>
    /// <returns>The style.</returns>
    private static Style CreateLineButtonStyle()
    {
        var style = new Style(typeof(RepeatButton));
        style.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, FocusVisualStyles.FocusVisual));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(1)));
        style.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        var border = new FrameworkElementFactory(typeof(Border), BorderName);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border.SetValue(Border.BackgroundProperty, StaticBackground);
        border.SetValue(Border.BorderBrushProperty, StaticBorder);
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter), ThemeParts.ContentPresenterName);
        ThemeParts.TemplateBind(presenter, FrameworkElement.MarginProperty, Control.PaddingProperty);
        ThemeParts.TemplateBind(presenter, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        ThemeParts.TemplateBind(presenter, FrameworkElement.HorizontalAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        ThemeParts.TemplateBind(presenter, FrameworkElement.VerticalAlignmentProperty, Control.VerticalContentAlignmentProperty);
        presenter.SetValue(UIElement.FocusableProperty, false);
        border.AppendChild(presenter);
        var template = new ControlTemplate(typeof(RepeatButton)) { VisualTree = border };
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsMouseOverProperty,
            true,
            new Setter(Border.BackgroundProperty, MouseOverBackground, BorderName),
            new Setter(Border.BorderBrushProperty, MouseOverBorder, BorderName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            ButtonBase.IsPressedProperty,
            true,
            new Setter(Border.BackgroundProperty, PressedBackground, BorderName),
            new Setter(Border.BorderBrushProperty, PressedBorder, BorderName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsEnabledProperty,
            false,
            new Setter(UIElement.OpacityProperty, DisabledContentOpacity, ThemeParts.ContentPresenterName),
            new Setter(Border.BackgroundProperty, DisabledBackground, BorderName),
            new Setter(Border.BorderBrushProperty, DisabledBorder, BorderName)));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    /// <summary>Creates the style of a thumb of a scroll bar: a rectangle with the colors of the states.</summary>
    /// <returns>The style.</returns>
    private static Style CreateScrollBarThumbStyle()
    {
        var style = new Style(typeof(Thumb));
        style.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        var rectangle = new FrameworkElementFactory(typeof(Rectangle), RectangleName);
        rectangle.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        rectangle.SetValue(Shape.FillProperty, StaticThumb);
        ThemeParts.TemplateBind(rectangle, FrameworkElement.HeightProperty, FrameworkElement.HeightProperty);
        ThemeParts.TemplateBind(rectangle, FrameworkElement.WidthProperty, FrameworkElement.WidthProperty);
        var template = new ControlTemplate(typeof(Thumb)) { VisualTree = rectangle };
        template.Triggers.Add(ThemeParts.CreateTrigger(UIElement.IsMouseOverProperty, true, new Setter(Shape.FillProperty, MouseOverThumb, RectangleName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(Thumb.IsDraggingProperty, true, new Setter(Shape.FillProperty, PressedThumb, RectangleName)));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    /// <summary>Creates the style of a scroll bar: vertical by default, with a trigger that gives a horizontal scroll bar its size and template.</summary>
    /// <param name="parts">The styles of the parts.</param>
    /// <returns>The style.</returns>
    private static Style CreateScrollBarStyle(PartStyles parts)
    {
        var style = new Style(typeof(ScrollBar));
        style.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        style.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style.Setters.Add(new Setter(Control.BackgroundProperty, StaticBackground));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, StaticBorder));
        style.Setters.Add(new Setter(Control.ForegroundProperty, ThemeParts.ControlTextBrush));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeParts.ParseThickness("1,0")));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, new DynamicResourceExtension(SystemParameters.VerticalScrollBarWidthKey)));
        style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, new DynamicResourceExtension(SystemParameters.VerticalScrollBarWidthKey)));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateScrollBarTemplate(true, parts)));
        style.Triggers.Add(ThemeParts.CreateTrigger(
            ScrollBar.OrientationProperty,
            Orientation.Horizontal,
            new Setter(FrameworkElement.WidthProperty, double.NaN),
            new Setter(FrameworkElement.MinWidthProperty, 0.0),
            new Setter(FrameworkElement.HeightProperty, new DynamicResourceExtension(SystemParameters.HorizontalScrollBarHeightKey)),
            new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension(SystemParameters.HorizontalScrollBarHeightKey)),
            new Setter(Control.BorderThicknessProperty, ThemeParts.ParseThickness("0,1")),
            new Setter(Control.TemplateProperty, CreateScrollBarTemplate(false, parts))));
        return style;
    }

    /// <summary>
    /// Creates a scroll bar template: a grid of three rows (or columns) with the line buttons at the ends and the track between them on a
    /// border, and the triggers that color the arrows.
    /// </summary>
    /// <param name="vertical">Whether the template is the vertical one.</param>
    /// <param name="parts">The styles of the parts.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateScrollBarTemplate(bool vertical, PartStyles parts)
    {
        var cellProperty = vertical ? Grid.RowProperty : Grid.ColumnProperty;
        var names = vertical
            ? new TemplateNames("PART_LineUpButton", "ArrowTop", "PART_LineDownButton", "ArrowBottom")
            : new TemplateNames("PART_LineLeftButton", "ArrowLeft", "PART_LineRightButton", "ArrowRight");
        var root = new FrameworkElementFactory(typeof(Grid), BackgroundName);
        root.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        AddCells(root, vertical);
        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        border.SetValue(cellProperty, 1);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        root.AppendChild(border);
        var first = CreateLineButton(names.FirstButton, vertical ? ScrollBar.LineUpCommand : ScrollBar.LineLeftCommand, parts.LineButton);
        first.AppendChild(CreateArrow(names.FirstArrow, vertical ? ArrowTopData : ArrowLeftData, vertical));
        root.AppendChild(first);
        root.AppendChild(CreateTrack(vertical, cellProperty, parts));
        var second = CreateLineButton(names.SecondButton, vertical ? ScrollBar.LineDownCommand : ScrollBar.LineRightCommand, parts.LineButton);
        second.SetValue(cellProperty, LastCell);
        second.AppendChild(CreateArrow(names.SecondArrow, vertical ? ArrowBottomData : ArrowRightData, vertical));
        root.AppendChild(second);
        var template = new ControlTemplate(typeof(ScrollBar)) { VisualTree = root };
        template.Triggers.Add(CreateArrowTrigger(names.SecondButton, true, names.SecondArrow, PressedGlyph));
        template.Triggers.Add(CreateArrowTrigger(names.FirstButton, true, names.FirstArrow, PressedGlyph));
        template.Triggers.Add(CreateArrowTrigger(names.SecondButton, false, names.SecondArrow, MouseOverGlyph));
        template.Triggers.Add(CreateArrowTrigger(names.FirstButton, false, names.FirstArrow, MouseOverGlyph));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsEnabledProperty,
            false,
            new Setter(Shape.FillProperty, DisabledGlyph, names.FirstArrow),
            new Setter(Shape.FillProperty, DisabledGlyph, names.SecondArrow)));
        return template;
    }

    /// <summary>Adds the rows of a vertical template, or the columns of a horizontal one: the buttons get at most their system size.</summary>
    /// <param name="root">The grid.</param>
    /// <param name="vertical">Whether the template is the vertical one.</param>
    private static void AddCells(FrameworkElementFactory root, bool vertical)
    {
        var definitionType = vertical ? typeof(RowDefinition) : typeof(ColumnDefinition);
        var maxProperty = vertical ? RowDefinition.MaxHeightProperty : ColumnDefinition.MaxWidthProperty;
        var buttonKey = vertical ? SystemParameters.VerticalScrollBarButtonHeightKey : SystemParameters.HorizontalScrollBarButtonWidthKey;
        var start = new FrameworkElementFactory(definitionType);
        start.SetResourceReference(maxProperty, buttonKey);
        root.AppendChild(start);
        var middle = new FrameworkElementFactory(definitionType);
        middle.SetValue(vertical ? RowDefinition.HeightProperty : ColumnDefinition.WidthProperty, new GridLength(TrackStar, GridUnitType.Star));
        root.AppendChild(middle);
        var end = new FrameworkElementFactory(definitionType);
        end.SetResourceReference(maxProperty, buttonKey);
        root.AppendChild(end);
    }

    /// <summary>Creates a line button, enabled only while the mouse is over the scroll bar.</summary>
    /// <param name="name">The name of the button.</param>
    /// <param name="command">The command of the button.</param>
    /// <param name="style">The line button style.</param>
    /// <returns>The factory of the button.</returns>
    private static FrameworkElementFactory CreateLineButton(string name, RoutedCommand command, Style style)
    {
        var button = new FrameworkElementFactory(typeof(RepeatButton), name);
        button.SetValue(ButtonBase.CommandProperty, command);
        ThemeParts.TemplateBind(button, UIElement.IsEnabledProperty, UIElement.IsMouseOverProperty);
        button.SetValue(FrameworkElement.StyleProperty, style);
        return button;
    }

    /// <summary>Creates the arrow of a line button.</summary>
    /// <param name="name">The name of the arrow.</param>
    /// <param name="data">The geometry of the arrow.</param>
    /// <param name="vertical">Whether the arrow is in a vertical scroll bar.</param>
    /// <returns>The factory of the arrow.</returns>
    private static FrameworkElementFactory CreateArrow(string name, string data, bool vertical)
    {
        var arrow = new FrameworkElementFactory(typeof(ShapePath), name);
        arrow.SetValue(ShapePath.DataProperty, ThemeParts.CreateGeometry(data));
        arrow.SetValue(Shape.StretchProperty, Stretch.Uniform);
        arrow.SetValue(FrameworkElement.MarginProperty, vertical ? ThemeParts.ParseThickness(VerticalArrowMargin) : new Thickness(HorizontalArrowMargin));
        arrow.SetValue(Shape.FillProperty, StaticGlyph);
        return arrow;
    }

    /// <summary>Creates the track part with its page buttons and thumb, enabled only while the mouse is over the scroll bar.</summary>
    /// <param name="vertical">Whether the track is in a vertical scroll bar, where its direction is reversed.</param>
    /// <param name="cellProperty">The row or column property.</param>
    /// <param name="parts">The styles of the parts.</param>
    /// <returns>The factory of the track.</returns>
    private static FrameworkElementFactory CreateTrack(bool vertical, DependencyProperty cellProperty, PartStyles parts)
    {
        var track = new FrameworkElementFactory(typeof(Track), TrackName);
        if (vertical)
        {
            track.SetValue(Track.IsDirectionReversedProperty, true);
        }

        ThemeParts.TemplateBind(track, UIElement.IsEnabledProperty, UIElement.IsMouseOverProperty);
        track.SetValue(cellProperty, 1);
        track.AppendChild(CreatePageButton(vertical ? ScrollBar.PageUpCommand : ScrollBar.PageLeftCommand, parts.TransparentButton));
        track.AppendChild(CreatePageButton(vertical ? ScrollBar.PageDownCommand : ScrollBar.PageRightCommand, parts.TransparentButton));
        var thumb = new FrameworkElementFactory(typeof(Thumb));
        thumb.SetValue(FrameworkElement.StyleProperty, vertical ? parts.VerticalThumb : parts.HorizontalThumb);
        track.AppendChild(thumb);
        return track;
    }

    /// <summary>Creates a page button of the track.</summary>
    /// <param name="command">The command of the button.</param>
    /// <param name="style">The transparent button style.</param>
    /// <returns>The factory of the button.</returns>
    private static FrameworkElementFactory CreatePageButton(RoutedCommand command, Style style)
    {
        var button = new FrameworkElementFactory(typeof(RepeatButton));
        button.SetValue(ButtonBase.CommandProperty, command);
        button.SetValue(FrameworkElement.StyleProperty, style);
        return button;
    }

    /// <summary>Creates the trigger that colors an arrow while the mouse is over its button, pressed or not.</summary>
    /// <param name="buttonName">The name of the button.</param>
    /// <param name="pressed">Whether the button is pressed.</param>
    /// <param name="arrowName">The name of the arrow.</param>
    /// <param name="fill">The color of the arrow.</param>
    /// <returns>The trigger.</returns>
    private static MultiDataTrigger CreateArrowTrigger(string buttonName, bool pressed, string arrowName, Brush fill)
    {
        var trigger = new MultiDataTrigger();
        trigger.Conditions.Add(new(new Binding { ElementName = buttonName, Path = new(UIElement.IsMouseOverProperty) }, true));
        trigger.Conditions.Add(new(new Binding { ElementName = buttonName, Path = new(ButtonBase.IsPressedProperty) }, pressed));
        trigger.Setters.Add(new Setter(Shape.FillProperty, fill, arrowName));
        return trigger;
    }

    /// <summary>Creates the style of a scroll viewer, which keeps the default template of the viewer and grays the text of a disabled viewer.</summary>
    /// <returns>The style.</returns>
    private static Style CreateScrollViewerStyle()
    {
        var style = new Style(typeof(ScrollViewer));
        style.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsEnabledProperty,
            false,
            new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey))));
        return style;
    }

    /// <summary>Creates the style of a thumb outside a scroll bar: a raised edge drawn with the system colors around its background.</summary>
    /// <returns>The style.</returns>
    private static Style CreateThumbStyle()
    {
        var style = new Style(typeof(Thumb));
        style.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        style.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style.Setters.Add(new Setter(Control.ForegroundProperty, ThemeParts.ControlTextBrush));
        var outer = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(outer, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(outer, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(outer, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.AppendChild(CreateEdge(0, SystemColors.ControlBrushKey, SystemColors.ControlDarkDarkBrushKey));
        grid.AppendChild(CreateEdge(1, SystemColors.ControlLightLightBrushKey, SystemColors.ControlDarkBrushKey));
        var face = new FrameworkElementFactory(typeof(Border));
        face.SetValue(FrameworkElement.MarginProperty, new Thickness(ThumbFaceMargin));
        ThemeParts.TemplateBind(face, Border.BackgroundProperty, Control.BackgroundProperty);
        grid.AppendChild(face);
        outer.AppendChild(grid);
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(Thumb)) { VisualTree = outer }));
        return style;
    }

    /// <summary>Creates an edge of the thumb face: a border on the right and bottom sides, with system colors.</summary>
    /// <param name="margin">The margin of the edge.</param>
    /// <param name="backgroundKey">The key of the background color.</param>
    /// <param name="borderKey">The key of the border color.</param>
    /// <returns>The factory of the edge.</returns>
    private static FrameworkElementFactory CreateEdge(double margin, ResourceKey backgroundKey, ResourceKey borderKey)
    {
        var edge = new FrameworkElementFactory(typeof(Border));
        edge.SetValue(Border.BorderThicknessProperty, ThemeParts.ParseThickness("0,0,1,1"));
        if (margin > 0)
        {
            edge.SetValue(FrameworkElement.MarginProperty, new Thickness(margin));
        }

        edge.SetResourceReference(Border.BackgroundProperty, backgroundKey);
        edge.SetResourceReference(Border.BorderBrushProperty, borderKey);
        return edge;
    }

    /// <summary>The styles of the parts of a scroll bar template.</summary>
    /// <param name="TransparentButton">The style of the page buttons.</param>
    /// <param name="LineButton">The style of the line buttons.</param>
    /// <param name="VerticalThumb">The style of the thumb of a vertical scroll bar.</param>
    /// <param name="HorizontalThumb">The style of the thumb of a horizontal scroll bar.</param>
    private sealed record PartStyles(Style TransparentButton, Style LineButton, Style VerticalThumb, Style HorizontalThumb);

    /// <summary>The names of the line buttons and arrows of a scroll bar template.</summary>
    /// <param name="FirstButton">The name of the line up or line left button.</param>
    /// <param name="FirstArrow">The name of the arrow of the first button.</param>
    /// <param name="SecondButton">The name of the line down or line right button.</param>
    /// <param name="SecondArrow">The name of the arrow of the second button.</param>
    private sealed record TemplateNames(string FirstButton, string FirstArrow, string SecondButton, string SecondArrow);
}
