// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the drag of the borders between the columns of a table in an editable rich text box: cursor, new widths, limits and undo unit.</summary>
[NotInParallel]
public sealed class RichTextBoxTableColumnResizeTests
{
    /// <summary>The width the editor is laid out in.</summary>
    private const double EditorWidth = 400;

    /// <summary>The height the editor is laid out in.</summary>
    private const double EditorHeight = 300;

    /// <summary>The width of the first column of a table with fixed columns.</summary>
    private const double FirstWidth = 60;

    /// <summary>The share of a distance that the first half of a drag covers.</summary>
    private const double HalfShare = 0.5;

    /// <summary>The width of the second column of a table with fixed columns.</summary>
    private const double SecondWidth = 80;

    /// <summary>The width of the third column of a table with fixed columns.</summary>
    private const double ThirdWidth = 100;

    /// <summary>The distance the tests drag a border.</summary>
    private const double Drag = 15;

    /// <summary>The distance that is more than any column can give.</summary>
    private const double FarAway = 1000;

    /// <summary>The offset of the middle of the one pixel wide mark of a border.</summary>
    private const double BorderCenter = 0.5;

    /// <summary>The distance from a border inside which the pointer grabs it.</summary>
    private const double Reach = 3;

    /// <summary>The text of the first cell of the first row.</summary>
    private const string FirstText = "ab";

    /// <summary>The text of the second cell of the first row.</summary>
    private const string SecondText = "cd";

    /// <summary>The text of the third cell of the first row.</summary>
    private const string ThirdText = "ef";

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

    /// <summary>Dragging the border between two columns of fixed width moves the border by the distance of the drag.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DraggingABorderMovesItByTheDistance()
    {
        var box = CreateTable(fixedWidths: true);
        var table = TableOf(box);
        var before = Border(box, SecondText);
        var third = Border(box, ThirdText);

        DragBorder(box, before, Drag);

        await Assert.That(table.Columns[0].Width.Value).IsEqualTo(FirstWidth + Drag);
        await Assert.That(table.Columns[1].Width.Value).IsEqualTo(SecondWidth - Drag);
        await Assert.That(table.Columns[2].Width.Value).IsEqualTo(ThirdWidth);
        await Assert.That(Border(box, SecondText)).IsEqualTo(before + Drag);
        await Assert.That(Border(box, ThirdText)).IsEqualTo(third);
    }

    /// <summary>Dragging a border of a table whose columns fit their content makes every column a column of fixed width, and the widths that the table had stay.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DraggingFixesTheWidthsOfAllColumns()
    {
        var box = CreateTable(fixedWidths: false);
        var table = TableOf(box);
        var first = Border(box, SecondText);
        var second = Border(box, ThirdText);

        DragBorder(box, first, Drag);

        await Assert.That(table.Columns[0].Width.GridUnitType).IsEqualTo(GridUnitType.Pixel);
        await Assert.That(table.Columns[1].Width.GridUnitType).IsEqualTo(GridUnitType.Pixel);
        await Assert.That(table.Columns[2].Width.GridUnitType).IsEqualTo(GridUnitType.Pixel);
        await Assert.That(Border(box, SecondText)).IsEqualTo(first + Drag);
        await Assert.That(Border(box, ThirdText)).IsEqualTo(second);
    }

    /// <summary>The border on the right of a cell and the border on the left of the next cell are the same border.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BothSidesOfABorderGrabIt()
    {
        var box = CreateTable(fixedWidths: true);
        var table = TableOf(box);
        var border = Border(box, SecondText);
        var y = RowY(box);

        box.DispatchPointerPressed(new(border - BorderCenter, y));
        box.DispatchPointerMoved(new(border + Drag, y));
        box.DispatchPointerReleased(new(border + Drag, y));

        await Assert.That(table.Columns[0].Width.Value).IsEqualTo(FirstWidth + Drag - BorderCenter);
    }

    /// <summary>The pointer shows the cursor of a horizontal resize over a border and the text cursor elsewhere.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheCursorShowsTheResizeOverABorder()
    {
        var box = CreateTable(fixedWidths: true);
        var border = Border(box, SecondText);
        var y = RowY(box);

        box.DispatchPointerMoved(new(border, y));
        var over = QueryCursor(box);
        box.DispatchPointerMoved(new(border + Reach, y));
        var near = QueryCursor(box);
        box.DispatchPointerMoved(new(border - (FirstWidth * HalfShare), y));
        var inside = QueryCursor(box);

        await Assert.That(over).IsEqualTo(Cursors.SizeWE);
        await Assert.That(near).IsEqualTo(Cursors.IBeam);
        await Assert.That(inside).IsEqualTo(Cursors.IBeam);
    }

