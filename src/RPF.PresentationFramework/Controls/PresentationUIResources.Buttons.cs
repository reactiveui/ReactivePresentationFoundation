// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationUI/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using ShapePath = System.Windows.Shapes.Path;

namespace System.Windows.Controls;

/// <content>The button styles of the tool bars of the flow document viewers.</content>
internal static partial class PresentationUIResources
{
    /// <summary>The name of the part of a button that scales while the mouse is over it.</summary>
    private const string ContentName = "Content";

    /// <summary>The name of the sheen of a zoom button.</summary>
    private const string SheenName = "Sheen";

    /// <summary>The opacity of a button.</summary>
    private const double ButtonOpacity = 0.5;

    /// <summary>The opacity of a disabled button.</summary>
    private const double DisabledOpacity = 0.3;

    /// <summary>The scale of a button while the mouse is over it.</summary>
    private const double HoverScale = 1.1;

    /// <summary>The scale of a button while it is pressed.</summary>
    private const double PressedScale = 0.9;

    /// <summary>The scale of a zoom button while it is pressed.</summary>
    private const double ZoomPressedScale = 1;

    /// <summary>The delay in milliseconds before a repeat button repeats.</summary>
    private const int RepeatDelay = 1000;

    /// <summary>The interval in milliseconds between two repeats of a repeat button.</summary>
    private const int RepeatInterval = 250;

    /// <summary>The padding of a repeat button.</summary>
    private const double RepeatPadding = 5;

    /// <summary>The thickness of the stroke of the sign of a zoom button.</summary>
    private const double SignThickness = 5;

    /// <summary>The position of the sign of a zoom button.</summary>
    private const double SignPosition = 16;

    /// <summary>The origin of the scale of a button.</summary>
    private const double ScaleOrigin = 0.5;

