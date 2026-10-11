// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Documents;
using System.Windows.Input;
using static RPF.Presentation.Tests.RichTextBoxTypingScenarios;

namespace RPF.Presentation.Tests;

/// <summary>
/// Builds documents with lists, tables, sections, figures, floaters, block containers, indented and right to left paragraphs, and runs the keys that look up the paragraph
/// of the caret (Backspace, Delete, Tab, Enter and the list and indentation commands) at every caret position, with and without a selection. The description of the document
/// after each key, after undo and after redo pins what the keys do, whichever way the paragraph of the caret is found.
/// </summary>
internal static class RichTextBoxStructuralKeyScenarios
{
    /// <summary>The indentation of the indented paragraph.</summary>
    private const double Indent = 20;

    /// <summary>The first line indentation of the paragraph that has one.</summary>
    private const double FirstLineIndent = 15;

    /// <summary>The size of the element of a block container.</summary>
    private const double ObjectSize = 10;

    /// <summary>The length of the hash that stands for a description, in bytes.</summary>
    private const int HashBytes = 8;

    /// <summary>The number of rows and columns of the sample tables.</summary>
    private const int TableSize = 2;

    /// <summary>The text of the paragraph in front of a block.</summary>
    private const string BeforeText = "before";

    /// <summary>The text of the paragraph after a block.</summary>
    private const string AfterText = "after";

    /// <summary>The names of the sample documents.</summary>
    private static readonly string[] DocumentNames = ["plain", "list", "table", "section", "figure", "floater", "container", "mixed", "rtl", "listFirst", "tableFirst", "containerFirst", "empty"];

    /// <summary>The names of the actions that a caret without selection runs.</summary>
    private static readonly string[] CollapsedActionNames =
        ["Back", "Delete", "Tab", "Enter", "Type", "TabBackward", "IncreaseIndentation", "DecreaseIndentation", "ToggleBullets", "ToggleNumbering"];

    /// <summary>The names of the actions that a selection runs.</summary>
    private static readonly string[] SelectionActionNames = ["Back", "Delete", "Type", "Enter"];

    /// <summary>The numbers of positions that a selection starting at a caret position is extended by.</summary>
    private static readonly int[] SelectionLengthValues = [2, 7];

    /// <summary>The actions by name.</summary>
    private static readonly Dictionary<string, Action<RichTextBox>> Actions = new(StringComparer.Ordinal)
    {
        ["Back"] = static box => Press(box, Key.Back),
        ["Delete"] = static box => Press(box, Key.Delete),
        ["Tab"] = static box => Press(box, Key.Tab),
        ["Enter"] = static box => Press(box, Key.Enter),
        ["Type"] = static box => Type(box, "Q"),
        ["TabBackward"] = static box => EditingCommands.TabBackward.Execute(null, box),
        ["IncreaseIndentation"] = static box => EditingCommands.IncreaseIndentation.Execute(null, box),
        ["DecreaseIndentation"] = static box => EditingCommands.DecreaseIndentation.Execute(null, box),
        ["ToggleBullets"] = static box => EditingCommands.ToggleBullets.Execute(null, box),
        ["ToggleNumbering"] = static box => EditingCommands.ToggleNumbering.Execute(null, box),
    };

    /// <summary>Gets the names of the sample documents.</summary>
    internal static IReadOnlyList<string> Documents => DocumentNames;

    /// <summary>Gets the names of the actions that a caret without selection runs.</summary>
    internal static IReadOnlyList<string> CollapsedActions => CollapsedActionNames;

    /// <summary>Gets the names of the actions that a selection runs.</summary>
    internal static IReadOnlyList<string> SelectionActions => SelectionActionNames;

    /// <summary>Gets the numbers of positions that a selection starting at a caret position is extended by.</summary>
    internal static IReadOnlyList<int> SelectionLengths => SelectionLengthValues;

    /// <summary>Creates an editor with one of the sample documents, with undo enabled and the caret at the start.</summary>
    /// <param name="name">The name of the document.</param>
    /// <returns>The editor.</returns>
    internal static RichTextBox CreateEditor(string name)
    {
        var box = new RichTextBox { IsUndoEnabled = true, AcceptsTab = true };
        box.Document.Blocks.Clear();
        foreach (var block in CreateBlocks(name))
        {
            box.Document.Blocks.Add(block);
        }

        box.ClearUndo();
        Place(box, 0, 0);
        return box;
    }

