// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Documents;
using static RPF.Presentation.Tests.RichTextBoxEditScript;
using static RPF.Presentation.Tests.RichTextBoxKeystrokeScenarios;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies that an edit that changes the height of a paragraph (a keystroke that wraps a line, Enter, a join of two paragraphs) costs what the edited blocks cost,
/// and that the layout that is kept shows exactly what a layout that is built from nothing shows when the metrics of the font are not exact binary fractions.
/// </summary>
[NotInParallel]
public sealed class RichTextBoxHeightEditTests
{
    /// <summary>The divisor that finds the middle of a range.</summary>
    private const int Halves = 2;

    /// <summary>The script of the Enter key.</summary>
    private const string Enter = "key Return";

    /// <summary>The number of paragraphs of a short document.</summary>
    private const int ShortDocument = 100;

    /// <summary>The number of paragraphs of a long document.</summary>
    private const int LongDocument = 400;

    /// <summary>The number of edits that the cost is measured over.</summary>
    private const int Edits = 4;

    /// <summary>The number of top level blocks that an edit may lay out: the replaced ones and the ones that the layout resumes in front of and behind them.</summary>
    private const int EditedBlockBudget = 6;

    /// <summary>The width of the editors, which holds a paragraph of the sample documents on one line.</summary>
    private const double ViewWidth = 400;

    /// <summary>The width of the editors of the documents whose metrics are rough.</summary>
    private const double RoughWidth = 300;

    /// <summary>The font size of the documents whose metrics are rough, whose line height of 1.4 times the size is no exact binary fraction.</summary>
    private const double RoughFontSize = 11.3;

    /// <summary>The number of paragraphs that the documents with rough metrics start with.</summary>
    private const int RoughParagraphs = 30;

    /// <summary>The index of the block that the mixed document makes a table.</summary>
    private const int TableIndex = 18;

    /// <summary>The index at which the document with a floater takes its paragraph.</summary>
    private const int FloaterIndex = 2;

    /// <summary>The width of the floater.</summary>
    private const double FloaterWidth = 60;

    /// <summary>The text of every paragraph of the sample documents.</summary>
    private const string Line = "Pump operating normally";

    /// <summary>The number of characters that are typed one by one to make a paragraph wrap.</summary>
    private const int WrapKeystrokes = 40;

    /// <summary>The names of the documents of the equivalence tests.</summary>
    private static readonly string[] Documents = ["plain", "table-tail", "list-tail", "floater-head", "mixed-middle"];

    /// <summary>The steps of the equivalence tests, which make edits that change heights and the number of lines and blocks.</summary>
    private static readonly (string Name, string Script)[] Steps =
    [
        ("type-until-wrap", "wrap 6 40 a"),
        ("enter-end", "end 12 Return"),
        ("enter-inside", "at 15 5 Return"),
        ("enter-first", "at 0 0 Return"),
        ("enter-last", "end last Return"),
        ("delete-join", "end 8 Delete"),
        ("backspace-join", "at 9 0 Back"),
        ("backspace-last", "at last 0 Back"),
        ("delete-across", "select 3 2 6 3;key Delete"),
        ("type-over", "select 2 1 4 2;type Q"),
        ("type-wrap-again", "wrap 20 30 b"),
        ("backspace-unwrap", "backs 30"),
        ("undo", "undo"),
        ("undo-again", "undo"),
        ("redo", "redo"),
    ];

    /// <summary>The texts of the paragraphs of the rough documents, which repeat so that some lines wrap and some are empty.</summary>
    private static readonly string[] RoughTexts =
    [
        string.Empty,
        "Short {0}",
        "Paragraph {0} that is long enough to wrap around once in the narrow editor of the test",
        "Medium {0} paragraph of words",
        "Averyveryverylongwordwithoutanyspaces{0}thatcannotbreakatall",
        "Another {0} paragraph that has a lot of words in it and wraps over three lines because it is so long in this editor",
        Line,
    ];

    /// <summary>The texts of the cells of the table.</summary>
    private static readonly string[][] TableTexts = [["r0c0 text", "r0c1"], ["r1c0 text", "r1c1 has a longer text that wraps in its cell"]];

    /// <summary>The texts of the items of the list.</summary>
    private static readonly string[] ListTexts = ["First item", "Second item which is long enough to wrap in the editor of the test", "Third"];

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Gets the names of the documents.</summary>
    /// <returns>The names.</returns>
    public static IEnumerable<string> DocumentNames() => Documents;

    /// <summary>Installs deterministic character measurement.</summary>
    [Before(Test)]
    public void BeforeTest() => _previousMeasurer = TextServices.Measurer;

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Enter at the end of a paragraph lays out the two blocks that it makes of the paragraph, in a short and in a long document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task EnterAtTheEndLaysOutOnlyTheEditedBlocks() => AssertEditsStayLocal(Enter);

