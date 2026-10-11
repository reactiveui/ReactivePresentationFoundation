// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the theme styles of <see cref="Button"/>, <see cref="ToggleButton"/> and <see cref="RepeatButton"/> from the Aero2 theme
/// dictionary: the template tree, the values of the style and the brushes the triggers give the border.
/// </summary>
public sealed class Aero2ButtonThemeTests
{
    /// <summary>The side of the content of the probes.</summary>
    private const double ContentSize = 20;

    /// <summary>The side of the arranged probes.</summary>
    private const double ArrangeSize = 60;

    /// <summary>The name of the border part.</summary>
    private const string BorderName = "border";

    /// <summary>The name of the content presenter part.</summary>
    private const string ContentPresenterName = "contentPresenter";

    /// <summary>The background of a button (Button.Static.Background).</summary>
    private const string StaticBackground = "#FFDDDDDD";

    /// <summary>The border of a button (Button.Static.Border).</summary>
    private const string StaticBorder = "#FF707070";

    /// <summary>The background of a button under the mouse.</summary>
    private const string MouseOverBackground = "#FFBEE6FD";

    /// <summary>The border of a button under the mouse.</summary>
    private const string MouseOverBorder = "#FF3C7FB1";

    /// <summary>The background of a pressed button.</summary>
    private const string PressedBackground = "#FFC4E5F6";

    /// <summary>The border of a pressed button.</summary>
    private const string PressedBorder = "#FF2C628B";

    /// <summary>The margin of the button focus rectangle.</summary>
    private const double FocusMargin = 2;

    /// <summary>The gap between the dots of a focus rectangle.</summary>
    private const double FocusDashGap = 2;

    /// <summary>The number of values of the dash array of a focus rectangle.</summary>
    private const int FocusDashCount = 2;

    /// <summary>The thickness the theme gives the border and the padding of a button.</summary>
    private static readonly Thickness One = new(1);