    /// <summary>Creates the blocks of a sample document.</summary>
    /// <param name="name">The name of the document.</param>
    /// <returns>The blocks.</returns>
    internal static Block[] CreateBlocks(string name) => name switch
    {
        "plain" => Plain(),
        "list" => [Text(BeforeText), CreateList(), Text(AfterText)],
        "table" => [Text(BeforeText), CreateTable(), Text(AfterText)],
        "section" => Sections(),
        "figure" => [WithAnchored(new Figure(), "ab", "cd"), Text("next"), WithAnchored(new Figure(), "x", string.Empty)],
        "floater" => [WithAnchored(new Floater(), "ab", "cd"), Text("next"), WithAnchored(new Floater(), string.Empty, "y")],
        "container" => Containers(),
        "mixed" => Mixed(),
        "rtl" => Rtl(),
        "listFirst" => [CreateList(), Text("end")],
        "tableFirst" => [CreateTable(), Text("middle"), CreateTable()],
        "containerFirst" => [Container(), Container(), Text("only text")],
        "empty" => [new Paragraph()],
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    /// <summary>Counts the caret positions of a sample document, which are the insertion positions that the arrow keys visit.</summary>
    /// <param name="name">The name of the document.</param>
    /// <returns>The number of positions.</returns>
    internal static int PositionCount(string name) => Positions(CreateEditor(name)).Count;

    /// <summary>Lists the insertion positions of an editor in document order.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The positions.</returns>
    internal static List<TextPointer> Positions(RichTextBox box)
    {
        var positions = new List<TextPointer>();
        for (var position = box.Document.ContentStart.GetInsertionPosition(LogicalDirection.Forward); position is not null; position = position.GetNextInsertionPosition(LogicalDirection.Forward))
        {
            positions.Add(position);
        }

        return positions;
    }

    /// <summary>Runs an action at a caret position or on a selection in a fresh editor and describes the document after it, after undo and after redo.</summary>
    /// <param name="name">The name of the document.</param>
    /// <param name="first">The index of the insertion position where the selection starts.</param>
    /// <param name="second">The index of the insertion position where the selection ends.</param>
    /// <param name="action">The name of the action.</param>
    /// <returns>A hash of the description, or the description of the failure.</returns>
    internal static string Run(string name, int first, int second, string action)
    {
        var box = CreateEditor(name);
        var positions = Positions(box);
        box.Selection.Select(positions[first], positions[second]);
        var builder = new StringBuilder();
        try
        {
            Invoke(box, action);
            _ = builder.Append(Describe(box));
            _ = builder.Append('|').Append(box.Undo()).Append(Describe(box));
            _ = builder.Append('|').Append(box.Redo()).Append(Describe(box));
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
        {
            _ = builder.Append("throws ").Append(exception.GetType().Name);
        }

        return Hash(builder.ToString());
    }

    /// <summary>Describes what a document holds: its text, the selection, and every block with the properties that the structural keys change.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The description.</returns>
    internal static string Describe(RichTextBox box)
    {
        var builder = new StringBuilder();
        _ = builder.Append(CultureInfo.InvariantCulture, $"{Escape(PlainText(box))} sel={Offset(box, box.Selection.Start)}-{Offset(box, box.Selection.End)} ");
        DescribeBlocks(builder, box.Document.Blocks);
        return builder.ToString();
    }

    /// <summary>Describes the blocks of a document, which shows the structure that a key kept, created or removed.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The description.</returns>
    internal static string DescribeDocument(FlowDocument document)
    {
        var builder = new StringBuilder();
        DescribeBlocks(builder, document.Blocks);
        return builder.ToString();
    }

    /// <summary>Escapes the control characters of a text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The escaped text.</returns>
    internal static string Escape(string text) => text.Replace("\r", "\\r", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal).Replace("￼", "\\o", StringComparison.Ordinal);

    /// <summary>Hashes a description to a short text.</summary>
    /// <param name="description">The description.</param>
    /// <returns>The first bytes of the SHA-256 hash in hexadecimal.</returns>
    private static string Hash(string description) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(description)).AsSpan(0, HashBytes));

