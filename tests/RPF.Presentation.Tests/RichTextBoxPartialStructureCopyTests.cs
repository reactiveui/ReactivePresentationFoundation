// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that copying a range that starts or ends inside a table or a list keeps the table, the rows and cells, the list and its items that the range crosses.</summary>
[NotInParallel]
public sealed class RichTextBoxPartialStructureCopyTests
{
    /// <summary>The start of a table in HTML.</summary>
    private const string TableOpen = "<table";

    /// <summary>The offset of the third character of the first paragraph.</summary>
    private const int InsideBefore = 3;

    /// <summary>The offset after the first character of the first cell of the second row, whose text starts at offset 15, as a cell that another cell follows ends with a tab.</summary>
    private const int InsideSecondRowCell = 16;

    /// <summary>The offset after the first character of the second list item, whose text starts at offset 5.</summary>
    private const int InsideSecondItem = 6;

    /// <summary>The offset after the first two characters of the paragraph after the list, whose text starts at offset 17.</summary>
    private const int InsideTail = 19;

    /// <summary>The offset after the first four characters of the paragraph after the table, whose text starts at offset 22.</summary>
    private const int InsideAfter = 26;

    /// <summary>The number of rows that the copy holds.</summary>
    private const int Rows = 2;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic character measurement and an in-memory clipboard.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
        _ = InMemoryClipboardBackend.Install();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A range from a paragraph into the second row of a table copies the table with the cells that the range reaches, as HTML.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARangeIntoATableWritesTheTableAsHtml()
    {
        var box = CreateTableBox();

        Copy(box, InsideBefore, InsideSecondRowCell);

        var html = Data(DataFormats.Html);
        await Assert.That(html).Contains(TableOpen);
        await Assert.That(CountOf(html, "<tr")).IsEqualTo(Rows);
        await Assert.That(html).Contains(">ore<");
        await Assert.That(html).Contains(">a1<");
        await Assert.That(html).Contains(">b1<");
        await Assert.That(html).Contains(">a<");
        await Assert.That(html).DoesNotContain("b2");
        await Assert.That(html).DoesNotContain("after");
    }

    /// <summary>The same range written as XAML holds the table, its two rows and the partial cell.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARangeIntoATableWritesTheTableAsXaml()
    {
        var box = CreateTableBox();

        Copy(box, InsideBefore, InsideSecondRowCell);

        var xaml = Data(DataFormats.Xaml);
        await Assert.That(xaml).Contains("<Table");
        await Assert.That(CountOf(xaml, "<TableRow ")).IsEqualTo(Rows);
        await Assert.That(xaml).DoesNotContain("b2");
        await Assert.That(Data(DataFormats.UnicodeText)).IsEqualTo("ore\r\na1\tb1\r\na");
    }

    /// <summary>A range from inside a table to the paragraph after it copies the cells from the start on and the paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARangeOutOfATableWritesTheCellsFromTheStart()
    {
        var box = CreateTableBox();
        Copy(box, InsideSecondRowCell - 1, InsideAfter);

        var html = Data(DataFormats.Html);
        await Assert.That(html).Contains(TableOpen);
        await Assert.That(CountOf(html, "<tr")).IsEqualTo(1);
        await Assert.That(html).Contains(">a2<");
        await Assert.That(html).Contains(">b2<");
        await Assert.That(html).Contains(">afte<");
    }

    /// <summary>A range inside one cell writes no table, because the cell is the common ancestor of the range.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARangeInsideOneCellWritesNoTable()
    {
        var box = CreateTableBox();

        Copy(box, InsideSecondRowCell - 1, InsideSecondRowCell);

        await Assert.That(Data(DataFormats.Html)).DoesNotContain(TableOpen);
    }

