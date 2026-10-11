// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonTwoLineText.cs.
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Windows.Controls;
using Path = System.Windows.Shapes.Path;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>
/// Shows the label of a ribbon control on one or two lines, with an optional shape, such as the arrow of a menu button, after the
/// last line. A label of two lines is broken where it makes the two lines as even as the words allow.
/// </summary>
[TemplatePart(Name = FirstLinePart, Type = typeof(TextBlock))]
[TemplatePart(Name = SecondLinePart, Type = typeof(TextBlock))]
[TemplatePart(Name = PathPart, Type = typeof(Path))]
public partial class RibbonTwoLineText : Control
{
    /// <summary>Identifies the <see cref="TextDecorations"/> dependency property.</summary>
    public static readonly DependencyProperty TextDecorationsProperty = TextBlock.TextDecorationsProperty.AddOwner(typeof(RibbonTwoLineText));

    /// <summary>Identifies the <see cref="TextEffects"/> dependency property.</summary>
    public static readonly DependencyProperty TextEffectsProperty = TextBlock.TextEffectsProperty.AddOwner(typeof(RibbonTwoLineText));

    /// <summary>Identifies the <see cref="BaselineOffset"/> dependency property.</summary>
    public static readonly DependencyProperty BaselineOffsetProperty = TextBlock.BaselineOffsetProperty.AddOwner(typeof(RibbonTwoLineText));

    /// <summary>Identifies the <see cref="Padding"/> dependency property.</summary>
    public static new readonly DependencyProperty PaddingProperty = TextBlock.PaddingProperty.AddOwner(typeof(RibbonTwoLineText));

    /// <summary>Identifies the <see cref="TextAlignment"/> dependency property.</summary>
    public static readonly DependencyProperty TextAlignmentProperty = TextBlock.TextAlignmentProperty.AddOwner(typeof(RibbonTwoLineText));

    /// <summary>Identifies the <see cref="TextTrimming"/> dependency property.</summary>
    public static readonly DependencyProperty TextTrimmingProperty = TextBlock.TextTrimmingProperty.AddOwner(typeof(RibbonTwoLineText));

    /// <summary>Identifies the <see cref="LineHeight"/> dependency property.</summary>
    public static readonly DependencyProperty LineHeightProperty = TextBlock.LineHeightProperty.AddOwner(typeof(RibbonTwoLineText));

    /// <summary>Identifies the <see cref="LineStackingStrategy"/> dependency property.</summary>
    public static readonly DependencyProperty LineStackingStrategyProperty = TextBlock.LineStackingStrategyProperty.AddOwner(typeof(RibbonTwoLineText));

    /// <summary>Identifies the <see cref="PathFill"/> dependency property.</summary>
    public static readonly DependencyProperty PathFillProperty = DependencyProperty.Register(nameof(PathFill), typeof(Brush), typeof(RibbonTwoLineText), null);

    /// <summary>Identifies the <see cref="PathStroke"/> dependency property.</summary>
    public static readonly DependencyProperty PathStrokeProperty = DependencyProperty.Register(nameof(PathStroke), typeof(Brush), typeof(RibbonTwoLineText), null);

