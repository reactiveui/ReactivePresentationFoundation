// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Documents;
using System.Windows.Media;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Builds random flow documents and applies random edits to them, for the tests that compare an incremental pagination with a full one. The numbers are deterministic for a seed.</summary>
internal static class FlowRandomDocuments
{
    /// <summary>The number of random blocks that a document starts with.</summary>
    internal const int StartBlocks = 18;

    /// <summary>The number of letters of the alphabet.</summary>
    private const int Alphabet = 26;

    /// <summary>The largest number of words of a random text.</summary>
    private const int MostWords = 8;

    /// <summary>The largest number of letters of a word of a random text.</summary>
    private const int MostLetters = 9;

    /// <summary>The number of kinds of random blocks.</summary>
    private const int BlockKinds = 8;

    /// <summary>The kind of the random block that is a section.</summary>
    private const int SectionKind = 0;

    /// <summary>The kind of the random block that is a list.</summary>
    private const int ListKind = 1;

    /// <summary>The kind of the random block that is a table.</summary>
    private const int TableKind = 2;

    /// <summary>The kind of the random block that is a paragraph with a floater.</summary>
    private const int FloaterKind = 3;

    /// <summary>The largest number of children of a random section, list or table.</summary>
    private const int MostChildren = 4;

    /// <summary>The width of the floaters of the random documents.</summary>
    private const double FloaterWidth = 40;

    /// <summary>The width of the columns of the random tables.</summary>
    private const double CellWidth = 50;

    /// <summary>The smallest number of blocks that a random removal leaves.</summary>
    private const int FewestBlocks = 4;

    /// <summary>The chance, as one in this number, that a paragraph has a margin.</summary>
    private const int MarginChance = 4;

    /// <summary>The chance, as one in this number, that a paragraph keeps its lines together or with the next paragraph.</summary>
    private const int KeepChance = 10;

    /// <summary>The chance, as one in this number, that a paragraph starts a page.</summary>
    private const int BreakChance = 16;

    /// <summary>The chance, as one in this number, that a paragraph has a bold span.</summary>
    private const int SpanChance = 8;

    /// <summary>The larger font size of the edits.</summary>
    private const double LargerFont = FontSize + 2;

    /// <summary>The edits, one for each kind.</summary>
    private static readonly Action<FlowDocument, EditRandom, int>[] Edits =
    [
        ChangeText,
        ChangeText,
        InsertBlock,
        RemoveBlock,
        static (document, random, _) => ChangeMargin(document, random),
        static (document, random, _) => ChangeKeeps(document, random),
        AppendInline,
        static (document, random, _) => ChangeFont(document, random),
        AppendBlock,
        static (document, random, _) => ChangeAlignment(document, random),
    ];

    /// <summary>Gets the number of kinds of edits.</summary>
    internal static int EditKindCount => Edits.Length;

    /// <summary>Creates a random document of the start blocks.</summary>
    /// <param name="random">The random numbers.</param>
    /// <returns>The document.</returns>
    internal static FlowDocument Create(EditRandom random)
    {
        var document = Document();
        for (var index = 0; index < StartBlocks; index++)
        {
            document.Blocks.Add(RandomBlock(random, index));
        }

        return document;
    }

    /// <summary>Applies one random edit to a document.</summary>
    /// <param name="document">The document.</param>
    /// <param name="random">The random numbers.</param>
    /// <param name="serial">The number that selects the letter of new text.</param>
    /// <returns>The number of the kind of edit.</returns>
    internal static int Edit(FlowDocument document, EditRandom random, int serial)
    {
        var kind = random.Next(Edits.Length);
        Edits[kind](document, random, serial);
        return kind;
    }

    /// <summary>Gets a top level block of a document.</summary>
    /// <param name="document">The document.</param>
    /// <param name="index">The zero based index.</param>
    /// <returns>The block.</returns>
    internal static Block BlockAt(FlowDocument document, int index)
    {
        var current = 0;
        foreach (var block in document.Blocks)
        {
            if (current == index)
            {
                return block;
            }

            current++;
        }

        throw new ArgumentOutOfRangeException(nameof(index));
    }

