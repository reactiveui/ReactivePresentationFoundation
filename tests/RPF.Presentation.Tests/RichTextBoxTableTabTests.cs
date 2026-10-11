// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that Tab and Shift+Tab move the selection between the cells of a table, as the table rules of the typing code of WPF do.</summary>
[NotInParallel]
public sealed class RichTextBoxTableTabTests
{
    /// <summary>The number of rows of the table.</summary>
    private const int Rows = 2;

    /// <summary>The number of cells of a row.</summary>
    private const int Columns = 2;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic character measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Tab selects the content of the next cell of the row.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabSelectsTheNextCell()
    {
        var box = CreateTable();
        Place(box, "a");

        EditingCommands.TabForward.Execute(null, box);

        await Assert.That(SelectedLetter(box)).IsEqualTo("b");
    }

    /// <summary>Tab in the last cell of a row selects the content of the first cell of the next row.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabAtTheEndOfARowGoesToTheNextRow()
    {
        var box = CreateTable();
        Place(box, "b");

        EditingCommands.TabForward.Execute(null, box);

        await Assert.That(SelectedLetter(box)).IsEqualTo("c");
    }

    /// <summary>Shift+Tab selects the content of the previous cell and, at the start of a row, of the last cell of the previous row.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShiftTabGoesBackwards()
    {
        var box = CreateTable();
        Place(box, "d");
        EditingCommands.TabBackward.Execute(null, box);
        var first = SelectedLetter(box);
        Place(box, "c");
        EditingCommands.TabBackward.Execute(null, box);

        await Assert.That(first).IsEqualTo("c");
        await Assert.That(SelectedLetter(box)).IsEqualTo("b");
    }

    /// <summary>Tab in the last cell of the table keeps the selection on that cell, as WPF does, and does not enter a tab character.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabInTheLastCellStaysInTheCell()
    {
        var box = CreateTable();
        Place(box, "d");
        var before = new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text;

        EditingCommands.TabForward.Execute(null, box);

        await Assert.That(SelectedLetter(box)).IsEqualTo("d");
        await Assert.That(new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text).IsEqualTo(before);
    }

    /// <summary>Creates an editor with a table of two rows of two cells that hold the letters a to d.</summary>
    /// <returns>The editor.</returns>
    private static RichTextBox CreateTable()
    {
        var box = new RichTextBox { AcceptsTab = true };
        box.Document.Blocks.Clear();
        Table table = new();
        table.Columns.Add(new());
        table.Columns.Add(new());
        var group = new TableRowGroup();
        var letter = 'a';
        for (var row = 0; row < Rows; row++)
        {
            var tableRow = new TableRow();
            for (var cell = 0; cell < Columns; cell++)
            {
                tableRow.Cells.Add(new(new Paragraph(new Run(letter.ToString()))));
                letter++;
            }

            group.Rows.Add(tableRow);
        }

        table.RowGroups.Add(group);
        box.Document.Blocks.Add(table);
        box.ClearUndo();
        return box;
    }

    /// <summary>Puts the caret in front of a letter of the table.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="letter">The letter.</param>
    private static void Place(RichTextBox box, string letter)
    {
        TextPointer? position = box.Document.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        while (position?.GetTextInRun(LogicalDirection.Forward).StartsWith(letter, StringComparison.Ordinal) == false)
        {
            position = position.GetNextInsertionPosition(LogicalDirection.Forward);
        }

        box.Selection.Select(position!, position!);
    }

    /// <summary>Gets the selected text without the paragraph breaks.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The text.</returns>
    private static string SelectedLetter(RichTextBox box) => box.Selection.Text.TrimEnd('\r', '\n', '\t');
}
