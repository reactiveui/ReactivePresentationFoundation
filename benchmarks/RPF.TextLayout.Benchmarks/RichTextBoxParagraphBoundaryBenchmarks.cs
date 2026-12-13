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

/// <summary>Measures caret movement and Delete and Backspace across paragraph boundaries of a rich text box over a document with many paragraphs.</summary>
public class RichTextBoxParagraphBoundaryBenchmarks
{
    /// <summary>The number of paragraph boundaries that an operation crosses.</summary>
    private const int Crossings = 16;

    /// <summary>The divisor that finds the middle of the document.</summary>
    private const int Halves = 2;

    /// <summary>The editor that holds the paragraphs.</summary>
    private RichTextBox _box = new();

    /// <summary>The paragraphs of the editor in reading order, as created.</summary>
    private Paragraph[] _paragraphs = [];

    /// <summary>Gets or sets the number of paragraphs.</summary>
    [Params(100, 400)]
    public int Paragraphs { get; set; }

    /// <summary>Installs deterministic character measurement.</summary>
    [GlobalSetup]
    public void Setup() => TextServices.Measurer = new CharacterMeasurer();

    /// <summary>Builds a fresh editor, because the editing operations change the document.</summary>
    [IterationSetup]
    public void CreateEditor()
    {
        _box = new() { IsUndoEnabled = false };
        _box.Document.Blocks.Clear();
        _paragraphs = new Paragraph[Paragraphs];
        for (var index = 0; index < _paragraphs.Length; index++)
        {
            _paragraphs[index] = new(new Run("Pump operating normally"));
            _box.Document.Blocks.Add(_paragraphs[index]);
        }
    }

    /// <summary>Moves the caret over paragraph boundaries with Right and Left, in the middle of the document.</summary>
    /// <returns>The number of paragraphs, which does not change.</returns>
    [Benchmark]
    public int MoveAcrossBoundaries()
    {
        var middle = _paragraphs[Paragraphs / Halves];
        _box.Selection.Select(middle.ContentEnd, middle.ContentEnd);
        for (var index = 0; index < Crossings; index++)
        {
            Press(Key.Right);
            Press(Key.Left);
        }

        return _box.Document.Blocks.Count;
    }

    /// <summary>Moves the caret to the line ends, over a boundary and back with Home and End, and down and up between paragraphs.</summary>
    /// <returns>The number of paragraphs, which does not change.</returns>
    [Benchmark]
    public int MoveByLinesAcrossBoundaries()
    {
        var middle = _paragraphs[Paragraphs / Halves];
        _box.Selection.Select(middle.ContentEnd, middle.ContentEnd);
        for (var index = 0; index < Crossings; index++)
        {
            Press(Key.Down);
            Press(Key.Up);
            Press(Key.End);
            Press(Key.Home);
        }

        return _box.Document.Blocks.Count;
    }

    /// <summary>Presses Delete at the end of paragraphs that are spread over the document.</summary>
    /// <returns>The number of paragraphs left: fewer than at the start when Delete joins them.</returns>
    [Benchmark]
    public int DeleteAtParagraphEnds()
    {
        var step = Paragraphs / Crossings;
        for (var index = 0; index < Crossings; index++)
        {
            var paragraph = _paragraphs[index * step];
            _box.Selection.Select(paragraph.ContentEnd, paragraph.ContentEnd);
            Press(Key.Delete);
        }

        return _box.Document.Blocks.Count;
    }

    /// <summary>Presses Backspace at the start of paragraphs that are spread over the document.</summary>
    /// <returns>The number of paragraphs left: fewer than at the start when Backspace joins them.</returns>
    [Benchmark]
    public int BackspaceAtParagraphStarts()
    {
        var step = Paragraphs / Crossings;
        for (var index = 0; index < Crossings; index++)
        {
            var paragraph = _paragraphs[(index * step) + 1];
            _box.Selection.Select(paragraph.ContentStart, paragraph.ContentStart);
            Press(Key.Back);
        }

        return _box.Document.Blocks.Count;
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
