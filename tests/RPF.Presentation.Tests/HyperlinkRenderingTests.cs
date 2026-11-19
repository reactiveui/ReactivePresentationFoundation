// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies decoration ranges remain visible independently of child property inheritance.</summary>
[NotInParallel]
public sealed class HyperlinkRenderingTests
{
    /// <summary>The test editor width.</summary>
    private const double EditorWidth = 120;

    /// <summary>The test editor height.</summary>
    private const double EditorHeight = 60;

    /// <summary>The number of independently positioned decoration ranges.</summary>
    private const int CombinedDecorationCount = 2;

    /// <summary>The text measurer restored after each test.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Uses deterministic text metrics independently of installed fonts.</summary>
    [Before(Test)]
    public void SetUp()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new DecorationTextMeasurer();
    }

    /// <summary>Restores the previous text service.</summary>
    [After(Test)]
    public void TearDown() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Verifies a child's strikethrough cannot erase the parent underline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildStrikethroughPreservesParentUnderline()
    {
        var run = new Run("W") { TextDecorations = TextDecorations.Strikethrough };
        var editor = CreateEditor(run);
        using var drawing = Draw(editor);
        var decorations = DecorationRectangles(drawing);

        await Assert.That(decorations.Count).IsEqualTo(CombinedDecorationCount);
        await Assert.That(decorations[0].Y).IsNotEqualTo(decorations[1].Y);
        await Assert.That(run.TextDecorations[0].Location).IsEqualTo(TextDecorationLocation.Strikethrough);
    }

    /// <summary>Verifies a child's explicit null decoration leaves the parent range visible.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildNullDecorationPreservesParentUnderline()
    {
        var run = new Run("W");
        run.SetValue(Inline.TextDecorationsProperty, null);
        var editor = CreateEditor(run);
        using var drawing = Draw(editor);

        await Assert.That(DecorationRectangles(drawing).Count).IsEqualTo(1);
        await Assert.That(run.GetValue(Inline.TextDecorationsProperty)).IsNull();
    }

    /// <summary>Verifies clearing the parent underline removes its rendered range.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParentNullDecorationRemovesUnderlineAndClearRestoresIt()
    {
        var run = new Run("W");
        var link = new Hyperlink(run);
        var editor = CreateEditor(link);
        link.SetValue(Inline.TextDecorationsProperty, null);
        using var cleared = Draw(editor);
        await Assert.That(DecorationRectangles(cleared).Count).IsEqualTo(0);

        link.ClearValue(Inline.TextDecorationsProperty);
        using var restored = Draw(editor);
        await Assert.That(DecorationRectangles(restored).Count).IsEqualTo(1);
    }

    /// <summary>Creates an enabled editor containing one hyperlink.</summary>
    /// <param name="inline">The link or its child run.</param>
    /// <returns>The arranged editor.</returns>
    private static RichTextBox CreateEditor(Inline inline)
    {
        var editor = new RichTextBox(new FlowDocument(new Paragraph(inline is Hyperlink ? inline : new Hyperlink(inline))))
        {
            IsDocumentEnabled = true,
        };
        editor.Measure(new(EditorWidth, EditorHeight));
        editor.Arrange(new(0, 0, EditorWidth, EditorHeight));
        return editor;
    }

    /// <summary>Records current drawing commands after pending layout.</summary>
    /// <param name="editor">The editor to draw.</param>
    /// <returns>The caller-owned drawing context.</returns>
    private static DrawingRecorder Draw(RichTextBox editor)
    {
        editor.UpdateLayout();
        var drawing = new DrawingRecorder();
        RichTextBoxTestViews.RenderDocument(editor, drawing);
        return drawing;
    }

    /// <summary>Finds the one-pixel text decoration rectangles.</summary>
    /// <param name="drawing">The recorded drawing.</param>
    /// <returns>The decoration bounds.</returns>
    private static List<Rect> DecorationRectangles(DrawingRecorder drawing)
    {
        List<Rect> rectangles = [];
        foreach (var command in drawing.Commands)
        {
            if (command is RectangleDrawCommand { Rect.Height: 1, Rect.Width: > 0 } rectangle)
            {
                rectangles.Add(rectangle.Rect);
            }
        }

        return rectangles;
    }

    /// <summary>Measures one-character decoration fixtures without native fonts.</summary>
    private sealed class DecorationTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
