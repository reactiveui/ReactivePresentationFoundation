// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Documents;
using System.Windows.Input;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.RichTextBoxTypingScenarios;

namespace RPF.Presentation.Tests;

/// <summary>
/// Builds documents with lists, tables, figures, floaters, block containers, wrapped lines and mixed formatting, runs series of keystrokes in them
/// and describes after every step what an editor shows: the text, the selection, the scroll position, the extent, the rectangle of every character,
/// what is drawn and what a grid of points hits. The descriptions pin the layout, the caret and the scrolling of an editor.
/// </summary>
internal static class RichTextBoxKeystrokeScenarios
{
    /// <summary>The height of the editors, which is small so that the caret scrolls the document.</summary>
    internal const double ViewHeight = 90;

    /// <summary>The distance between the points of the grid that is hit tested.</summary>
    private const double GridStep = 13;

    /// <summary>The number of characters that are typed one by one to make a paragraph wrap.</summary>
    private const int LongTyping = 30;

    /// <summary>The number of characters that are deleted one by one.</summary>
    private const int LongDeleting = 14;

    /// <summary>The offset of the first digit of the typed digits.</summary>
    private const int DigitCount = 10;

    /// <summary>The width of the object of a block container.</summary>
    private const double ObjectWidth = 60;

    /// <summary>The height of the object of a block container.</summary>
    private const double ObjectHeight = 40;

    /// <summary>The column that the selection of the replacing step ends at.</summary>
    private const int ReplaceEndColumn = 2;

    /// <summary>The column that lines are pasted at.</summary>
    private const int PasteColumn = 2;

    /// <summary>The number of rows of the table.</summary>
    private const int TableRowCount = 3;

    /// <summary>The width of the anchored blocks.</summary>
    private const double AnchoredWidth = 60;

    /// <summary>The scale of the font size of the enlarged run.</summary>
    private const double EnlargedScale = 1.5;

    /// <summary>The thickness of the border of the bordered paragraph.</summary>
    private const double BorderSize = 2;

    /// <summary>The padding of the bordered paragraph.</summary>
    private const double PaddingSize = 4;

    /// <summary>The line height of the paragraph with an explicit line height.</summary>
    private const double ExplicitLineHeight = 20;

    /// <summary>The number of paragraphs of the long document.</summary>
    private const int LongParagraphs = 40;

    /// <summary>The first column that a keystroke is made at.</summary>
    private const int FirstColumn = 3;

    /// <summary>The column that a paragraph is split at.</summary>
    private const int SplitColumn = 4;

    /// <summary>The names of the sample documents.</summary>
    private static readonly string[] Documents = ["wrapped", "list", "table", "figure", "floater", "container", "mixed", "long"];

    /// <summary>The paragraphs of the sample documents that the steps edit: where text is typed, where paragraphs are split, and where they are joined.</summary>
    private static readonly Dictionary<string, Spots> Places = new(StringComparer.Ordinal)
    {
        ["wrapped"] = new(2, 5, 7),
        ["list"] = new(2, 4, 1),
        ["table"] = new(3, 7, 0),
        ["figure"] = new(0, 2, 4),
        ["floater"] = new(0, 2, 4),
        ["container"] = new(1, 2, 0),
        ["mixed"] = new(1, 3, 5),
        ["long"] = new(20, 10, 30),
    };

    /// <summary>Gets the names of the scenarios: one for every sample document.</summary>
    /// <returns>The names.</returns>
    internal static IEnumerable<string> Names() => Documents;

    /// <summary>Creates an editor with a sample document, laid out, with undo enabled and the caret at the start.</summary>
    /// <param name="name">The name of the document.</param>
    /// <returns>The editor.</returns>
    internal static RichTextBox CreateEditor(string name)
    {
        var box = new RichTextBox
        {
            IsUndoEnabled = true,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        };
        box.Document.Blocks.Clear();
        box.Document.FontSize = FontSize;
        foreach (var block in CreateBlocks(name))
        {
            box.Document.Blocks.Add(block);
        }

        box.ClearUndo();
        LayOut(box);
        Place(box, 0, 0);
        LayOut(box);
        return box;
    }

    /// <summary>Measures and arranges an editor in the small size that the scenarios use.</summary>
    /// <param name="box">The editor.</param>
    internal static void LayOut(RichTextBox box)
    {
        box.Measure(new(EditorWidth, ViewHeight));
        box.Arrange(new(0, 0, EditorWidth, ViewHeight));
    }

