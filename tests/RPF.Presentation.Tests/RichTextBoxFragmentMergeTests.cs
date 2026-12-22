// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Documents;
using System.Windows.Media.Imaging;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a table or a block container keeps its structure when it is pasted into the middle of a paragraph, and that a copy holds a container.</summary>
[NotInParallel]
public sealed class RichTextBoxFragmentMergeTests
{
    /// <summary>The offset where the table of the source box starts: after the text of the first paragraph and its break.</summary>
    private const int TableStart = 8;

    /// <summary>The offset after the table of the source box.</summary>
    private const int TableEnd = 22;

    /// <summary>The offset after the third character of the first paragraph.</summary>
    private const int InsideBefore = 3;

    /// <summary>The offset after the word at the start of the text that receives a paste.</summary>
    private const int AfterHello = 5;

    /// <summary>The offset after the first character of the text that receives a paste.</summary>
    private const int AfterFirstCharacter = 1;

    /// <summary>The offset after the first character of the first paragraph of the box with a container.</summary>
    private const int AfterFirstLetter = 1;

    /// <summary>The offset after the first character of the paragraph that follows the container, whose text starts at offset 7 after the space and break of the container.</summary>
    private const int AfterThirdLetter = 8;

    /// <summary>The offset after the first character of the paragraph that follows the list of a list box with a two character item.</summary>
    private const int ListCopyEnd = 5;

    /// <summary>The offset of the paragraph that follows the list of a list box with a two character item.</summary>
    private const int AfterListItem = 4;

    /// <summary>The offset after the first character of a paragraph of three characters.</summary>
    private const int AfterFirstOfPre = 1;

    /// <summary>The offset after the first character of the item that follows a paragraph of three characters.</summary>
    private const int InsideItemAfterPre = 6;

    /// <summary>The offset after the text of the first paragraph of a target of a list paste.</summary>
    private const int AfterAb = 2;

    /// <summary>The number of items of a list after another list was pasted into it.</summary>
    private const int MergedItems = 2;

    /// <summary>The number of blocks after a table is pasted between the halves of a paragraph.</summary>
    private const int BlocksAfterTablePaste = 3;

    /// <summary>The number of blocks after a container is pasted between the halves of a paragraph.</summary>
    private const int BlocksAfterContainerPaste = 3;

    /// <summary>The length in the text of a floater that holds the paragraph flat: its characters and the break that ends the paragraph.</summary>
    private const int FloaterLength = 6;

    /// <summary>The kinds of the blocks after a table was pasted between the halves of a paragraph.</summary>
    private const string ParagraphTableParagraph = "Paragraph,Table,Paragraph";

    /// <summary>The text that receives a paste after its first word.</summary>
    private const string Hello = "hello";

    /// <summary>The text that follows the first word of the text that receives a paste.</summary>
    private const string World = " world";

    /// <summary>The resolution of the bitmaps.</summary>
    private const double Dpi = 96;

    /// <summary>The bytes of the one pixel of a bitmap.</summary>
    private const int PixelBytes = 4;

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

    /// <summary>A table pasted into the middle of a paragraph stays a table between the two halves of the paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ATablePastesBetweenTheHalvesOfAParagraph()
    {
        Copy(CreateTableBox(), TableStart, TableEnd);
        var target = CreateTextBox(Hello + World);

        PasteAt(target, AfterHello);

        await Assert.That(Kinds(target)).IsEqualTo(ParagraphTableParagraph);
        await Assert.That(TextOf(target.Document.Blocks[0])).IsEqualTo(Hello);
        await Assert.That(TextOf(target.Document.Blocks[BlocksAfterTablePaste - 1])).IsEqualTo(World);
    }

    /// <summary>A copy that starts with the end of a paragraph joins the text before the paste point, and the table follows.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ATextAndATablePasteIntoTheMiddleOfAParagraph()
    {
        var source = CreateTableBox();
        var table = (Table)source.Document.Blocks[1];
        var cell = table.RowGroups[0].Rows[1].Cells[0];
        var start = DocumentTextPositions.AtTextOffset(source.Document, InsideBefore);

        // A prefix range reaching this cell now includes the whole row. Locate the character directly.
        var inside = cell.ContentStart.GetInsertionPosition(LogicalDirection.Forward).GetNextInsertionPosition(LogicalDirection.Forward)!;
        source.Selection.Select(start, inside);
        await Assert.That(source.Selection.Text).IsEqualTo("ore\r\na1\tb1\r\na2\tb2\r\n");
        source.Copy();
        var target = CreateTextBox(Hello + World);

        PasteAt(target, AfterHello);

        await Assert.That(Kinds(target)).Contains("Table");
        await Assert.That(TextOf(target.Document.Blocks[0])).IsEqualTo($"{Hello}ore");
        await Assert.That(new TextRange(target.Document.ContentStart, target.Document.ContentEnd).Text).Contains(World);
    }

