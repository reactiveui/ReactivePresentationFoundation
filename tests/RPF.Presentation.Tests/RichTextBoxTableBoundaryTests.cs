// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks table edge selection and caret placement against Windows Desktop 11.</summary>
[NotInParallel]
public sealed class RichTextBoxTableBoundaryTests
{
    /// <summary>The first row including the paragraph break at the end of the row.</summary>
    private const string FirstRow = "a\tb\tc\r\n";

    /// <summary>The second row of the first table.</summary>
    private const string SecondRow = "d\te\tf\r\n";

    /// <summary>The range between cells of two distinct tables.</summary>
    private const string BetweenTables = $"{FirstRow}{SecondRow}y\r\ng\th\ti\r\n";

    /// <summary>Tests the same ordered range and selection with both anchor directions.</summary>
    /// <param name="anchor">The run at whose start selection begins.</param>
    /// <param name="moving">The run at whose end selection finishes.</param>
    /// <param name="expected">The WPF text, including row separators.</param>
    /// <param name="backward">Whether the moving endpoint is the start.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments('x', 'b', $"x\r\n{FirstRow}", false)]
    [Arguments('b', 'x', $"\r\n{FirstRow}", true)]
    [Arguments('x', 'e', $"x\r\n{FirstRow}{SecondRow}", false)]
    [Arguments('e', 'x', $"\r\n{FirstRow}{SecondRow}", true)]
    [Arguments('b', 'y', $"{FirstRow}{SecondRow}y", false)]
    [Arguments('y', 'b', $"{FirstRow}{SecondRow}", true)]
    [Arguments('e', 'y', $"{SecondRow}y", false)]
    [Arguments('y', 'e', SecondRow, true)]
    [Arguments('b', 'i', BetweenTables, false)]
    [Arguments('i', 'b', BetweenTables, true)]
    [Arguments('b', 'e', "b\te\t", false)]
    [Arguments('e', 'b', "b\te\t", true)]
    [Arguments('b', 'f', "b\tc\r\ne\tf\r\n", false)]
    [Arguments('f', 'b', "b\tc\r\ne\tf\r\n", true)]
    public async Task RangeAndEditorSelectTheSameSegments(char anchor, char moving, string expected, bool backward)
    {
        var box = new RichTextBox();
        var runs = new Dictionary<char, Run>();
        var blocks = box.Document.Blocks;
        blocks.Clear();
        blocks.Add(ParagraphOf(runs, 'x'));
        blocks.Add(TableOf(runs, 'a'));
        blocks.Add(ParagraphOf(runs, 'y'));
        blocks.Add(TableOf(runs, 'g'));
        blocks.Add(ParagraphOf(runs, 'z'));
        var first = runs[anchor].ContentStart;
        var last = runs[moving].ContentEnd;
        var range = new TextRange(first, last);
        box.Selection.Select(first, last);

        await Assert.That(range.Text).IsEqualTo(expected);
        await Assert.That(box.Selection.Text).IsEqualTo(expected);
        await Assert.That(box.Selection.Start.CompareTo(range.Start)).IsEqualTo(0);
        await Assert.That(box.Selection.End.CompareTo(range.End)).IsEqualTo(0);
        await Assert.That(box.CaretPosition.CompareTo(backward ? range.Start : range.End)).IsEqualTo(0);
    }