    /// <summary>The cursor of a read-only box is the text cursor everywhere, and the borders cannot be dragged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AReadOnlyBoxHasNoResize()
    {
        var box = CreateTable(fixedWidths: true);
        box.IsReadOnly = true;
        var table = TableOf(box);
        var border = Border(box, SecondText);

        box.DispatchPointerMoved(new(border, RowY(box)));
        var cursor = QueryCursor(box);
        DragBorder(box, border, Drag);

        await Assert.That(cursor).IsEqualTo(Cursors.IBeam);
        await Assert.That(table.Columns[0].Width.Value).IsEqualTo(FirstWidth);
    }

    /// <summary>A border cannot be dragged further to the right than the width of the next column, and not further to the left than the width of its own column.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ADragIsLimitedByTheTwoColumns()
    {
        var box = CreateTable(fixedWidths: true);
        var border = Border(box, SecondText);

        DragBorder(box, border, FarAway);

        await Assert.That(TableOf(box).Columns[0].Width.Value).IsEqualTo(FirstWidth + SecondWidth);
        await Assert.That(TableOf(box).Columns[1].Width.Value).IsEqualTo(0);

        _ = box.Undo();
        DragBorder(box, Border(box, SecondText), -FarAway);

        await Assert.That(TableOf(box).Columns[0].Width.Value).IsEqualTo(0);
        await Assert.That(TableOf(box).Columns[1].Width.Value).IsEqualTo(FirstWidth + SecondWidth);
        await Assert.That(TableOf(box).Columns[2].Width.Value).IsEqualTo(ThirdWidth);
    }

    /// <summary>The right border of the last column grows the column into the space the table leaves free, and not further.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheLastBorderGrowsIntoTheFreeSpace()
    {
        var box = CreateTable(fixedWidths: true);
        var border = Border(box, ThirdText) + ThirdWidth;

        DragBorder(box, border, Drag);
        var grown = TableOf(box).Columns[2].Width.Value;
        _ = box.Undo();
        DragBorder(box, Border(box, ThirdText) + ThirdWidth, FarAway);
        var limit = TableOf(box).Columns[2].Width.Value;

        await Assert.That(grown).IsEqualTo(ThirdWidth + Drag);
        await Assert.That(limit).IsGreaterThan(ThirdWidth + Drag);
        await Assert.That(limit).IsLessThan(EditorWidth);
        await Assert.That(TableOf(box).Columns[0].Width.Value).IsEqualTo(FirstWidth);
        await Assert.That(TableOf(box).Columns[1].Width.Value).IsEqualTo(SecondWidth);
    }

    /// <summary>A drag with many moves is one unit of undo: undo restores the widths, redo sets them again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ADragIsOneUndoUnit()
    {
        var box = CreateTable(fixedWidths: true);
        var border = Border(box, SecondText);
        var y = RowY(box);

        box.DispatchPointerPressed(new(border, y));
        for (var step = 1; step <= (int)Drag; step++)
        {
            box.DispatchPointerMoved(new(border + step, y));
        }

        box.DispatchPointerReleased(new(border + Drag + BorderCenter, y));
        var canUndo = box.CanUndo;
        _ = box.Undo();
        var afterUndo = (Width: TableOf(box).Columns[0].Width.Value, Border: Border(box, SecondText), box.CanUndo, box.CanRedo);
        _ = box.Redo();
        var afterRedo = (Width: TableOf(box).Columns[0].Width.Value, Border: Border(box, SecondText), box.CanUndo, box.CanRedo);

        await Assert.That(canUndo).IsTrue();
        await Assert.That(afterUndo.Width).IsEqualTo(FirstWidth);
        await Assert.That(afterUndo.Border).IsEqualTo(border);
        await Assert.That(afterUndo.CanUndo).IsFalse();
        await Assert.That(afterUndo.CanRedo).IsTrue();
        await Assert.That(afterRedo.Width).IsEqualTo(FirstWidth + Drag);
        await Assert.That(afterRedo.Border).IsEqualTo(border + Drag);
        await Assert.That(afterRedo.CanUndo).IsTrue();
        await Assert.That(afterRedo.CanRedo).IsFalse();
    }

    /// <summary>A click on a border without a drag changes no width and makes no unit of undo.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AClickOnABorderChangesNothing()
    {
        var box = CreateTable(fixedWidths: false);
        var table = TableOf(box);
        var border = Border(box, SecondText);
        var y = RowY(box);

        box.DispatchPointerPressed(new(border, y));
        box.DispatchPointerReleased(new(border + BorderCenter, y));

        await Assert.That(table.Columns[0].Width.IsAuto).IsTrue();
        await Assert.That(box.CanUndo).IsFalse();
    }

