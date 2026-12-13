// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a paste replaces its range as WPF does: the range is emptied first, also when an end is in a floater or a figure or the ends are in different parents.</summary>
[NotInParallel]
public sealed class RichTextBoxPasteStructureTests
{
    /// <summary>The offset where the table of the source box starts: after the text of the first paragraph and its break.</summary>
    private const int TableStart = 8;

    /// <summary>The offset after the table of the source box.</summary>
    private const int TableEnd = 22;

    /// <summary>The text of the table of the source box.</summary>
    private const string SourceTable = "T[[P(a1),P(b1)],[P(a2),P(b2)]]";

    /// <summary>The text after which the paste goes.</summary>
    private const string Hello = "hello";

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

    /// <summary>Formatted text without structure pasted into a document with a table keeps the table.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FormattedTextKeepsTheTablesOfTheTarget()
    {
        CopyFormatted();
        var target = CreateTableThenText();
        Select(target, After(target, Hello), After(target, Hello));

        target.Paste();

        await Assert.That(Describe(target)).IsEqualTo($"{SourceTable}|P(helloXY world)");
        await Assert.That(new TextRange(After(target, Hello), After(target, $"{Hello}XY")).GetPropertyValue(TextElement.FontWeightProperty)).IsEqualTo(FontWeights.Bold);
    }

    /// <summary>A range that starts inside a floater and ends after it is widened to the whole floater, which the paste replaces.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARangeWithOneEndInAFloaterReplacesTheWholeFloater()
    {
        CopyTable();
        var target = CreateAnchoredBox(new Floater());

        Select(target, Before(target, "at"), After(target, "llo"));
        target.Paste();

        await Assert.That(Describe(target)).IsEqualTo($"P(he)|{SourceTable}|P( world)");
    }

    /// <summary>A range that starts before a floater and ends inside it is widened to the whole floater, which the paste replaces.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARangeThatEndsInAFloaterReplacesTheWholeFloater()
    {
        CopyTable();
        var target = CreateAnchoredBox(new Floater());

        Select(target, After(target, "h"), After(target, "fl"));
        target.Paste();

        await Assert.That(Describe(target)).IsEqualTo($"P(h)|{SourceTable}|P(llo world)");
    }

    /// <summary>A range that starts inside a figure and ends after it is widened to the whole figure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARangeWithOneEndInAFigureReplacesTheWholeFigure()
    {
        CopyTable();
        var target = CreateAnchoredBox(new Figure());

        Select(target, Before(target, "at"), After(target, "llo"));
        target.Paste();

        await Assert.That(Describe(target)).IsEqualTo($"P(he)|{SourceTable}|P( world)");
    }

    /// <summary>A range from a list item to a paragraph after the list is emptied first and the table goes to the single position that is left.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARangeFromAListItemToAParagraphPastesAtTheJoinedPosition()
    {
        CopyTable();
        var emptied = CreateListThenText();
        var pasted = CreateListThenText();
        var start = GetOffset(pasted, "b2");
        var end = GetOffset(pasted, "x") + 1;

        PasteOver(pasted, start, end);
        EmptyThenPaste(emptied, start, end);

        await Assert.That(Describe(pasted)).Contains(SourceTable);
        await Assert.That(Describe(pasted)).IsEqualTo(Describe(emptied));
    }

    /// <summary>A range from a cell of a table to a paragraph after the table is emptied first and the table goes to the position that is left.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARangeFromATableToAParagraphPastesAtTheJoinedPosition()
    {
        CopyTable();
        var emptied = CreateTableThenText();
        var pasted = CreateTableThenText();

        var start = GetOffset(pasted, "a") + 1;
        var end = GetOffset(pasted, "he") + "he".Length;

        PasteOver(pasted, start, end);
        EmptyThenPaste(emptied, start, end);

        await Assert.That(Describe(pasted)).IsEqualTo(Describe(emptied));
    }

    /// <summary>A range from a paragraph of a section to a paragraph after the section is emptied first and the table goes to the position that is left.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARangeFromASectionToAParagraphPastesAtTheJoinedPosition()
    {
        CopyTable();
        var emptied = CreateSectionThenText();
        var pasted = CreateSectionThenText();

        var start = GetOffset(pasted, "s") + 1;
        var end = GetOffset(pasted, "ta") + "ta".Length;

        PasteOver(pasted, start, end);
        EmptyThenPaste(emptied, start, end);

        await Assert.That(Describe(pasted)).Contains(SourceTable);
        await Assert.That(Describe(pasted)).IsEqualTo(Describe(emptied));
    }