    /// <summary>Undo restores the original table corners and the active edge after replacing a selection.</summary>
    /// <param name="anchor">The first run.</param>
    /// <param name="moving">The run where selection ends.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments('x', 'b')]
    [Arguments('b', 'x')]
    [Arguments('b', 'e')]
    [Arguments('e', 'b')]
    [Arguments('b', 'f')]
    [Arguments('f', 'b')]
    [Arguments('b', 'i')]
    [Arguments('i', 'b')]
    public async Task UndoRestoresTheActiveTableEdge(char anchor, char moving)
    {
        var box = new RichTextBox { IsUndoEnabled = true };
        var runs = new Dictionary<char, Run>();
        var blocks = box.Document.Blocks;
        blocks.Clear();
        blocks.Add(ParagraphOf(runs, 'x'));
        blocks.Add(TableOf(runs, 'a'));
        blocks.Add(ParagraphOf(runs, 'y'));
        blocks.Add(TableOf(runs, 'g'));
        blocks.Add(ParagraphOf(runs, 'z'));
        box.ClearUndo();
        box.Selection.Select(runs[anchor].ContentStart, runs[moving].ContentEnd);
        var expected = box.Selection.Text;
        var caret = box.Document.ContentStart.GetOffsetToPosition(box.CaretPosition);
        box.Selection.Text = "Q";
        await Assert.That(box.Undo()).IsTrue();
        await Assert.That(box.Selection.Text).IsEqualTo(expected);
        await Assert.That(box.Document.ContentStart.GetOffsetToPosition(box.CaretPosition)).IsEqualTo(caret);
    }

    /// <summary>Undoing a paragraph split before a table leaves the original caret collapsed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UndoParagraphBreakBeforeTableRestoresCaret()
    {
        var box = new RichTextBox { IsUndoEnabled = true };
        var runs = new Dictionary<char, Run>();
        box.Document.Blocks.Clear();
        box.Document.Blocks.Add(ParagraphOf(runs, 'x'));
        box.Document.Blocks.Add(TableOf(runs, 'a'));
        box.ClearUndo();
        box.CaretPosition = runs['x'].ContentEnd;
        var caret = box.Document.ContentStart.GetOffsetToPosition(box.CaretPosition);
        EditingCommands.EnterParagraphBreak.Execute(null, box);

        await Assert.That(box.Undo()).IsTrue();
        await Assert.That(box.Selection.IsEmpty).IsTrue();
        await Assert.That(box.Document.ContentStart.GetOffsetToPosition(box.CaretPosition)).IsEqualTo(caret);
    }

    /// <summary>A document boundary outside the first table remains outside when the first row is selected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DocumentStartRemainsOutsideTheFirstTable()
    {
        var box = new RichTextBox();
        var runs = new Dictionary<char, Run>();
        var document = box.Document;
        document.Blocks.Clear();
        document.Blocks.Add(TableOf(runs, 'a'));
        var range = new TextRange(document.ContentStart, runs['b'].ContentEnd);
        box.Selection.Select(document.ContentStart, runs['b'].ContentEnd);

        await Assert.That(range.Text).IsEqualTo(FirstRow);
        await Assert.That(box.Selection.Text).IsEqualTo(FirstRow);
        await Assert.That(range.Start.CompareTo(document.ContentStart)).IsEqualTo(0);
        await Assert.That(box.Selection.Start.CompareTo(document.ContentStart)).IsEqualTo(0);
    }

    /// <summary>Creates a table with two rows of three cells.</summary>
    /// <param name="runs">The runs indexed by character.</param>
    /// <param name="letter">The first letter of the table.</param>
    /// <returns>The populated table.</returns>
    private static Table TableOf(Dictionary<char, Run> runs, char letter)
    {
        const int Rows = 2;
        const int Columns = 3;
        var table = new Table();
        var group = new TableRowGroup();
        table.RowGroups.Add(group);
        for (var rowIndex = 0; rowIndex < Rows; rowIndex++)
        {
            var row = new TableRow();
            group.Rows.Add(row);
            for (var index = 0; index < Columns; index++)
            {
                row.Cells.Add(new(ParagraphOf(runs, letter)));
                letter++;
            }
        }

        return table;
    }

    /// <summary>Creates a paragraph with a known text position.</summary>
    /// <param name="runs">The runs indexed by character.</param>
    /// <param name="letter">The character to insert.</param>
    /// <returns>The paragraph.</returns>
    private static Paragraph ParagraphOf(Dictionary<char, Run> runs, char letter)
    {
        var run = new Run(letter.ToString());
        runs.Add(letter, run);
        return new(run);
    }
}