    /// <summary>A button, a toggle button and a repeat button have a border holding a content presenter, from the theme style.</summary>
    /// <param name="kind">The control.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("Button")]
    [Arguments("ToggleButton")]
    [Arguments("RepeatButton")]
    public async Task TemplateHasTheBorderAndTheContentPresenter(string kind)
    {
        var button = Host(Create(kind));
        await Assert.That(DependencyPropertyHelper.GetValueSource(button, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(VisualTreeHelper.GetChildrenCount(button)).IsEqualTo(1);
        var border = VisualTreeHelper.GetChild(button, 0) as Border;
        await Assert.That(border).IsNotNull();
        await Assert.That(border!.Name).IsEqualTo(BorderName);
        await Assert.That(border.SnapsToDevicePixels).IsTrue();
        await Assert.That(VisualTreeHelper.GetChildrenCount(border)).IsEqualTo(1);
        var presenter = VisualTreeHelper.GetChild(border, 0) as ContentPresenter;
        await Assert.That(presenter).IsNotNull();
        await Assert.That(presenter!.Name).IsEqualTo(ContentPresenterName);
        await Assert.That(presenter.Content).IsSameReferenceAs(button.Content);
        await Assert.That(presenter.RecognizesAccessKey).IsTrue();
        await Assert.That(presenter.Focusable).IsFalse();
        await Assert.That(presenter.Margin).IsEqualTo(One);
        await Assert.That(presenter.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Center);
        await Assert.That(presenter.VerticalAlignment).IsEqualTo(VerticalAlignment.Center);
        await Assert.That(button.Template!.FindName(BorderName, button)).IsSameReferenceAs(border);
    }

    /// <summary>The style gives the button the brushes, thicknesses, alignments and focus visual of the theme.</summary>
    /// <param name="kind">The control.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("Button")]
    [Arguments("ToggleButton")]
    [Arguments("RepeatButton")]
    public async Task StyleSetsTheThemeValues(string kind)
    {
        var button = Host(Create(kind));
        var border = Part<Border>(button, BorderName);
        await Assert.That(ColorOf(button.Background)).IsEqualTo(StaticBackground);
        await Assert.That(ColorOf(button.BorderBrush)).IsEqualTo(StaticBorder);
        await Assert.That(button.Foreground).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(button.BorderThickness).IsEqualTo(One);
        await Assert.That(button.Padding).IsEqualTo(One);
        await Assert.That(button.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Center);
        await Assert.That(button.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Center);
        await Assert.That(FocusRectangleMargin(button.FocusVisualStyle)).IsEqualTo(new(FocusMargin));
        await Assert.That(ColorOf(border.Background)).IsEqualTo(StaticBackground);
        await Assert.That(ColorOf(border.BorderBrush)).IsEqualTo(StaticBorder);
        await Assert.That(border.BorderThickness).IsEqualTo(One);
        await Assert.That(Stylus.GetIsPressAndHoldEnabled(button)).IsEqualTo(kind != "RepeatButton");
    }

    /// <summary>Hovering, pressing and disabling the button give the border the brushes of the state; leaving restores them.</summary>
    /// <param name="kind">The control.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("Button")]
    [Arguments("ToggleButton")]
    [Arguments("RepeatButton")]
    public async Task StateTriggersSetTheBorderBrushes(string kind)
    {
        var button = Host(Create(kind));
        var border = Part<Border>(button, BorderName);
        var inside = new Point(1, 1);
        button.DispatchPointerMoved(inside);
        var hover = (ColorOf(border.Background), ColorOf(border.BorderBrush));
        button.DispatchPointerPressed(inside);
        var pressed = (ColorOf(border.Background), ColorOf(border.BorderBrush));
        button.DispatchPointerReleased(inside);
        if (button is ToggleButton toggle)
        {
            // The press and release clicked the toggle button, which checked it.
            toggle.IsChecked = false;
        }

        button.DispatchPointerExited(new(-1, -1));
        new StackPanel().DispatchPointerMoved(inside);
        var normal = (ColorOf(border.Background), ColorOf(border.BorderBrush));
        button.IsEnabled = false;
        var disabled = (ColorOf(border.Background), ColorOf(border.BorderBrush), ColorOf(button.Foreground));
        await Assert.That(hover).IsEqualTo((MouseOverBackground, MouseOverBorder));
        await Assert.That(pressed).IsEqualTo((PressedBackground, PressedBorder));
        await Assert.That(normal).IsEqualTo((StaticBackground, StaticBorder));
        await Assert.That(disabled).IsEqualTo(("#FFF4F4F4", "#FFADB2B5", "#FF838383"));
    }

    /// <summary>A checked toggle button has the checked brushes; unchecking restores the normal ones.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CheckedToggleButtonHasTheCheckedBrushes()
    {
        var button = (ToggleButton)Host(Create("ToggleButton"));
        var border = Part<Border>(button, BorderName);
        button.IsChecked = true;
        var isChecked = (ColorOf(border.Background), ColorOf(border.BorderBrush));
        button.IsChecked = false;
        await Assert.That(isChecked).IsEqualTo(("#FFBCDDEE", "#FF245A83"));
        await Assert.That((ColorOf(border.Background), ColorOf(border.BorderBrush))).IsEqualTo((StaticBackground, StaticBorder));
    }

    /// <summary>The template has the trigger that gives a defaulted button the highlight color of the system as its border.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TemplateHasTheDefaultedTrigger()
    {
        var button = Host(new Button { Content = CreateContent() });
        Trigger? defaulted = null;
        foreach (var trigger in button.Template!.Triggers)
        {
            if (trigger is Trigger { Property: var property } candidate && ReferenceEquals(property, Button.IsDefaultedProperty))
            {
                defaulted = candidate;
            }
        }

        await Assert.That(defaulted).IsNotNull();
        var setter = (Setter)defaulted!.Setters[0];
        await Assert.That(setter.TargetName).IsEqualTo(BorderName);
        await Assert.That(setter.Property).IsSameReferenceAs(Border.BorderBrushProperty);
        await Assert.That(setter.Value is DynamicResourceExtension { ResourceKey: var key } && ReferenceEquals(key, SystemColors.HighlightBrushKey)).IsTrue();
    }

    /// <summary>The theme style of a button yields to an application style and to local values.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ApplicationValuesComeBeforeTheThemeStyle()
    {
        var button = new Button { Content = CreateContent(), Background = Brushes.Red };
        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Green));
        button.Style = style;
        _ = Host(button);
        var border = Part<Border>(button, BorderName);
        await Assert.That(border.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(border.BorderBrush).IsSameReferenceAs(Brushes.Green);
        await Assert.That(ColorOf(button.Foreground)).IsEqualTo(ColorOf(SystemColors.ControlTextBrush));
    }

    /// <summary>A button draws only what its template draws: the border in the normal and in the hover state.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ButtonRendersTheBorderOfItsTemplate()
    {
        const double HalfBorder = 0.5;
        var button = Host(new Button { Content = CreateContent() });
        var border = Part<Border>(button, BorderName);
        using var own = new DrawingRecorder();
        button.RenderDrawing(own);
        var normal = Record(border);
        button.DispatchPointerMoved(new(1, 1));
        var hover = Record(border);
        await Assert.That(own.Commands.Count).IsEqualTo(0);
        var strokeBounds = new Rect(HalfBorder, HalfBorder, ArrangeSize - 1, ArrangeSize - 1);
        await Assert.That(normal).IsEqualTo((StaticBackground, StaticBorder, 1.0, strokeBounds));
        await Assert.That(hover).IsEqualTo((MouseOverBackground, MouseOverBorder, 1.0, strokeBounds));
    }

    /// <summary>The focus visual style of the system and the button focus visual of the theme draw a dotted rectangle.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FocusVisualStylesDrawDottedRectangles()
    {
        var button = Host(new Button { Content = CreateContent() });
        var system = button.TryFindResource(SystemParameters.FocusVisualStyleKey) as Style;
        await Assert.That(system).IsNotNull();
        await Assert.That(FocusRectangleMargin(system)).IsEqualTo(default(Thickness));
        var rectangle = FocusRectangle(button.FocusVisualStyle!);
        await Assert.That(rectangle.StrokeThickness).IsEqualTo(1.0);
        await Assert.That(rectangle.SnapsToDevicePixels).IsTrue();
        await Assert.That(rectangle.Stroke).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(rectangle.StrokeDashArray!.Count).IsEqualTo(FocusDashCount);
        await Assert.That(rectangle.StrokeDashArray[0]).IsEqualTo(1.0);
        await Assert.That(rectangle.StrokeDashArray[1]).IsEqualTo(FocusDashGap);
    }

    /// <summary>Creates a probe of a kind with sized content.</summary>
    /// <param name="kind">The control.</param>
    /// <returns>The probe.</returns>
    internal static ButtonBase Create(string kind) => kind switch
    {
        "ToggleButton" => new ToggleButton { Content = CreateContent() },
        "RepeatButton" => new RepeatButton { Content = CreateContent() },
        _ => new Button { Content = CreateContent() },
    };

    /// <summary>Puts a control in a panel, which activates its theme template, and lays it out.</summary>
    /// <typeparam name="T">The control type.</typeparam>
    /// <param name="control">The control.</param>
    /// <returns>The same control.</returns>
    internal static T Host<T>(T control)
        where T : Control
    {
        var host = new StackPanel();
        _ = host.Children.Add(control);
        _ = control.ApplyTemplate();
        control.Measure(new(ArrangeSize, ArrangeSize));
        control.Arrange(new(0, 0, ArrangeSize, ArrangeSize));
        return control;
    }

    /// <summary>Finds a named part of the template of a control.</summary>
    /// <typeparam name="T">The type of the part.</typeparam>
    /// <param name="control">The control.</param>
    /// <param name="name">The name of the part.</param>
    /// <returns>The part.</returns>
    internal static T Part<T>(Control control, string name)
        where T : class => (T)control.Template!.FindName(name, control);

    /// <summary>Describes a solid brush by its color.</summary>
    /// <param name="brush">The brush.</param>
    /// <returns>The color in #AARRGGBB notation, or null.</returns>
    internal static string? ColorOf(Brush? brush) => (brush as SolidColorBrush)?.Color.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Creates the template root of a focus visual style.</summary>
    /// <param name="style">The style.</param>
    /// <returns>The rectangle.</returns>
    internal static Rectangle FocusRectangle(Style style)
    {
        var host = new Control { Style = style };
        _ = host.ApplyTemplate();
        return (Rectangle)VisualTreeHelper.GetChild(host, 0);
    }

    /// <summary>Gets the margin of the rectangle of a focus visual style.</summary>
    /// <param name="style">The style.</param>
    /// <returns>The margin.</returns>
    internal static Thickness FocusRectangleMargin(Style? style) => FocusRectangle(style!).Margin;

    /// <summary>Records what a border draws.</summary>
    /// <param name="border">The border.</param>
    /// <returns>The colors of the background and the pen, the pen thickness and the rectangle.</returns>
    internal static (string? Background, string? Pen, double Thickness, Rect Rect) Record(Border border)
    {
        using var drawing = new DrawingRecorder();
        border.RenderDrawing(drawing);
        var command = (RectangleDrawCommand)drawing.Commands[0];
        var background = drawing.Commands.Count > 1 && drawing.Commands[1] is RectangleDrawCommand fill ? fill.Brush : command.Brush;
        return (ColorOf(background), ColorOf(command.Pen?.Brush), command.Pen?.Thickness ?? 0, command.Rect);
    }

    /// <summary>Creates sized content that needs no text measurement.</summary>
    /// <returns>The content.</returns>
    private static Border CreateContent() => new() { Width = ContentSize, Height = ContentSize };
}