    /// <summary>Describes the blocks of a document: paragraphs by their inlines, tables by their rows and cells, lists by their items and sections by their blocks.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The description, with the top level blocks separated by bars.</returns>
    private static string Describe(RichTextBox box)
    {
        var builder = new StringBuilder();
        AppendBlocks(builder, box.Document.Blocks, '|');
        return builder.ToString();
    }

    /// <summary>Appends the description of blocks.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="blocks">The blocks.</param>
    /// <param name="separator">The text between two blocks.</param>
    private static void AppendBlocks(StringBuilder builder, IEnumerable<Block> blocks, char separator)
    {
        var first = true;
        foreach (var block in blocks)
        {
            if (!first)
            {
                _ = builder.Append(separator);
            }

            first = false;
            AppendBlock(builder, block);
        }
    }

    /// <summary>Appends the description of one block.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="block">The block.</param>
    private static void AppendBlock(StringBuilder builder, Block block)
    {
        if (block is Paragraph paragraph)
        {
            _ = builder.Append("P(");
            AppendInlines(builder, paragraph.Inlines);
            _ = builder.Append(')');
        }
        else if (block is Table table)
        {
            AppendTable(builder, table);
        }
        else if (block is List list)
        {
            _ = builder.Append("L<");
            var firstItem = true;
            foreach (var item in list.ListItems)
            {
                if (!firstItem)
                {
                    _ = builder.Append(',');
                }

                firstItem = false;
                AppendBlocks(builder, item.Blocks, ';');
            }

            _ = builder.Append('>');
        }
        else if (block is Section section)
        {
            _ = builder.Append("S{");
            AppendBlocks(builder, section.Blocks, ';');
            _ = builder.Append('}');
        }
        else
        {
            _ = builder.Append(block.GetType().Name);
        }
    }

    /// <summary>Appends the description of a table.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="table">The table.</param>
    private static void AppendTable(StringBuilder builder, Table table)
    {
        _ = builder.Append("T[");
        var firstRow = true;
        foreach (var group in table.RowGroups)
        {
            foreach (var row in group.Rows)
            {
                if (!firstRow)
                {
                    _ = builder.Append(',');
                }

                firstRow = false;
                _ = builder.Append('[');
                var firstCell = true;
                foreach (var cell in row.Cells)
                {
                    if (!firstCell)
                    {
                        _ = builder.Append(',');
                    }

                    firstCell = false;
                    AppendBlocks(builder, cell.Blocks, ';');
                }

                _ = builder.Append(']');
            }
        }

        _ = builder.Append(']');
    }

    /// <summary>Appends the description of inlines.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="inlines">The inlines.</param>
    private static void AppendInlines(StringBuilder builder, IEnumerable<Inline> inlines)
    {
        foreach (var inline in inlines)
        {
            if (inline is Run run)
            {
                _ = builder.Append(run.Text);
            }
            else if (inline is Span span)
            {
                AppendInlines(builder, span.Inlines);
            }
            else if (inline is Floater floater)
            {
                _ = builder.Append("F{");
                AppendBlocks(builder, floater.Blocks, ';');
                _ = builder.Append('}');
            }
            else if (inline is Figure figure)
            {
                _ = builder.Append("G{");
                AppendBlocks(builder, figure.Blocks, ';');
                _ = builder.Append('}');
            }
            else
            {
                _ = builder.Append(inline.GetType().Name);
            }
        }
    }