    /// <summary>A press on a border starts no selection, and the selection stays where it was.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ADragOfABorderDoesNotSelectText()
    {
        var box = CreateTable(fixedWidths: true);
        var border = Border(box, SecondText);
        var start = box.Document.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        box.Selection.Select(start, start);
        var before = GetOffset(box, start);

        DragBorder(box, border, Drag);

        await Assert.That(box.Selection.IsEmpty).IsTrue();
        await Assert.That(GetOffset(box, box.CaretPosition)).IsEqualTo(before);
    }

    /// <summary>A canceled gesture leaves the widths as they were.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ACanceledDragChangesNothing()
    {
        var box = CreateTable(fixedWidths: true);
        var table = TableOf(box);
        var border = Border(box, SecondText);
        var y = RowY(box);

        box.DispatchPointerPressed(new(border, y));
        box.DispatchPointerMoved(new(border + Drag, y));
        box.DispatchPointerCanceled();
        box.DispatchPointerReleased(new(border + Drag, y));

        await Assert.That(table.Columns[0].Width.Value).IsEqualTo(FirstWidth);
        await Assert.That(box.CanUndo).IsFalse();
    }

    /// <summary>In a table that flows from right to left the first column is at the right, and a drag to the right makes it narrower.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARightToLeftTableResizesTowardsTheOtherSide()
    {
        var box = CreateTable(fixedWidths: true);
        var table = TableOf(box);
        table.FlowDirection = FlowDirection.RightToLeft;
        Arrange(box);
        var y = RowY(box);
        var border = FindBorder(box, y);

        box.DispatchPointerPressed(new(border, y));
        box.DispatchPointerMoved(new(border + Drag, y));
        box.DispatchPointerReleased(new(border + Drag, y));

        await Assert.That(table.Columns[0].Width.Value).IsEqualTo(FirstWidth - Drag);
        await Assert.That(table.Columns[1].Width.Value).IsEqualTo(SecondWidth + Drag);
        await Assert.That(table.Columns[2].Width.Value).IsEqualTo(ThirdWidth);
    }

    /// <summary>A table inside a cell of another table has its own borders, which resize its own columns.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ANestedTableResizesItsOwnColumns()
    {
        var box = CreateNestedTable(out var outer, out var inner);
        var y = RowY(box, "wx");
        var border = Border(box, "yz");

        box.DispatchPointerPressed(new(border, y));
        box.DispatchPointerMoved(new(border + Drag, y));
        box.DispatchPointerReleased(new(border + Drag + BorderCenter, y));

        await Assert.That(inner.Columns[0].Width.Value).IsEqualTo(FirstWidth + Drag);
        await Assert.That(inner.Columns[1].Width.Value).IsEqualTo(SecondWidth - Drag);
        await Assert.That(outer.Columns[0].Width.Value).IsEqualTo(ThirdWidth + FirstWidth + SecondWidth);
    }