    /// <summary>Runs the steps of a scenario and describes the editor after each of them.</summary>
    /// <param name="name">The name of the document.</param>
    /// <param name="verifyFresh">Called after every step with the editor and the line, to compare it with a layout that is built again from nothing.</param>
    /// <returns>One line for every step: its name, a tab and the description.</returns>
    internal static List<string> RunSteps(string name, Action<RichTextBox, string>? verifyFresh = null)
    {
        var box = CreateEditor(name);
        var clipboard = CurrentClipboard();
        var lines = new List<string>();
        try
        {
            var spots = Places[name];
            foreach (var (stepName, step) in Steps())
            {
                step(box, spots);
                LayOut(box);
                lines.Add($"{name}-{stepName}\t{Describe(box)}");
                verifyFresh?.Invoke(box, lines[^1]);
            }
        }
        finally
        {
            if (clipboard is not null)
            {
                Clipboard.Backend = clipboard;
            }
        }

        return lines;
    }

    /// <summary>Describes what an editor shows: the same text, selection, scroll position, extent, rectangles, drawing and hits give the same description.</summary>
    /// <param name="box">The laid out editor.</param>
    /// <returns>The description.</returns>
    internal static string Describe(RichTextBox box)
    {
        var text = PlainText(box);
        var caret = box.CaretPosition.GetCharacterRect(LogicalDirection.Forward);
        var selection = $"{Offset(box, box.Selection.Start)}-{Offset(box, box.Selection.End)}";
        var scroll = $"v={box.VerticalOffset:R} h={box.HorizontalOffset:R} ext={box.ExtentWidth:R}x{box.ExtentHeight:R}";
        return string.Create(
            CultureInfo.InvariantCulture,
            $"len={text.Length} sel={selection} {scroll} caret={caret.X:R},{caret.Y:R},{caret.Height:R} {DescribeGeometry(box, text.Length)}");
    }

    /// <summary>Describes the layout of an editor without its scroll position: character rectangles, drawing and hits.</summary>
    /// <param name="box">The laid out editor.</param>
    /// <param name="length">The length of the text of the document.</param>
    /// <returns>The description.</returns>
    internal static string DescribeGeometry(RichTextBox box, int length)
    {
        var rectangles = new Hasher();
        for (var offset = 0; offset <= length; offset++)
        {
            try
            {
                rectangles.Add(box.GetCharacterRect(offset));
            }
            catch (ArgumentOutOfRangeException)
            {
                rectangles.Add(-1L);
            }
        }

        var drawing = new Hasher();
        foreach (var drawn in DrawnTexts(box))
        {
            drawing.Add(drawn.Text);
            drawing.Add(drawn.X);
            drawing.Add(drawn.Y);
        }

        foreach (var drawn in DrawnRectangles(box))
        {
            drawing.Add(drawn.X);
            drawing.Add(drawn.Y);
            drawing.Add(drawn.Width);
            drawing.Add(drawn.Height);
        }

        foreach (var bounds in DrawnGeometries(box))
        {
            drawing.Add(bounds);
        }

        var hits = new Hasher();
        for (var y = 0.0; y < ViewHeight; y += GridStep)
        {
            for (var x = 0.0; x < EditorWidth; x += GridStep)
            {
                hits.Add(box.HitTestPosition(new(x, y)));
            }
        }

        return string.Create(CultureInfo.InvariantCulture, $"rects={rectangles.Value:x16} drawn={drawing.Value:x16} hits={hits.Value:x16}");
    }

