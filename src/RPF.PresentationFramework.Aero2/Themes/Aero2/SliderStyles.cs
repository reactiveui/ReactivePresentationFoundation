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

/// <summary>The styles of the Aero2 theme dictionary for <see cref="Slider"/>: the thumbs, the horizontal and the vertical template, and the style that switches them.</summary>
internal static class SliderStyles
{
    /// <summary>The name of the thumb of the templates.</summary>
    internal const string ThumbName = "Thumb";

    /// <summary>The name of the grip of the thumb templates.</summary>
    internal const string GripName = "grip";

    /// <summary>The name of the tick bar before the track.</summary>
    internal const string TopTickName = "TopTick";

    /// <summary>The name of the tick bar after the track.</summary>
    internal const string BottomTickName = "BottomTick";

    /// <summary>The name of the border behind the track.</summary>
    internal const string TrackBackgroundName = "TrackBackground";

    /// <summary>The name of the track.</summary>
    internal const string TrackName = "PART_Track";

    /// <summary>The name of the element that shows the selection range.</summary>
    internal const string SelectionRangeName = "PART_SelectionRange";

    /// <summary>The key of the template of the thumb of a horizontal slider without ticks (U+01A6).</summary>
    private const string HorizontalThumbKey = "Ʀ";

    /// <summary>The index of the brush of the ticks, which is the foreground of the style.</summary>
    private const int Foreground = 2;

    /// <summary>The row or column of the ticks after the track.</summary>
    private const int AfterTrackIndex = 2;

    /// <summary>The first key of the brushes of the slider (U+019B).</summary>
    private const int FirstBrushKey = 0x19B;

    /// <summary>The first key of the templates of the thumbs and the sliders (U+01A6).</summary>
    private const int FirstTemplateKey = 0x1A6;

    /// <summary>The thickness of the line of a track and of its border.</summary>
    private const double TrackThickness = 4;

    /// <summary>The length of the ticks bars across the slider.</summary>
    private const double TickLength = 4;

    /// <summary>The geometry of the grip of the horizontal thumb without ticks.</summary>
    private const string HorizontalGrip = "M 0,0 C0,0 11,0 11,0 11,0 11,18 11,18 11,18 0,18 0,18 0,18 0,0 0,0 z";

    /// <summary>The geometry of the grip of the horizontal thumb that points up.</summary>
    private const string TopGrip = "M 0,6 C0,6 5.5,0 5.5,0 5.5,0 11,6 11,6 11,6 11,18 11,18 11,18 0,18 0,18 0,18 0,6 0,6 z";

    /// <summary>The geometry of the grip of the horizontal thumb that points down.</summary>
    private const string BottomGrip = "M 0,12 C0,12 5.5,18 5.5,18 5.5,18 11,12 11,12 11,12 11,0 11,0 11,0 0,0 0,0 0,0 0,12 0,12 z";

    /// <summary>The geometry of the grip of the vertical thumb without ticks.</summary>
    private const string VerticalGrip = "M0.5,0.5 L18.5,0.5 18.5,11.5 0.5,11.5z";

    /// <summary>The geometry of the grip of the vertical thumb that points left.</summary>
    private const string LeftGrip = "M 6,11 C6,11 0,5.5 0,5.5 0,5.5 6,0 6,0 6,0 18,0 18,0 18,0 18,11 18,11 18,11 6,11 6,11 z";

    /// <summary>The geometry of the grip of the vertical thumb that points right.</summary>
    private const string RightGrip = "M 12,11 C12,11 18,5.5 18,5.5 18,5.5 12,0 12,0 12,0 0,0 0,0 0,0 0,11 0,11 0,11 12,11 12,11 z";

    /// <summary>The width of the thumb of a horizontal slider and the height of the thumb of a vertical one.</summary>
    private const double ThumbShort = 11;

    /// <summary>The height of the thumb of a horizontal slider and the width of the thumb of a vertical one.</summary>
    private const double ThumbLong = 18;

    /// <summary>The colors of the brushes of the slider, in the order of their keys.</summary>
    private static readonly string[] BrushColors =
    [
        "#FFF0F0F0",
        "#FFACACAC",
        "#FFE5E5E5",
        "#FFDCECFC",
        "#FF7Eb4EA",
        "#FFDAECFC",
        "#FF569DE5",
        "#FFF0F0F0",
        "#FFD9D9D9",
        "#FFE7EAEA",
        "#FFD6D6D6",
    ];

    /// <summary>Adds the styles to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        var brushes = new SolidColorBrush[BrushColors.Length];
        for (var index = 0; index < BrushColors.Length; index++)
        {
            brushes[index] = ThemeParts.CreateBrush(BrushColors[index]);
            dictionary.Add(((char)(FirstBrushKey + index)).ToString(), brushes[index]);
        }