    /// <summary>A range from inside a list item into the paragraph after the list copies the list with the items it reaches.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARangeAcrossAListWritesTheListItemsItReaches()
    {
        var box = CreateListBox();

        Copy(box, InsideSecondItem, InsideTail);

        var html = Data(DataFormats.Html);
        await Assert.That(html).Contains("<ol");
        await Assert.That(CountOf(html, "<li")).IsEqualTo(Rows);
        await Assert.That(html).Contains(">wo<");
        await Assert.That(html).Contains(">three<");
        await Assert.That(html).Contains(">ta<");
        await Assert.That(html).DoesNotContain(">one<");
        var xaml = Data(DataFormats.Xaml);
        await Assert.That(xaml).Contains("<List");
        await Assert.That(CountOf(xaml, "<ListItem")).IsEqualTo(Rows);
    }

    /// <summary>A range inside one list item writes no list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARangeInsideOneListItemWritesNoList()
    {
        var box = CreateListBox();

        Copy(box, InsideSecondItem - 1, InsideSecondItem);

        await Assert.That(Data(DataFormats.Html)).DoesNotContain("<ol");
    }

    /// <summary>A copy that holds a table pastes as a table.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task APartialTableCopyPastesAsATable()
    {
        var box = CreateTableBox();
        Copy(box, InsideBefore, InsideSecondRowCell);
        var target = new RichTextBox();
        target.SelectAll();

        target.Paste();

        var kinds = new List<string>();
        foreach (var block in target.Document.Blocks)
        {
            kinds.Add(block.GetType().Name);
        }

        await Assert.That(string.Join(",", kinds)).Contains(nameof(Table));
    }

    /// <summary>Creates a box with a paragraph, a table of two rows and two columns, and a paragraph.</summary>
    /// <returns>The box.</returns>
    private static RichTextBox CreateTableBox()
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        box.Document.Blocks.Add(new Paragraph(new Run("before")));
        var table = new Table();
        table.Columns.Add(new());
        table.Columns.Add(new());
        var group = new TableRowGroup();
        group.Rows.Add(CreateRow("a1", "b1"));
        group.Rows.Add(CreateRow("a2", "b2"));
        table.RowGroups.Add(group);
        box.Document.Blocks.Add(table);
        box.Document.Blocks.Add(new Paragraph(new Run("after")));
        return box;
    }

    /// <summary>Creates a row of two cells.</summary>
    /// <param name="first">The text of the first cell.</param>
    /// <param name="second">The text of the second cell.</param>
    /// <returns>The row.</returns>
    private static TableRow CreateRow(string first, string second)
    {
        var row = new TableRow();
        row.Cells.Add(new(new Paragraph(new Run(first))));
        row.Cells.Add(new(new Paragraph(new Run(second))));
        return row;
    }

    /// <summary>Creates a box with a numbered list of three items and a paragraph after it.</summary>
    /// <returns>The box.</returns>
    private static RichTextBox CreateListBox()
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        var list = new List(new ListItem(new Paragraph(new Run("one")))) { MarkerStyle = TextMarkerStyle.Decimal };
        list.ListItems.Add(new(new Paragraph(new Run("two"))));
        list.ListItems.Add(new(new Paragraph(new Run("three"))));
        box.Document.Blocks.Add(list);
        box.Document.Blocks.Add(new Paragraph(new Run("tail")));
        return box;
    }

    /// <summary>Selects a range by plain text offsets and copies it.</summary>
    /// <param name="box">The box.</param>
    /// <param name="start">The first offset.</param>
    /// <param name="end">The offset after the range.</param>
    private static void Copy(RichTextBox box, int start, int end)
    {
        box.Selection.Select(DocumentTextPositions.AtTextOffset(box.Document, start), DocumentTextPositions.AtTextOffset(box.Document, end));
        box.Copy();
    }

    /// <summary>Gets a text representation from the clipboard.</summary>
    /// <param name="format">The format.</param>
    /// <returns>The text.</returns>
    private static string Data(string format) => (string)Clipboard.GetDataObject().GetData(format, false)!;

    /// <summary>Counts the occurrences of a text.</summary>
    /// <param name="text">The text to search.</param>
    /// <param name="value">The text to count.</param>
    /// <returns>The number of occurrences.</returns>
    private static int CountOf(string text, string value)
    {
        var count = 0;
        for (var index = text.IndexOf(value, StringComparison.Ordinal); index >= 0; index = text.IndexOf(value, index + value.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }
}