    /// <summary>Gets the installed clipboard backend.</summary>
    /// <returns>The backend, or null when none is installed.</returns>
    private static IClipboardBackend? CurrentClipboard()
    {
        try
        {
            return Clipboard.Backend;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>Creates the blocks of a sample document.</summary>
    /// <param name="name">The name of the document.</param>
    /// <returns>The blocks.</returns>
    private static Block[] CreateBlocks(string name) => name switch
    {
        "wrapped" => Wrapped(),
        "list" => WithList(),
        "table" => WithTable(),
        "figure" => WithAnchored(CreateFigure()),
        "floater" => WithAnchored(CreateFloater()),
        "container" => WithContainers(),
        "mixed" => Mixed(),
        "long" => Long(),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    /// <summary>Creates a paragraph of a text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The paragraph.</returns>
    private static Paragraph Text(string text) => new(new Run(text));

    /// <summary>Creates paragraphs that are shorter and longer than a line.</summary>
    /// <returns>The blocks.</returns>
    private static Block[] Wrapped() =>
    [
        Text("Short one"),
        Text("This paragraph is long enough to wrap onto several lines of the editor"),
        Text("Two words"),
        Text("Another paragraph that wraps because it has a lot of words in it"),
        Text("x"),
        Text("Medium length line here"),
        Text("Averyveryverylongwordwithoutanyspacesthatcannotbreak"),
        Text("Last but one paragraph of text"),
        Text("Tail"),
        Text("The final paragraph also wraps over two lines"),
    ];

    /// <summary>Creates paragraphs around a numbered list.</summary>
    /// <returns>The blocks.</returns>
    private static Block[] WithList()
    {
        var list = new List { MarkerStyle = TextMarkerStyle.Decimal };
        list.ListItems.Add(new(Text("First item")));
        list.ListItems.Add(new(Text("Second item which is long enough to wrap in the editor")));
        list.ListItems.Add(new(Text("Third")));
        return [Text("Before the list"), list, Text("After the list with some more words to wrap"), Text("Last")];
    }

    /// <summary>Creates paragraphs around a table.</summary>
    /// <returns>The blocks.</returns>
    private static Block[] WithTable()
    {
        var table = new Table();
        table.Columns.Add(new());
        table.Columns.Add(new());
        var group = new TableRowGroup();
        for (var row = 0; row < TableRowCount; row++)
        {
            var tableRow = new TableRow();
            tableRow.Cells.Add(new(Text($"r{row}c0 text")));
            tableRow.Cells.Add(new(Text(row == 1 ? "r1c1 has a longer text that wraps" : $"r{row}c1")));
            group.Rows.Add(tableRow);
        }

        table.RowGroups.Add(group);
        return [Text("Before the table"), table, Text("After the table that wraps around two lines")];
    }

    /// <summary>Creates a figure that holds two paragraphs.</summary>
    /// <returns>The figure.</returns>
    private static Figure CreateFigure()
    {
        var figure = new Figure { Width = new(AnchoredWidth), HorizontalAnchor = FigureHorizontalAnchor.ContentLeft };
        figure.Blocks.Add(TextParagraph("fig one"));
        figure.Blocks.Add(TextParagraph("fig two"));
        return figure;
    }

    /// <summary>Creates a floater that holds two paragraphs.</summary>
    /// <returns>The floater.</returns>
    private static Floater CreateFloater()
    {
        var floater = new Floater { Width = AnchoredWidth, HorizontalAlignment = HorizontalAlignment.Left };
        floater.Blocks.Add(TextParagraph("flo one"));
        floater.Blocks.Add(TextParagraph("flo two"));
        return floater;
    }

    /// <summary>Creates a paragraph that holds an anchored block and a text, with paragraphs around it.</summary>
    /// <param name="anchored">The figure or floater.</param>
    /// <returns>The blocks.</returns>
    private static Block[] WithAnchored(AnchoredBlock anchored)
    {
        var first = new Paragraph();
        first.Inlines.Add(anchored);
        first.Inlines.Add(new Run("The text that follows the anchor and flows around the anchored block over many lines of the editor"));
        return
        [
            first,
            Text("Paragraph after the anchored block"),
            Text("Another one that has quite a few words in it so it wraps"),
            Text("Short"),
            Text("The final one with a bit of text to see what happens"),
        ];
    }

    /// <summary>Creates paragraphs around block containers.</summary>
    /// <returns>The blocks.</returns>
    private static Block[] WithContainers() =>
    [
        Text("Before the first container"),
        new BlockUIContainer(new SizedChild(new(ObjectWidth, ObjectHeight))),
        Text("Between the containers with some more words"),
        Text("Another paragraph between"),
        new BlockUIContainer(new SizedChild(new(ObjectWidth, ObjectHeight))),
        Text("After the last container which wraps over two lines"),
    ];

    /// <summary>Creates paragraphs with mixed formatting: runs, spans, a section, alignments, borders, a line break and a right to left paragraph.</summary>
    /// <returns>The blocks.</returns>
    private static Block[] Mixed()
    {
        var formatted = new Paragraph();
        formatted.Inlines.Add(new Run("Normal "));
        formatted.Inlines.Add(new Bold(new Run("bold words")));
        formatted.Inlines.Add(new Run(" then ") { FontSize = FontSize * EnlargedScale });
        formatted.Inlines.Add(new Italic(new Run("italic text")));
        formatted.Inlines.Add(new LineBreak());
        formatted.Inlines.Add(new Run("after the break"));
        var section = new Section();
        section.Blocks.Add(Text("Inside the section"));
        section.Blocks.Add(Text("Second in the section with enough words to wrap"));
        return
        [
            Text("Plain first"),
            formatted,
            section,
            new Paragraph(new Run("Centered text in a paragraph")) { TextAlignment = TextAlignment.Center },
            new Paragraph(new Run("Justified text that is long enough to wrap and be justified")) { TextAlignment = TextAlignment.Justify },
            new Paragraph(new Run("Bordered paragraph")) { BorderThickness = new(BorderSize), Padding = new(PaddingSize), BorderBrush = Brushes.Black },
            new Paragraph(new Run("Right to left paragraph with several words in it")) { FlowDirection = FlowDirection.RightToLeft },
            new Paragraph(new Run("Explicit line height")) { LineHeight = ExplicitLineHeight },
        ];
    }

    /// <summary>Creates many short paragraphs.</summary>
    /// <returns>The blocks.</returns>
    private static Block[] Long()
    {
        var blocks = new Block[LongParagraphs];
        for (var index = 0; index < blocks.Length; index++)
        {
            blocks[index] = Text($"Paragraph number {index} of the long document");
        }

        return blocks;
    }

    /// <summary>Lists the steps of the scenario of a document.</summary>
    /// <returns>The names and the actions.</returns>
    private static List<(string Name, Action<RichTextBox, Spots> Run)> Steps() =>
    [
        ("type-x", static (box, spots) => TypeAtEnd(box, spots.Typed, "x")),
        ("type-yz", static (box, _) => TypeKeys(box, "yz")),
        ("type-long", static (box, _) => TypeDigits(box, LongTyping)),
        ("backspace-long", static (box, _) => PressMany(box, Key.Back, LongDeleting)),
        ("type-space-inside", static (box, spots) => TypeAt(box, spots.Typed, FirstColumn, " ")),
        ("delete-start", static (box, spots) => PressAt(box, spots.Split, 0, Key.Delete)),
        ("enter-inside", static (box, spots) => PressAt(box, spots.Split, SplitColumn, Key.Return)),
        ("backspace-join", static (box, _) => Press(box, Key.Back)),
        ("delete-join", static (box, spots) => PressAtEnd(box, spots.Joined, Key.Delete)),
        ("enter-end", static (box, spots) => PressAtEnd(box, spots.Typed, Key.Return)),
        ("type-new-paragraph", static (box, _) => Type(box, "N")),
        ("replace-across", ReplaceAcross),
        ("paste-lines", static (box, spots) => PasteAt(box, spots.Split)),
        ("type-last", static (box, _) => TypeAtEnd(box, Paragraphs(box).Count - 1, "z")),
        ("type-first", static (box, _) => TypeAt(box, 0, 0, "A")),
        ("undo", static (box, unused) => _ = box.Undo()),
        ("undo-again", static (box, unused) => _ = box.Undo()),
        ("redo", static (box, unused) => _ = box.Redo()),
    ];

    /// <summary>Types a text one character at a time.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The text.</param>
    private static void TypeKeys(RichTextBox box, string text)
    {
        foreach (var character in text)
        {
            Type(box, character.ToString());
        }
    }

    /// <summary>Types a text at the end of a paragraph.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="paragraph">The index of the paragraph.</param>
    /// <param name="text">The text.</param>
    private static void TypeAtEnd(RichTextBox box, int paragraph, string text)
    {
        PlaceEnd(box, paragraph);
        Type(box, text);
    }

    /// <summary>Types a text at a column of a paragraph.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="paragraph">The index of the paragraph.</param>
    /// <param name="column">The column.</param>
    /// <param name="text">The text.</param>
    private static void TypeAt(RichTextBox box, int paragraph, int column, string text)
    {
        Place(box, Valid(box, paragraph), column);
        Type(box, text);
    }

    /// <summary>Presses a key at a column of a paragraph.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="paragraph">The index of the paragraph.</param>
    /// <param name="column">The column.</param>
    /// <param name="key">The key.</param>
    private static void PressAt(RichTextBox box, int paragraph, int column, Key key)
    {
        Place(box, Valid(box, paragraph), column);
        Press(box, key);
    }

    /// <summary>Presses a key at the end of a paragraph.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="paragraph">The index of the paragraph.</param>
    /// <param name="key">The key.</param>
    private static void PressAtEnd(RichTextBox box, int paragraph, Key key)
    {
        PlaceEnd(box, paragraph);
        Press(box, key);
    }

    /// <summary>Selects text across two paragraphs and types over it.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="spots">The paragraphs.</param>
    private static void ReplaceAcross(RichTextBox box, Spots spots)
    {
        Select(box, Valid(box, spots.Typed), 1, Valid(box, spots.Joined), ReplaceEndColumn);
        Type(box, "Q");
    }

    /// <summary>Pastes several lines at a column of a paragraph.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="paragraph">The index of the paragraph.</param>
    private static void PasteAt(RichTextBox box, int paragraph)
    {
        Place(box, Valid(box, paragraph), PasteColumn);
        Paste(box, "one\r\ntwo\r\nthree");
    }

    /// <summary>Limits a paragraph index to the paragraphs that the document has now, because edits remove paragraphs.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="paragraph">The index of the paragraph.</param>
    /// <returns>The index, or the index of the last paragraph.</returns>
    private static int Valid(RichTextBox box, int paragraph) => Math.Min(paragraph, Paragraphs(box).Count - 1);

    /// <summary>Puts the caret at the end of a paragraph.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="paragraph">The index of the paragraph.</param>
    private static void PlaceEnd(RichTextBox box, int paragraph)
    {
        var target = Paragraphs(box)[Valid(box, paragraph)];
        var position = target.ContentEnd.GetInsertionPosition(LogicalDirection.Backward);
        box.Selection.Select(position, position);
    }

    /// <summary>Types digits one by one, laying the editor out after each of them as the dispatcher does.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="count">The number of digits.</param>
    private static void TypeDigits(RichTextBox box, int count)
    {
        for (var index = 0; index < count; index++)
        {
            Type(box, ((char)('0' + (index % DigitCount))).ToString());
            LayOut(box);
        }
    }

    /// <summary>Presses a key several times, laying the editor out after each press.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="key">The key.</param>
    /// <param name="count">The number of presses.</param>
    private static void PressMany(RichTextBox box, Key key, int count)
    {
        for (var index = 0; index < count; index++)
        {
            Press(box, key);
            LayOut(box);
        }
    }

    /// <summary>Pastes text.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The text.</param>
    private static void Paste(RichTextBox box, string text)
    {
        Clipboard.Backend = new KeystrokeClipboard();
        Clipboard.SetText(text);
        box.Paste();
    }

    /// <summary>The paragraphs that a document's steps edit.</summary>
    /// <param name="Typed">The paragraph that text is typed in.</param>
    /// <param name="Split">The paragraph that is split.</param>
    /// <param name="Joined">The paragraph that is joined with the next.</param>
    private readonly record struct Spots(int Typed, int Split, int Joined);

    /// <summary>Folds values into a 64 bit hash.</summary>
    private sealed class Hasher
    {
        /// <summary>The offset basis of the FNV-1a hash.</summary>
        private const ulong Basis = 14_695_981_039_346_656_037UL;

        /// <summary>The prime of the FNV-1a hash.</summary>
        private const ulong Prime = 1_099_511_628_211UL;

        /// <summary>Gets the hash.</summary>
        internal ulong Value { get; private set; } = Basis;

        /// <summary>Adds a number.</summary>
        /// <param name="value">The number.</param>
        internal void Add(long value) => Value = (Value ^ (ulong)value) * Prime;

        /// <summary>Adds a number by its bits.</summary>
        /// <param name="value">The number.</param>
        internal void Add(double value) => Add(BitConverter.DoubleToInt64Bits(value));

        /// <summary>Adds a rectangle.</summary>
        /// <param name="value">The rectangle.</param>
        internal void Add(Rect value)
        {
            Add(value.X);
            Add(value.Y);
            Add(value.Width);
            Add(value.Height);
        }

        /// <summary>Adds a text.</summary>
        /// <param name="value">The text.</param>
        internal void Add(string value)
        {
            foreach (var character in value)
            {
                Add((long)character);
            }

            Add(value.Length);
        }
    }

    /// <summary>Keeps the clipboard text in memory.</summary>
    private sealed class KeystrokeClipboard : IClipboardBackend
    {
        /// <summary>The data object that was set.</summary>
        private IDataObject _data = new DataObject();

        /// <inheritdoc/>
        public IDataObject GetDataObject() => new DataObject(_data);

        /// <inheritdoc/>
        public void SetDataObject(IDataObject data, bool copy) => _data = new DataObject(data);

        /// <inheritdoc/>
        public void Clear() => _data = new DataObject();
    }
}