    /// <summary>A table pasted at the end of the last paragraph is kept and follows the paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ATablePastesAtTheEndOfAParagraph()
    {
        Copy(CreateTableBox(), TableStart, TableEnd);
        var target = CreateTextBox(Hello);

        PasteAt(target, AfterHello);

        await Assert.That(Kinds(target)).StartsWith("Paragraph,Table");
        await Assert.That(TextOf(target.Document.Blocks[0])).IsEqualTo(Hello);
    }

    /// <summary>The copy of a range across a block container holds the container, which the package of XAML writes with its image.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ACopyAcrossABlockContainerHoldsTheContainer()
    {
        var box = CreateContainerBox(Bitmap());

        Copy(box, AfterFirstLetter, AfterThirdLetter);

        await Assert.That(Data(DataFormats.UnicodeText)).Contains("b");
        await Assert.That(Data(DataFormats.UnicodeText)).Contains("c");
        await Assert.That(Data(DataFormats.XamlPackage)).Contains("Xaml/Image1.png");
    }

    /// <summary>A copy across a block container pastes into the middle of a paragraph with the container between the halves of the paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ABlockContainerPastesBetweenTheHalvesOfAParagraph()
    {
        var box = CreateContainerBox(Bitmap());
        Copy(box, AfterFirstLetter, AfterThirdLetter);
        var target = CreateTextBox("xy");

        PasteAt(target, AfterFirstCharacter);

        await Assert.That(target.Document.Blocks.Count).IsEqualTo(BlocksAfterContainerPaste);
        await Assert.That(Kinds(target)).IsEqualTo("Paragraph,BlockUIContainer,Paragraph");
        await Assert.That(TextOf(target.Document.Blocks[0])).IsEqualTo("xb");
        await Assert.That(TextOf(target.Document.Blocks[BlocksAfterContainerPaste - 1])).IsEqualTo("cy");
        var container = (BlockUIContainer)target.Document.Blocks[1];
        await Assert.That(container.Child).IsTypeOf<Image>();
    }

    /// <summary>A container whose element is not an image is left out of the formats that cannot hold it, and the copy does not fail.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AContainerOfAnElementThatNoFormatHoldsDoesNotFailTheCopy()
    {
        var box = CreateContainerBox(new SizedChild(new(1, 1)));

        Copy(box, AfterFirstLetter, AfterThirdLetter);

        await Assert.That(Data(DataFormats.Html)).Contains("b");
        await Assert.That(Data(DataFormats.Xaml)).Contains("<Paragraph");
        await Assert.That(Data(DataFormats.Rtf)).Contains("rtf1");
    }

    /// <summary>A floater in the copied text pastes as a floater with its content, and not as plain paragraphs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AFloaterPastesAsAFloater()
    {
        var source = CreateTextBox("ab");
        var floater = new Floater();
        floater.Blocks.Add(new Paragraph(new Run("fl")));
        ((Paragraph)source.Document.Blocks[0]).Inlines.Add(floater);
        source.Selection.Select(source.Document.ContentStart, source.Document.ContentEnd);
        source.Copy();
        await Assert.That(Data(DataFormats.Xaml)).Contains("<Floater");
        var target = CreateTextBox(Hello + World);

        PasteAt(target, AfterHello);

        await Assert.That(CountInlines<Floater>(target.Document)).IsEqualTo(1);
        await Assert.That(new TextRange(target.Document.ContentStart, target.Document.ContentEnd).Text).Contains("fl");
    }

    /// <summary>A line break in the copied text pastes as a line break in the middle of a paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ALineBreakPastesAsALineBreak()
    {
        var source = CreateTextBox("ab");
        var paragraph = (Paragraph)source.Document.Blocks[0];
        paragraph.Inlines.Add(new LineBreak());
        paragraph.Inlines.Add(new Run("cd"));
        source.Selection.Select(source.Document.ContentStart, source.Document.ContentEnd);
        source.Copy();
        var target = CreateTextBox(Hello + World);

        PasteAt(target, AfterHello);

        await Assert.That(CountInlines<LineBreak>(target.Document)).IsEqualTo(1);
    }

    /// <summary>Editing text in front of a floater keeps the floater with its content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EditingInFrontOfAFloaterKeepsTheFloater()
    {
        var box = CreateTextBox("ab");
        var floater = new Floater();
        floater.Blocks.Add(new Paragraph(new Run("fl")));
        ((Paragraph)box.Document.Blocks[0]).Inlines.Add(floater);
        ((Paragraph)box.Document.Blocks[0]).Inlines.Add(new Run("cd"));

        new TextRange(DocumentTextPositions.AtTextOffset(box.Document, 0), DocumentTextPositions.AtTextOffset(box.Document, 1)).Text = "XY";

        await Assert.That(CountInlines<Floater>(box.Document)).IsEqualTo(1);
        await Assert.That(floater.Blocks.Count).IsEqualTo(1);
        await Assert.That(new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text).Contains("XYb");
    }