    /// <summary>Enter inside the text of a paragraph lays out the two blocks that it makes of the paragraph, in a short and in a long document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task EnterInsideTheTextLaysOutOnlyTheEditedBlocks() => AssertEditsStayLocal("at middle 11 Return");

    /// <summary>Delete at the end of a paragraph joins it with the next one and lays out only the joined block, in a short and in a long document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task DeleteJoinLaysOutOnlyTheEditedBlocks() => AssertEditsStayLocal("end middle Delete");

    /// <summary>Backspace at the start of a paragraph joins it with the one before it and lays out only the joined block, in a short and in a long document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task BackspaceJoinLaysOutOnlyTheEditedBlocks() => AssertEditsStayLocal("at middle 0 Back");

    /// <summary>The keystroke that wraps a line lays out only the edited block, in a short and in a long document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrappingAKeystrokeLaysOutOnlyTheEditedBlock()
    {
        TextServices.Measurer = new FlowLayoutTestSupport.CharacterMeasurer();
        var shortBlocks = MostBlocksWhileWrapping(ShortDocument, out var shortWrapped);
        var longBlocks = MostBlocksWhileWrapping(LongDocument, out var longWrapped);

        await Assert.That(shortWrapped).IsTrue();
        await Assert.That(longWrapped).IsTrue();
        await Assert.That(shortBlocks).IsLessThanOrEqualTo(EditedBlockBudget);
        await Assert.That(longBlocks).IsLessThanOrEqualTo(EditedBlockBudget);
    }

    /// <summary>Every edit that changes the height brings the layout from before it up to date instead of building a layout.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryHeightChangingEditBringsTheLayoutUpToDate()
    {
        TextServices.Measurer = new FlowLayoutTestSupport.CharacterMeasurer();
        var box = CreateBox(LongDocument, Line, ViewWidth);
        Perform(box, Enter, ViewWidth);
        var before = FlowInternals.UpdatedLayoutCount;
        for (var index = 0; index < Edits; index++)
        {
            Perform(box, Enter, ViewWidth);
        }

        await Assert.That(FlowInternals.UpdatedLayoutCount - before).IsGreaterThanOrEqualTo(Edits);
    }

    /// <summary>After every step the kept layout equals the one that is built from nothing, with a font whose metrics are not exact binary fractions.</summary>
    /// <param name="name">The name of the document.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(DocumentNames))]
    public async Task EveryStepShowsTheSameLayoutAsALayoutBuiltFromNothing(string name)
    {
        TextServices.Measurer = new RoughMeasurer();
        var box = CreateRoughBox(name);
        var differences = new List<string>();
        var stepNumber = 0;
        foreach (var (stepName, script) in Steps)
        {
            Perform(box, script, RoughWidth);
            stepNumber++;
            var kept = Describe(box);
            var keptOffsets = (box.VerticalOffset, box.HorizontalOffset);
            box.InvalidateMeasure();
            LayOut(box, RoughWidth);
            var fresh = Describe(box);
            var freshOffsets = (box.VerticalOffset, box.HorizontalOffset);
            if (kept != fresh || keptOffsets != freshOffsets)
            {
                differences.Add(string.Create(CultureInfo.InvariantCulture, $"{name} step {stepNumber} {stepName}: kept {kept} {keptOffsets}, fresh {fresh} {freshOffsets}"));
            }
        }

        await Assert.That(differences.Count).IsEqualTo(0);
    }

    /// <summary>Checks that the edit lays out few blocks in a short and in a long document.</summary>
    /// <param name="script">The edit; the word <c>middle</c> stands for the index of the middle paragraph.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertEditsStayLocal(string script)
    {
        TextServices.Measurer = new FlowLayoutTestSupport.CharacterMeasurer();
        var shortBlocks = MostBlocksPerEdit(ShortDocument, script);
        var longBlocks = MostBlocksPerEdit(LongDocument, script);

        await Assert.That(shortBlocks).IsLessThanOrEqualTo(EditedBlockBudget);
        await Assert.That(longBlocks).IsLessThanOrEqualTo(EditedBlockBudget);
    }

    /// <summary>Creates a laid out editor of one of the documents with rough metrics.</summary>
    /// <param name="name">The name of the document.</param>
    /// <returns>The editor.</returns>
    private static RichTextBox CreateRoughBox(string name)
    {
        var box = CreateEmptyBox(RoughFontSize);
        foreach (var block in CreateRoughBlocks(name))
        {
            box.Document.Blocks.Add(block);
        }

        box.ClearUndo();
        LayOut(box, RoughWidth);
        Perform(box, "place 0 0", RoughWidth);
        return box;
    }

