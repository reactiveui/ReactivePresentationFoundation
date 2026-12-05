// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that copying a whole document writes its tables and lists to the HTML clipboard format.</summary>
[NotInParallel]
public sealed class RichHtmlTableCopyTests
{
    /// <summary>The column span of the spanning cell.</summary>
    private const int Span = 2;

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

    /// <summary>A table is written with its rows, cells, column span and row span.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ATableIsWrittenWithRowsCellsAndSpans()
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        var table = new Table();
        table.Columns.Add(new());
        table.Columns.Add(new());
        var group = new TableRowGroup();
        var first = new TableRow();
        first.Cells.Add(new(new Paragraph(new Run("wide"))) { ColumnSpan = Span });
        var second = new TableRow();
        second.Cells.Add(new(new Paragraph(new Run("tall"))) { RowSpan = Span });
        second.Cells.Add(new(new Paragraph(new Run("right"))));
        var third = new TableRow();
        third.Cells.Add(new(new Paragraph(new Run("end"))));
        group.Rows.Add(first);
        group.Rows.Add(second);
        group.Rows.Add(third);
        table.RowGroups.Add(group);
        box.Document.Blocks.Add(table);

        box.SelectAll();
        box.Copy();

        var html = (string)Clipboard.GetDataObject().GetData(DataFormats.Html, false)!;
        await Assert.That(html).Contains("<table");
        await Assert.That(html).Contains("colspan=\"2\"");
        await Assert.That(html).Contains("rowspan=\"2\"");
        await Assert.That(html).Contains(">wide<");
        await Assert.That(html).Contains(">end<");
        await Assert.That(CountOf(html, "<tr")).IsEqualTo(Span + 1);
    }

    /// <summary>A numbered list is written as an ordered list with its start index.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AListIsWrittenAsAnOrderedList()
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        var list = new List(new ListItem(new Paragraph(new Run("one")))) { MarkerStyle = TextMarkerStyle.Decimal, StartIndex = Span + 1 };
        list.ListItems.Add(new(new Paragraph(new Run("two"))));
        box.Document.Blocks.Add(list);

        box.SelectAll();
        box.Copy();

        var html = (string)Clipboard.GetDataObject().GetData(DataFormats.Html, false)!;
        await Assert.That(html).Contains("<ol");
        await Assert.That(html).Contains("start=\"3\"");
        await Assert.That(CountOf(html, "<li")).IsEqualTo(Span);
    }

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