    /// <summary>Copies the table of a box with a paragraph, a table and a paragraph.</summary>
    private static void CopyTable()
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
        box.Selection.Select(DocumentTextPositions.AtTextOffset(box.Document, TableStart), DocumentTextPositions.AtTextOffset(box.Document, TableEnd));
        box.Copy();
    }

    /// <summary>Copies a bold text without structure.</summary>
    private static void CopyFormatted()
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        box.Document.Blocks.Add(new Paragraph(new Bold(new Run("XY"))));
        box.Selection.Select(box.Document.ContentStart, box.Document.ContentEnd);
        box.Copy();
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

    /// <summary>Creates a box with a table of the cells a1, b1, a2 and b2, and the paragraph hello world.</summary>
    /// <returns>The box.</returns>
    private static RichTextBox CreateTableThenText()
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        var table = new Table();
        table.Columns.Add(new());
        table.Columns.Add(new());
        var group = new TableRowGroup();
        group.Rows.Add(CreateRow("a1", "b1"));
        group.Rows.Add(CreateRow("a2", "b2"));
        table.RowGroups.Add(group);
        box.Document.Blocks.Add(table);
        box.Document.Blocks.Add(new Paragraph(new Run($"{Hello} world")));
        return box;
    }

    /// <summary>Creates a box with a list of the items a1 and b2, and the paragraph xyz.</summary>
    /// <returns>The box.</returns>
    private static RichTextBox CreateListThenText()
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        var list = new List();
        list.ListItems.Add(new(new Paragraph(new Run("a1"))));
        list.ListItems.Add(new(new Paragraph(new Run("b2"))));
        box.Document.Blocks.Add(list);
        box.Document.Blocks.Add(new Paragraph(new Run("xyz")));
        return box;
    }

    /// <summary>Creates a box with a section of the paragraphs s1 and s2, and the paragraph tail.</summary>
    /// <returns>The box.</returns>
    private static RichTextBox CreateSectionThenText()
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        var section = new Section();
        section.Blocks.Add(new Paragraph(new Run("s1")));
        section.Blocks.Add(new Paragraph(new Run("s2")));
        box.Document.Blocks.Add(section);
        box.Document.Blocks.Add(new Paragraph(new Run("tail")));
        return box;
    }

    /// <summary>Creates a box with a paragraph that holds the text he, a floater or figure with the text flat, and the text llo world.</summary>
    /// <param name="block">The floater or figure.</param>
    /// <returns>The box.</returns>
    private static RichTextBox CreateAnchoredBox(AnchoredBlock block)
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        block.Blocks.Add(new Paragraph(new Run("flat")));
        var paragraph = new Paragraph(new Run("he"));
        paragraph.Inlines.Add(block);
        paragraph.Inlines.Add(new Run("llo world"));
        box.Document.Blocks.Add(paragraph);
        return box;
    }

    /// <summary>Selects a range of the editor.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="start">The start.</param>
    /// <param name="end">The end.</param>
    private static void Select(RichTextBox box, TextPointer start, TextPointer end) => box.Selection.Select(start, end);

    /// <summary>Pastes over a range.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="start">The first offset of the range.</param>
    /// <param name="end">The offset after the range.</param>
    private static void PasteOver(RichTextBox box, int start, int end)
    {
        box.Selection.Select(AtOffset(box, start), AtOffset(box, end));
        box.Paste();
    }

    /// <summary>Deletes a range as a text assignment does, then pastes at the single position that is left, as WPF pastes.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="start">The first offset of the range.</param>
    /// <param name="end">The offset after the range.</param>
    private static void EmptyThenPaste(RichTextBox box, int start, int end)
    {
        new TextRange(AtOffset(box, start), AtOffset(box, end)).Text = string.Empty;
        var position = AtOffset(box, start);
        box.Selection.Select(position, position);
        box.Paste();
    }

    /// <summary>Finds the position after a text of the document.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The text.</param>
    /// <returns>The position.</returns>
    private static TextPointer After(RichTextBox box, string text) => AtOffset(box, GetOffset(box, text) + text.Length);

    /// <summary>Finds the position in front of a text of the document.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The text.</param>
    /// <returns>The position.</returns>
    private static TextPointer Before(RichTextBox box, string text) => AtOffset(box, GetOffset(box, text));

    /// <summary>Finds the position at an offset of the text of the document.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="offset">The UTF-16 offset.</param>
    /// <returns>The position.</returns>
    private static TextPointer AtOffset(RichTextBox box, int offset) => DocumentTextPositions.AtTextOffset(box.Document, offset);

    /// <summary>Finds the offset of the first occurrence of a text in the text of the document.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The text.</param>
    /// <returns>The offset.</returns>
    private static int GetOffset(RichTextBox box, string text) =>
        new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text.IndexOf(text, StringComparison.Ordinal);
}
