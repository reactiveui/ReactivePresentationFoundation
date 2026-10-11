// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures typing, caret movement and joining paragraphs in a laid out rich text box, each followed by the layout pass that shows the result.</summary>
public class RichTextBoxTypingBenchmarks
{
    /// <summary>The number of edits or moves that an operation makes.</summary>
    private const int Operations = 8;

    /// <summary>The divisor that finds the middle of the document.</summary>
    private const int Halves = 2;

    /// <summary>The offset in the text of the paragraph at which Delete removes a character.</summary>
    private const int DeleteColumn = 3;

    /// <summary>The width the editor is laid out in.</summary>
    private const double EditorWidth = 400;

    /// <summary>The height the editor is laid out in.</summary>
    private const double EditorHeight = 300;

    /// <summary>The editor that holds the paragraphs.</summary>
    private RichTextBox _box = new();

    /// <summary>Gets or sets the number of paragraphs.</summary>
    [Params(100, 400)]
    public int Paragraphs { get; set; }

    /// <summary>Installs deterministic character measurement.</summary>
    [GlobalSetup]
    public void Setup() => TextServices.Measurer = new CharacterMeasurer();

    /// <summary>Builds a fresh editor in the middle of the document, because the editing operations change the document.</summary>
    [IterationSetup]
    public void CreateEditor()
    {
        _box = new() { IsUndoEnabled = true };
        _ = new StackPanel().Children.Add(_box);
        _ = _box.ApplyTemplate();
        _box.Document.Blocks.Clear();
        for (var index = 0; index < Paragraphs; index++)
        {
            _box.Document.Blocks.Add(new Paragraph(new Run("Pump operating normally")));
        }

        _box.ClearUndo();
        LayOut();
        _box.Selection.Select(Middle().ContentEnd, Middle().ContentEnd);
        LayOut();
    }

    /// <summary>Types characters at the end of the middle paragraph, laying out after each one.</summary>
    /// <returns>The number of paragraphs, which does not change.</returns>
    [Benchmark]
    public int TypeAndLayOut()
    {
        for (var index = 0; index < Operations; index++)
        {
            _box.RaiseEvent(new TextCompositionEventArgs("x") { RoutedEvent = UIElement.TextInputEvent });
            LayOut();
        }

        return _box.Document.Blocks.Count;
    }

    /// <summary>Deletes characters at the end of the middle paragraph with Backspace, laying out after each one.</summary>
    /// <returns>The number of paragraphs, which does not change.</returns>
    [Benchmark]
    public int BackspaceAndLayOut()
    {
        for (var index = 0; index < Operations; index++)
        {
            Press(Key.Back);
            LayOut();
        }

        return _box.Document.Blocks.Count;
    }

    /// <summary>Deletes characters inside the middle paragraph with Delete, laying out after each one.</summary>
    /// <returns>The number of paragraphs, which does not change.</returns>
    [Benchmark]
    public int DeleteAndLayOut()
    {
        for (var index = 0; index < Operations; index++)
        {
            var position = Middle().ContentStart.GetInsertionPosition(LogicalDirection.Forward).GetPositionAtOffset(DeleteColumn)!;
            _box.Selection.Select(position, position);
            Press(Key.Delete);
            LayOut();
        }

        return _box.Document.Blocks.Count;
    }

    /// <summary>Joins the middle paragraph with the one before it with Backspace at its start, laying out after each join.</summary>
    /// <returns>The number of paragraphs left.</returns>
    [Benchmark]
    public int BackspaceJoinAndLayOut()
    {
        for (var index = 0; index < Operations; index++)
        {
            var position = Middle().ContentStart.GetInsertionPosition(LogicalDirection.Forward);
            _box.Selection.Select(position, position);
            Press(Key.Back);
            LayOut();
        }

        return _box.Document.Blocks.Count;
    }

    /// <summary>Moves the caret one character right and left, laying out after each move.</summary>
    /// <returns>The number of paragraphs, which does not change.</returns>
    [Benchmark]
    public int MoveAndLayOut()
    {
        for (var index = 0; index < Operations; index++)
        {
            Press(Key.Left);
            LayOut();
            Press(Key.Right);
            LayOut();
        }

        return _box.Document.Blocks.Count;
    }

    /// <summary>Joins the middle paragraph with the one after it with Delete, laying out after each join.</summary>
    /// <returns>The number of paragraphs left.</returns>
    [Benchmark]
    public int JoinAndLayOut()
    {
        for (var index = 0; index < Operations; index++)
        {
            var paragraph = Middle();
            _box.Selection.Select(paragraph.ContentEnd, paragraph.ContentEnd);
            Press(Key.Delete);
            LayOut();
        }

        return _box.Document.Blocks.Count;
    }

    /// <summary>Presses Enter at the end of the middle paragraph, which splits it in two, laying out after each press.</summary>
    /// <returns>The number of paragraphs after the presses.</returns>
    [Benchmark]
    public int EnterAndLayOut()
    {
        for (var index = 0; index < Operations; index++)
        {
            var paragraph = Middle();
            _box.Selection.Select(paragraph.ContentEnd, paragraph.ContentEnd);
            Press(Key.Enter);
            LayOut();
        }

        return _box.Document.Blocks.Count;
    }

    /// <summary>Finds the paragraph in the middle of the document.</summary>
    /// <returns>The paragraph.</returns>
    private Paragraph Middle()
    {
        var block = _box.Document.Blocks.FirstBlock;
        for (var index = 0; index < Paragraphs / Halves; index++)
        {
            block = block.NextBlock;
        }

        return (Paragraph)block;
    }

    /// <summary>Measures and arranges the editor, as the layout pass that follows an edit does.</summary>
    private void LayOut()
    {
        _box.Measure(new(EditorWidth, EditorHeight));
        _box.Arrange(new(0, 0, EditorWidth, EditorHeight));
    }

    /// <summary>Dispatches a physical key to the editor.</summary>
    /// <param name="key">The key.</param>
    private void Press(Key key) => _box.RaiseEvent(new KeyEventArgs(key) { RoutedEvent = UIElement.KeyDownEvent });

    /// <summary>Measures characters independently of installed fonts.</summary>
    private sealed class CharacterMeasurer : ITextMeasurer
    {
        /// <summary>The share of the font size that a character is wide.</summary>
        private const double CharacterShare = 0.5;

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize * CharacterShare, fontSize);
    }
}
