// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationUI/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using ShapePath = System.Windows.Shapes.Path;

namespace System.Windows.Controls;

/// <content>The zoom slider of the tool bars of the flow document viewers.</content>
internal static partial class PresentationUIResources
{
    /// <summary>The name of the track of the slider.</summary>
    private const string TrackName = "PART_Track";

    /// <summary>The name of the selection range of the slider.</summary>
    private const string SelectionRangeName = "PART_SelectionRange";

    /// <summary>The name of the tick bar above the track.</summary>
    private const string TopTickName = "TopTick";

    /// <summary>The name of the tick bar below the track.</summary>
    private const string BottomTickName = "BottomTick";

    /// <summary>The outline of the thumb of the slider.</summary>
    private const string ThumbOutline = "F1 M 1,0 L 10,0 L 11,1 L 11,13 L 6.5,17 L 4.5,17 L 0,13 L 0,1 L 1,0 Z";

    /// <summary>The opacity of the slider.</summary>
    private const double SliderOpacity = 0.75;

    /// <summary>The minimum width of the slider.</summary>
    private const double SliderMinWidth = 50;

    /// <summary>The scale of the slider while the mouse is over it.</summary>
    private const double SliderHoverScale = 1.05;

    /// <summary>The width of the thumb canvas.</summary>
    private const double ThumbWidth = 13;

    /// <summary>The height of the thumb canvas.</summary>
    private const double ThumbHeight = 17;

    /// <summary>The padding of the thumb.</summary>
    private const double ThumbPadding = 6;

    /// <summary>The negative margin of the thumb.</summary>
    private const double ThumbMargin = -2;

    /// <summary>The thickness of the outline of the thumb.</summary>
    private const double ThumbStroke = 0.75;

    /// <summary>The height of a tick bar.</summary>
    private const double TickHeight = 4;

    /// <summary>The height of the line of the track.</summary>
    private const double TrackLineHeight = 2;

    /// <summary>The height of the canvas of the selection range.</summary>
    private const double SelectionHeight = 4;

    /// <summary>The distance of the selection range from the top of its canvas.</summary>
    private const double SelectionTop = 1;

    /// <summary>The offset of the light stop of the sheen of the thumb.</summary>
    private const double SheenHigh = 0.8;

    /// <summary>The offset of the second light stop of the sheen of the thumb.</summary>
    private const double SheenLow = 0.2;

    /// <summary>The angle of the sheen of the thumb.</summary>
    private const double SheenAngle = 110;

    /// <summary>The center of the sheen of the thumb.</summary>
    private const double SheenCenter = 0.5;

    /// <summary>The fourth row of the slider template.</summary>
    private const int TrackRow = 1;

    /// <summary>Creates the style of the repeat buttons next to the thumb: an invisible, unfocusable page button.</summary>
    /// <returns>The style.</returns>
    private static Style CreateSliderRepeatButtonStyle()
    {
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        var template = new ControlTemplate(typeof(RepeatButton)) { VisualTree = border };
        template.Seal();
        var style = new Style(typeof(RepeatButton));
        style.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        style.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return Seal(style);
    }

