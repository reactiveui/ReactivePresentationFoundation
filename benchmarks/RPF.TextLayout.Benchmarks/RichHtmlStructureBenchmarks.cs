// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;
using RPF.Wpf.Skia;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Reads HTML tables and lists into a document, and copies a range that starts or ends inside a table or a list.</summary>
[MemoryDiagnoser]
public class RichHtmlStructureBenchmarks
{
    /// <summary>The number of cells of each row of the table.</summary>
    private const int Columns = 4;

    /// <summary>The number of symbols from the start of a paragraph to the third character of its text.</summary>
    private const int InsideText = 4;

    /// <summary>The number that divides the rows to find the middle one.</summary>
    private const int MiddleDivisor = 2;

    /// <summary>The start of a table in HTML.</summary>
    private const string TableOpen = "<table";

    /// <summary>The start of a numbered list in HTML.</summary>
    private const string ListOpen = "<ol";

    /// <summary>The encoded HTML of the document.</summary>
    private byte[] _encoded = [];

    /// <summary>The editor that holds the document.</summary>
    private RichTextBox? _box;

    /// <summary>The start of the range that goes from the paragraph before the table into the table.</summary>
    private TextPointer? _beforeTable;

    /// <summary>The end of the range that goes from the paragraph before the table into the table.</summary>
    private TextPointer? _insideTable;

    /// <summary>The start of the range that goes from inside the list to the paragraph after it.</summary>
    private TextPointer? _insideList;

    /// <summary>The end of the range that goes from inside the list to the paragraph after it.</summary>
    private TextPointer? _afterList;

    /// <summary>Gets or sets the number of rows of the table and the number of items of the list.</summary>
    [Params(3, 200)]
    public int Rows { get; set; }

    /// <summary>Builds the document, encodes it as HTML and prepares the ranges that are copied.</summary>
    [GlobalSetup]
    public void Setup()
    {
        TextServices.Measurer = new SkiaTextMeasurer();
        Clipboard.Backend = new MemoryClipboard();
        _box = new RichTextBox { IsUndoEnabled = false };
        _box.Document.Blocks.Clear();
        var before = new Paragraph(new Run("before the table"));
        var table = CreateTable();
        var list = CreateList();
        var after = new Paragraph(new Run("after the list"));
        _box.Document.Blocks.Add(before);
        _box.Document.Blocks.Add(table);
        _box.Document.Blocks.Add(list);
        _box.Document.Blocks.Add(after);
        _beforeTable = before.ContentStart.GetPositionAtOffset(InsideText)!;
        _insideTable = FirstParagraph(table.RowGroups[0].Rows[Rows / MiddleDivisor].Cells[0].Blocks).ContentStart.GetPositionAtOffset(InsideText)!;
        _insideList = FirstParagraph(list.ListItems[Rows / MiddleDivisor].Blocks).ContentStart.GetPositionAtOffset(InsideText)!;
        _afterList = after.ContentStart.GetPositionAtOffset(InsideText)!;
        using var stream = new MemoryStream();
        new TextRange(_box.Document.ContentStart, _box.Document.ContentEnd).Save(stream, DataFormats.Html);
        _encoded = stream.ToArray();
        CheckCopy(_beforeTable, _insideTable, TableOpen);
        CheckCopy(_insideList, _afterList, ListOpen);
    }

    /// <summary>Loads the HTML of the document, which holds a table, a list and two paragraphs, through the strict reader of the rich text codec.</summary>
    /// <returns>The number of blocks of the loaded document.</returns>
    [Benchmark]
    public int LoadTablesAndLists()
    {
        var document = new FlowDocument();
        using var stream = new MemoryStream(_encoded, writable: false);
        new TextRange(document.ContentStart, document.ContentEnd).Load(stream, DataFormats.Html);
        return document.Blocks.Count;
    }

    /// <summary>Copies a range from a paragraph into the middle of the table, which writes the table with the rows that the range reaches.</summary>
    [Benchmark]
    public void CopyRangeIntoTable()
    {
        _box!.Selection.Select(_beforeTable!, _insideTable!);
        _box.Copy();
    }

    /// <summary>Copies a range from the middle of the list to the paragraph after it, which writes the list with the items that the range reaches.</summary>
    [Benchmark]
    public void CopyRangeAcrossList()
    {
        _box!.Selection.Select(_insideList!, _afterList!);
        _box.Copy();
    }

    /// <summary>Gets the first paragraph of a collection of blocks.</summary>
    /// <param name="blocks">The blocks.</param>
    /// <returns>The first block, which is a paragraph.</returns>
    private static Paragraph FirstParagraph(BlockCollection blocks) => (Paragraph)blocks.FirstBlock;

    /// <summary>Creates a table of rows and columns whose cells each hold a short paragraph.</summary>
    /// <returns>The table.</returns>
    private Table CreateTable()
    {
        var table = new Table();
        for (var column = 0; column < Columns; column++)
        {
            table.Columns.Add(new());
        }

        var group = new TableRowGroup();
        for (var rowIndex = 0; rowIndex < Rows; rowIndex++)
        {
            var row = new TableRow();
            for (var column = 0; column < Columns; column++)
            {
                row.Cells.Add(new(new Paragraph(new Run($"cell {rowIndex}.{column}"))));
            }

            group.Rows.Add(row);
        }

        table.RowGroups.Add(group);
        return table;
    }

    /// <summary>Creates a numbered list with one short paragraph in each item.</summary>
    /// <returns>The list.</returns>
    private List CreateList()
    {
        var list = new List { MarkerStyle = TextMarkerStyle.Decimal };
        for (var item = 0; item < Rows; item++)
        {
            list.ListItems.Add(new(new Paragraph(new Run($"item {item}"))));
        }

        return list;
    }

    /// <summary>Copies a range and checks that the HTML on the clipboard holds the structure the range crosses.</summary>
    /// <param name="start">The start of the range.</param>
    /// <param name="end">The end of the range.</param>
    /// <param name="marker">The HTML that the structure starts with.</param>
    private void CheckCopy(TextPointer start, TextPointer end, string marker)
    {
        _box!.Selection.Select(start, end);
        _box.Copy();
        if (Clipboard.GetDataObject().GetData(DataFormats.Html, false) is not string html || !html.Contains(marker, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"The copied range did not hold {marker}.");
        }
    }

    /// <summary>Supplies the clipboard payload without desktop or clipboard-manager overhead.</summary>
    private sealed class MemoryClipboard : IClipboardBackend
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
