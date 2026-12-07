// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the theme styles of <see cref="CheckBox"/> and <see cref="RadioButton"/> from the Aero2 theme dictionary: the template tree,
/// the values of the style and what the triggers do to the box and the option mark.
/// </summary>
public sealed class Aero2OptionThemeTests
{
    /// <summary>The side of the content of the probes.</summary>
    private const double ContentSize = 20;

    /// <summary>The name of the root grid.</summary>
    private const string TemplateRootName = "templateRoot";

    /// <summary>The name of the grid around the option mark.</summary>
    private const string MarkGridName = "markGrid";

    /// <summary>The name of the option mark.</summary>
    private const string OptionMarkName = "optionMark";

    /// <summary>The name of the indeterminate mark of a check box.</summary>
    private const string IndeterminateMarkName = "indeterminateMark";

    /// <summary>The name of the content presenter.</summary>
    private const string ContentPresenterName = "contentPresenter";

    /// <summary>The name of the box of a check box.</summary>
    private const string CheckBoxBorderName = "checkBoxBorder";

    /// <summary>The name of the round border of a radio button.</summary>
    private const string RadioButtonBorderName = "radioButtonBorder";

    /// <summary>The opacity of the mark of an indeterminate radio button.</summary>
    private const double IndeterminateRadioOpacity = 0.56;

    /// <summary>The background of the box.</summary>
    private const string StaticBackground = "#FFFFFFFF";

    /// <summary>The border of the box.</summary>
    private const string StaticBorder = "#FF707070";

    /// <summary>The color of the marks.</summary>
    private const string Glyph = "#FF212121";

    /// <summary>The background of the box under the mouse.</summary>
    private const string MouseOverBackground = "#FFF3F9FF";

    /// <summary>The border of the box under the mouse.</summary>
    private const string MouseOverBorder = "#FF5593FF";

    /// <summary>The number of columns of the root grid.</summary>
    private const int ColumnCount = 2;

    /// <summary>The corner radius that makes the border of a radio button round.</summary>
    private const double RoundRadius = 100;

    /// <summary>The smallest side of the mark of a radio button.</summary>
    private const double RadioMarkMinimumSize = 6;

    /// <summary>The width of the check mark geometry.</summary>
    private const double CheckMarkWidth = 9.97498;

    /// <summary>The tolerance of the comparison of the width of the check mark geometry.</summary>
    private const double CheckMarkTolerance = 0.001;

    /// <summary>The thickness of the border of the box.</summary>
    private static readonly Thickness One = new(1);

    /// <summary>The margin of the indeterminate mark and of the grid around the mark of a radio button.</summary>
    private static readonly Thickness Two = new(2);

    /// <summary>The padding a check box or radio button with content gets.</summary>
    private static readonly Thickness ContentPadding = new(4, -1, 0, 0);

    /// <summary>The margin of the focus rectangle of a check box or radio button with content.</summary>
    private static readonly Thickness OptionFocusMargin = new(14, 0, 0, 0);

    /// <summary>The margin of the round border of a radio button.</summary>
    private static readonly Thickness RadioBorderMargin = new(1, 1, 2, 1);

    /// <summary>A check box has the grid with the box, the marks and the content presenter of the theme template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CheckBoxTemplateHasTheBoxAndTheMarks()
    {
        var checkBox = Aero2ButtonThemeTests.Host(new CheckBox { Content = CreateContent() });
        var root = (Grid)VisualTreeHelper.GetChild(checkBox, 0);
        var border = (Border)VisualTreeHelper.GetChild(root, 0);
        var markGrid = (Grid)border.Child;
        var presenter = (ContentPresenter)VisualTreeHelper.GetChild(root, 1);
        await Assert.That((root.Name, border.Name, markGrid.Name, presenter.Name)).IsEqualTo((TemplateRootName, CheckBoxBorderName, MarkGridName, ContentPresenterName));
        await Assert.That(root.ColumnDefinitions.Count).IsEqualTo(ColumnCount);
        await Assert.That(root.ColumnDefinitions[0].Width).IsEqualTo(GridLength.Auto);
        await Assert.That(root.ColumnDefinitions[1].Width).IsEqualTo(new(1, GridUnitType.Star));
        await Assert.That(root.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(Grid.GetColumn(presenter)).IsEqualTo(1);
        await Assert.That(border.Margin).IsEqualTo(One);
        var optionMark = (ShapePath)markGrid.Children[0];
        var indeterminateMark = (Rectangle)markGrid.Children[1];
        await Assert.That((optionMark.Name, indeterminateMark.Name)).IsEqualTo((OptionMarkName, IndeterminateMarkName));
        await Assert.That(optionMark.Stretch).IsEqualTo(Stretch.None);
        await Assert.That(optionMark.Margin).IsEqualTo(One);
        await Assert.That(indeterminateMark.Margin).IsEqualTo(Two);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(optionMark.Fill)).IsEqualTo(Glyph);
        await Assert.That(optionMark.Data!.Bounds.Width).IsEqualTo(CheckMarkWidth).Within(CheckMarkTolerance);
    }

