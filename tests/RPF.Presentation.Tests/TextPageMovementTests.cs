// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the page commands scroll the viewport by a page and move the caret by the lines of a page in a text box and a rich text box.</summary>
[NotInParallel]
public sealed class TextPageMovementTests
{
    /// <summary>The number of lines of the text.</summary>
    private const int LineCount = 30;

    /// <summary>The length of one line of the text, which is the letter, two digits and the line break.</summary>
    private const int LineLength = 5;

    /// <summary>The width of the control.</summary>
    private const double Width = 120;

    /// <summary>The height of the control, which holds a few lines.</summary>
    private const double Height = 60;

    /// <summary>The number of lines that the text box shows.</summary>
    private const int VisibleLines = 4;

    /// <summary>The font size.</summary>
    private const double FontSize = 10;

    /// <summary>The line where the caret starts.</summary>
    private const int StartLine = 2;

    /// <summary>The column where the caret starts.</summary>
    private const int Column = 1;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers deterministic text measurement and an in-memory clipboard.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new AccessTextTestTextMeasurer();
        _ = InMemoryClipboardBackend.Install();
    }

    /// <summary>Restores the text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Page down and page up of a text box scroll the viewport by its height and move the caret by the lines of a page in the same column.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBoxPageCommandsScrollAndMoveTheCaret()
    {
        var box = CreateTextBox();
        var page = LinesPerPage(box);
        box.Select((StartLine * LineLength) + Column, 0);
        EditingCommands.MoveDownByPage.Execute(null, box);
        var down = (Line(box.SelectionStart), Col(box.SelectionStart), box.VerticalOffset);
        EditingCommands.MoveUpByPage.Execute(null, box);
        var up = (Line(box.SelectionStart), Col(box.SelectionStart), box.VerticalOffset);

        await Assert.That(page).IsGreaterThan(1);
        await Assert.That(down).IsEqualTo((StartLine + page, Column, box.ViewportHeight));
        await Assert.That(up).IsEqualTo((StartLine, Column, 0.0));
    }

    /// <summary>The select commands extend the selection by a page and keep its anchor, and scroll.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBoxSelectByPageExtendsTheSelection()
    {
        var box = CreateTextBox();
        var page = LinesPerPage(box);
        const int start = (StartLine * LineLength) + Column;
        box.Select(start, 0);
        EditingCommands.SelectDownByPage.Execute(null, box);
        var selected = (box.SelectionStart, box.SelectionLength, box.VerticalOffset);

        await Assert.That(selected).IsEqualTo((start, page * LineLength, box.ViewportHeight));
    }

    /// <summary>Page down on the last page moves the caret to the end of the text, and page up on the first page to its start.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextBoxPageCommandsStopAtTheEdgesOfTheText()
    {
        var box = CreateTextBox();
        box.Select(box.Text.Length - 1, 0);
        EditingCommands.MoveDownByPage.Execute(null, box);
        var end = box.SelectionStart;
        box.Select(1, 0);
        EditingCommands.MoveUpByPage.Execute(null, box);

        await Assert.That(end).IsEqualTo(box.Text.Length);
        await Assert.That(box.SelectionStart).IsEqualTo(0);
    }

    /// <summary>A rich text box scrolls the viewport by a page and moves the caret by the lines of a page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RichTextBoxPageCommandsScrollAndMoveTheCaret()
    {
        var box = CreateRichTextBox();
        var pitch = box.GetCharacterRect(LineLength).Y - box.GetCharacterRect(0).Y;
        var page = (int)(box.ViewportHeight / pitch);
        box.Selection.Select(Position(box, StartLine, Column), Position(box, StartLine, Column));
        EditingCommands.MoveDownByPage.Execute(null, box);
        var down = (LineOf(box.Selection.Start), box.VerticalOffset);
        EditingCommands.MoveUpByPage.Execute(null, box);
        var up = (LineOf(box.Selection.Start), box.VerticalOffset);

        await Assert.That(page).IsGreaterThan(1);
        await Assert.That(down.Item1).IsBetween(StartLine + page - 1, StartLine + page + 1);
        await Assert.That(down.VerticalOffset).IsBetween(box.ViewportHeight, box.ViewportHeight + pitch);
        await Assert.That(up.Item1).IsEqualTo(StartLine);
        await Assert.That(up.VerticalOffset).IsLessThan(down.VerticalOffset);
    }

    /// <summary>Creates a laid out text box with numbered lines.</summary>
    /// <returns>The text box.</returns>
    private static TextBox CreateTextBox()
    {
        var box = new TextBox
        {
            Text = Lines(),
            AcceptsReturn = true,
            FontSize = FontSize,
            BorderThickness = default,
            Padding = default,
            VerticalScrollBarVisibility = ScrollBarVisibility.Visible,
            MaxLines = VisibleLines,
        };
        box.Measure(new(Width, Height));
        box.Arrange(new(0, 0, Width, Height));
        return box;
    }

    /// <summary>Creates a laid out rich text box with a paragraph for each numbered line.</summary>
    /// <returns>The rich text box.</returns>
    private static RichTextBox CreateRichTextBox()
    {
        var document = new FlowDocument();
        for (var line = 0; line < LineCount; line++)
        {
            document.Blocks.Add(new Paragraph(new Run($"L{line:00}")));
        }

        var box = new RichTextBox(document)
        {
            FontSize = FontSize,
            VerticalScrollBarVisibility = ScrollBarVisibility.Visible,
            Width = Width,
            Height = Height,
        };
        box.Measure(new(Width, Height));
        box.Arrange(new(0, 0, Width, Height));
        return box;
    }

    /// <summary>Builds the text of numbered lines, each of the same length.</summary>
    /// <returns>The text.</returns>
    private static string Lines()
    {
        var builder = new StringBuilder();
        for (var line = 0; line < LineCount; line++)
        {
            _ = builder.Append('L').Append(line.ToString("00", System.Globalization.CultureInfo.InvariantCulture));
            if (line < LineCount - 1)
            {
                _ = builder.Append("\r\n");
            }
        }

        return builder.ToString();
    }

    /// <summary>Gets the number of lines that a page holds.</summary>
    /// <param name="box">The text box.</param>
    /// <returns>The number of lines.</returns>
    private static int LinesPerPage(TextBox box)
    {
        var lineHeight = box.GetRectFromCharacterIndex(LineLength).Y - box.GetRectFromCharacterIndex(0).Y;
        return Math.Max(1, (int)(box.ViewportHeight / lineHeight));
    }

    /// <summary>Gets the line of an offset.</summary>
    /// <param name="offset">The offset.</param>
    /// <returns>The zero based line.</returns>
    private static int Line(int offset) => offset / LineLength;

    /// <summary>Gets the column of an offset.</summary>
    /// <param name="offset">The offset.</param>
    /// <returns>The zero based column.</returns>
    private static int Col(int offset) => offset % LineLength;

    /// <summary>Gets the line of a position of a rich text box.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The zero based line.</returns>
    private static int LineOf(TextPointer position) => Line(new TextRange(position.DocumentStart, position).Text.Length);

    /// <summary>Gets the position at a line and column of a rich text box.</summary>
    /// <param name="box">The rich text box.</param>
    /// <param name="line">The line.</param>
    /// <param name="column">The column.</param>
    /// <returns>The position.</returns>
    private static TextPointer Position(RichTextBox box, int line, int column)
    {
        var position = ((Paragraph)box.Document.Blocks[line]).ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        for (var index = 0; index < column; index++)
        {
            position = position.GetNextInsertionPosition(LogicalDirection.Forward)!;
        }

        return position;
    }
}
