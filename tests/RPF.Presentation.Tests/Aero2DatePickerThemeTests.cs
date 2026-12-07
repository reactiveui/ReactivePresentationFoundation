// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Globalization;
using System.Windows.Automation;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Calendar = System.Windows.Controls.Calendar;
using ShapePath = System.Windows.Shapes.Path;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the theme styles of <see cref="DatePicker"/> and <see cref="DatePickerTextBox"/> from the Aero2 theme dictionary and the template parts the controls
/// use: the trees, the values, the visual states and the drawing.
/// </summary>
[TUnit.Core.Executors.TestExecutor<CalendarPresentationTestExecutor>]
[NotInParallel]
public sealed class Aero2DatePickerThemeTests
{
    /// <summary>The padding of the date picker.</summary>
    private const double Padding = 2;

    /// <summary>The width of the button of the date picker.</summary>
    private const double ButtonWidth = 20;

    /// <summary>The height of the face of the button.</summary>
    private const double FaceHeight = 18;

    /// <summary>The width of the face of the button.</summary>
    private const double FaceWidth = 19;

    /// <summary>The number of children of the grid of the face of the button.</summary>
    private const int FaceChildren = 7;

    /// <summary>The number of children of the grid of the content of the template of the text box.</summary>
    private const int ContentChildren = 4;

    /// <summary>The number of children of the root grid of the date picker template.</summary>
    private const int RootChildren = 3;

    /// <summary>The number of children of the grid that covers a disabled date picker.</summary>
    private const int CoverChildren = 3;

    /// <summary>The number of stops of the gradient over the face of the button.</summary>
    private const int FaceStops = 4;

    /// <summary>The index of the stop that the states of the button animate first.</summary>
    private const int LastStop = 3;

    /// <summary>The milliseconds a scenario lets pass before it reads an animated value.</summary>
    private const int TickMilliseconds = 100;

    /// <summary>The size of the space the pickers are laid out in.</summary>
    private const double LayoutSize = 400;

    /// <summary>The name of the group of the common states.</summary>
    private const string CommonGroup = "CommonStates";

    /// <summary>The name of the group of the watermark states.</summary>
    private const string WatermarkGroup = "WatermarkStates";

    /// <summary>The name of the group of the focus states.</summary>
    private const string FocusGroup = "FocusStates";

    /// <summary>The name of the button that opens the calendar.</summary>
    private const string ButtonName = "PART_Button";

    /// <summary>The name of the text box of the picker.</summary>
    private const string TextBoxName = "PART_TextBox";

    /// <summary>The name of the grid that covers a disabled picker.</summary>
    private const string DisabledVisualName = "PART_DisabledVisual";

    /// <summary>The name of the border that highlights the button.</summary>
    private const string HighlightName = "Highlight";

    /// <summary>The name of the border around the face of the button.</summary>
    private const string BackgroundName = "Background";

    /// <summary>The name of the border with the gradient over the face of the button.</summary>
    private const string GradientName = "BackgroundGradient";

    /// <summary>The name of the border that outlines the text of the text box.</summary>
    private const string ContentElementName = "ContentElement";

    /// <summary>The name of the part that shows the watermark.</summary>
    private const string WatermarkName = "PART_Watermark";

    /// <summary>The name of the border of the text box.</summary>
    private const string BorderName = "Border";

    /// <summary>The color of the outlines of the text box under the mouse.</summary>
    private const string HotBorder = "#FF99C1E2";

    /// <summary>The number of columns of the grid of the picker and of the cover.</summary>
    private const int TwoColumns = 2;

    /// <summary>The index of the cover among the children of the root grid.</summary>
    private const int CoverIndex = 2;

    /// <summary>The index of the gradient border among the children of the face of the button.</summary>
    private const int GradientIndex = 2;

    /// <summary>The index of the strip among the children of the face of the button.</summary>
    private const int StripIndex = 3;

    /// <summary>The index of the glyph among the children of the face of the button.</summary>
    private const int GlyphIndex = 4;