    /// <summary>Replaces the text of the first run of a top level paragraph.</summary>
    /// <param name="document">The document.</param>
    /// <param name="index">The index of the paragraph.</param>
    /// <param name="text">The new text.</param>
    internal static void SetText(FlowDocument document, int index, string text) => FirstRun((Paragraph)BlockAt(document, index))!.Text = text;

    /// <summary>Changes the text of a random paragraph.</summary>
    /// <param name="document">The document.</param>
    /// <param name="random">The random numbers.</param>
    /// <param name="serial">The number that selects the letter of new text.</param>
    private static void ChangeText(FlowDocument document, EditRandom random, int serial)
    {
        var target = RandomParagraphOf(document, random);
        if (FirstRun(target) is { } run)
        {
            run.Text = RandomText(random, serial);
            return;
        }

        target.Inlines.Add(new Run(RandomText(random, serial)));
    }

    /// <summary>Inserts a random block before a random block.</summary>
    /// <param name="document">The document.</param>
    /// <param name="random">The random numbers.</param>
    /// <param name="serial">The number that selects the letter of new text.</param>
    private static void InsertBlock(FlowDocument document, EditRandom random, int serial) =>
        document.Blocks.InsertBefore(RandomTopBlock(document, random), RandomBlock(random, serial));

    /// <summary>Removes a random block when enough blocks remain, otherwise appends one.</summary>
    /// <param name="document">The document.</param>
    /// <param name="random">The random numbers.</param>
    /// <param name="serial">The number that selects the letter of new text.</param>
    private static void RemoveBlock(FlowDocument document, EditRandom random, int serial)
    {
        if (document.Blocks.Count > FewestBlocks)
        {
            _ = document.Blocks.Remove(RandomTopBlock(document, random));
            return;
        }

        AppendBlock(document, random, serial);
    }

    /// <summary>Gives a random block a margin.</summary>
    /// <param name="document">The document.</param>
    /// <param name="random">The random numbers.</param>
    private static void ChangeMargin(FlowDocument document, EditRandom random) =>
        RandomTopBlock(document, random).Margin = new(0, random.Flip() ? FontSize : 0, 0, random.Flip() ? HalfLine : 0);

    /// <summary>Changes the keep and break settings of a random paragraph.</summary>
    /// <param name="document">The document.</param>
    /// <param name="random">The random numbers.</param>
    private static void ChangeKeeps(FlowDocument document, EditRandom random)
    {
        var target = RandomParagraphOf(document, random);
        target.KeepTogether = !target.KeepTogether;
        target.KeepWithNext = random.Flip();
        target.BreakPageBefore = random.Chance(MarginChance);
    }

    /// <summary>Appends a run to a random paragraph.</summary>
    /// <param name="document">The document.</param>
    /// <param name="random">The random numbers.</param>
    /// <param name="serial">The number that selects the letter of new text.</param>
    private static void AppendInline(FlowDocument document, EditRandom random, int serial) =>
        RandomParagraphOf(document, random).Inlines.Add(new Run($" {RandomText(random, serial)}"));

    /// <summary>Changes the foreground and font size of a random paragraph.</summary>
    /// <param name="document">The document.</param>
    /// <param name="random">The random numbers.</param>
    private static void ChangeFont(FlowDocument document, EditRandom random)
    {
        var target = RandomParagraphOf(document, random);
        target.Foreground = random.Flip() ? Brushes.Red : Brushes.Blue;
        target.FontSize = random.Flip() ? FontSize : LargerFont;
    }

    /// <summary>Appends a random block at the end of the document.</summary>
    /// <param name="document">The document.</param>
    /// <param name="random">The random numbers.</param>
    /// <param name="serial">The number that selects the letter of new text.</param>
    private static void AppendBlock(FlowDocument document, EditRandom random, int serial) => document.Blocks.Add(RandomBlock(random, serial));

