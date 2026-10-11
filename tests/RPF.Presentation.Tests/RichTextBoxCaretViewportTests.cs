// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies caret geometry remains visible through parent-driven editor layout.</summary>
[NotInParallel]
public sealed class RichTextBoxCaretViewportTests
{
    /// <summary>The editor's finite width.</summary>
    private const double EditorWidth = 120;

    /// <summary>The editor's finite height.</summary>
    private const double EditorHeight = 48;

    /// <summary>The number of document paragraphs.</summary>
    private const int ParagraphCount = 8;

    /// <summary>The last paragraph's text.</summary>
    private const string LastParagraphText = "last";

    /// <summary>The text appended after formatting.</summary>
    private const string TypedText = "!";

    /// <summary>The horizontal offset used in the remeasure regression.</summary>
    private const double HorizontalOffset = 60;

    /// <summary>The vertical offset used in the remeasure regression.</summary>
    private const double VerticalOffset = 70;

    /// <summary>The overflowing inline visual dimensions.</summary>
    private static readonly Size OverflowSize = new(EditorWidth * 2, EditorHeight * 4);

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic character measurements.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
    }

    /// <summary>Restores the text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Formatting and typing at the final paragraph keep the caret visible after parent layout.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypingAtLastParagraphKeepsCaretInsideStackPanelViewport()
    {
        var document = new FlowDocument();
        for (var index = 0; index < ParagraphCount - 1; index++)
        {
            document.Blocks.Add(new Paragraph(new Run($"line {index}")));
        }

        var lastParagraph = new Paragraph(new Run(LastParagraphText));
        document.Blocks.Add(lastParagraph);
        var editor = new RichTextBox(document)
        {
            Height = EditorHeight,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
        };
        var parent = new StackPanel();
        _ = parent.Children.Add(editor);
        Layout(parent);
        editor.CaretPosition = editor.Document.ContentEnd;
        editor.Selection.ApplyPropertyValue(TextElement.FontWeightProperty, FontWeights.Bold);
        Insert(editor, TypedText);
        Layout(parent);

        var caretOffset = new TextRange(editor.Document.ContentStart, editor.CaretPosition).Text.Length;
        var caret = editor.GetCharacterRect(caretOffset);
        await Assert.That(editor.VerticalOffset).IsGreaterThan(0);
        await Assert.That(caret.Y).IsGreaterThanOrEqualTo(0);
        await Assert.That(caret.Bottom).IsLessThanOrEqualTo(EditorHeight);
    }

    /// <summary>Re-measuring with one unbounded axis preserves horizontal and vertical offsets.</summary>
    /// <param name="unboundedWidth">Whether the measure uses infinite width instead of infinite height.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnboundedRemeasureRetainsBothOffsetsAfterFiniteArrange(bool unboundedWidth)
    {
        var editor = new RichTextBox(new(new Paragraph(new InlineUIContainer(new SizedChild(OverflowSize)))))
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
        };
        Layout(editor);
        var viewport = TextViewport(editor);
        editor.ScrollToHorizontalOffset(HorizontalOffset);
        editor.ScrollToVerticalOffset(VerticalOffset);
        var horizontalOffset = editor.HorizontalOffset;
        var verticalOffset = editor.VerticalOffset;
        editor.InvalidateMeasure();
        editor.Measure(unboundedWidth
            ? new(double.PositiveInfinity, EditorHeight)
            : new(EditorWidth, double.PositiveInfinity));
        await Assert.That(editor.HorizontalOffset).IsEqualTo(horizontalOffset);
        await Assert.That(editor.VerticalOffset).IsEqualTo(verticalOffset);
        await Assert.That(TextViewport(editor)).IsEqualTo(viewport);

        // Native WPF restores viewport layout through a finite measure before arrangement.
        editor.Measure(new(EditorWidth, EditorHeight));
        editor.Arrange(new(0, 0, EditorWidth, EditorHeight));

        await Assert.That(horizontalOffset).IsGreaterThan(0);
        await Assert.That(verticalOffset).IsGreaterThan(0);
        await Assert.That(editor.HorizontalOffset).IsEqualTo(horizontalOffset);
        await Assert.That(editor.VerticalOffset).IsEqualTo(verticalOffset);
    }

    /// <summary>Measures and arranges the parent at the editor's finite viewport size.</summary>
    /// <param name="parent">The parent panel.</param>
    private static void Layout(StackPanel parent)
    {
        parent.Measure(new(EditorWidth, EditorHeight));
        parent.Arrange(new(0, 0, EditorWidth, EditorHeight));
    }

    /// <summary>Measures and arranges the editor at its finite viewport size.</summary>
    /// <param name="editor">The editor to lay out.</param>
    private static void Layout(RichTextBox editor)
    {
        editor.Measure(new(EditorWidth, EditorHeight));
        editor.Arrange(new(0, 0, EditorWidth, EditorHeight));
    }

    /// <summary>Reads the editor's rendered text viewport.</summary>
    /// <param name="editor">The editor to render.</param>
    /// <returns>The text viewport clip rectangle.</returns>
    private static Rect TextViewport(RichTextBox editor)
    {
        using var drawing = new DrawingRecorder();
        RichTextBoxTestViews.RenderDocument(editor, drawing);
        foreach (var command in drawing.Commands)
        {
            if (command is ClipDrawCommand clip)
            {
                return clip.Rect;
            }
        }

        throw new InvalidOperationException("The editor did not draw its text viewport clip.");
    }

    /// <summary>Raises a text input event on the editor.</summary>
    /// <param name="editor">The editor receiving input.</param>
    /// <param name="text">The text to insert.</param>
    private static void Insert(RichTextBox editor, string text) => editor.RaiseEvent(new System.Windows.Input.TextCompositionEventArgs(text) { RoutedEvent = UIElement.TextInputEvent });

    /// <summary>Measures each character independently of installed fonts.</summary>
    private sealed class CharacterMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }

    /// <summary>Provides a fixed size for an embedded visual.</summary>
    /// <param name="size">The visual's desired dimensions.</param>
    private sealed class SizedChild(Size size) : UIElement
    {
        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize) => size;
    }
}