    /// <summary>The index of the dot among the children of the face of the button.</summary>
    private const int DotIndex = 5;

    /// <summary>The index of the cover among the children of the face of the button.</summary>
    private const int CoverFaceIndex = 6;

    /// <summary>The index of the text host among the children of the content of the text box.</summary>
    private const int HostIndex = 2;

    /// <summary>The star height of the first row of the face of the button.</summary>
    private const double FirstRow = 23;

    /// <summary>The star height of the other rows of the face of the button.</summary>
    private const double OtherRow = 19;

    /// <summary>The horizontal middle of the gradients.</summary>
    private const double Middle = 0.5;

    /// <summary>A thickness of one on each side.</summary>
    private static readonly Thickness UnitThickness = new(1);

    /// <summary>The padding of the picker and of the watermark.</summary>
    private static readonly Thickness PaddingThickness = new(Padding);

    /// <summary>The margin of the button.</summary>
    private static readonly Thickness ButtonMargin = new(LastStop, 0, LastStop, 0);

    /// <summary>The corner radius of the text box.</summary>
    private static readonly CornerRadius UnitRadius = new(1);

    /// <summary>The height of the first row of the face of the button.</summary>
    private static readonly GridLength FirstRowHeight = new(FirstRow, GridUnitType.Star);

    /// <summary>The height of the other rows of the face of the button.</summary>
    private static readonly GridLength OtherRowHeight = new(OtherRow, GridUnitType.Star);

    /// <summary>The start point of the border gradient of the picker.</summary>
    private static readonly Point GradientStart = new(Middle, 1);

    /// <summary>The end point of the border gradient of the picker.</summary>
    private static readonly Point GradientEnd = new(Middle, 0);

    /// <summary>The date that the tests select.</summary>
    private static readonly DateTime Selected = new(2026, 11, 14, 0, 0, 0, DateTimeKind.Unspecified);