    /// <summary>A radio button has the grid with the round border, the option mark and the content presenter of the theme template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RadioButtonTemplateHasTheRoundBorderAndTheMark()
    {
        var radioButton = Aero2ButtonThemeTests.Host(new RadioButton { Content = CreateContent() });
        var root = (Grid)VisualTreeHelper.GetChild(radioButton, 0);
        var border = (Border)VisualTreeHelper.GetChild(root, 0);
        var markGrid = (Grid)border.Child;
        var optionMark = (Ellipse)markGrid.Children[0];
        var presenter = (ContentPresenter)VisualTreeHelper.GetChild(root, 1);
        await Assert.That((root.Name, border.Name, markGrid.Name, optionMark.Name, presenter.Name))
            .IsEqualTo((TemplateRootName, RadioButtonBorderName, MarkGridName, OptionMarkName, ContentPresenterName));
        await Assert.That(border.CornerRadius).IsEqualTo(new(RoundRadius));
        await Assert.That(border.Margin).IsEqualTo(RadioBorderMargin);
        await Assert.That(markGrid.Margin).IsEqualTo(Two);
        await Assert.That((optionMark.MinWidth, optionMark.MinHeight, optionMark.Opacity)).IsEqualTo((RadioMarkMinimumSize, RadioMarkMinimumSize, 0.0));
        await Assert.That(Grid.GetColumn(presenter)).IsEqualTo(1);
    }

