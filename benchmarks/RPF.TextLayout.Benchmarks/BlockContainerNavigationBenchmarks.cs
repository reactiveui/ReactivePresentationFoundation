// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures moving through a document of paragraphs and block containers: insertion positions, symbol offsets and keyboard selection.</summary>
public class BlockContainerNavigationBenchmarks
{
    /// <summary>The font size of the document.</summary>
    private const double TextSize = 10;

    /// <summary>The width of the editor.</summary>
    private const double EditorWidth = 400;

    /// <summary>The height of the editor.</summary>
    private const double EditorHeight = 600;

    /// <summary>The height of the element of a container.</summary>
    private const double ElementHeight = 12;

    /// <summary>The document.</summary>
    private FlowDocument _document = new();

    /// <summary>The containers of the document, in order.</summary>
    private BlockUIContainer[] _containers = [];

    /// <summary>The paragraphs before each container, in order.</summary>
    private Paragraph[] _paragraphs = [];

    /// <summary>The editor of the document.</summary>
    private RichTextBox _editor = new();

    /// <summary>Gets or sets the number of block containers; a paragraph precedes each one.</summary>
    [Params(8, 64, 256)]
    public int Containers { get; set; }

    /// <summary>Creates the document and the editor, with deterministic character measurement.</summary>
    [GlobalSetup]
    public void Setup()
    {
        TextServices.Measurer = new CharacterMeasurer();
        _document = new FlowDocument { FontSize = TextSize };
        _containers = new BlockUIContainer[Containers];
        _paragraphs = new Paragraph[Containers];
        for (var index = 0; index < Containers; index++)
        {
            var paragraph = new Paragraph(new Run("Pump operating normally")) { Margin = default };
            var container = new BlockUIContainer(new Border { Height = ElementHeight }) { Margin = default };
            _document.Blocks.Add(paragraph);
            _document.Blocks.Add(container);
            _paragraphs[index] = paragraph;
            _containers[index] = container;
        }

        _document.Blocks.Add(new Paragraph(new Run("End")) { Margin = default });
        _editor = new(_document)
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        };
        _editor.Measure(new(EditorWidth, EditorHeight));
        _editor.Arrange(new(0, 0, EditorWidth, EditorHeight));
    }

    /// <summary>Steps from the start of the document to its end over every insertion position.</summary>
    /// <returns>The number of insertion positions.</returns>
    [Benchmark]
    public int WalkInsertionPositions()
    {
        var count = 0;
        for (var position = _document.ContentStart.GetInsertionPosition(LogicalDirection.Forward); position is not null; position = position.GetNextInsertionPosition(LogicalDirection.Forward))
        {
            count++;
        }

        return count;
    }

    /// <summary>Finds the position of the symbol offset of each container and normalizes it to an insertion position.</summary>
    /// <returns>The sum of the distances from the insertion position to the end of the container.</returns>
    [Benchmark]
    public int PositionAtEachContainer()
    {
        var start = _document.ContentStart;
        var sum = 0;
        for (var index = 0; index < _containers.Length; index++)
        {
            var container = _containers[index];
            var offset = start.GetOffsetToPosition(container.ElementStart);
            var insertion = start.GetPositionAtOffset(offset)!.GetInsertionPosition(LogicalDirection.Forward);
            sum += insertion.GetOffsetToPosition(container.ElementEnd);
        }

        return sum;
    }

    /// <summary>Puts the caret at the end of the text before each container, moves onto the container and selects to the right.</summary>
    /// <returns>The sum of the symbol distances that the selections span.</returns>
    [Benchmark]
    public int SelectEachContainerWithTheKeyboard()
    {
        var sum = 0;
        for (var index = 0; index < _containers.Length; index++)
        {
            var end = _paragraphs[index].ContentEnd.GetInsertionPosition(LogicalDirection.Backward);
            _editor.Selection.Select(end, end);
            EditingCommands.MoveRightByCharacter.Execute(null, _editor);
            EditingCommands.SelectRightByCharacter.Execute(null, _editor);
            sum += _editor.Selection.Start.GetOffsetToPosition(_editor.Selection.End);
        }

        return sum;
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