    /// <summary>The picker has the values of the theme and a template of a border around a grid of the text box, the button and the cover with the popup.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PickerHasTheThemeValuesAndTemplateParts()
    {
        var picker = Aero2ButtonThemeTests.Host(new DatePicker());
        var border = (Border)VisualTreeHelper.GetChild(picker, 0);
        var root = (Grid)border.Child;
        var button = Aero2ButtonThemeTests.Part<Button>(picker, ButtonName);
        var text = Aero2ButtonThemeTests.Part<DatePickerTextBox>(picker, TextBoxName);
        var cover = Aero2ButtonThemeTests.Part<Grid>(picker, DisabledVisualName);
        await Assert.That(DependencyPropertyHelper.GetValueSource(picker, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(picker.Foreground)).IsEqualTo("#FF333333");
        await Assert.That(picker.IsTodayHighlighted).IsTrue();
        await Assert.That(picker.SelectedDateFormat).IsEqualTo(DatePickerFormat.Short);
        await Assert.That(picker.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(picker.Padding).IsEqualTo(PaddingThickness);
        await Assert.That(picker.BorderThickness).IsEqualTo(UnitThickness);
        await Assert.That(picker.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Stretch);
        var gradient = (LinearGradientBrush)picker.BorderBrush!;
        await Assert.That(gradient.StartPoint).IsEqualTo(GradientStart);
        await Assert.That(gradient.EndPoint).IsEqualTo(GradientEnd);
        await Assert.That(gradient.GradientStops.Count).IsEqualTo(FaceStops);
        await Assert.That(border.BorderBrush).IsSameReferenceAs(picker.BorderBrush);
        await Assert.That(border.BorderThickness).IsEqualTo(picker.BorderThickness);
        await Assert.That(border.Background).IsSameReferenceAs(picker.Background);
        await Assert.That(border.Padding).IsEqualTo(picker.Padding);
        await Assert.That(root.Name).IsEqualTo("PART_Root");
        await Assert.That(root.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Stretch);
        await Assert.That(root.ColumnDefinitions.Count).IsEqualTo(TwoColumns);
        await Assert.That(VisualTreeHelper.GetChildrenCount(root)).IsEqualTo(RootChildren);
        await Assert.That(VisualTreeHelper.GetChild(root, 0)).IsSameReferenceAs(button);
        await Assert.That(VisualTreeHelper.GetChild(root, 1)).IsSameReferenceAs(text);
        await Assert.That(VisualTreeHelper.GetChild(root, CoverIndex)).IsSameReferenceAs(cover);
        await Assert.That(Grid.GetColumn(button)).IsEqualTo(1);
        await Assert.That(button.Width).IsEqualTo(ButtonWidth);
        await Assert.That(button.Margin).IsEqualTo(ButtonMargin);
        await Assert.That(button.Focusable).IsFalse();
        await Assert.That(button.VerticalAlignment).IsEqualTo(VerticalAlignment.Top);
        await Assert.That(button.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Left);
        await Assert.That(button.Content).IsEqualTo("Show Calendar");
        await Assert.That(button.Foreground).IsSameReferenceAs(picker.Foreground);
        await Assert.That(text.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Stretch);
        await Assert.That(text.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Stretch);
    }

    /// <summary>The cover of a disabled picker is a grid of two rectangles with the popup, which holds the calendar of the picker, below the text box.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CoverHoldsThePopupOfTheCalendar()
    {
        var picker = Aero2ButtonThemeTests.Host(new DatePicker());
        var cover = Aero2ButtonThemeTests.Part<Grid>(picker, DisabledVisualName);
        var popup = Aero2ButtonThemeTests.Part<Popup>(picker, "PART_Popup");
        var text = Aero2ButtonThemeTests.Part<DatePickerTextBox>(picker, TextBoxName);
        await Assert.That(cover.Opacity).IsEqualTo(0.0);
        await Assert.That(cover.IsHitTestVisible).IsFalse();
        await Assert.That(Grid.GetColumnSpan(cover)).IsEqualTo(TwoColumns);
        await Assert.That(cover.Children.Count).IsEqualTo(CoverChildren);
        var face = (Rectangle)cover.Children[1];
        await Assert.That(face.Height).IsEqualTo(FaceHeight);
        await Assert.That(face.Width).IsEqualTo(FaceWidth);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(face.Fill)).IsEqualTo("#A5FFFFFF");
        await Assert.That(popup.Placement).IsEqualTo(PlacementMode.Bottom);
        await Assert.That(popup.StaysOpen).IsFalse();
        await Assert.That(popup.AllowsTransparency).IsTrue();
        await Assert.That(popup.PlacementTarget).IsSameReferenceAs(text);
        await Assert.That(popup.Child).IsTypeOf<Calendar>();
    }

    /// <summary>The template of the button is a grid with the face of the calendar glyph, with its strip, its gradient, its dot and its cover.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ButtonShowsTheCalendarFace()
    {
        var picker = Aero2ButtonThemeTests.Host(new DatePicker());
        var button = Aero2ButtonThemeTests.Part<Button>(picker, ButtonName);
        _ = button.ApplyTemplate();
        var root = (Grid)VisualTreeHelper.GetChild(button, 0);
        var face = (Grid)VisualTreeHelper.GetChild(root, 0);
        await Assert.That(VisualTreeHelper.GetChildrenCount(root)).IsEqualTo(1);
        await Assert.That(face.Height).IsEqualTo(FaceHeight);
        await Assert.That(face.Width).IsEqualTo(FaceWidth);
        await Assert.That(face.FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
        await Assert.That(face.ColumnDefinitions.Count).IsEqualTo(FaceStops);
        await Assert.That(face.RowDefinitions.Count).IsEqualTo(FaceStops);
        await Assert.That(face.RowDefinitions[0].Height).IsEqualTo(FirstRowHeight);
        await Assert.That(face.RowDefinitions[1].Height).IsEqualTo(OtherRowHeight);
        await Assert.That(VisualTreeHelper.GetChildrenCount(face)).IsEqualTo(FaceChildren);
        await Assert.That(((FrameworkElement)VisualTreeHelper.GetChild(face, 0)).Name).IsEqualTo(HighlightName);
        await Assert.That(((FrameworkElement)VisualTreeHelper.GetChild(face, 1)).Name).IsEqualTo(BackgroundName);
        await Assert.That(((FrameworkElement)VisualTreeHelper.GetChild(face, GradientIndex)).Name).IsEqualTo(GradientName);
        await Assert.That(VisualTreeHelper.GetChild(face, StripIndex)).IsTypeOf<Rectangle>();
        await Assert.That(VisualTreeHelper.GetChild(face, GlyphIndex)).IsTypeOf<ShapePath>();
        await Assert.That(VisualTreeHelper.GetChild(face, DotIndex)).IsTypeOf<Ellipse>();
        await Assert.That(((FrameworkElement)VisualTreeHelper.GetChild(face, CoverFaceIndex)).Name).IsEqualTo("DisabledVisual");
        var gradient = Aero2ButtonThemeTests.Part<Border>(button, GradientName);
        var brush = (LinearGradientBrush)gradient.Background!;
        await Assert.That(brush.GradientStops.Count).IsEqualTo(FaceStops);
        await Assert.That(brush.IsFrozen).IsFalse();
        await Assert.That(Aero2ButtonThemeTests.ColorOf(Aero2ButtonThemeTests.Part<Border>(button, BackgroundName).Background)).IsEqualTo("#FF1F3B53");
        await Assert.That(Aero2ButtonThemeTests.Part<Border>(button, HighlightName).Opacity).IsEqualTo(0.0);
        await Assert.That(Aero2ButtonThemeTests.Part<Border>(button, "DisabledVisual").Opacity).IsEqualTo(0.0);
        await Assert.That(VisualStateManager.GetVisualStateGroups(root).Count).IsEqualTo(1);
    }

    /// <summary>A disabled picker goes to the disabled state, and covers itself with the translucent grid.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisabledPickerShowsTheCover()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            GC.KeepAlive(factory);
            var picker = new DatePicker();
            var window = new Window { Content = picker };
            window.Show();
            _ = picker.ApplyTemplate();
            var cover = Aero2ButtonThemeTests.Part<Grid>(picker, DisabledVisualName);
            var root = (FrameworkElement)VisualTreeHelper.GetChild(picker, 0);
            var before = (cover.Opacity, StateOf(root, CommonGroup));
            picker.IsEnabled = false;
            Tick();
            var disabled = (cover.Opacity, StateOf(root, CommonGroup));
            picker.IsEnabled = true;
            Tick();
            var after = (cover.Opacity, StateOf(root, CommonGroup));
            window.Close();
            return (before, disabled, after);
        });
        await Assert.That(result.before).IsEqualTo((0.0, "Normal"));
        await Assert.That(result.disabled).IsEqualTo((1.0, "Disabled"));
        await Assert.That(result.after).IsEqualTo(result.before);
    }

    /// <summary>The text box of the picker takes the foreground of the picker while high contrast is off.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TextBoxFollowsTheForegroundOfThePicker()
    {
        var picker = Aero2ButtonThemeTests.Host(new DatePicker { Foreground = Brushes.Red });
        var text = Aero2ButtonThemeTests.Part<DatePickerTextBox>(picker, TextBoxName);
        var before = text.Foreground;
        picker.Foreground = Brushes.Blue;
        await Assert.That(before).IsSameReferenceAs(Brushes.Red);
        await Assert.That(text.Foreground).IsSameReferenceAs(Brushes.Blue);
    }

    /// <summary>The text box has the system colors and the template of the watermark, with its outlines and its focus visual.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TextBoxHasTheStyleAndTemplateOfTheTheme()
    {
        var picker = Aero2ButtonThemeTests.Host(new DatePicker());
        var text = Aero2ButtonThemeTests.Part<DatePickerTextBox>(picker, TextBoxName);
        _ = text.ApplyTemplate();
        var root = (Grid)VisualTreeHelper.GetChild(text, 0);
        var border = (Border)VisualTreeHelper.GetChild(root, 0);
        var content = (Grid)border.Child;
        await Assert.That(DependencyPropertyHelper.GetValueSource(text, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(border.Name).IsEqualTo("Border");
        await Assert.That(border.CornerRadius).IsEqualTo(UnitRadius);
        await Assert.That(border.Background).IsSameReferenceAs(text.Background);
        await Assert.That(border.BorderBrush).IsSameReferenceAs(text.BorderBrush);
        await Assert.That(border.BorderThickness).IsEqualTo(text.BorderThickness);
        await Assert.That(border.Padding).IsEqualTo(text.Padding);
        await Assert.That(VisualTreeHelper.GetChildrenCount(content)).IsEqualTo(ContentChildren);
        await Assert.That(((FrameworkElement)VisualTreeHelper.GetChild(content, 0)).Name).IsEqualTo(ContentElementName);
        var decorator = Aero2ButtonThemeTests.Part<Border>(text, "watermark_decorator");
        var watermark = Aero2ButtonThemeTests.Part<ContentControl>(text, WatermarkName);
        var host = Aero2ButtonThemeTests.Part<ScrollViewer>(text, "PART_ContentHost");
        await Assert.That(decorator.Child).IsSameReferenceAs(watermark);
        await Assert.That(VisualTreeHelper.GetChild(content, HostIndex)).IsSameReferenceAs(host);
        await Assert.That(watermark.Opacity).IsEqualTo(0.0);
        await Assert.That(watermark.Focusable).IsFalse();
        await Assert.That(watermark.IsHitTestVisible).IsFalse();
        await Assert.That(watermark.Padding).IsEqualTo(PaddingThickness);
        await Assert.That(watermark.Content).IsEqualTo("Select a date");
        var focus = Aero2ButtonThemeTests.Part<Border>(text, "FocusVisual");
        await Assert.That(focus.Opacity).IsEqualTo(0.0);
        await Assert.That(focus.IsHitTestVisible).IsFalse();
        await Assert.That(Aero2ButtonThemeTests.ColorOf(focus.BorderBrush)).IsEqualTo("#FF45D6FA");
        await Assert.That(VisualStateManager.GetVisualStateGroups(root).Count).IsEqualTo(RootChildren);
    }

    /// <summary>The style of the text box takes the system colors and the automation properties of its date picker.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TextBoxTakesTheSystemColorsAndTheAutomationOfThePicker()
    {
        var picker = new DatePicker();
        AutomationProperties.SetName(picker, "Birthday");
        var host = Aero2ButtonThemeTests.Host(picker);
        var text = Aero2ButtonThemeTests.Part<DatePickerTextBox>(host, TextBoxName);
        var alone = Aero2ButtonThemeTests.Host(new DatePickerTextBox());
        await Assert.That(alone.Foreground).IsSameReferenceAs(SystemColors.WindowTextBrush);
        await Assert.That(alone.Background).IsSameReferenceAs(SystemColors.WindowBrush);
        await Assert.That(AutomationProperties.GetName(text)).IsEqualTo("Birthday");
        await Assert.That(ScrollViewer.GetPanningMode(text)).IsEqualTo(PanningMode.VerticalFirst);
        await Assert.That(System.Windows.Input.Stylus.GetIsFlicksEnabled(text)).IsFalse();
    }

    /// <summary>The text box shows its watermark while it is empty, and the states of the watermark follow the text.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WatermarkStatesFollowTheText()
    {
        var picker = Aero2ButtonThemeTests.Host(new DatePicker());
        var text = Aero2ButtonThemeTests.Part<DatePickerTextBox>(picker, TextBoxName);
        _ = text.ApplyTemplate();
        var root = (FrameworkElement)VisualTreeHelper.GetChild(text, 0);
        var empty = StateOf(root, WatermarkGroup);
        picker.SelectedDate = Selected;
        var filled = StateOf(root, WatermarkGroup);
        picker.SelectedDate = null;
        var cleared = StateOf(root, WatermarkGroup);
        await Assert.That(empty).IsEqualTo("Watermarked");
        await Assert.That(filled).IsEqualTo("Unwatermarked");
        await Assert.That(cleared).IsEqualTo("Watermarked");
    }

    /// <summary>The watermarked state fades the text out and the watermark in, and the focus state shows the focus visual.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WatermarkAndFocusStoryboardsChangeTheParts()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            GC.KeepAlive(factory);
            var picker = new DatePicker();
            var window = new Window { Content = picker };
            window.Show();
            _ = picker.ApplyTemplate();
            var text = Aero2ButtonThemeTests.Part<DatePickerTextBox>(picker, TextBoxName);
            _ = text.ApplyTemplate();
            Tick();
            var watermarked = (Aero2ButtonThemeTests.Part<Border>(text, ContentElementName).Opacity, Aero2ButtonThemeTests.Part<ContentControl>(text, WatermarkName).Opacity);
            picker.SelectedDate = Selected;
            Tick();
            var unwatermarked = (Aero2ButtonThemeTests.Part<Border>(text, ContentElementName).Opacity, Aero2ButtonThemeTests.Part<ContentControl>(text, WatermarkName).Opacity);
            _ = text.Focus();
            Tick();
            var focus = Aero2ButtonThemeTests.Part<Border>(text, "FocusVisual").Opacity;
            window.Close();
            return (watermarked, unwatermarked, focus);
        });
        await Assert.That(result.watermarked).IsEqualTo((0.0, 1.0));
        await Assert.That(result.unwatermarked).IsEqualTo((1.0, 0.0));
        await Assert.That(result.focus).IsEqualTo(1.0);
    }

    /// <summary>The mouse over state of the text box turns its outlines light blue, and a disabled text box is read only.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MouseOverTurnsTheOutlinesBlue()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            GC.KeepAlive(factory);
            var picker = new DatePicker();
            var window = new Window { Content = picker };
            window.Show();
            _ = picker.ApplyTemplate();
            var text = Aero2ButtonThemeTests.Part<DatePickerTextBox>(picker, TextBoxName);
            _ = text.ApplyTemplate();
            var content = Aero2ButtonThemeTests.Part<Border>(text, ContentElementName);
            var before = Aero2ButtonThemeTests.ColorOf(content.BorderBrush);
            _ = VisualStateManager.GoToState(text, "MouseOver", false);
            Tick();
            var hot = (HexOf(content.BorderBrush), HexOf(Aero2ButtonThemeTests.Part<Border>(text, "watermark_decorator").BorderBrush));
            picker.IsEnabled = false;
            var readOnly = text.IsReadOnly;
            window.Close();
            return (before, hot, readOnly);
        });
        await Assert.That(result.before).IsEqualTo("#FFFFFFFF");
        await Assert.That(result.hot).IsEqualTo((HotBorder, HotBorder));
        await Assert.That(result.readOnly).IsTrue();
    }

    /// <summary>The states of the button turn its face blue while the mouse is over it and while it is pressed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ButtonStatesChangeTheFace()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            GC.KeepAlive(factory);
            var picker = new DatePicker();
            var window = new Window { Content = picker };
            window.Show();
            _ = picker.ApplyTemplate();
            var button = Aero2ButtonThemeTests.Part<Button>(picker, ButtonName);
            _ = button.ApplyTemplate();
            var background = Aero2ButtonThemeTests.Part<Border>(button, BackgroundName);
            var gradient = (LinearGradientBrush)Aero2ButtonThemeTests.Part<Border>(button, GradientName).Background!;
            var highlight = Aero2ButtonThemeTests.Part<Border>(button, HighlightName);
            var normal = (HexOf(background.Background), HexOf(new SolidColorBrush(gradient.GradientStops[LastStop].Color)), highlight.Opacity);
            _ = VisualStateManager.GoToState(button, "MouseOver", false);
            Tick();
            var hover = (HexOf(background.Background), HexOf(new SolidColorBrush(gradient.GradientStops[LastStop].Color)), highlight.Opacity);
            _ = VisualStateManager.GoToState(button, "Pressed", false);
            Tick();
            var pressed = (HexOf(background.Background), HexOf(new SolidColorBrush(gradient.GradientStops[LastStop].Color)), highlight.Opacity);
            window.Close();
            return (normal, hover, pressed);
        });
        await Assert.That(result.normal).IsEqualTo(("#FF1F3B53", "#C6FFFFFF", 0.0));
        await Assert.That(result.hover).IsEqualTo(("#FF448DCA", "#7FFFFFFF", 0.0));
        await Assert.That(result.pressed).IsEqualTo(("#FF448DCA", "#6BFFFFFF", 1.0));
    }

    /// <summary>The picker draws the border and background of its border, and the text box draws the window colors of its border.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PickerAndTextBoxDrawTheirBorders()
    {
        const int DrawingCount = 2;
        var picker = Aero2ButtonThemeTests.Host(new DatePicker { Background = Brushes.White });
        var border = (Border)VisualTreeHelper.GetChild(picker, 0);
        var text = Aero2ButtonThemeTests.Part<DatePickerTextBox>(picker, TextBoxName);
        _ = text.ApplyTemplate();
        using var own = new DrawingRecorder();
        picker.RenderDrawing(own);
        using var outline = new DrawingRecorder();
        border.RenderDrawing(outline);
        var stroke = (GeometryDrawCommand)outline.Commands[0];
        var fill = (GeometryDrawCommand)outline.Commands[1];
        var textBorder = Aero2ButtonThemeTests.Part<Border>(text, BorderName);
        var texts = Aero2ButtonThemeTests.Record(textBorder);
        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That(outline.Commands.Count).IsEqualTo(DrawingCount);
        await Assert.That(fill.Brush).IsSameReferenceAs(Brushes.White);
        await Assert.That(stroke.Brush).IsSameReferenceAs(picker.BorderBrush);
        await Assert.That(stroke.Pen).IsNull();
        await Assert.That(fill.Pen).IsNull();
        await Assert.That(texts.Background).IsEqualTo(Aero2ButtonThemeTests.ColorOf(SystemColors.WindowBrush));
    }

    /// <summary>Describes a solid brush by its color in bytes, which an animation of the color leaves in the notation of its channels.</summary>
    /// <param name="brush">The brush.</param>
    /// <returns>The color in #AARRGGBB notation, or null.</returns>
    private static string? HexOf(Brush? brush) => brush is SolidColorBrush solid ? Hex(solid.Color) : null;

    /// <summary>Describes a color by its bytes.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The color in #AARRGGBB notation.</returns>
    private static string Hex(Color color) => string.Create(CultureInfo.InvariantCulture, $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}");

    /// <summary>Gets the name of the current state of a group of a template root.</summary>
    /// <param name="root">The element that holds the groups.</param>
    /// <param name="group">The name of the group.</param>
    /// <returns>The name of the state, or null.</returns>
    private static string? StateOf(FrameworkElement root, string group)
    {
        foreach (var candidate in VisualStateManager.GetVisualStateGroups(root))
        {
            if (candidate is VisualStateGroup found && found.Name == group)
            {
                return found.CurrentState?.Name;
            }
        }

        return null;
    }

    /// <summary>Lets the dispatcher of the thread deliver the clock ticks of the time that has passed.</summary>
    private static void Tick()
    {
        System.Windows.Threading.Dispatcher.CurrentDispatcher.Pump();
        Thread.Sleep(TickMilliseconds);
        System.Windows.Threading.Dispatcher.CurrentDispatcher.Pump();
    }
}
#endif