    /// <summary>Changes the text alignment of the document.</summary>
    /// <param name="document">The document.</param>
    /// <param name="random">The random numbers.</param>
    private static void ChangeAlignment(FlowDocument document, EditRandom random) =>
        document.TextAlignment = random.Flip() ? TextAlignment.Left : TextAlignment.Center;

    /// <summary>Gets a random top level block.</summary>
    /// <param name="document">The document.</param>
    /// <param name="random">The random numbers.</param>
    /// <returns>The block.</returns>
    private static Block RandomTopBlock(FlowDocument document, EditRandom random) => BlockAt(document, random.Next(document.Blocks.Count));

    /// <summary>Gets a random paragraph of the document, also one inside a section, list or table.</summary>
    /// <param name="document">The document.</param>
    /// <param name="random">The random numbers.</param>
    /// <returns>The paragraph.</returns>
    private static Paragraph RandomParagraphOf(FlowDocument document, EditRandom random)
    {
        var paragraphs = new List<Paragraph>();
        foreach (var block in document.Blocks)
        {
            Collect(block, paragraphs);
        }

        return paragraphs[random.Next(paragraphs.Count)];
    }

    /// <summary>Gets the first run of a paragraph.</summary>
    /// <param name="paragraph">The paragraph.</param>
    /// <returns>The run, or <see langword="null"/> when the first inlines are no run.</returns>
    private static Run? FirstRun(Paragraph paragraph)
    {
        foreach (var inline in paragraph.Inlines)
        {
            if (inline is Run run)
            {
                return run;
            }
        }

        return null;
    }

    /// <summary>Collects the paragraphs of a block, also those of sections, lists and tables.</summary>
    /// <param name="block">The block.</param>
    /// <param name="paragraphs">The list that receives the paragraphs.</param>
    private static void Collect(Block block, List<Paragraph> paragraphs)
    {
        if (block is Paragraph paragraph)
        {
            paragraphs.Add(paragraph);
        }
        else if (block is Section section)
        {
            CollectAll(section.Blocks, paragraphs);
        }
        else if (block is List list)
        {
            foreach (var item in list.ListItems)
            {
                CollectAll(item.Blocks, paragraphs);
            }
        }
        else if (block is Table table)
        {
            CollectTable(table, paragraphs);
        }
    }

    /// <summary>Collects the paragraphs of the cells of a table.</summary>
    /// <param name="table">The table.</param>
    /// <param name="paragraphs">The list that receives the paragraphs.</param>
    private static void CollectTable(Table table, List<Paragraph> paragraphs)
    {
        foreach (var group in table.RowGroups)
        {
            foreach (var row in group.Rows)
            {
                foreach (var cell in row.Cells)
                {
                    CollectAll(cell.Blocks, paragraphs);
                }
            }
        }
    }

    /// <summary>Collects the paragraphs of a collection of blocks.</summary>
    /// <param name="blocks">The blocks.</param>
    /// <param name="paragraphs">The list that receives the paragraphs.</param>
    private static void CollectAll(BlockCollection blocks, List<Paragraph> paragraphs)
    {
        foreach (var block in blocks)
        {
            Collect(block, paragraphs);
        }
    }

    /// <summary>Makes a random text of words of letters, which wraps at the ten characters of a line.</summary>
    /// <param name="random">The random numbers.</param>
    /// <param name="serial">The number that selects the letter of the text.</param>
    /// <returns>The text.</returns>
    private static string RandomText(EditRandom random, int serial)
    {
        var letter = (char)('a' + (serial % Alphabet));
        var builder = new StringBuilder();
        var words = random.Next(1, MostWords);
        for (var word = 0; word < words; word++)
        {
            if (word > 0)
            {
                _ = builder.Append(' ');
            }

            _ = builder.Append(letter, random.Next(1, MostLetters));
        }

        return builder.ToString();
    }