    /// <summary>Runs an action on an editor.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="action">The name of the action.</param>
    private static void Invoke(RichTextBox box, string action) => Actions[action](box);

    /// <summary>Describes blocks one after the other.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="blocks">The blocks.</param>
    private static void DescribeBlocks(StringBuilder builder, BlockCollection blocks)
    {
        foreach (var block in blocks)
        {
            DescribeBlock(builder, block);
        }
    }

    /// <summary>Describes a block and what it holds.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="block">The block.</param>
    private static void DescribeBlock(StringBuilder builder, Block block)
    {
        if (block is Paragraph paragraph)
        {
            _ = builder.Append(CultureInfo.InvariantCulture, $"p[{paragraph.Margin.Left:R},{paragraph.Margin.Right:R},{paragraph.TextIndent:R},{paragraph.FlowDirection}](");
            DescribeInlines(builder, paragraph.Inlines);
            _ = builder.Append(')');
        }
        else if (block is Section section)
        {
            _ = builder.Append("sec{");
            DescribeBlocks(builder, section.Blocks);
            _ = builder.Append('}');
        }
        else if (block is List list)
        {
            _ = builder.Append(CultureInfo.InvariantCulture, $"list<{list.MarkerStyle}>{{");
            foreach (var item in list.ListItems)
            {
                _ = builder.Append("item{");
                DescribeBlocks(builder, item.Blocks);
                _ = builder.Append('}');
            }

            _ = builder.Append('}');
        }
        else if (block is Table table)
        {
            DescribeTable(builder, table);
        }
        else
        {
            _ = builder.Append(block is BlockUIContainer ? "buic" : block.GetType().Name);
        }
    }

    /// <summary>Describes the rows and cells of a table.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="table">The table.</param>
    private static void DescribeTable(StringBuilder builder, Table table)
    {
        _ = builder.Append("table{");
        foreach (var group in table.RowGroups)
        {
            foreach (var row in group.Rows)
            {
                _ = builder.Append("row[");
                foreach (var cell in row.Cells)
                {
                    _ = builder.Append("cell{");
                    DescribeBlocks(builder, cell.Blocks);
                    _ = builder.Append('}');
                }

                _ = builder.Append(']');
            }
        }

        _ = builder.Append('}');
    }

    /// <summary>Names an inline that holds no other content.</summary>
    /// <param name="inline">The inline.</param>
    /// <returns>The name.</returns>
    private static string Describe(Inline inline)
    {
        if (inline is LineBreak)
        {
            return "br";
        }

        return inline is InlineUIContainer ? "iuc" : inline.GetType().Name;
    }

    /// <summary>Describes inlines one after the other.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="inlines">The inlines.</param>
    private static void DescribeInlines(StringBuilder builder, IEnumerable<Inline> inlines)
    {
        foreach (var inline in inlines)
        {
            if (inline is Run run)
            {
                _ = builder.Append('"').Append(Escape(run.Text)).Append('"');
            }
            else if (inline is AnchoredBlock anchored)
            {
                _ = builder.Append(anchored.GetType().Name).Append('{');
                DescribeBlocks(builder, anchored.Blocks);
                _ = builder.Append('}');
            }
            else if (inline is Span span)
            {
                _ = builder.Append(span.GetType().Name).Append('<');
                DescribeInlines(builder, span.Inlines);
                _ = builder.Append('>');
            }
            else
            {
                _ = builder.Append(Describe(inline));
            }
        }
    }

    /// <summary>Creates a block container that holds an element of a fixed size.</summary>
    /// <returns>The block container.</returns>
    private static BlockUIContainer Container() => new(new Border { Width = ObjectSize, Height = ObjectSize });

    /// <summary>Creates a paragraph of a text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The paragraph.</returns>
    private static Paragraph Text(string text) => string.IsNullOrEmpty(text) ? new() : new(new Run(text));

    /// <summary>Creates paragraphs that are empty, indented, or have a first line indentation.</summary>
    /// <returns>The blocks.</returns>
    private static Block[] Plain() =>
    [
        Text("Alpha"),
        new Paragraph(),
        new Paragraph(new Run("Charlie")) { Margin = new(Indent, 0, 0, 0) },
        new Paragraph(new Run("Delta")) { TextIndent = FirstLineIndent },
        Text("Echo"),
        new Paragraph(),
    ];