    /// <summary>A table pasted into a paragraph that has a floater after the paste point keeps the table and the floater, which goes with the second half.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ATablePastesIntoAParagraphWithAFloaterAfterThePastePoint()
    {
        Copy(CreateTableBox(), TableStart, TableEnd);
        var target = CreateFloaterBox(Hello + World, string.Empty);

        PasteAt(target, AfterHello);

        await Assert.That(Kinds(target)).IsEqualTo(ParagraphTableParagraph);
        await Assert.That(TextOf(target.Document.Blocks[0])).IsEqualTo(Hello);
        await Assert.That(FloaterCount((Paragraph)target.Document.Blocks[0])).IsEqualTo(0);
        await Assert.That(FloaterCount((Paragraph)target.Document.Blocks[BlocksAfterTablePaste - 1])).IsEqualTo(1);
    }

    /// <summary>A table pasted into a paragraph that has a floater before the paste point keeps the floater with the first half.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ATablePastesIntoAParagraphWithAFloaterBeforeThePastePoint()
    {
        Copy(CreateTableBox(), TableStart, TableEnd);
        var target = CreateFloaterBox("he", "llo world");

        PasteAt(target, AfterHello + FloaterLength);

        await Assert.That(Kinds(target)).IsEqualTo(ParagraphTableParagraph);
        await Assert.That(FloaterCount((Paragraph)target.Document.Blocks[0])).IsEqualTo(1);
        await Assert.That(FloaterCount((Paragraph)target.Document.Blocks[BlocksAfterTablePaste - 1])).IsEqualTo(0);
        await Assert.That(TextOf(target.Document.Blocks[BlocksAfterTablePaste - 1])).IsEqualTo(World);
    }

    /// <summary>A table pasted into the text of a floater goes between the halves of the paragraph of the floater and the floater keeps its place in the paragraph that holds it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ATablePastesIntoTheTextOfAFloater()
    {
        Copy(CreateTableBox(), TableStart, TableEnd);
        var target = CreateFloaterBox("ab", string.Empty);
        var floater = (Floater)((Paragraph)target.Document.Blocks[0]).Inlines.LastInline;

        PasteAt(target, "ab".Length + "fl".Length);

        await Assert.That(target.Document.Blocks.Count).IsEqualTo(1);
        await Assert.That(floater.Blocks.Count).IsEqualTo(BlocksAfterTablePaste);
        await Assert.That(floater.Blocks[1]).IsTypeOf<Table>();
        await Assert.That(TextOf(floater.Blocks[0])).IsEqualTo("fl");
        await Assert.That(TextOf(floater.Blocks[BlocksAfterTablePaste - 1])).IsEqualTo("at");
    }

    /// <summary>A list pasted at the start of the paragraph after a list joins that list, as ToggleBullets and paste of WPF merge the lists around the new one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AListPastesIntoTheListBeforeIt()
    {
        Copy(CreateListBox("xy", "tail"), 0, ListCopyEnd);
        var target = CreateListBox("ab", "cd");

        PasteAt(target, AfterListItem);

        await Assert.That(Kinds(target)).IsEqualTo("List,Paragraph");
        await Assert.That(((List)target.Document.Blocks.FirstBlock!).ListItems.Count).IsEqualTo(MergedItems);
    }

    /// <summary>A list pasted at the end of the paragraph before a list joins that list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AListPastesIntoTheListAfterIt()
    {
        Copy(CreateListAfterParagraphBox(), AfterFirstOfPre, InsideItemAfterPre);
        var target = CreateTextBox("ab");
        target.Document.Blocks.Add(new List(new ListItem(new Paragraph(new Run("cd")))));

        PasteAt(target, AfterAb);

        await Assert.That(Kinds(target)).IsEqualTo("Paragraph,List");
        await Assert.That(((List)target.Document.Blocks.LastBlock!).ListItems.Count).IsEqualTo(MergedItems);
    }

    /// <summary>Counts the floaters in a paragraph.</summary>
    /// <param name="paragraph">The paragraph.</param>
    /// <returns>The number of floaters among its inlines.</returns>
    private static int FloaterCount(Paragraph paragraph)
    {
        var count = 0;
        foreach (var inline in paragraph.Inlines)
        {
            count += inline is Floater ? 1 : 0;
        }

        return count;
    }