    /// <summary>Identifies the <see cref="Text"/> dependency property.</summary>
    public static readonly DependencyProperty TextProperty = TextBlock.TextProperty.AddOwner(
        typeof(RibbonTwoLineText),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Identifies the attached property that holds the shape shown after the last line.</summary>
    public static readonly DependencyProperty PathDataProperty = DependencyProperty.RegisterAttached(
        "PathData",
        typeof(Geometry),
        typeof(RibbonTwoLineText),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the attached property that tells whether the label may take two lines.</summary>
    public static readonly DependencyProperty HasTwoLinesProperty = DependencyProperty.RegisterAttached(
        "HasTwoLines",
        typeof(bool),
        typeof(RibbonTwoLineText),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>The name of the template part that shows the first line.</summary>
    private const string FirstLinePart = "PART_TextBlock1";

    /// <summary>The name of the template part that shows the second line.</summary>
    private const string SecondLinePart = "PART_TextBlock2";

    /// <summary>The name of the template part that shows the shape.</summary>
    private const string PathPart = "PART_Path";

    /// <summary>What a measured width is widened by before the text block is arranged to find the line break, so that rounding does not move the break.</summary>
    private const double ArrangeSlack = 0.5;

    /// <summary>The number of lines the label is spread over.</summary>
    private const int LineCount = 2;

    /// <summary>Stores the template part that shows the first line.</summary>
    private TextBlock _textBlock1;

    /// <summary>Stores the template part that shows the second line.</summary>
    private TextBlock _textBlock2;

    /// <summary>Stores the template part that shows the shape.</summary>
    private Path _path;

    /// <summary>Initializes static members of the <see cref="RibbonTwoLineText"/> class.</summary>
    static RibbonTwoLineText()
    {
        var ownerType = typeof(RibbonTwoLineText);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        FocusableProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Gets or sets the decorations of the text, such as an underline.</summary>
    public TextDecorationCollection TextDecorations
    {
        get => (TextDecorationCollection)GetValue(TextDecorationsProperty);
        set => SetValue(TextDecorationsProperty, value);
    }

    /// <summary>Gets or sets the effects applied to the text.</summary>
    public TextEffectCollection TextEffects
    {
        get => (TextEffectCollection)GetValue(TextEffectsProperty);
        set => SetValue(TextEffectsProperty, value);
    }

    /// <summary>Gets or sets the distance of the baseline of the first line from the upper edge of each line.</summary>
    public double BaselineOffset
    {
        get => (double)GetValue(BaselineOffsetProperty);
        set => SetValue(BaselineOffsetProperty, value);
    }

    /// <summary>Gets or sets the space around the text of each line.</summary>
    public new Thickness Padding
    {
        get => (Thickness)GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    /// <summary>Gets or sets the horizontal alignment of the text.</summary>
    public TextAlignment TextAlignment
    {
        get => (TextAlignment)GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    /// <summary>Gets or sets how the last line is trimmed when it does not fit.</summary>
    public TextTrimming TextTrimming
    {
        get => (TextTrimming)GetValue(TextTrimmingProperty);
        set => SetValue(TextTrimmingProperty, value);
    }

    /// <summary>Gets or sets the height of each line.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double LineHeight
    {
        get => (double)GetValue(LineHeightProperty);
        set => SetValue(LineHeightProperty, value);
    }

    /// <summary>Gets or sets how the height of a line is determined.</summary>
    public LineStackingStrategy LineStackingStrategy
    {
        get => (LineStackingStrategy)GetValue(LineStackingStrategyProperty);
        set => SetValue(LineStackingStrategyProperty, value);
    }

    /// <summary>Gets or sets the fill of the shape.</summary>
    public Brush PathFill
    {
        get => (Brush)GetValue(PathFillProperty);
        set => SetValue(PathFillProperty, value);
    }

    /// <summary>Gets or sets the outline of the shape.</summary>
    public Brush PathStroke
    {
        get => (Brush)GetValue(PathStrokeProperty);
        set => SetValue(PathStrokeProperty, value);
    }

    /// <summary>Gets or sets the text of the label.</summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>Gets the shape shown after the last line of the label of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The shape.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static Geometry GetPathData(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (Geometry)element.GetValue(PathDataProperty);
    }

    /// <summary>Sets the shape shown after the last line of the label of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The shape.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetPathData(DependencyObject element, Geometry value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(PathDataProperty, value);
    }

    /// <summary>Gets a value indicating whether the label of an element may take two lines.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether the label may take two lines.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static bool GetHasTwoLines(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(HasTwoLinesProperty);
    }

    /// <summary>Sets a value indicating whether the label of an element may take two lines.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">Whether the label may take two lines.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetHasTwoLines(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(HasTwoLinesProperty, value);
    }

    /// <summary>Takes the parts of the template.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _textBlock1 = GetTemplateChild(FirstLinePart) as TextBlock;
        _textBlock2 = GetTemplateChild(SecondLinePart) as TextBlock;
        _path = GetTemplateChild(PathPart) as Path;
    }

    /// <summary>Spreads the text over the lines of the template, then measures the template.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The size the label asks for.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        if (_textBlock1 is not null && _textBlock2 is not null && _path is not null)
        {
            SpreadText(constraint);
        }

        return base.MeasureOverride(constraint);
    }

    /// <summary>Creates the automation peer of the label.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonTwoLineTextAutomationPeer(this);

    /// <summary>Puts the text on the second line alone, or breaks it over both lines.</summary>
    /// <param name="availableSize">The available size.</param>
    private void SpreadText(Size availableSize)
    {
        if (!GetHasTwoLines(this))
        {
            // All text is shown on the second line, next to the shape.
            ShowLines(null, Text);
            return;
        }

        // The break is the one the available width gives; a label that fits one line is broken in two even halves instead.
        var secondLine = MeasureWithConstraint(availableSize) ?? MeasureWithoutConstraint();
        if (secondLine is null)
        {
            // The text is short enough for the first line alone.
            ShowLines(Text, null);
            return;
        }

        // The first line is shown in full. The second one is trimmed if trimming is set, and clipped otherwise.
        ShowLines(secondLine.GetTextInRun(LogicalDirection.Backward), secondLine.GetTextInRun(LogicalDirection.Forward));
    }

    /// <summary>Gives each line its text, collapses a line without text and has the template measure again.</summary>
    /// <param name="firstLine">The text of the first line; null for no first line.</param>
    /// <param name="secondLine">The text of the second line; null for no second line.</param>
    private void ShowLines(string firstLine, string secondLine)
    {
        _textBlock1.Text = firstLine;
        _textBlock1.Visibility = firstLine is null ? Visibility.Collapsed : Visibility.Visible;
        _textBlock2.Text = secondLine;
        _textBlock2.Visibility = secondLine is null ? Visibility.Collapsed : Visibility.Visible;
        if (secondLine is null)
        {
            return;
        }

        TreeHelper.InvalidateMeasureForVisualAncestorPath<RibbonTwoLineText>(_textBlock2);
    }

    /// <summary>Wraps the whole text in the first text block at the available width and finds where its second line starts.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The start of the second line; null when the text fits one line.</returns>
    private TextPointer MeasureWithConstraint(Size availableSize)
    {
        _textBlock1.Text = Text;
        _textBlock1.TextWrapping = TextWrapping.WrapWithOverflow;
        _textBlock1.Visibility = Visibility.Visible;
        _textBlock1.Measure(availableSize);

        // The width is widened a little so that layout rounding cannot move the break between this pass and the real one.
        _textBlock1.Arrange(new(0, 0, _textBlock1.DesiredSize.Width + ArrangeSlack, _textBlock1.DesiredSize.Height));
        var secondLine = _textBlock1.ContentStart.GetLineStartPosition(1);
        _textBlock1.ClearValue(TextBlock.TextWrappingProperty);
        return secondLine;
    }

    /// <summary>Wraps the whole text at half of the width it takes on one line and finds where its second line starts.</summary>
    /// <returns>The start of the second line; null for a text of one word.</returns>
    private TextPointer MeasureWithoutConstraint()
    {
        _textBlock1.Text = Text;
        _textBlock1.TextWrapping = TextWrapping.WrapWithOverflow;
        _textBlock1.Visibility = Visibility.Visible;
        var infinity = new Size(double.PositiveInfinity, double.PositiveInfinity);
        _textBlock1.Measure(infinity);
        TextPointer secondLine = null;
        if (!string.IsNullOrEmpty(Text) && Text.Split().Length > 1)
        {
            _textBlock1.Width = Math.Max(1.0, _textBlock1.DesiredSize.Width / LineCount);
            _textBlock1.Measure(infinity);
            _textBlock1.Arrange(new(default, _textBlock1.DesiredSize));
            if (_textBlock1.ContentStart.GetLineStartPosition(LineCount) is { } thirdLine)
            {
                // The text ran into more than two lines: the two first lines share the length of the others.
                _textBlock1.Width += MeasureLinesFrom(thirdLine) / LineCount;
                _textBlock1.Measure(infinity);
                _textBlock1.Arrange(new(default, _textBlock1.DesiredSize));
            }

            secondLine = _textBlock1.ContentStart.GetLineStartPosition(1);
            _textBlock1.ClearValue(WidthProperty);
        }

        _textBlock1.ClearValue(TextBlock.TextWrappingProperty);
        return secondLine;
    }

    /// <summary>Adds up the lengths of a line and the lines after it.</summary>
    /// <param name="line">The start of the first line to measure.</param>
    /// <returns>The total length.</returns>
    private double MeasureLinesFrom(TextPointer line)
    {
        var length = 0.0;
        var next = line.GetLineStartPosition(1);
        while (next is not null)
        {
            length += Math.Abs(next.GetCharacterRect(LogicalDirection.Backward).X - line.GetCharacterRect(LogicalDirection.Forward).X);
            line = next;
            next = next.GetLineStartPosition(1);
        }

        return length + Math.Abs(_textBlock1.ContentEnd.GetCharacterRect(LogicalDirection.Backward).X - line.GetCharacterRect(LogicalDirection.Forward).X);
    }
}