    /// <summary>Creates the style that the buttons of the tool bars share: translucent, hand cursor, scaled while hovered or pressed.</summary>
    /// <returns>The style.</returns>
    private static Style CreateButtonBaseStyle()
    {
        var content = new FrameworkElementFactory(typeof(ContentPresenter), ContentName);
        content.SetValue(UIElement.RenderTransformOriginProperty, new Point(ScaleOrigin, ScaleOrigin));
        var border = new FrameworkElementFactory(typeof(Border));
        Bind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        border.AppendChild(content);
        var template = new ControlTemplate(typeof(ButtonBase)) { VisualTree = border };
        template.Triggers.Add(CreateTrigger(UIElement.IsMouseOverProperty, true, new Setter(UIElement.RenderTransformProperty, Scale(HoverScale), ContentName)));
        template.Triggers.Add(CreateTrigger(ButtonBase.IsPressedProperty, true, new Setter(UIElement.RenderTransformProperty, Scale(PressedScale), ContentName)));
        template.Seal();

        var style = new Style(typeof(ButtonBase));
        style.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style.Setters.Add(new Setter(UIElement.OpacityProperty, ButtonOpacity));
        style.Setters.Add(new Setter(FrameworkElement.CursorProperty, Input.Cursors.Hand));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.PaddingProperty, Margin("3,1")));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, null));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
        style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
        style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 0.0));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        style.Triggers.Add(CreateTrigger(UIElement.IsEnabledProperty, false, new Setter(UIElement.OpacityProperty, DisabledOpacity)));
        style.Triggers.Add(CreateTrigger(UIElement.IsMouseOverProperty, true, new Setter(UIElement.OpacityProperty, 1.0)));
        return Seal(style);
    }

    /// <summary>Creates the style of the toggle button of the find tool bar: hidden while disabled, opaque while checked.</summary>
    /// <param name="baseStyle">The style that the buttons share.</param>
    /// <returns>The style.</returns>
    private static Style CreateToggleButtonStyle(Style baseStyle)
    {
        var style = new Style(typeof(ToggleButton), baseStyle);
        style.Triggers.Add(CreateTrigger(UIElement.IsEnabledProperty, false, new Setter(UIElement.VisibilityProperty, Visibility.Collapsed)));
        style.Triggers.Add(CreateTrigger(ToggleButton.IsCheckedProperty, true, new Setter(UIElement.OpacityProperty, 1.0)));
        return Seal(style);
    }

    /// <summary>Creates the style of the radio buttons that switch the viewing mode: the toggle button style with a template that shows padding and border.</summary>
    /// <param name="toggle">The style of the toggle button.</param>
    /// <returns>The style.</returns>
    private static Style CreateRadioButtonStyle(Style toggle)
    {
        var content = new FrameworkElementFactory(typeof(ContentPresenter), ContentName);
        content.SetValue(UIElement.RenderTransformOriginProperty, new Point(ScaleOrigin, ScaleOrigin));
        var border = new FrameworkElementFactory(typeof(Border));
        Bind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        Bind(border, Border.PaddingProperty, Control.PaddingProperty);
        Bind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        Bind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        border.AppendChild(content);
        var template = new ControlTemplate(typeof(RadioButton)) { VisualTree = border };
        template.Triggers.Add(CreateTrigger(ButtonBase.IsPressedProperty, true, new Setter(UIElement.RenderTransformProperty, Scale(PressedScale), ContentName)));
        template.Seal();
        var style = new Style(typeof(RadioButton), toggle);
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return Seal(style);
    }

    /// <summary>Creates the style of the repeat buttons: the shared style with more padding and the repeat timing.</summary>
    /// <param name="baseStyle">The style that the buttons share.</param>
    /// <returns>The style.</returns>
    private static Style CreateGrowShrinkRepeatButtonStyle(Style baseStyle)
    {
        var style = new Style(typeof(RepeatButton), baseStyle);
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(RepeatPadding)));
        style.Setters.Add(new Setter(RepeatButton.DelayProperty, RepeatDelay));
        style.Setters.Add(new Setter(RepeatButton.IntervalProperty, RepeatInterval));
        return Seal(style);
    }

    /// <summary>Creates the style of a zoom button: a circle with a minus or a plus sign, a sheen that darkens while it is pressed.</summary>
    /// <param name="repeat">The style of the repeat buttons.</param>
    /// <param name="zoomOut">Whether the button zooms out.</param>
    /// <param name="upBrush">The brush of the sheen.</param>
    /// <param name="downBrush">The brush of the sheen while pressed.</param>
    /// <returns>The style.</returns>
    private static Style CreateZoomButtonStyle(Style repeat, bool zoomOut, Brush upBrush, Brush downBrush)
    {
        var background = CreateCirclePath(null);
        background.SetValue(ShapePath.FillProperty, ParentBinding(Control.BackgroundProperty));
        var sheen = CreateCirclePath(SheenName);
        sheen.SetValue(ShapePath.FillProperty, upBrush);
        var sign = new FrameworkElementFactory(typeof(ShapePath));
        sign.SetValue(Shapes.Shape.StrokeThicknessProperty, SignThickness);
        sign.SetValue(Canvas.TopProperty, SignPosition);
        sign.SetValue(Canvas.LeftProperty, SignPosition);
        sign.SetValue(Shapes.Shape.StrokeProperty, ParentBinding(Control.ForegroundProperty));
        sign.SetValue(ShapePath.DataProperty, CreateGeometry(zoomOut ? "M -10,0 L 10,0" : "M -10,0 L 10,0 M 0,-10 L 0,10"));
        var canvas = new FrameworkElementFactory(typeof(Canvas));
        canvas.SetValue(FrameworkElement.WidthProperty, CircleSize);
        canvas.SetValue(FrameworkElement.HeightProperty, CircleSize);
        canvas.AppendChild(background);
        canvas.AppendChild(sheen);
        canvas.AppendChild(sign);
        var viewbox = new FrameworkElementFactory(typeof(Viewbox), ContentName);
        viewbox.SetValue(UIElement.RenderTransformOriginProperty, new Point(ScaleOrigin, ScaleOrigin));
        viewbox.AppendChild(canvas);
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        border.SetValue(Border.PaddingProperty, ParentBinding(Control.PaddingProperty));
        border.AppendChild(viewbox);
        var template = new ControlTemplate(typeof(RepeatButton)) { VisualTree = border };
        template.Triggers.Add(CreateTrigger(UIElement.IsMouseOverProperty, true, new Setter(UIElement.RenderTransformProperty, Scale(HoverScale), ContentName)));
        template.Triggers.Add(CreateTrigger(
            ButtonBase.IsPressedProperty,
            true,
            new Setter(UIElement.RenderTransformProperty, Scale(ZoomPressedScale), ContentName),
            new Setter(ShapePath.FillProperty, downBrush, SheenName)));
        template.Seal();
        var style = new Style(typeof(RepeatButton), repeat);
        style.Setters.Add(new Setter(Control.PaddingProperty, Margin(zoomOut ? "2,2,0,2" : "0,2,2,2")));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return Seal(style);
    }

    /// <summary>Creates a frozen scale transform of the same factor in both directions.</summary>
    /// <param name="factor">The factor.</param>
    /// <returns>The transform.</returns>
    private static ScaleTransform Scale(double factor)
    {
        var transform = new ScaleTransform(factor, factor);
        transform.Freeze();
        return transform;
    }

    /// <summary>The styles and brushes that the tool bars of the viewers are built from.</summary>
    /// <param name="Repeat">The style of the page buttons.</param>
    /// <param name="ZoomOut">The style of the button that decreases the zoom.</param>
    /// <param name="ZoomIn">The style of the button that increases the zoom.</param>
    /// <param name="Slider">The style of the zoom slider.</param>
    /// <param name="Toggle">The style of the find button.</param>
    /// <param name="Radio">The style of the buttons that switch the viewing mode.</param>
    private sealed record ToolBarParts(Style Repeat, Style ZoomOut, Style ZoomIn, Style Slider, Style Toggle, Style Radio);
}
