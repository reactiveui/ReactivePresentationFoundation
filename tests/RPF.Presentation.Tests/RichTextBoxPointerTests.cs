// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies document pointing-device selection and scrolling.</summary>
[NotInParallel]
public sealed class RichTextBoxPointerTests
{
    /// <summary>The arranged editor width.</summary>
    private const double EditorWidth = 240;

    /// <summary>The arranged editor height.</summary>
    private const double EditorHeight = 60;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers deterministic grapheme measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new PointerTextMeasurer();
    }

    /// <summary>Restores measurement and modifier state.</summary>
    [After(Test)]
    public void AfterTest()
    {
        var element = new RichTextBox();
        element.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Left) { RoutedEvent = UIElement.KeyUpEvent });
        TextServices.Measurer = _previousMeasurer;
    }

    /// <summary>Read-only backwards dragging selects whole emoji and combining characters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyDraggingPreservesGraphemesAndAnchor()
    {
        const string Text = "a😀e\u0301z";
        var editor = Create(new(new System.Windows.Documents.Paragraph(new System.Windows.Documents.Run(Text))));
        editor.IsReadOnly = true;
        var end = editor.GetCharacterRect(Text.Length);
        var start = editor.GetCharacterRect(1);
        editor.DispatchPointerPressed(new(end.X, end.Y + 1));
        editor.DispatchPointerMoved(new(start.X, start.Y + 1));
        editor.DispatchPointerReleased(new(start.X, start.Y + 1));
        var selected = editor.Selection.Text;
        var activeEnd = editor.CaretPosition.CompareTo(editor.Selection.Start);
        var caret = new System.Windows.Documents.TextRange(editor.Document.ContentStart, editor.CaretPosition).Text.Length;
        editor.DispatchPointerMoved(new(end.X, end.Y + 1));
        await Assert.That(selected).IsEqualTo("😀e\u0301z");
        await Assert.That(caret).IsEqualTo(1);
        await Assert.That(activeEnd).IsEqualTo(0);
        await Assert.That(editor.Selection.Text).IsEqualTo(selected);
    }

    /// <summary>Shift clicking extends selection from its original anchor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShiftClickExtendsExistingSelection()
    {
        var editor = Create(new(new System.Windows.Documents.Paragraph(new System.Windows.Documents.Run("abcd"))));
        var start = editor.GetCharacterRect(1);
        editor.DispatchPointerPressed(new(start.X, start.Y + 1));
        editor.DispatchPointerReleased(new(start.X, start.Y + 1));
        editor.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Right, System.Windows.Input.ModifierKeys.Shift) { RoutedEvent = UIElement.KeyDownEvent });
        var end = editor.GetCharacterRect("abcd".Length);
        editor.DispatchPointerPressed(new(end.X, end.Y + 1));
        editor.DispatchPointerReleased(new(end.X, end.Y + 1));
        await Assert.That(editor.Selection.Text).IsEqualTo("bcd");
    }

    /// <summary>Nested hyperlink activation obeys document enablement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedHyperlinkRequiresEnabledDocument()
    {
        var link = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Span(new System.Windows.Documents.Run("link"))) { NavigateUri = new("https://example.com/") };
        var editor = Create(new(new System.Windows.Documents.Paragraph(link)));
        var navigations = 0;
        link.RequestNavigate += (_, _) => navigations++;
        var rectangle = editor.GetCharacterRect(0);
        var point = new Point(rectangle.X + 1, rectangle.Y + 1);
        editor.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Left, System.Windows.Input.ModifierKeys.Control) { RoutedEvent = UIElement.KeyDownEvent });
        editor.DispatchPointerPressed(point);
        editor.DispatchPointerReleased(point);
        var disabledCount = navigations;
        editor.IsDocumentEnabled = true;
        editor.DispatchPointerPressed(point);
        editor.DispatchPointerReleased(point);
        await Assert.That(disabledCount).IsEqualTo(0);
        await Assert.That(navigations).IsEqualTo(1);
    }

    /// <summary>Embedded visuals receive pointer input only when the document is enabled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmbeddedVisualPointerInteractionObeysDocumentEnabled()
    {
        var child = new PointerChild();
        var editor = Create(new(new System.Windows.Documents.Paragraph(new System.Windows.Documents.InlineUIContainer(child))));
        var rectangle = editor.GetCharacterRect(0);
        var point = new Point(rectangle.X + 1, rectangle.Y + 1);
        editor.DispatchPointerPressed(point);
        editor.DispatchPointerReleased(point);
        var disabledCount = child.Presses;
        editor.IsDocumentEnabled = true;
        editor.DispatchPointerPressed(point);
        editor.DispatchPointerReleased(point);
        await Assert.That(disabledCount).IsEqualTo(0);
        await Assert.That(child.Presses).IsEqualTo(1);
        await Assert.That(child.Releases).IsEqualTo(1);
    }

    /// <summary>Scrolling clamps to content and disabled scrolling returns to zero.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScrollingClampsAfterDocumentAndViewportChanges()
    {
        var editor = Create(new(new System.Windows.Documents.Paragraph(new System.Windows.Documents.Run("one\r\ntwo\r\nthree\r\nfour\r\nfive"))));
        editor.ScrollToVerticalOffset(double.MaxValue);
        var maximum = editor.VerticalOffset;
        editor.ScrollToVerticalOffset(double.MaxValue);
        var repeated = editor.VerticalOffset;
        editor.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
        editor.UpdateLayout();
        var disabled = editor.VerticalOffset;
        editor.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
        editor.Document = new(new System.Windows.Documents.Paragraph(new System.Windows.Documents.Run("short")));
        editor.UpdateLayout();
        await Assert.That(maximum).IsGreaterThan(0);
        await Assert.That(repeated).IsEqualTo(maximum);
        await Assert.That(disabled).IsEqualTo(0);
        await Assert.That(editor.VerticalOffset).IsEqualTo(0);
    }

    /// <summary>Creates an arranged editor.</summary>
    /// <param name="document">The edited document.</param>
    /// <returns>The editor.</returns>
    private static RichTextBox Create(System.Windows.Documents.FlowDocument document)
    {
        var editor = new RichTextBox(document);
        editor.Measure(new(EditorWidth, EditorHeight));
        editor.Arrange(new(0, 0, EditorWidth, EditorHeight));
        return editor;
    }

    /// <summary>Provides deterministic text-element dimensions.</summary>
    private sealed class PointerTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(System.Globalization.StringInfo.ParseCombiningCharacters(text).Length * fontSize, fontSize);
    }

    /// <summary>Records input delivered to an embedded visual.</summary>
    private sealed class PointerChild : UIElement
    {
        /// <summary>Gets the press count.</summary>
        internal int Presses { get; private set; }

        /// <summary>Gets the release count.</summary>
        internal int Releases { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize) => new(EditorHeight, EditorHeight);

        /// <inheritdoc/>
        protected override void OnPointerPressed(Point position) => Presses++;

        /// <inheritdoc/>
        protected override void OnPointerReleased(Point position) => Releases++;
    }
}
