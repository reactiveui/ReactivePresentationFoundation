// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Builds the documents and runs the edits whose text change notifications the tests of typing pin, and describes what an edit published.</summary>
internal static partial class RichTextBoxTypingScenarios
{
    /// <summary>The number of rows and of columns of the sample table.</summary>
    private const int TableSize = 2;

    /// <summary>Creates an editor with one of the sample documents, with undo enabled.</summary>
    /// <param name="name">The name of the document.</param>
    /// <returns>The editor.</returns>
    internal static RichTextBox Create(string name)
    {
        var box = new RichTextBox { IsUndoEnabled = true };
        box.Document.Blocks.Clear();
        foreach (var block in CreateBlocks(name))
        {
            box.Document.Blocks.Add(block);
        }

        box.ClearUndo();
        return box;
    }

    /// <summary>Gets every paragraph of the document of an editor in document order, including the ones in lists and tables.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The paragraphs.</returns>
    internal static List<Paragraph> Paragraphs(RichTextBox box)
    {
        var paragraphs = new List<Paragraph>();
        Collect(box.Document.Blocks, paragraphs);
        return paragraphs;
    }

    /// <summary>Puts the caret in a paragraph after a number of characters.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="paragraph">The index of the paragraph.</param>
    /// <param name="column">The number of characters in front of the caret.</param>
    internal static void Place(RichTextBox box, int paragraph, int column)
    {
        var position = Caret(box, paragraph, column);
        box.Selection.Select(position, position);
    }

    /// <summary>Selects text inside the document.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="firstParagraph">The index of the paragraph the selection starts in.</param>
    /// <param name="firstColumn">The number of characters in front of the start.</param>
    /// <param name="lastParagraph">The index of the paragraph the selection ends in.</param>
    /// <param name="lastColumn">The number of characters in front of the end.</param>
    internal static void Select(RichTextBox box, int firstParagraph, int firstColumn, int lastParagraph, int lastColumn) =>
        box.Selection.Select(Caret(box, firstParagraph, firstColumn), Caret(box, lastParagraph, lastColumn));

    /// <summary>Types text as the text input of a keyboard.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The text.</param>
    internal static void Type(RichTextBox box, string text) =>
        box.RaiseEvent(new TextCompositionEventArgs(text) { RoutedEvent = UIElement.TextInputEvent });

    /// <summary>Presses a key.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="key">The key.</param>
    internal static void Press(RichTextBox box, Key key) => box.RaiseEvent(new KeyEventArgs(key) { RoutedEvent = UIElement.KeyDownEvent });

    /// <summary>Runs an action and describes what the editor published for it: the text changes of every notification, the text and the selection.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="action">The action.</param>
    /// <returns>The description.</returns>
    internal static string Observe(RichTextBox box, Action action)
    {
        var builder = new StringBuilder();
        TextChangedEventHandler handler = (_, args) => AppendNotification(builder, args);
        box.TextChanged += handler;
        try
        {
            action();
        }
        finally
        {
            box.TextChanged -= handler;
        }

        var selection = $"{Offset(box, box.Selection.Start)}-{Offset(box, box.Selection.End)}";
        return $"{builder} text={Escape(PlainText(box))} sel={selection}";
    }

    /// <summary>Gets the text of the document.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The text.</returns>
    internal static string PlainText(RichTextBox box) => new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text;

    /// <summary>Describes the runs and the paragraphs of a document, which shows which of them an edit kept.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The description.</returns>
    internal static string Structure(RichTextBox box)
    {
        var builder = new StringBuilder();
        foreach (var paragraph in Paragraphs(box))
        {
            _ = builder.Append("p(");
            DescribeInlines(builder, paragraph.Inlines);
            _ = builder.Append(')');
        }

        return builder.ToString();
    }

    /// <summary>Gets the number of characters of the document in front of a position.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="position">The position.</param>
    /// <returns>The offset in the text of the document.</returns>
    internal static int Offset(RichTextBox box, TextPointer position) => new TextRange(box.Document.ContentStart, position).Text.Length;

    /// <summary>Gets the position after a number of characters of a paragraph.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="paragraph">The index of the paragraph.</param>
    /// <param name="column">The number of characters in front of the position.</param>
    /// <returns>The insertion position.</returns>
    internal static TextPointer Caret(RichTextBox box, int paragraph, int column)
    {
        var position = Paragraphs(box)[paragraph].ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        for (var index = 0; index < column; index++)
        {
            position = position.GetNextInsertionPosition(LogicalDirection.Forward)!;
        }

        return position;
    }

    /// <summary>Appends the text changes of a notification.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="args">The notification.</param>
    private static void AppendNotification(StringBuilder builder, TextChangedEventArgs args)
    {
        _ = builder.Append(args.UndoAction == UndoAction.None ? '<' : '[').Append(args.UndoAction).Append(':');
        foreach (var change in args.Changes)
        {
            _ = builder.Append(CultureInfo.InvariantCulture, $"({change.Offset},+{change.AddedLength},-{change.RemovedLength})");
        }

        _ = builder.Append(']');
    }