    /// <summary>Asks an element which cursor it shows at the place of the pointer.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The cursor.</returns>
    private static Cursor QueryCursor(UIElement element)
    {
        var query = new QueryCursorEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.QueryCursorEvent, Cursor = Cursors.Arrow };
        element.RaiseEvent(query);
        return query.Cursor;
    }

    /// <summary>Presses at a border, moves the pointer and releases it.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="border">The control relative x of the border.</param>
    /// <param name="distance">The distance to drag to the right, which is negative to drag to the left.</param>
    private static void DragBorder(RichTextBox box, double border, double distance)
    {
        var y = RowY(box);
        box.DispatchPointerPressed(new(border, y));
        box.DispatchPointerMoved(new(border + (distance * HalfShare), y));
        box.DispatchPointerMoved(new(border + distance, y));
        box.DispatchPointerReleased(new(border + distance + BorderCenter, y));
    }

    /// <summary>Gets the x of the left edge of the cell that holds a text of the first row.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The text of the cell.</param>
    /// <returns>The control relative x.</returns>
    private static double Border(RichTextBox box, string text)
    {
        Arrange(box);
        return FindText(box, text).GetCharacterRect(LogicalDirection.Forward).X;
    }

    /// <summary>Gets the y of the middle of the row that holds a text.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The text of a cell of the row.</param>
    /// <returns>The control relative y.</returns>
    private static double RowY(RichTextBox box, string text = FirstText)
    {
        Arrange(box);
        var rect = FindText(box, text).GetCharacterRect(LogicalDirection.Forward);
        return rect.Y + (rect.Height * HalfShare);
    }

    /// <summary>Finds the x where the pointer shows the cursor of a resize.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="y">The y of the pointer.</param>
    /// <returns>The first x from the right where the cursor is the resize cursor.</returns>
    private static double FindBorder(RichTextBox box, double y)
    {
        for (var x = EditorWidth; x > 0; x -= BorderCenter)
        {
            box.DispatchPointerMoved(new(x, y));
            if (QueryCursor(box) == Cursors.SizeWE)
            {
                return x;
            }
        }

        throw new InvalidOperationException("No border was found.");
    }

    /// <summary>Gets the first table of the editor.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The table.</returns>
    private static Table TableOf(RichTextBox box)
    {
        foreach (var block in box.Document.Blocks)
        {
            if (block is Table table)
            {
                return table;
            }
        }

        throw new InvalidOperationException("The document has no table.");
    }

    /// <summary>Creates an editor with a table of two rows of three cells.</summary>
    /// <param name="fixedWidths">Whether the columns have a fixed width, otherwise they fit their content.</param>
    /// <returns>The editor.</returns>
    private static RichTextBox CreateTable(bool fixedWidths)
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        Table table = new() { CellSpacing = 0 };
        double[] widths = [FirstWidth, SecondWidth, ThirdWidth];
        foreach (var width in widths)
        {
            table.Columns.Add(fixedWidths ? new() { Width = new(width) } : new());
        }

        var group = new TableRowGroup();
        group.Rows.Add(CreateRow(FirstText, SecondText, ThirdText));
        group.Rows.Add(CreateRow("gh", "ij", "kl"));
        table.RowGroups.Add(group);
        box.Document.Blocks.Add(table);
        Layout(box);
        return box;
    }

    /// <summary>Creates an editor with a table whose first cell holds a table of two rows of two cells.</summary>
    /// <param name="outer">Receives the outer table.</param>
    /// <param name="inner">Receives the inner table.</param>
    /// <returns>The editor.</returns>
    private static RichTextBox CreateNestedTable(out Table outer, out Table inner)
    {
        var box = new RichTextBox();
        box.Document.Blocks.Clear();
        inner = new() { CellSpacing = 0 };
        inner.Columns.Add(new() { Width = new(FirstWidth) });
        inner.Columns.Add(new() { Width = new(SecondWidth) });
        var innerGroup = new TableRowGroup();
        innerGroup.Rows.Add(CreateRow("wx", "yz"));
        inner.RowGroups.Add(innerGroup);
        outer = new() { CellSpacing = 0 };
        outer.Columns.Add(new() { Width = new(ThirdWidth + FirstWidth + SecondWidth) });
        var outerGroup = new TableRowGroup();
        var outerRow = new TableRow();
        outerRow.Cells.Add(new(inner));
        outerGroup.Rows.Add(outerRow);
        outer.RowGroups.Add(outerGroup);
        box.Document.Blocks.Add(outer);
        Layout(box);
        return box;
    }

    /// <summary>Creates a row of cells with one paragraph each.</summary>
    /// <param name="texts">The texts of the cells.</param>
    /// <returns>The row.</returns>
    private static TableRow CreateRow(params string[] texts)
    {
        var row = new TableRow();
        foreach (var text in texts)
        {
            row.Cells.Add(new(new Paragraph(new Run(text)) { Margin = default }));
        }

        return row;
    }

    /// <summary>Lays the editor out and forgets the edits that built it.</summary>
    /// <param name="box">The editor.</param>
    private static void Layout(RichTextBox box)
    {
        box.ClearUndo();
        Arrange(box);
    }

    /// <summary>Gets the offset of a position in the text of the document.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="position">The position.</param>
    /// <returns>The UTF-16 offset.</returns>
    private static int GetOffset(RichTextBox box, TextPointer position) => new TextRange(box.Document.ContentStart, position).Text.Length;

    /// <summary>Measures and arranges the editor in its size.</summary>
    /// <param name="box">The editor.</param>
    private static void Arrange(RichTextBox box)
    {
        box.Measure(new(EditorWidth, EditorHeight));
        box.Arrange(new(0, 0, EditorWidth, EditorHeight));
    }

    /// <summary>Finds the position in front of a text of the document.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The text.</param>
    /// <returns>The position.</returns>
    private static TextPointer FindText(RichTextBox box, string text)
    {
        TextPointer? position = box.Document.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        while (position?.GetTextInRun(LogicalDirection.Forward).StartsWith(text, StringComparison.Ordinal) == false)
        {
            position = position.GetNextInsertionPosition(LogicalDirection.Forward);
        }

        return position!;
    }
}
