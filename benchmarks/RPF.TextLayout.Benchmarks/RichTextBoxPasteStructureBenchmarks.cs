// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures a paste of a table into a document with many blocks: into a paragraph, over a range with an end in a floater, and over a range whose ends are in different parents.</summary>
public class RichTextBoxPasteStructureBenchmarks
{
    /// <summary>The number of columns and of rows of the pasted table.</summary>
    private const int TableSize = 2;

    /// <summary>The index of the block that holds the paste targets, as a share of the number of blocks.</summary>
    private const int Halves = 2;

    /// <summary>The editor with the large document.</summary>
    private RichTextBox _box = new();

    /// <summary>Gets or sets the number of paragraphs around the paste targets.</summary>
    [Params(100, 1000)]
    public int Blocks { get; set; }

    /// <summary>Builds the document, installs the clipboard and copies a table to it.</summary>
    [GlobalSetup]
    public void Setup()
    {
        TextServices.Measurer = new CharacterMeasurer();
        Clipboard.Backend = new BenchmarkClipboard();
        CopyTable();
        _box = new RichTextBox { IsUndoEnabled = true };
        _box.Document.Blocks.Clear();
        for (var index = 0; index < Blocks; index++)
        {
            _box.Document.Blocks.Add(new Paragraph(new Run(string.Create(CultureInfo.InvariantCulture, $"Paragraph {index} with some words of text"))));
        }

        var floater = new Floater();
        floater.Blocks.Add(new Paragraph(new Run("floater text")));
        var host = new Paragraph(new Run("before the floater"));
        host.Inlines.Add(floater);
        host.Inlines.Add(new Run(" after the floater"));
        _box.Document.Blocks.InsertAfter(_box.Document.Blocks.FirstBlock, host);
        var list = new List(new ListItem(new Paragraph(new Run("first item"))));
        list.ListItems.Add(new(new Paragraph(new Run("second item"))));
        _box.Document.Blocks.InsertAfter(host, list);
        _box.ClearUndo();
    }

    /// <summary>Pastes the table into the middle of a paragraph.</summary>
    /// <returns>The number of top level blocks after the undo.</returns>
    [Benchmark(Baseline = true)]
    public int PasteIntoOneParagraph()
    {
        var paragraph = (Paragraph)_box.Document.Blocks.LastBlock;
        var middle = paragraph.ContentStart.GetPositionAtOffset(Halves + 1, LogicalDirection.Forward)!;
        _box.Selection.Select(middle, middle);
        _box.Paste();
        _ = _box.Undo();
        return _box.Document.Blocks.Count;
    }

    /// <summary>Pastes the table over a range from the inside of a floater to the end of the paragraph that holds it.</summary>
    /// <returns>The number of top level blocks after the undo.</returns>
    [Benchmark]
    public int PasteAcrossAFloaterBoundary()
    {
        var host = (Paragraph)_box.Document.Blocks.FirstBlock.NextBlock;
        var from = FindFloater(host).Blocks.FirstBlock.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        _box.Selection.Select(from, host.ContentEnd.GetInsertionPosition(LogicalDirection.Backward));
        _box.Paste();
        _ = _box.Undo();
        return _box.Document.Blocks.Count;
    }

    /// <summary>Pastes the table over a range from the inside of a list item to a paragraph after the list.</summary>
    /// <returns>The number of top level blocks after the undo.</returns>
    [Benchmark]
    public int PasteAcrossParents()
    {
        var list = (List)_box.Document.Blocks.FirstBlock.NextBlock.NextBlock;
        var tail = list.NextBlock;
        var from = list.ListItems.LastListItem.Blocks.FirstBlock.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        _box.Selection.Select(from, tail.ContentStart.GetInsertionPosition(LogicalDirection.Forward));
        _box.Paste();
        _ = _box.Undo();
        return _box.Document.Blocks.Count;
    }

    /// <summary>Finds the floater of a paragraph, which an undo replaces by a copy.</summary>
    /// <param name="host">The paragraph.</param>
    /// <returns>The floater.</returns>
    private static Floater FindFloater(Paragraph host)
    {
        foreach (var inline in host.Inlines)
        {
            if (inline is Floater floater)
            {
                return floater;
            }
        }

        throw new InvalidOperationException("The paragraph holds no floater.");
    }

    /// <summary>Copies a table of two rows and two columns to the clipboard.</summary>
    private static void CopyTable()
    {
        var source = new RichTextBox();
        source.Document.Blocks.Clear();
        var table = new Table();
        for (var column = 0; column < TableSize; column++)
        {
            table.Columns.Add(new());
        }

        var group = new TableRowGroup();
        for (var rowIndex = 0; rowIndex < TableSize; rowIndex++)
        {
            var row = new TableRow();
            for (var column = 0; column < TableSize; column++)
            {
                row.Cells.Add(new(new Paragraph(new Run(string.Create(CultureInfo.InvariantCulture, $"r{rowIndex}c{column}")))));
            }

            group.Rows.Add(row);
        }

        table.RowGroups.Add(group);
        source.Document.Blocks.Add(table);
        var first = table.RowGroups[0].Rows[0].Cells[0].Blocks.FirstBlock.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        var lastCell = table.RowGroups[0].Rows[TableSize - 1].Cells[TableSize - 1];
        var last = lastCell.Blocks.FirstBlock.ContentEnd.GetInsertionPosition(LogicalDirection.Backward);
        source.Selection.Select(first, last);
        source.Copy();
    }

    /// <summary>Measures characters independently of installed fonts.</summary>
    private sealed class CharacterMeasurer : ITextMeasurer
    {
        /// <summary>The share of the font size that a character is wide.</summary>
        private const double CharacterShare = 0.5;

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize * CharacterShare, fontSize);
    }

    /// <summary>A clipboard that keeps the published data in memory.</summary>
    private sealed class BenchmarkClipboard : IClipboardBackend
    {
        /// <summary>The currently published payload.</summary>
        private IDataObject _data = new DataObject();

        /// <inheritdoc/>
        public IDataObject GetDataObject() => _data;

        /// <inheritdoc/>
        public void SetDataObject(IDataObject data, bool copy) => _data = data;

        /// <inheritdoc/>
        public void Clear() => _data = new DataObject();
    }
}