        var horizontalPlain = CreateThumbTemplate(HorizontalGrip, true, brushes);
        var horizontalTop = CreateThumbTemplate(TopGrip, true, brushes);
        var horizontalBottom = CreateThumbTemplate(BottomGrip, true, brushes);
        var verticalPlain = CreateThumbTemplate(VerticalGrip, false, brushes);
        var verticalLeft = CreateThumbTemplate(LeftGrip, false, brushes);
        var verticalRight = CreateThumbTemplate(RightGrip, false, brushes);
        var page = (Style)dictionary[ScrollBarStyles.TransparentRepeatButtonKey]!;
        var horizontal = CreateSliderTemplate(true, page, horizontalPlain, horizontalTop, horizontalBottom, brushes);
        var vertical = CreateSliderTemplate(false, page, verticalPlain, verticalLeft, verticalRight, brushes);
        ControlTemplate[] templates = [horizontalPlain, horizontalTop, horizontalBottom, horizontal, verticalPlain, verticalLeft, verticalRight, vertical];
        for (var index = 0; index < templates.Length; index++)
        {
            dictionary.Add(((char)(FirstTemplateKey + index)).ToString(), templates[index]);
        }

        dictionary.Add(typeof(Slider), CreateStyle(brushes[Foreground], horizontal, vertical));
    }

    /// <summary>Creates the style of a slider.</summary>
    /// <param name="foreground">The brush of the ticks.</param>
    /// <param name="horizontal">The template of a horizontal slider.</param>
    /// <param name="vertical">The template of a vertical slider.</param>
    /// <returns>The style.</returns>
    private static Style CreateStyle(Brush foreground, ControlTemplate horizontal, ControlTemplate vertical)
    {
        var style = new Style(typeof(Slider));
        style.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.ForegroundProperty, foreground));
        style.Setters.Add(new Setter(Control.TemplateProperty, horizontal));
        style.Triggers.Add(ThemeParts.CreateTrigger(Slider.OrientationProperty, Orientation.Vertical, new Setter(Control.TemplateProperty, vertical)));
        return style;
    }

    /// <summary>Creates the template of a thumb: its grip, in the brushes of its states.</summary>
    /// <param name="data">The geometry of the grip.</param>
    /// <param name="horizontal">Whether the grip belongs to a horizontal slider, whose grip has a stroke thickness and snaps to pixels.</param>
    /// <param name="brushes">The brushes of the slider.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateThumbTemplate(string data, bool horizontal, SolidColorBrush[] brushes)
    {
        var grip = new FrameworkElementFactory(typeof(ShapePath), GripName);
        grip.SetValue(ShapePath.DataProperty, ThemeParts.CreateGeometry(data));
        grip.SetValue(Shape.StretchProperty, Stretch.Fill);
        grip.SetValue(Shape.StrokeProperty, brushes[1]);
        grip.SetValue(Shape.FillProperty, brushes[0]);
        if (horizontal)
        {
            grip.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
            grip.SetValue(Shape.StrokeThicknessProperty, 1.0);
            grip.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            grip.SetValue(FrameworkElement.UseLayoutRoundingProperty, true);
        }

        var root = new FrameworkElementFactory(typeof(Grid));
        root.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        root.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        root.SetValue(FrameworkElement.UseLayoutRoundingProperty, true);
        root.AppendChild(grip);
        var template = new ControlTemplate(typeof(Thumb)) { VisualTree = root };
        template.Triggers.Add(ThemeParts.CreateTrigger(UIElement.IsMouseOverProperty, true, GripSetter(Shape.FillProperty, brushes[3]), GripSetter(Shape.StrokeProperty, brushes[4])));
        template.Triggers.Add(ThemeParts.CreateTrigger(Thumb.IsDraggingProperty, true, GripSetter(Shape.FillProperty, brushes[5]), GripSetter(Shape.StrokeProperty, brushes[6])));
        template.Triggers.Add(ThemeParts.CreateTrigger(UIElement.IsEnabledProperty, false, GripSetter(Shape.FillProperty, brushes[7]), GripSetter(Shape.StrokeProperty, brushes[8])));
        return template;
    }

    /// <summary>Creates the setter of a property of the grip of a thumb template.</summary>
    /// <param name="property">The property.</param>
    /// <param name="brush">The brush.</param>
    /// <returns>The setter.</returns>
    private static Setter GripSetter(DependencyProperty property, Brush brush) => new(property, brush, GripName);

    /// <summary>Gets the margin that keeps a tick bar at a distance from the track.</summary>
    /// <param name="horizontal">Whether the slider is horizontal.</param>
    /// <param name="after">Whether the bar is after the track.</param>
    /// <returns>The margin in XAML notation.</returns>
    private static string TickMargin(bool horizontal, bool after) => (horizontal, after) switch
    {
        (true, true) => "0,2,0,0",
        (true, false) => "0,0,0,2",
        (false, true) => "2,0,0,0",
        _ => "0,0,2,0",
    };

    /// <summary>Creates the tick bar of one side of the track.</summary>
    /// <param name="name">The name of the bar.</param>
    /// <param name="placement">The side of the slider the bar is on.</param>
    /// <param name="horizontal">Whether the slider is horizontal.</param>
    /// <returns>The factory of the bar.</returns>
    private static FrameworkElementFactory CreateTickBar(string name, TickBarPlacement placement, bool horizontal)
    {
        var after = placement is TickBarPlacement.Bottom or TickBarPlacement.Right;
        var bar = new FrameworkElementFactory(typeof(TickBar), name);
        bar.SetValue(TickBar.PlacementProperty, placement);
        bar.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        bar.SetValue(horizontal ? FrameworkElement.HeightProperty : FrameworkElement.WidthProperty, TickLength);
        bar.SetValue(horizontal ? Grid.RowProperty : Grid.ColumnProperty, after ? AfterTrackIndex : 0);
        bar.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(TickMargin(horizontal, after)));
        ThemeParts.TemplateBind(bar, TickBar.FillProperty, Control.ForegroundProperty);
        return bar;
    }

    /// <summary>Creates the border behind the track, with the canvas that holds the element of the selection range.</summary>
    /// <param name="horizontal">Whether the slider is horizontal.</param>
    /// <param name="brushes">The brushes of the slider.</param>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateTrackBackground(bool horizontal, SolidColorBrush[] brushes)
    {
        var range = new FrameworkElementFactory(typeof(Rectangle), SelectionRangeName);
        range.SetValue(horizontal ? FrameworkElement.HeightProperty : FrameworkElement.WidthProperty, TrackThickness);
        range.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        range.SetResourceReference(Shape.FillProperty, SystemColors.HighlightBrushKey);
        var canvas = new FrameworkElementFactory(typeof(Canvas));
        canvas.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(horizontal ? "-6,-1" : "-1,-6"));
        canvas.AppendChild(range);
        var border = new FrameworkElementFactory(typeof(Border), TrackBackgroundName);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        border.SetValue(horizontal ? FrameworkElement.HeightProperty : FrameworkElement.WidthProperty, TrackThickness);
        border.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(horizontal ? "5,0" : "0,5"));
        border.SetValue(Grid.RowProperty, horizontal ? 1 : 0);
        border.SetValue(Grid.ColumnProperty, horizontal ? 0 : 1);
        border.SetValue(horizontal ? FrameworkElement.VerticalAlignmentProperty : FrameworkElement.HorizontalAlignmentProperty, horizontal ? VerticalAlignment.Center : HorizontalAlignment.Center);
        border.SetValue(Border.BorderBrushProperty, brushes[10]);
        border.SetValue(Border.BackgroundProperty, brushes[9]);
        border.AppendChild(canvas);
        return border;
    }

    /// <summary>Creates the track: the two page buttons, which run the large change commands, and the thumb.</summary>
    /// <param name="horizontal">Whether the slider is horizontal.</param>
    /// <param name="page">The style of the page buttons.</param>
    /// <param name="thumb">The template of the thumb.</param>
    /// <returns>The factory of the track.</returns>
    private static FrameworkElementFactory CreateTrack(bool horizontal, Style page, ControlTemplate thumb)
    {
        var track = new FrameworkElementFactory(typeof(Track), TrackName);
        track.SetValue(horizontal ? Grid.RowProperty : Grid.ColumnProperty, 1);

        // WPF binds the minimum size of the row or column of the track to the minimum size of the slider, which RPF cannot do for a definition.
        // The track is the only thing in that row or column that has a size, so its own minimum size has the same effect.
        var minimum = horizontal ? FrameworkElement.MinHeightProperty : FrameworkElement.MinWidthProperty;
        ThemeParts.TemplateBind(track, minimum, minimum);
        var decrease = new FrameworkElementFactory(typeof(RepeatButton));
        decrease.SetValue(ButtonBase.CommandProperty, Slider.DecreaseLarge);
        decrease.SetValue(FrameworkElement.StyleProperty, page);
        track.AppendChild(decrease);
        var increase = new FrameworkElementFactory(typeof(RepeatButton));
        increase.SetValue(ButtonBase.CommandProperty, Slider.IncreaseLarge);
        increase.SetValue(FrameworkElement.StyleProperty, page);
        track.AppendChild(increase);
        var knob = new FrameworkElementFactory(typeof(Thumb), ThumbName);
        knob.SetValue(FrameworkElement.OverridesDefaultStyleProperty, true);
        knob.SetValue(UIElement.FocusableProperty, false);
        knob.SetValue(FrameworkElement.VerticalAlignmentProperty, horizontal ? VerticalAlignment.Center : VerticalAlignment.Top);
        knob.SetValue(Control.TemplateProperty, thumb);
        knob.SetValue(FrameworkElement.WidthProperty, horizontal ? ThumbShort : ThumbLong);
        knob.SetValue(FrameworkElement.HeightProperty, horizontal ? ThumbLong : ThumbShort);
        track.AppendChild(knob);
        return track;
    }

    /// <summary>Creates the template of a slider of an orientation.</summary>
    /// <param name="horizontal">Whether the template is the one of a horizontal slider.</param>
    /// <param name="page">The style of the page buttons.</param>
    /// <param name="plain">The template of the thumb of a slider without ticks.</param>
    /// <param name="before">The template of the thumb that points to the ticks before the track.</param>
    /// <param name="after">The template of the thumb that points to the ticks after the track.</param>
    /// <param name="brushes">The brushes of the slider.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateSliderTemplate(bool horizontal, Style page, ControlTemplate plain, ControlTemplate before, ControlTemplate after, SolidColorBrush[] brushes)
    {
        var grid = new FrameworkElementFactory(typeof(Grid));
        AddDefinitions(grid, horizontal);
        grid.AppendChild(CreateTickBar(TopTickName, horizontal ? TickBarPlacement.Top : TickBarPlacement.Left, horizontal));
        grid.AppendChild(CreateTickBar(BottomTickName, horizontal ? TickBarPlacement.Bottom : TickBarPlacement.Right, horizontal));
        grid.AppendChild(CreateTrackBackground(horizontal, brushes));
        grid.AppendChild(CreateTrack(horizontal, page, plain));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        border.AppendChild(grid);
        var template = new ControlTemplate(typeof(Slider)) { VisualTree = border };
        AddTriggers(template, horizontal, before, after);
        return template;
    }

    /// <summary>Creates the row or the column of a part of the slider, which is as large as its content.</summary>
    /// <param name="horizontal">Whether the slider is horizontal, so that the definition is a row.</param>
    /// <returns>The factory of the definition.</returns>
    private static FrameworkElementFactory CreateDefinition(bool horizontal)
    {
        var definition = new FrameworkElementFactory(horizontal ? typeof(RowDefinition) : typeof(ColumnDefinition));
        definition.SetValue(horizontal ? RowDefinition.HeightProperty : ColumnDefinition.WidthProperty, GridLength.Auto);
        return definition;
    }

    /// <summary>Adds the row or column definitions of a slider template: the ticks before the track, the track with the minimum size of the slider, and the ticks after it.</summary>
    /// <param name="grid">The grid of the template.</param>
    /// <param name="horizontal">Whether the slider is horizontal.</param>
    private static void AddDefinitions(FrameworkElementFactory grid, bool horizontal)
    {
        grid.AppendChild(CreateDefinition(horizontal));
        grid.AppendChild(CreateDefinition(horizontal));
        grid.AppendChild(CreateDefinition(horizontal));
    }

    /// <summary>Adds the triggers of the tick placement, of the selection range and of the keyboard focus to a slider template.</summary>
    /// <param name="template">The template.</param>
    /// <param name="horizontal">Whether the slider is horizontal.</param>
    /// <param name="before">The template of the thumb that points to the ticks before the track.</param>
    /// <param name="after">The template of the thumb that points to the ticks after the track.</param>
    private static void AddTriggers(ControlTemplate template, bool horizontal, ControlTemplate before, ControlTemplate after)
    {
        template.Triggers.Add(ThemeParts.CreateTrigger(
            Slider.TickPlacementProperty,
            TickPlacement.TopLeft,
            new Setter(UIElement.VisibilityProperty, Visibility.Visible, TopTickName),
            new Setter(Control.TemplateProperty, before, ThumbName),
            new Setter(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(horizontal ? "5,2,5,0" : "2,5,0,5"), TrackBackgroundName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            Slider.TickPlacementProperty,
            TickPlacement.BottomRight,
            new Setter(UIElement.VisibilityProperty, Visibility.Visible, BottomTickName),
            new Setter(Control.TemplateProperty, after, ThumbName),
            new Setter(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(horizontal ? "5,0,5,2" : "0,5,2,5"), TrackBackgroundName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            Slider.TickPlacementProperty,
            TickPlacement.Both,
            new Setter(UIElement.VisibilityProperty, Visibility.Visible, TopTickName),
            new Setter(UIElement.VisibilityProperty, Visibility.Visible, BottomTickName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(Slider.IsSelectionRangeEnabledProperty, true, new Setter(UIElement.VisibilityProperty, Visibility.Visible, SelectionRangeName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(UIElement.IsKeyboardFocusedProperty, true, new Setter(Control.ForegroundProperty, Brushes.Blue, ThumbName)));
    }
}