    /// <summary>Creates the paragraphs of a sample document: short, wrapping and empty ones, with other blocks in places that decide what the layout can keep.</summary>
    /// <param name="name">The name of the document.</param>
    /// <returns>The blocks.</returns>
    private static List<Block> CreateRoughBlocks(string name)
    {
        var blocks = new List<Block>();
        for (var index = 0; index < RoughParagraphs; index++)
        {
            blocks.Add(name == "mixed-middle" && index == TableIndex ? CreateTable() : RoughParagraph(index));
        }

        if (name == "table-tail")
        {
            blocks.Add(CreateTable());
            blocks.Add(RoughParagraph(blocks.Count));
        }
        else if (name == "list-tail")
        {
            blocks.Add(CreateList());
        }
        else if (name == "floater-head")
        {
            blocks.Insert(FloaterIndex, CreateFloaterParagraph());
        }

        return blocks;
    }

    /// <summary>Creates a paragraph whose length depends on its index, so that some lines wrap and some are empty.</summary>
    /// <param name="index">The index of the paragraph.</param>
    /// <returns>The paragraph.</returns>
    private static Paragraph RoughParagraph(int index)
    {
        var text = string.Format(CultureInfo.InvariantCulture, RoughTexts[index % RoughTexts.Length], index);
        return text.Length == 0 ? new() : new(new Run(text));
    }

    /// <summary>Creates a table of two rows.</summary>
    /// <returns>The table.</returns>
    private static Table CreateTable()
    {
        var table = new Table();
        table.Columns.Add(new());
        table.Columns.Add(new());
        var group = new TableRowGroup();
        foreach (var cells in TableTexts)
        {
            var tableRow = new TableRow();
            foreach (var text in cells)
            {
                tableRow.Cells.Add(new(new Paragraph(new Run(text))));
            }

            group.Rows.Add(tableRow);
        }

        table.RowGroups.Add(group);
        return table;
    }

    /// <summary>Creates a list of three items.</summary>
    /// <returns>The list.</returns>
    private static List CreateList()
    {
        var list = new List { MarkerStyle = TextMarkerStyle.Decimal };
        foreach (var text in ListTexts)
        {
            list.ListItems.Add(new(new Paragraph(new Run(text))));
        }

        return list;
    }

    /// <summary>Creates a paragraph that holds a floater and a text that flows around it.</summary>
    /// <returns>The paragraph.</returns>
    private static Paragraph CreateFloaterParagraph()
    {
        var floater = new Floater { Width = FloaterWidth, HorizontalAlignment = HorizontalAlignment.Left };
        floater.Blocks.Add(new Paragraph(new Run("flo one")));
        floater.Blocks.Add(new Paragraph(new Run("flo two")));
        var paragraph = new Paragraph();
        paragraph.Inlines.Add(floater);
        paragraph.Inlines.Add(new Run("The text that follows the floater and flows around it over many lines of the editor of the test"));
        return paragraph;
    }

    /// <summary>Measures the most top level blocks that an edit and the layout after it lay out.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <param name="script">The edit; the word <c>middle</c> stands for the index of the middle paragraph.</param>
    /// <returns>The blocks for the edit that laid out the most.</returns>
    private static long MostBlocksPerEdit(int paragraphs, string script)
    {
        var box = CreateBox(paragraphs, Line, ViewWidth);
        var edit = script.Replace("middle", (paragraphs / Halves).ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Perform(box, edit, ViewWidth);
        var most = 0L;
        for (var index = 0; index < Edits; index++)
        {
            var before = FlowInternals.LaidOutBlockCount;
            Perform(box, edit, ViewWidth);
            most = Math.Max(most, FlowInternals.LaidOutBlockCount - before);
        }

        return most;
    }

    /// <summary>Types characters at the end of the middle paragraph until it wraps, and measures the blocks that a keystroke and the layout after it lay out.</summary>
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <param name="wrapped">Receives whether the paragraph became taller while the characters were typed.</param>
    /// <returns>The blocks for the keystroke that laid out the most.</returns>
    private static long MostBlocksWhileWrapping(int paragraphs, out bool wrapped)
    {
        var box = CreateBox(paragraphs, Line, ViewWidth);
        Perform(box, "type x", ViewWidth);
        var height = box.ExtentHeight;
        var most = 0L;
        for (var index = 0; index < WrapKeystrokes; index++)
        {
            var before = FlowInternals.LaidOutBlockCount;
            Perform(box, "type x", ViewWidth);
            most = Math.Max(most, FlowInternals.LaidOutBlockCount - before);
        }

        wrapped = box.ExtentHeight > height;
        return most;
    }

    /// <summary>Measures characters with widths and heights that are no exact binary fractions, independently of installed fonts.</summary>
    private sealed class RoughMeasurer : ITextMeasurer
    {
        /// <summary>The share of the font size that a character is wide.</summary>
        private const double Share = 0.5137;

        /// <summary>The share of the font size that a line is tall.</summary>
        private const double Height = 1.0371;

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize * Share, fontSize * Height);
    }
}
