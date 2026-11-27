// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the caret moves between the cells of a table by geometry: down and up keep the column, left and right follow the text.</summary>
[NotInParallel]
public sealed class RichTextBoxTableNavigationTests
{
    /// <summary>The width the editor is laid out in.</summary>
    private const double EditorWidth = 300;

    /// <summary>The height the editor is laid out in.</summary>
    private const double EditorHeight = 300;

    /// <summary>The texts of the cells: two rows of two cells.</summary>
    private static readonly string[][] CellTexts = [["ab", "cd"], ["ef", "gh"]];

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

    /// <summary>Moving down from the first column of a row goes to the first column of the next row.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DownKeepsTheColumn()
    {
        var box = CreateTable();
        Place(box, "ab");

        EditingCommands.MoveDownByLine.Execute(null, box);

        await Assert.That(box.CaretPosition.GetTextInRun(LogicalDirection.Forward)).StartsWith("ef");
    }

    /// <summary>Moving up from the second column of a row goes to the second column of the row above.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UpKeepsTheColumn()
    {
        var box = CreateTable();
        Place(box, "gh");

        EditingCommands.MoveUpByLine.Execute(null, box);

        await Assert.That(box.CaretPosition.GetTextInRun(LogicalDirection.Forward)).StartsWith("cd");
    }

    /// <summary>Moving right from the end of a cell goes to the start of the next cell of the row.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightAtTheEndOfACellEntersTheNextCell()
    {
        var box = CreateTable();
        Place(box, "b");
        var end = box.CaretPosition.GetNextInsertionPosition(LogicalDirection.Forward)!;
        box.Selection.Select(end, end);

        EditingCommands.MoveRightByCharacter.Execute(null, box);

        await Assert.That(box.CaretPosition.GetTextInRun(LogicalDirection.Forward)).StartsWith("cd");
    }

    /// <summary>Creates an editor with a table of two rows of two cells that hold the texts ab, cd, ef and gh, and lays it out.</summary>
    /// <returns>The editor.</returns>
    private static RichTextBox CreateTable()
    {
        var box = new RichTextBox { AcceptsTab = true };
        box.Document.Blocks.Clear();
        Table table = new() { CellSpacing = 0 };
        table.Columns.Add(new());
        table.Columns.Add(new());
        var group = new TableRowGroup();
        foreach (var rowTexts in CellTexts)
        {
            var row = new TableRow();
            foreach (var text in rowTexts)
            {
                row.Cells.Add(new(new Paragraph(new Run(text)) { Margin = default }));
            }

            group.Rows.Add(row);
        }

        table.RowGroups.Add(group);
        box.Document.Blocks.Add(table);
        box.ClearUndo();
        box.Measure(new(EditorWidth, EditorHeight));
        box.Arrange(new(0, 0, EditorWidth, EditorHeight));
        return box;
    }

    /// <summary>Puts the caret in front of a text of the table.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The text that follows the caret.</param>
    private static void Place(RichTextBox box, string text)
    {
        TextPointer? position = box.Document.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        while (position?.GetTextInRun(LogicalDirection.Forward).StartsWith(text, StringComparison.Ordinal) == false)
        {
            position = position.GetNextInsertionPosition(LogicalDirection.Forward);
        }

        box.Selection.Select(position!, position!);
    }
}
