// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the selection and caret properties of the text controls: that they decide what is drawn and how the pointer selects.</summary>
[NotInParallel]
public sealed class TextSelectionPropertyTests
{
    /// <summary>A text of three words.</summary>
    private const string Sample = "one two three";

    /// <summary>The width of the controls that are drawn.</summary>
    private const double Width = 200;

    /// <summary>The height of the controls that are drawn.</summary>
    private const double Height = 60;

    /// <summary>The font size, which is also the width of each character of the test measurer.</summary>
    private const double FontSize = 10;

    /// <summary>The offset of the second letter of the second word.</summary>
    private const int InsideSecondWord = 5;

    /// <summary>The offset inside the third word.</summary>
    private const int InsideThirdWord = 9;

    /// <summary>The selection opacity that the tests set.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The first selected offset of the text that is drawn with the selection text brush.</summary>
    private const int SelectionStart = 1;

    /// <summary>The length of the selection that is drawn with the selection text brush.</summary>
    private const int SelectionLength = 2;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new AccessTextTestTextMeasurer();
    }

    /// <summary>Restores the text measurement service.</summary>
    [After(Test)]
    public void AfterTest()
    {
        _ = Keyboard.Focus(null);
        TextServices.Measurer = _previousMeasurer;
    }

    /// <summary>A text box draws its selection while it has the focus, and without the focus only when the inactive highlight is enabled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBoxDrawsTheInactiveSelectionOnlyWhenEnabled()
    {
        var box = Arranged(new TextBox { Text = Sample, SelectionBrush = Brushes.Green });
        box.SelectAll();
        var inactive = Rectangles(box, Brushes.Green);
        box.IsInactiveSelectionHighlightEnabled = true;
        var enabled = Rectangles(box, Brushes.Green);
        box.IsInactiveSelectionHighlightEnabled = false;
        _ = box.Focus();
        var active = (Rectangles(box, Brushes.Green), box.IsSelectionActive);
        _ = Keyboard.Focus(null);
        var lost = Rectangles(box, Brushes.Green);

        await Assert.That(inactive).IsEqualTo(0);
        await Assert.That(enabled).IsEqualTo(1);
        await Assert.That(active).IsEqualTo((1, true));
        await Assert.That(lost).IsEqualTo(0);
    }

    /// <summary>The selected text of a text box is drawn with the selection text brush.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBoxDrawsSelectedTextWithTheSelectionTextBrush()
    {
        var box = Arranged(new TextBox { Text = "abcdef", SelectionTextBrush = Brushes.Red });
        box.Select(SelectionStart, SelectionLength);
        _ = box.Focus();
        using var drawing = new DrawingRecorder();
        box.RenderDrawing(drawing);
        var parts = new List<string>();
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand text)
            {
                parts.Add($"{text.Text.Text}:{(ReferenceEquals(text.Text.Foreground, Brushes.Red) ? "selected" : "plain")}");
            }
        }

        await Assert.That(string.Join(',', parts)).IsEqualTo("a:plain,bc:selected,def:plain");
    }

    /// <summary>A text box paints its selection with its selection brush and opacity, and its caret with its caret brush.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBoxReadsSelectionBrushOpacityAndCaretBrush()
    {
        var box = Arranged(new TextBox { Text = Sample, SelectionBrush = Brushes.Green, SelectionOpacity = HalfOpacity, CaretBrush = Brushes.Blue });
        box.Select(0, 1);
        _ = box.Focus();
        using var drawing = new DrawingRecorder();
        box.RenderDrawing(drawing);
        var opacities = new List<double>();
        foreach (var command in drawing.Commands)
        {
            if (command is OpacityDrawCommand opacity)
            {
                opacities.Add(opacity.Opacity);
            }
        }

        box.Select(0, 0);

        await Assert.That(opacities.Contains(HalfOpacity)).IsTrue();
        await Assert.That(Rectangles(box, Brushes.Green)).IsEqualTo(0);
        await Assert.That(Rectangles(box, Brushes.Blue)).IsEqualTo(1);
    }

    /// <summary>A read-only text box draws its caret only when <see cref="TextBoxBase.IsReadOnlyCaretVisible"/> is set.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyTextBoxDrawsItsCaretOnlyWhenAsked()
    {
        var box = Arranged(new TextBox { Text = Sample, CaretBrush = Brushes.Blue });
        _ = box.Focus();
        var editable = Rectangles(box, Brushes.Blue);
        box.IsReadOnly = true;
        var hidden = Rectangles(box, Brushes.Blue);
        box.IsReadOnlyCaretVisible = true;
        var shown = Rectangles(box, Brushes.Blue);

        await Assert.That(editable).IsEqualTo(1);
        await Assert.That(hidden).IsEqualTo(0);
        await Assert.That(shown).IsEqualTo(1);
    }

    /// <summary>Dragging with the pointer takes in whole words when <see cref="TextBoxBase.AutoWordSelection"/> is set.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBoxAutoWordSelectionExpandsADragToWords()
    {
        var words = new TextBox { Text = Sample, FontSize = FontSize, AutoWordSelection = true };
        var characters = new TextBox { Text = Sample, FontSize = FontSize };
        foreach (var box in new[] { words, characters })
        {
            box.DispatchPointerPressed(new((InsideSecondWord * FontSize) + 1, 1));
            box.DispatchPointerMoved(new((InsideThirdWord * FontSize) + 1, 1));
            box.DispatchPointerReleased(new((InsideThirdWord * FontSize) + 1, 1));
        }

        await Assert.That(words.SelectedText).IsEqualTo("two three");
        await Assert.That(characters.SelectedText).IsEqualTo("wo t");
    }

    /// <summary>Dragging in a rich text box takes in whole words when <see cref="TextBoxBase.AutoWordSelection"/> is set.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RichTextBoxAutoWordSelectionExpandsADragToWords()
    {
        var words = ArrangedRich();
        words.AutoWordSelection = true;
        var characters = ArrangedRich();
        foreach (var editor in new[] { words, characters })
        {
            var start = editor.GetCharacterRect(InsideSecondWord);
            var end = editor.GetCharacterRect(InsideThirdWord);
            editor.DispatchPointerPressed(new(start.X + 1, start.Y + 1));
            editor.DispatchPointerMoved(new(end.X + 1, end.Y + 1));
            editor.DispatchPointerReleased(new(end.X + 1, end.Y + 1));
        }

        await Assert.That(words.Selection.Text).IsEqualTo("two three");
        await Assert.That(characters.Selection.Text).IsEqualTo("wo t");
    }

    /// <summary>A rich text box draws its selection while it has the focus or when the inactive highlight is enabled, in its selection brush.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RichTextBoxDrawsTheSelectionWithItsBrushOnlyWhenActive()
    {
        var editor = ArrangedRich();
        editor.SelectAll();
        var inactive = RichRectangles(editor, static _ => true);
        editor.IsInactiveSelectionHighlightEnabled = true;
        var enabled = RichRectangles(editor, static _ => true);
        editor.IsInactiveSelectionHighlightEnabled = false;
        _ = editor.Focus();
        var active = RichRectangles(editor, IsDefaultSelection);
        editor.SelectionBrush = Brushes.Green;
        editor.SelectionOpacity = HalfOpacity;
        var custom = RichRectangles(editor, static brush => brush is SolidColorBrush solid && solid.Color == Colors.Green && Math.Abs(solid.Opacity - HalfOpacity) < double.Epsilon);

        await Assert.That(inactive).IsEqualTo(0);
        await Assert.That(enabled).IsGreaterThan(0);
        await Assert.That(active).IsGreaterThan(0);
        await Assert.That(custom).IsGreaterThan(0);
    }

    /// <summary>A rich text box draws its caret in the caret brush, and a read-only one only when its caret is visible.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RichTextBoxDrawsItsCaretWithItsBrushUnlessReadOnly()
    {
        var editor = ArrangedRich();
        editor.CaretBrush = Brushes.Blue;
        editor.CaretPosition = editor.Document.ContentStart;
        _ = editor.Focus();
        var editable = RichRectangles(editor, static brush => ReferenceEquals(brush, Brushes.Blue));
        editor.IsReadOnly = true;
        var hidden = RichRectangles(editor, static brush => ReferenceEquals(brush, Brushes.Blue));
        editor.IsReadOnlyCaretVisible = true;
        var shown = RichRectangles(editor, static brush => ReferenceEquals(brush, Brushes.Blue));

        await Assert.That(editable).IsEqualTo(1);
        await Assert.That(hidden).IsEqualTo(0);
        await Assert.That(shown).IsEqualTo(1);
    }

    /// <summary>A viewer with <see cref="FlowDocumentScrollViewer.IsSelectionEnabled"/> off has no selection and no selection commands.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlowDocumentScrollViewerSelectionEnabledSwitchesSelectionOff()
    {
        var viewer = new FlowDocumentScrollViewer { Document = new(new Paragraph(new Run(Sample))) };
        var host = HostOf(viewer);
        host.SelectAll();
        var enabled = (viewer.Selection is not null, ApplicationCommands.SelectAll.CanExecute(null, host), ApplicationCommands.Copy.CanExecute(null, host));
        viewer.IsSelectionEnabled = false;
        host.DispatchPointerPressed(new(1, 1));
        var disabled = (viewer.Selection is null, ApplicationCommands.SelectAll.CanExecute(null, host), ApplicationCommands.Copy.CanExecute(null, host));
        var collapsed = host.Selection.IsEmpty;
        viewer.IsSelectionEnabled = true;

        await Assert.That(enabled).IsEqualTo((true, true, true));
        await Assert.That(disabled).IsEqualTo((true, false, false));
        await Assert.That(collapsed).IsTrue();
        await Assert.That(ApplicationCommands.SelectAll.CanExecute(null, host)).IsTrue();
    }

    /// <summary>Finds the text editor that a viewer composes.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The rich text box among the visual children of the viewer.</returns>
    private static RichTextBox HostOf(FlowDocumentScrollViewer viewer)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(viewer); index++)
        {
            if (VisualTreeHelper.GetChild(viewer, index) is RichTextBox host)
            {
                return host;
            }
        }

        throw new InvalidOperationException("The viewer has no text editor.");
    }

    /// <summary>Checks whether a brush is the built-in selection highlight of the rich text box.</summary>
    /// <param name="brush">The brush.</param>
    /// <returns>Whether the brush is the highlight.</returns>
    private static bool IsDefaultSelection(Brush? brush) => brush is SolidColorBrush solid && solid.Color == Color.Parse("#6E4682E6");

    /// <summary>Lays a text box out.</summary>
    /// <param name="box">The text box.</param>
    /// <returns>The same text box.</returns>
    private static TextBox Arranged(TextBox box)
    {
        box.FontSize = FontSize;
        box.Measure(new(Width, Height));
        box.Arrange(new(0, 0, Width, Height));
        return box;
    }

    /// <summary>Creates a laid out rich text box with the sample text.</summary>
    /// <returns>The rich text box.</returns>
    private static RichTextBox ArrangedRich()
    {
        var editor = new RichTextBox(new FlowDocument(new Paragraph(new Run(Sample))));
        editor.Measure(new(Width, Height));
        editor.Arrange(new(0, 0, Width, Height));
        return editor;
    }

    /// <summary>Counts the rectangles of a brush that a text box draws.</summary>
    /// <param name="box">The text box.</param>
    /// <param name="brush">The brush.</param>
    /// <returns>The number of rectangles.</returns>
    private static int Rectangles(TextBox box, Brush brush)
    {
        using var drawing = new DrawingRecorder();
        box.RenderDrawing(drawing);
        var count = 0;
        foreach (var command in drawing.Commands)
        {
            if (command is RectangleDrawCommand rectangle && ReferenceEquals(rectangle.Brush, brush))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Counts the rectangles that a rich text box draws and whose brush a test accepts.</summary>
    /// <param name="editor">The rich text box.</param>
    /// <param name="accepts">Decides whether a brush counts.</param>
    /// <returns>The number of rectangles.</returns>
    private static int RichRectangles(RichTextBox editor, Func<Brush?, bool> accepts)
    {
        using var drawing = new DrawingRecorder();
        RichTextBoxTestViews.RenderDocument(editor, drawing);
        var count = 0;
        foreach (var command in drawing.Commands)
        {
            if (command is RectangleDrawCommand rectangle && accepts(rectangle.Brush))
            {
                count++;
            }
        }

        return count;
    }
}