    /// <summary>Makes control characters visible.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The escaped text.</returns>
    private static string Escape(string text) => text.Replace("\r", "\\r", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);

    /// <summary>Creates the blocks of a sample document.</summary>
    /// <param name="name">The name of the document.</param>
    /// <returns>The blocks.</returns>
    private static Block[] CreateBlocks(string name) => name switch
    {
        "plain" => [Para(new Run("Alpha")), Para(new Run("Bravo")), Para(new Run("Charlie"))],
        "formatted" =>
        [
            Para(new Run("Normal "), new Bold(new Run("bold")), new Run(" tail")),
            Para(new Run("aa") { FontWeight = FontWeights.Bold }, new Run("bb"), new Run("cc") { FontStyle = FontStyles.Italic }),
            Para(new Run("last")),
        ],
        "list" => [Para(new Run("before")), CreateList(), Para(new Run("after"))],
        "table" => [Para(new Run("before")), CreateTable(), Para(new Run("after"))],
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    /// <summary>Creates a paragraph of inlines.</summary>
    /// <param name="inlines">The inlines.</param>
    /// <returns>The paragraph.</returns>
    private static Paragraph Para(params Inline[] inlines)
    {
        var paragraph = new Paragraph();
        foreach (var inline in inlines)
        {
            paragraph.Inlines.Add(inline);
        }

        return paragraph;
    }

    /// <summary>Creates a list of two items.</summary>
    /// <returns>The list.</returns>
    private static List CreateList()
    {
        var list = new List();
        list.ListItems.Add(new(Para(new Run("one"))));
        list.ListItems.Add(new(Para(new Run("two"))));
        return list;
    }

    /// <summary>Creates a table of two rows and two cells.</summary>
    /// <returns>The table.</returns>
    private static Table CreateTable()
    {
        var table = new Table();
        for (var column = 0; column < TableSize; column++)
        {
            table.Columns.Add(new());
        }

        var group = new TableRowGroup();
        for (var row = 0; row < TableSize; row++)
        {
            var tableRow = new TableRow();
            for (var column = 0; column < TableSize; column++)
            {
                tableRow.Cells.Add(new(Para(new Run($"r{row}c{column}"))));
            }

            group.Rows.Add(tableRow);
        }

        table.RowGroups.Add(group);
        return table;
    }

    /// <summary>Collects the paragraphs of blocks.</summary>
    /// <param name="blocks">The blocks.</param>
    /// <param name="paragraphs">The collected paragraphs.</param>
    private static void Collect(IEnumerable<Block> blocks, List<Paragraph> paragraphs)
    {
        foreach (var block in blocks)
        {
            if (block is Paragraph paragraph)
            {
                paragraphs.Add(paragraph);
            }
            else if (block is List list)
            {
                CollectList(list, paragraphs);
            }
            else if (block is Table table)
            {
                CollectTable(table, paragraphs);
            }
        }
    }

    /// <summary>Collects the paragraphs of the items of a list.</summary>
    /// <param name="list">The list.</param>
    /// <param name="paragraphs">The collected paragraphs.</param>
    private static void CollectList(List list, List<Paragraph> paragraphs)
    {
        foreach (var item in list.ListItems)
        {
            Collect(item.Blocks, paragraphs);
        }
    }

    /// <summary>Collects the paragraphs of the cells of a table.</summary>
    /// <param name="table">The table.</param>
    /// <param name="paragraphs">The collected paragraphs.</param>
    private static void CollectTable(Table table, List<Paragraph> paragraphs)
    {
        foreach (var group in table.RowGroups)
        {
            foreach (var row in group.Rows)
            {
                foreach (var cell in row.Cells)
                {
                    Collect(cell.Blocks, paragraphs);
                }
            }
        }
    }

    /// <summary>Appends the description of inlines.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="inlines">The inlines.</param>
    private static void DescribeInlines(StringBuilder builder, IEnumerable<Inline> inlines)
    {
        var first = true;
        foreach (var inline in inlines)
        {
            if (!first)
            {
                _ = builder.Append('|');
            }

            first = false;
            DescribeInline(builder, inline);
        }
    }

    /// <summary>Appends the description of an inline.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="inline">The inline.</param>
    private static void DescribeInline(StringBuilder builder, Inline inline)
    {
        if (inline is Run run)
        {
            var bold = run.FontWeight == FontWeights.Bold ? "B" : string.Empty;
            var italic = run.FontStyle == FontStyles.Italic ? "I" : string.Empty;
            _ = builder.Append(CultureInfo.InvariantCulture, $"{bold}{italic}\"{run.Text}\"");
        }
        else if (inline is Span span)
        {
            _ = builder.Append(span.GetType().Name).Append('[');
            DescribeInlines(builder, span.Inlines);
            _ = builder.Append(']');
        }
        else
        {
            _ = builder.Append(inline.GetType().Name);
        }
    }
}