    /// <summary>Creates a box with a paragraph that holds a text, a floater with the text flat and a second text.</summary>
    /// <param name="before">The text in front of the floater.</param>
    /// <param name="after">The text after the floater.</param>
    /// <returns>The box.</returns>
    private static RichTextBox CreateFloaterBox(string before, string after)
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        var floater = new Floater();
        floater.Blocks.Add(new Paragraph(new Run("flat")));
        var paragraph = new Paragraph(new Run(before));
        paragraph.Inlines.Add(floater);
        if (after.Length > 0)
        {
            paragraph.Inlines.Add(new Run(after));
        }

        box.Document.Blocks.Add(paragraph);
        return box;
    }

    /// <summary>Counts the inlines of a type in the paragraphs of the top level of a document.</summary>
    /// <typeparam name="T">The type of inline.</typeparam>
    /// <param name="document">The document.</param>
    /// <returns>The number of inlines.</returns>
    private static int CountInlines<T>(FlowDocument document)
        where T : Inline
    {
        var count = 0;
        foreach (var block in document.Blocks)
        {
            if (block is not Paragraph paragraph)
            {
                continue;
            }

            foreach (var inline in paragraph.Inlines)
            {
                count += inline is T ? 1 : 0;
            }
        }

        return count;
    }

    /// <summary>Creates a bitmap that an image of a container shows.</summary>
    /// <returns>The bitmap.</returns>
    private static BitmapSource Bitmap() => BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, new byte[PixelBytes], PixelBytes);

    /// <summary>Creates a box with a paragraph, a table of two rows and two columns, and a paragraph.</summary>
    /// <returns>The box.</returns>
    private static RichTextBox CreateTableBox()
    {
        var box = CreateTextBox("before");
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

    /// <summary>Creates a box with a paragraph of one text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The box.</returns>
    private static RichTextBox CreateTextBox(string text)
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        box.Document.Blocks.Add(new Paragraph(new Run(text)));
        return box;
    }

    /// <summary>Creates a box with the paragraph ab, a block container and the paragraph cd.</summary>
    /// <param name="element">The element of the container.</param>
    /// <returns>The box.</returns>
    private static RichTextBox CreateContainerBox(object element)
    {
        var box = CreateTextBox("ab");
        var child = element is BitmapSource bitmap ? new Image { Source = bitmap } : (UIElement)element;
        box.Document.Blocks.Add(new BlockUIContainer(child));
        box.Document.Blocks.Add(new Paragraph(new Run("cd")));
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

    /// <summary>Puts the caret at an offset and pastes.</summary>
    /// <param name="box">The box.</param>
    /// <param name="offset">The offset of the caret.</param>
    private static void PasteAt(RichTextBox box, int offset)
    {
        var position = DocumentTextPositions.AtTextOffset(box.Document, offset);
        box.Selection.Select(position, position);
        box.Paste();
    }

    /// <summary>Creates a box with the paragraph pre, a list of the item xy and the paragraph post.</summary>
    /// <returns>The box.</returns>
    private static RichTextBox CreateListAfterParagraphBox()
    {
        var box = CreateTextBox("pre");
        box.Document.Blocks.Add(new List(new ListItem(new Paragraph(new Run("xy")))));
        box.Document.Blocks.Add(new Paragraph(new Run("post")));
        return box;
    }

    /// <summary>Creates a box with a list of one item and a paragraph after it.</summary>
    /// <param name="item">The text of the item.</param>
    /// <param name="after">The text of the paragraph.</param>
    /// <returns>The box.</returns>
    private static RichTextBox CreateListBox(string item, string after)
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        box.Document.Blocks.Add(new List(new ListItem(new Paragraph(new Run(item)))));
        box.Document.Blocks.Add(new Paragraph(new Run(after)));
        return box;
    }

    /// <summary>Lists the type names of the top level blocks of a box.</summary>
    /// <param name="box">The box.</param>
    /// <returns>The names, separated by commas.</returns>
    private static string Kinds(RichTextBox box)
    {
        var kinds = new List<string>();
        foreach (var block in box.Document.Blocks)
        {
            kinds.Add(block.GetType().Name);
        }

        return string.Join(",", kinds);
    }

    /// <summary>Gets the text of a block.</summary>
    /// <param name="block">The block.</param>
    /// <returns>The text.</returns>
    private static string TextOf(Block block) => new TextRange(block.ContentStart, block.ContentEnd).Text;

    /// <summary>Gets a text representation from the clipboard.</summary>
    /// <param name="format">The format.</param>
    /// <returns>The text.</returns>
    private static string Data(string format) => Clipboard.GetDataObject().GetData(format, false) switch
    {
        string text => text,
        byte[] bytes => Encoding.Latin1.GetString(bytes),
        MemoryStream stream => Encoding.Latin1.GetString(stream.ToArray()),
        _ => string.Empty,
    };
}