    /// <summary>Creates a numbered list with an item of two paragraphs, an item with a nested list and an empty item, between paragraphs.</summary>
    /// <returns>The list.</returns>
    private static List CreateList()
    {
        var nested = new List { MarkerStyle = TextMarkerStyle.Disc };
        nested.ListItems.Add(new(Text("n1")));
        nested.ListItems.Add(new(Text("n2")));
        var first = new ListItem(Text("one"));
        first.Blocks.Add(Text("one b"));
        var second = new ListItem(Text("two"));
        second.Blocks.Add(nested);
        var list = new List { MarkerStyle = TextMarkerStyle.Decimal };
        list.ListItems.Add(first);
        list.ListItems.Add(second);
        list.ListItems.Add(new(new Paragraph()));
        return list;
    }

    /// <summary>Creates a table with a cell of two paragraphs and an empty cell.</summary>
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
                var cell = new TableCell(row == 1 && column == 1 ? new Paragraph() : Text($"r{row}c{column}"));
                if (row == 0 && column == 0)
                {
                    cell.Blocks.Add(Text("r0c0 b"));
                }

                tableRow.Cells.Add(cell);
            }

            group.Rows.Add(tableRow);
        }

        table.RowGroups.Add(group);
        return table;
    }

    /// <summary>Creates sections that hold paragraphs and a nested section.</summary>
    /// <returns>The blocks.</returns>
    private static Block[] Sections()
    {
        var inner = new Section();
        inner.Blocks.Add(Text("b"));
        inner.Blocks.Add(Text("c"));
        var outer = new Section();
        outer.Blocks.Add(Text("a"));
        outer.Blocks.Add(inner);
        outer.Blocks.Add(Text("d"));
        return [Text("s0"), outer, new Section(), Text("end")];
    }

    /// <summary>Creates a paragraph that holds a figure or floater between two runs.</summary>
    /// <param name="anchored">The anchored block.</param>
    /// <param name="before">The text before it.</param>
    /// <param name="after">The text after it.</param>
    /// <returns>The paragraph.</returns>
    private static Paragraph WithAnchored(AnchoredBlock anchored, string before, string after)
    {
        anchored.Blocks.Add(Text("one"));
        anchored.Blocks.Add(Text("two"));
        var paragraph = new Paragraph();
        if (before.Length > 0)
        {
            paragraph.Inlines.Add(new Run(before));
        }

        paragraph.Inlines.Add(anchored);
        if (after.Length > 0)
        {
            paragraph.Inlines.Add(new Run(after));
        }

        return paragraph;
    }

    /// <summary>Creates paragraphs around and between block containers.</summary>
    /// <returns>The blocks.</returns>
    private static Block[] Containers() =>
    [
        Text(BeforeText),
        Container(),
        Text("between"),
        Container(),
        Container(),
        Text(AfterText),
        Container(),
    ];

    /// <summary>Creates paragraphs with formatting spans, a line break and an inline container.</summary>
    /// <returns>The blocks.</returns>
    private static Block[] Mixed()
    {
        var formatted = new Paragraph();
        formatted.Inlines.Add(new Run("Normal "));
        formatted.Inlines.Add(new Bold(new Run("bold ")));
        formatted.Inlines.Add(new LineBreak());
        formatted.Inlines.Add(new Run("tail"));
        var nested = new Paragraph(new Italic(new Bold(new Run("deep"))));
        nested.Inlines.Add(new Run(" end"));
        var embedded = new Paragraph();
        embedded.Inlines.Add(new Run("ab"));
        embedded.Inlines.Add(new InlineUIContainer(new Border { Width = ObjectSize, Height = ObjectSize }));
        embedded.Inlines.Add(new Run("cd"));
        return [formatted, nested, embedded, Text("last")];
    }

    /// <summary>Creates right to left paragraphs, one with an indentation on the right.</summary>
    /// <returns>The blocks.</returns>
    private static Block[] Rtl() =>
    [
        new Paragraph(new Run("first")) { FlowDirection = FlowDirection.RightToLeft },
        new Paragraph(new Run("second")) { FlowDirection = FlowDirection.RightToLeft, Margin = new(0, 0, Indent, 0) },
        new Paragraph(new Run("third")) { FlowDirection = FlowDirection.RightToLeft, TextIndent = FirstLineIndent },
        Text("left"),
    ];
}
