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

/// <summary>Measures Delete, Backspace, typing and caret movement of a rich text box at run boundaries and next to block containers.</summary>
public class RichTextBoxDeleteBackspaceBenchmarks
{
    /// <summary>The number of keys that an operation presses.</summary>
    private const int Presses = 16;

    /// <summary>The size of the element of a block container.</summary>
    private const double ElementSize = 10;

    /// <summary>The offset in a run where the caret is inside the text.</summary>
    private const int InsideOffset = 3;

    /// <summary>The editor that holds the paragraphs.</summary>
    private RichTextBox _box = new();

    /// <summary>The paragraphs of the editor in reading order, as created; each holds a bold run and a plain run.</summary>
    private Paragraph[] _paragraphs = [];

    /// <summary>The block containers of the editor in reading order.</summary>
    private BlockUIContainer[] _containers = [];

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
        _containers = new BlockUIContainer[Presses];
        var step = Paragraphs / Presses;
        var container = 0;
        for (var index = 0; index < _paragraphs.Length; index++)
        {
            _paragraphs[index] = new();
            _paragraphs[index].Inlines.Add(new Bold(new Run("Pump operating")));
            _paragraphs[index].Inlines.Add(new Run(" normally today"));
            _box.Document.Blocks.Add(_paragraphs[index]);
            if (index % step == 0 && container < _containers.Length)
            {
                _containers[container] = new(new Border { Width = ElementSize, Height = ElementSize });
                _box.Document.Blocks.Add(_containers[container]);
                container++;
            }
        }
    }

    /// <summary>Presses Delete inside the text of runs.</summary>
    /// <returns>The number of paragraphs, which does not change.</returns>
    [Benchmark]
    public int DeleteInsideRuns() => Repeat(static paragraph => paragraph.Inlines.FirstInline.ContentStart.GetPositionAtOffset(InsideOffset)!, Key.Delete);

    /// <summary>Presses Backspace inside the text of runs.</summary>
    /// <returns>The number of paragraphs, which does not change.</returns>
    [Benchmark]
    public int BackspaceInsideRuns() => Repeat(static paragraph => paragraph.Inlines.FirstInline.ContentStart.GetPositionAtOffset(InsideOffset)!, Key.Back);

    /// <summary>Presses Delete at the boundary of two runs.</summary>
    /// <returns>The number of paragraphs, which does not change.</returns>
    [Benchmark]
    public int DeleteAtRunBoundaries() => Repeat(static paragraph => paragraph.Inlines.FirstInline.ElementEnd.GetInsertionPosition(LogicalDirection.Backward), Key.Delete);

    /// <summary>Presses Backspace at the boundary of two runs.</summary>
    /// <returns>The number of paragraphs, which does not change.</returns>
    [Benchmark]
    public int BackspaceAtRunBoundaries() => Repeat(static paragraph => paragraph.Inlines.LastInline.ContentStart.GetInsertionPosition(LogicalDirection.Forward), Key.Back);

    /// <summary>Presses Delete at the end of the paragraph in front of a block container, which moves the caret onto the container, and again, which removes it.</summary>
    /// <returns>The number of block containers left.</returns>
    [Benchmark]
    public int DeleteAcrossContainers()
    {
        var step = Paragraphs / Presses;
        for (var index = 0; index < _containers.Length; index++)
        {
            var end = _paragraphs[index * step].ContentEnd.GetInsertionPosition(LogicalDirection.Backward);
            _box.Selection.Select(end, end);
            Press(Key.Delete);
            Press(Key.Delete);
        }

        return CountContainers();
    }

    /// <summary>Presses Backspace at the start of the paragraph behind a block container, which moves the caret behind the object, and again, which removes the container.</summary>
    /// <returns>The number of block containers left.</returns>
    [Benchmark]
    public int BackspaceAcrossContainers()
    {
        var step = Paragraphs / Presses;
        for (var index = 0; index < _containers.Length; index++)
        {
            var start = _paragraphs[(index * step) + 1].ContentStart.GetInsertionPosition(LogicalDirection.Forward);
            _box.Selection.Select(start, start);
            Press(Key.Back);
            Press(Key.Back);
        }

        return CountContainers();
    }

    /// <summary>Moves the caret over a run boundary with Right and Left and types a character at each stop.</summary>
    /// <returns>The number of paragraphs, which does not change.</returns>
    [Benchmark]
    public int TypeAtRunBoundaries()
    {
        var step = Paragraphs / Presses;
        for (var index = 0; index < Presses; index++)
        {
            var end = _paragraphs[index * step].Inlines.FirstInline.ContentEnd.GetInsertionPosition(LogicalDirection.Backward);
            _box.Selection.Select(end, end);
            Press(Key.Right);
            Type("x");
            Press(Key.Left);
            Type("y");
        }

        return _box.Document.Blocks.Count;
    }

    /// <summary>Reads the caret position after moving to the line ends.</summary>
    /// <returns>The number of times that the caret faces forward.</returns>
    [Benchmark]
    public int ReadCaretDirection()
    {
        var forward = 0;
        var step = Paragraphs / Presses;
        for (var index = 0; index < Presses; index++)
        {
            var start = _paragraphs[index * step].ContentStart.GetInsertionPosition(LogicalDirection.Forward);
            _box.Selection.Select(start, start);
            Press(Key.End);
            forward += _box.CaretPosition.LogicalDirection == LogicalDirection.Forward ? 1 : 0;
            Press(Key.Home);
            forward += _box.CaretPosition.LogicalDirection == LogicalDirection.Forward ? 1 : 0;
        }

        return forward;
    }

    /// <summary>Places the caret in paragraphs that are spread over the document and presses a key there.</summary>
    /// <param name="position">Finds the caret position in a paragraph.</param>
    /// <param name="key">The key.</param>
    /// <returns>The number of paragraphs.</returns>
    private int Repeat(Func<Paragraph, TextPointer> position, Key key)
    {
        var step = Paragraphs / Presses;
        for (var index = 0; index < Presses; index++)
        {
            var caret = position(_paragraphs[index * step]);
            _box.Selection.Select(caret, caret);
            Press(key);
        }

        return _box.Document.Blocks.Count;
    }

    /// <summary>Counts the block containers that the document still holds.</summary>
    /// <returns>The number of block containers.</returns>
    private int CountContainers()
    {
        var count = 0;
        foreach (var block in _box.Document.Blocks)
        {
            count += block is BlockUIContainer ? 1 : 0;
        }

        return count;
    }

    /// <summary>Dispatches a physical key to the editor.</summary>
    /// <param name="key">The key.</param>
    private void Press(Key key) => _box.RaiseEvent(new KeyEventArgs(key) { RoutedEvent = UIElement.KeyDownEvent });

    /// <summary>Dispatches typed text to the editor.</summary>
    /// <param name="text">The text.</param>
    private void Type(string text) => _box.RaiseEvent(new TextCompositionEventArgs(text) { RoutedEvent = UIElement.TextInputEvent });

    /// <summary>Measures characters independently of installed fonts.</summary>
    private sealed class CharacterMeasurer : ITextMeasurer
    {
        /// <summary>The share of the font size that a character is wide.</summary>
        private const double CharacterShare = 0.5;

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize * CharacterShare, fontSize);
    }
}
