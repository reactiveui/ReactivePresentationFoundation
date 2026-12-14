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

/// <summary>Measures undo and redo of typed characters in a laid out rich text box, each followed by the layout pass that shows the result.</summary>
public class RichTextBoxUndoBenchmarks
{
    /// <summary>The number of edits that the history holds and the benchmarks undo or redo.</summary>
    private const int Operations = 8;

    /// <summary>The divisor that finds the middle of the document.</summary>
    private const int Halves = 2;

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

    /// <summary>Builds a fresh editor whose history holds the typed characters, because undo and redo change the document.</summary>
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
        var middle = Middle();
        _box.Selection.Select(middle.ContentEnd, middle.ContentEnd);
        LayOut();
        for (var index = 0; index < Operations; index++)
        {
            _box.RaiseEvent(new TextCompositionEventArgs("x") { RoutedEvent = UIElement.TextInputEvent });
        }

        LayOut();
    }

    /// <summary>Undoes every typed character, laying out after each one.</summary>
    /// <returns>The number of paragraphs, which does not change.</returns>
    [Benchmark]
    public int UndoAndLayOut()
    {
        for (var index = 0; index < Operations; index++)
        {
            _ = _box.Undo();
            LayOut();
        }

        return _box.Document.Blocks.Count;
    }

    /// <summary>Undoes and redoes every typed character, laying out after each step.</summary>
    /// <returns>The number of paragraphs, which does not change.</returns>
    [Benchmark]
    public int UndoRedoAndLayOut()
    {
        for (var index = 0; index < Operations; index++)
        {
            _ = _box.Undo();
            LayOut();
        }

        for (var index = 0; index < Operations; index++)
        {
            _ = _box.Redo();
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

    /// <summary>Measures characters independently of installed fonts.</summary>
    private sealed class CharacterMeasurer : ITextMeasurer
    {
        /// <summary>The share of the font size that a character is wide.</summary>
        private const double CharacterShare = 0.5;

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize * CharacterShare, fontSize);
    }
}