    /// <summary>Makes a paragraph of a random text with random keep, break and margin settings.</summary>
    /// <param name="random">The random numbers.</param>
    /// <param name="serial">The number that selects the letter of the text.</param>
    /// <returns>The paragraph.</returns>
    private static Paragraph RandomParagraph(EditRandom random, int serial)
    {
        var paragraph = TextParagraph(RandomText(random, serial));
        if (random.Chance(MarginChance))
        {
            paragraph.Margin = new(0, random.Flip() ? HalfLine : 0, 0, random.Flip() ? HalfLine : 0);
        }

        paragraph.KeepTogether = random.Chance(KeepChance);
        paragraph.KeepWithNext = random.Chance(KeepChance);
        paragraph.BreakPageBefore = random.Chance(BreakChance);
        if (random.Chance(SpanChance))
        {
            paragraph.Inlines.Add(new Bold(new Run(RandomText(random, serial + 1))));
        }

        return paragraph;
    }

    /// <summary>Makes a random block: a paragraph, a section, a list, a table or a paragraph with a floater.</summary>
    /// <param name="random">The random numbers.</param>
    /// <param name="serial">The number that selects the letter of the text.</param>
    /// <returns>The block.</returns>
    private static Block RandomBlock(EditRandom random, int serial)
    {
        var kind = random.Next(BlockKinds);
        return kind switch
        {
            SectionKind => RandomSection(random, serial),
            ListKind => RandomList(random, serial),
            TableKind => RandomTable(random, serial),
            FloaterKind => RandomFloater(random, serial),
            _ => RandomParagraph(random, serial),
        };
    }

    /// <summary>Makes a section of random paragraphs.</summary>
    /// <param name="random">The random numbers.</param>
    /// <param name="serial">The number that selects the letter of the text.</param>
    /// <returns>The section.</returns>
    private static Section RandomSection(EditRandom random, int serial)
    {
        var section = new Section { Margin = new(0, HalfLine, 0, 0) };
        for (var index = random.Next(1, MostChildren); index > 0; index--)
        {
            section.Blocks.Add(RandomParagraph(random, serial));
        }

        return section;
    }

    /// <summary>Makes a list of random paragraphs.</summary>
    /// <param name="random">The random numbers.</param>
    /// <param name="serial">The number that selects the letter of the text.</param>
    /// <returns>The list.</returns>
    private static List RandomList(EditRandom random, int serial)
    {
        var list = new List();
        for (var index = random.Next(1, MostChildren); index > 0; index--)
        {
            list.ListItems.Add(new(RandomParagraph(random, serial)));
        }

        return list;
    }

    /// <summary>Makes a table of two columns and random rows.</summary>
    /// <param name="random">The random numbers.</param>
    /// <param name="serial">The number that selects the letter of the text.</param>
    /// <returns>The table.</returns>
    private static Table RandomTable(EditRandom random, int serial)
    {
        var table = new Table { Margin = default };
        table.Columns.Add(new() { Width = new(CellWidth) });
        table.Columns.Add(new() { Width = new(CellWidth) });
        var rows = new TableRowGroup();
        for (var index = random.Next(1, MostChildren); index > 0; index--)
        {
            var row = new TableRow();
            row.Cells.Add(new(TextParagraph(RandomText(random, serial))));
            row.Cells.Add(new(TextParagraph(RandomText(random, serial + 1))));
            rows.Rows.Add(row);
        }

        table.RowGroups.Add(rows);
        return table;
    }

    /// <summary>Makes a paragraph that holds a floater and a text.</summary>
    /// <param name="random">The random numbers.</param>
    /// <param name="serial">The number that selects the letter of the text.</param>
    /// <returns>The paragraph.</returns>
    private static Paragraph RandomFloater(EditRandom random, int serial)
    {
        var floater = new Floater
        {
            Width = FloaterWidth,
            HorizontalAlignment = random.Flip() ? HorizontalAlignment.Left : HorizontalAlignment.Right,
        };
        floater.Blocks.Add(TextParagraph(RandomText(random, serial + 1)));
        var anchor = new Paragraph { Margin = default };
        anchor.Inlines.Add(floater);
        anchor.Inlines.Add(new Run(RandomText(random, serial)));
        return anchor;
    }
}