    /// <summary>Creates the sheen gradient of the thumb, rotated by a relative transform.</summary>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush CreateThumbSheen()
    {
        var brush = new LinearGradientBrush { StartPoint = new(0, SheenCenter), EndPoint = new(1, SheenCenter) };
        brush.GradientStops.Add(new(Color.FromArgb(0xCC, 0x99, 0x99, 0x99), SheenCenter));
        brush.GradientStops.Add(new(Color.FromArgb(0xCC, 0xFF, 0xFF, 0xFF), SheenHigh));
        brush.GradientStops.Add(new(Color.FromArgb(0xCC, 0xFF, 0xFF, 0xFF), SheenLow));
        var group = new TransformGroup();
        group.Children.Add(new TranslateTransform(-SheenCenter, -SheenCenter));
        group.Children.Add(new ScaleTransform(1, 1));
        group.Children.Add(new SkewTransform(0, 0));
        group.Children.Add(new RotateTransform(SheenAngle));
        group.Children.Add(new TranslateTransform(SheenCenter, SheenCenter));
        brush.RelativeTransform = group;
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates the style of the thumb of the zoom slider: a pointer shape that is filled with the foreground and outlined with a sheen.</summary>
    /// <returns>The style.</returns>
    private static Style CreateSliderThumbStyle()
    {
        var outline = CreateGeometry(ThumbOutline);
        var fill = new FrameworkElementFactory(typeof(ShapePath));
        fill.SetValue(ShapePath.FillProperty, ParentBinding(Control.ForegroundProperty));
        fill.SetValue(ShapePath.DataProperty, outline);
        var sheen = new FrameworkElementFactory(typeof(ShapePath));
        Bind(sheen, Shapes.Shape.StrokeProperty, Control.BackgroundProperty);
        sheen.SetValue(Shapes.Shape.StrokeThicknessProperty, ThumbStroke);
        sheen.SetValue(Shapes.Shape.StrokeMiterLimitProperty, 1.0);
        sheen.SetValue(Shapes.Shape.StrokeLineJoinProperty, PenLineJoin.Round);
        sheen.SetValue(Shapes.Shape.StrokeEndLineCapProperty, PenLineCap.Round);
        sheen.SetValue(Shapes.Shape.StrokeDashCapProperty, PenLineCap.Round);
        sheen.SetValue(ShapePath.DataProperty, outline);
        sheen.SetValue(ShapePath.FillProperty, CreateThumbSheen());
        var canvas = new FrameworkElementFactory(typeof(Canvas));
        canvas.SetValue(FrameworkElement.WidthProperty, ThumbWidth);
        canvas.SetValue(FrameworkElement.HeightProperty, ThumbHeight);
        canvas.AppendChild(fill);
        canvas.AppendChild(sheen);
        var viewbox = new FrameworkElementFactory(typeof(Viewbox));
        viewbox.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        viewbox.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        viewbox.SetValue(FrameworkElement.WidthProperty, ParentBinding(Control.FontSizeProperty));
        viewbox.SetValue(FrameworkElement.LayoutTransformProperty, new ScaleTransform(1, 1));
        viewbox.AppendChild(canvas);
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        border.SetValue(FrameworkElement.MarginProperty, new Thickness(ThumbMargin));
        border.SetValue(Border.PaddingProperty, ParentBinding(Control.PaddingProperty));
        border.AppendChild(viewbox);
        var template = new ControlTemplate(typeof(Thumb)) { VisualTree = border };
        template.Seal();
        var style = new Style(typeof(Thumb));
        style.Setters.Add(new Setter(Control.BackgroundProperty, ParentBinding(Control.BackgroundProperty)));
        style.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.Hand));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(ThumbPadding)));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return Seal(style);
    }

    /// <summary>Creates the track of the slider with its two page buttons and the thumb.</summary>
    /// <returns>The factory of the track.</returns>
    private static FrameworkElementFactory CreateSliderTrack()
    {
        var track = new FrameworkElementFactory(typeof(Track), TrackName);
        track.SetValue(Grid.RowProperty, TrackRow);
        Bind(track, FrameworkElement.MinHeightProperty, FrameworkElement.MinHeightProperty);
        var page = CreateSliderRepeatButtonStyle();
        var decrease = new FrameworkElementFactory(typeof(RepeatButton));
        decrease.SetValue(FrameworkElement.StyleProperty, page);
        decrease.SetValue(ButtonBase.CommandProperty, Slider.DecreaseLarge);
        track.AppendChild(decrease);
        var increase = new FrameworkElementFactory(typeof(RepeatButton));
        increase.SetValue(FrameworkElement.StyleProperty, page);
        increase.SetValue(ButtonBase.CommandProperty, Slider.IncreaseLarge);
        track.AppendChild(increase);
        var thumb = new FrameworkElementFactory(typeof(Thumb));
        thumb.SetValue(FrameworkElement.StyleProperty, CreateSliderThumbStyle());
        Bind(thumb, Control.BackgroundProperty, Control.BackgroundProperty);
        track.AppendChild(thumb);
        return track;
    }

    /// <summary>Creates a tick bar of the slider, collapsed until the placement of the ticks shows it.</summary>
    /// <param name="name">The name of the tick bar.</param>
    /// <param name="placement">The side of the track.</param>
    /// <param name="row">The row.</param>
    /// <returns>The factory of the tick bar.</returns>
    private static FrameworkElementFactory CreateTickBar(string name, TickBarPlacement placement, int row)
    {
        var bar = new FrameworkElementFactory(typeof(TickBar), name);
        Bind(bar, Shapes.Shape.FillProperty, Control.ForegroundProperty);
        bar.SetValue(Grid.RowProperty, row);
        bar.SetValue(TickBar.PlacementProperty, placement);
        bar.SetValue(FrameworkElement.HeightProperty, TickHeight);
        bar.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        return bar;
    }

    /// <summary>Creates the template of the zoom slider.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateSliderTemplate()
    {
        var line = new FrameworkElementFactory(typeof(Border));
        line.SetValue(Grid.RowProperty, TrackRow);
        line.SetValue(FrameworkElement.HeightProperty, TrackLineHeight);
        line.SetValue(Border.CornerRadiusProperty, new CornerRadius(TrackLineHeight));
        Bind(line, Border.BackgroundProperty, Control.ForegroundProperty);
        line.SetValue(UIElement.OpacityProperty, ButtonOpacity);
        var range = new FrameworkElementFactory(typeof(Shapes.Rectangle), SelectionRangeName);
        range.SetValue(Canvas.TopProperty, SelectionTop);
        Bind(range, Shapes.Shape.FillProperty, Control.ForegroundProperty);
        range.SetValue(FrameworkElement.HeightProperty, TrackLineHeight);
        range.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        var selection = new FrameworkElementFactory(typeof(Canvas));
        selection.SetValue(Grid.RowProperty, TrackRow);
        selection.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        selection.SetValue(FrameworkElement.HeightProperty, SelectionHeight);
        selection.AppendChild(range);
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.SetValue(UIElement.ClipToBoundsProperty, false);
        grid.AppendChild(CreateDefinition(typeof(RowDefinition), GridLength.Auto));
        grid.AppendChild(CreateDefinition(typeof(RowDefinition), GridLength.Auto));
        grid.AppendChild(CreateDefinition(typeof(RowDefinition), GridLength.Auto));
        grid.AppendChild(CreateDefinition(typeof(RowDefinition), new(1, GridUnitType.Star)));
        grid.AppendChild(CreateDefinition(typeof(ColumnDefinition), new(1, GridUnitType.Star)));
        grid.AppendChild(CreateTickBar(TopTickName, TickBarPlacement.Top, 0));
        grid.AppendChild(line);
        grid.AppendChild(selection);
        grid.AppendChild(CreateSliderTrack());
        grid.AppendChild(CreateTickBar(BottomTickName, TickBarPlacement.Bottom, Third));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        Bind(border, Border.PaddingProperty, Control.PaddingProperty);
        border.AppendChild(grid);
        var template = new ControlTemplate(typeof(Slider)) { VisualTree = border };
        template.Triggers.Add(CreateTrigger(Slider.TickPlacementProperty, TickPlacement.TopLeft, new Setter(UIElement.VisibilityProperty, Visibility.Visible, TopTickName)));
        template.Triggers.Add(CreateTrigger(Slider.TickPlacementProperty, TickPlacement.BottomRight, new Setter(UIElement.VisibilityProperty, Visibility.Visible, BottomTickName)));
        template.Triggers.Add(CreateTrigger(
            Slider.TickPlacementProperty,
            TickPlacement.Both,
            new Setter(UIElement.VisibilityProperty, Visibility.Visible, TopTickName),
            new Setter(UIElement.VisibilityProperty, Visibility.Visible, BottomTickName)));
        template.Triggers.Add(CreateTrigger(Slider.IsSelectionRangeEnabledProperty, true, new Setter(UIElement.VisibilityProperty, Visibility.Visible, SelectionRangeName)));
        template.Triggers.Add(CreateTrigger(
            UIElement.IsMouseOverProperty,
            true,
            new Setter(UIElement.OpacityProperty, 1.0),
            new Setter(UIElement.RenderTransformProperty, Scale(SliderHoverScale))));
        template.Triggers.Add(CreateTrigger(UIElement.IsEnabledProperty, false, new Setter(UIElement.OpacityProperty, DisabledOpacity)));
        template.Seal();
        return template;
    }

    /// <summary>Creates the style of the zoom slider.</summary>
    /// <returns>The style.</returns>
    private static Style CreateSliderStyle()
    {
        var style = new Style(typeof(Slider));
        style.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        style.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style.Setters.Add(new Setter(Control.BackgroundProperty, ParentBinding(Control.BackgroundProperty)));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.ForegroundProperty, ParentBinding(Control.ForegroundProperty)));
        style.Setters.Add(new Setter(Slider.IsSnapToTickEnabledProperty, true));
        style.Setters.Add(new Setter(UIElement.RenderTransformOriginProperty, new Point(ScaleOrigin, ScaleOrigin)));
        style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, SliderMinWidth));
        style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 0.0));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, double.NaN));
        style.Setters.Add(new Setter(Control.PaddingProperty, Margin("2,0")));
        style.Setters.Add(new Setter(FrameworkElement.HeightProperty, double.NaN));
        style.Setters.Add(new Setter(UIElement.OpacityProperty, SliderOpacity));
        style.Setters.Add(new Setter(Slider.DelayProperty, RepeatDelay));
        style.Setters.Add(new Setter(Slider.IntervalProperty, RepeatInterval));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateSliderTemplate()));
        return Seal(style);
    }
}