    /// <summary>The style gives check boxes and radio buttons the brushes of the box and the content padding and focus visual.</summary>
    /// <param name="radio">Whether the probe is a radio button.</param>
    /// <param name="withContent">Whether the probe has content.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, true)]
    [Arguments(false, false)]
    [Arguments(true, true)]
    [Arguments(true, false)]
    public async Task StyleSetsTheThemeValues(bool radio, bool withContent)
    {
        var content = withContent ? CreateContent() : null;
        ToggleButton option = radio ? new RadioButton { Content = content } : new CheckBox { Content = content };
        _ = Aero2ButtonThemeTests.Host(option);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(option.Background)).IsEqualTo(StaticBackground);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(option.BorderBrush)).IsEqualTo(StaticBorder);
        await Assert.That(option.Foreground).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(option.BorderThickness).IsEqualTo(One);
        await Assert.That(option.Padding).IsEqualTo(withContent ? ContentPadding : default);
        await Assert.That(Aero2ButtonThemeTests.FocusRectangleMargin(option.FocusVisualStyle)).IsEqualTo(withContent ? OptionFocusMargin : Two);
    }

    /// <summary>The check state shows the check mark, the indeterminate mark or neither.</summary>
    /// <param name="state">The check state: 1 checked, 0 unchecked, -1 indeterminate.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(0)]
    [Arguments(-1)]
    public async Task CheckStateShowsTheMarks(int state)
    {
        bool? isChecked = state switch { 1 => true, 0 => false, _ => null };
        var checkBox = Aero2ButtonThemeTests.Host(new CheckBox { Content = CreateContent(), IsThreeState = true, IsChecked = isChecked });
        var radioButton = Aero2ButtonThemeTests.Host(new RadioButton { Content = CreateContent(), IsChecked = isChecked });
        var checkMark = Aero2ButtonThemeTests.Part<ShapePath>(checkBox, OptionMarkName);
        var indeterminateMark = Aero2ButtonThemeTests.Part<Rectangle>(checkBox, IndeterminateMarkName);
        var radioMark = Aero2ButtonThemeTests.Part<Ellipse>(radioButton, OptionMarkName);
        (double Check, double Indeterminate, double Radio) expected = state switch
        {
            1 => (1, 0, 1),
            0 => (0, 0, 0),
            _ => (0, 1, IndeterminateRadioOpacity),
        };
        await Assert.That((checkMark.Opacity, indeterminateMark.Opacity, radioMark.Opacity)).IsEqualTo(expected);
    }

    /// <summary>Hovering, pressing and disabling give the box and the marks the brushes of the state.</summary>
    /// <param name="radio">Whether the probe is a radio button.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task StateTriggersSetTheBoxBrushes(bool radio)
    {
        ToggleButton option = radio ? new RadioButton { Content = CreateContent() } : new CheckBox { Content = CreateContent() };
        _ = Aero2ButtonThemeTests.Host(option);
        var border = Aero2ButtonThemeTests.Part<Border>(option, radio ? RadioButtonBorderName : CheckBoxBorderName);
        var mark = Aero2ButtonThemeTests.Part<Shape>(option, OptionMarkName);
        var inside = new Point(1, 1);
        var normal = Snapshot(border, mark);
        option.DispatchPointerMoved(inside);
        var hover = Snapshot(border, mark);
        option.DispatchPointerPressed(inside);
        var pressed = Snapshot(border, mark);
        option.DispatchPointerReleased(inside);
        new StackPanel().DispatchPointerMoved(inside);
        option.IsEnabled = false;
        var disabled = Snapshot(border, mark);
        await Assert.That(normal).IsEqualTo((StaticBackground, StaticBorder, Glyph));
        await Assert.That(hover).IsEqualTo((MouseOverBackground, MouseOverBorder, Glyph));
        await Assert.That(pressed).IsEqualTo(("#FFD9ECFF", "#FF3C77DD", Glyph));
        await Assert.That(disabled).IsEqualTo(("#FFE6E6E6", "#FFBCBCBC", StaticBorder));
    }

    /// <summary>A check box draws its box from the template and, once checked, the check mark; the box changes color under the mouse.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CheckBoxRendersTheBoxAndTheCheckMark()
    {
        var checkBox = Aero2ButtonThemeTests.Host(new CheckBox { Content = CreateContent(), IsChecked = true });
        var border = Aero2ButtonThemeTests.Part<Border>(checkBox, CheckBoxBorderName);
        var mark = Aero2ButtonThemeTests.Part<ShapePath>(checkBox, OptionMarkName);
        using var own = new DrawingRecorder();
        checkBox.RenderDrawing(own);
        var normal = Aero2ButtonThemeTests.Record(border);
        using var markDrawing = new DrawingRecorder();
        mark.RenderDrawing(markDrawing);
        checkBox.DispatchPointerMoved(new(1, 1));
        var hover = Aero2ButtonThemeTests.Record(border);
        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That((normal.Background, normal.Pen, normal.Thickness)).IsEqualTo((StaticBackground, StaticBorder, 1.0));
        await Assert.That((hover.Background, hover.Pen)).IsEqualTo((MouseOverBackground, MouseOverBorder));
        await Assert.That(markDrawing.Commands.Count).IsEqualTo(1);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(((GeometryDrawCommand)markDrawing.Commands[0]).Brush)).IsEqualTo(Glyph);
    }

    /// <summary>A radio button draws its round border from the template; the border changes color under the mouse.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RadioButtonRendersTheRoundBorder()
    {
        const int DrawingCount = 2;
        var radioButton = Aero2ButtonThemeTests.Host(new RadioButton { Content = CreateContent() });
        var border = Aero2ButtonThemeTests.Part<Border>(radioButton, RadioButtonBorderName);
        using var own = new DrawingRecorder();
        radioButton.RenderDrawing(own);
        using var normal = new DrawingRecorder();
        border.RenderDrawing(normal);
        radioButton.DispatchPointerMoved(new(1, 1));
        var hover = Aero2ButtonThemeTests.Record(border);
        var command = (RectangleDrawCommand)normal.Commands[0];
        var fill = (RectangleDrawCommand)normal.Commands[1];
        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That(normal.Commands.Count).IsEqualTo(DrawingCount);
        await Assert.That(command.Brush).IsNull();
        await Assert.That(fill.Pen).IsNull();
        await Assert.That((Aero2ButtonThemeTests.ColorOf(fill.Brush), Aero2ButtonThemeTests.ColorOf(command.Pen?.Brush))).IsEqualTo((StaticBackground, StaticBorder));
        await Assert.That(command.RadiusX).IsEqualTo(RoundRadius);
        await Assert.That((hover.Background, hover.Pen)).IsEqualTo((MouseOverBackground, MouseOverBorder));
    }

    /// <summary>Describes the brushes of the box and the mark.</summary>
    /// <param name="border">The box.</param>
    /// <param name="mark">The mark.</param>
    /// <returns>The colors of the background and border of the box and of the fill of the mark.</returns>
    private static (string? Background, string? Border, string? Glyph) Snapshot(Border border, Shape mark) =>
        (Aero2ButtonThemeTests.ColorOf(border.Background), Aero2ButtonThemeTests.ColorOf(border.BorderBrush), Aero2ButtonThemeTests.ColorOf(mark.Fill));

    /// <summary>Creates sized content that needs no text measurement.</summary>
    /// <returns>The content.</returns>
    private static Border CreateContent() => new() { Width = ContentSize, Height = ContentSize };
}
