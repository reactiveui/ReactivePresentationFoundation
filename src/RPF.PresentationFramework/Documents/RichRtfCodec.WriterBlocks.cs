// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;

namespace System.Windows.Documents;

/// <summary>Reads and writes bounded RTF flow fragments.</summary>
internal static partial class RichRtfCodec
{
    /// <summary>The number of list levels RTF defines per list.</summary>
    private const int RtfListLevelCount = 9;

    /// <summary>The left indent step of each list level in twips.</summary>
    private const int ListLevelIndentTwips = 720;

    /// <summary>The hanging indent of list levels in twips.</summary>
    private const int ListHangingIndentTwips = 360;

    /// <summary>The width of a table column without a pixel width in twips.</summary>
    private const int DefaultColumnTwips = 1_440;

    /// <summary>Half the gap between table cells in twips.</summary>
    private const int CellGapTwips = 108;

    /// <summary>The merge flag of the first cell of a merged range.</summary>
    private const int WriterMergeFirst = 1;

    /// <summary>The merge flag of a cell merged into the previous one.</summary>
    private const int WriterMergeContinue = 2;

    /// <summary>Writes the list and list override tables.</summary>
    /// <param name="output">The RTF output buffer.</param>
    /// <param name="context">The writer state.</param>
    private static void WriteListTables(StringBuilder output, WriterContext context)
    {
        if (context.ListSpecs.Count == 0)
        {
            return;
        }

        _ = output.Append(@"{\*\listtable");
        foreach (var spec in context.ListSpecs)
        {
            _ = output.Append(@"{\list\listtemplateid").Append(spec.Id);
            for (var level = 0; level < RtfListLevelCount; level++)
            {
                WriteListLevel(output, spec, level);
            }

            _ = output.Append(@"\listid").Append(spec.Id).Append('}');
        }

        _ = output.Append(@"}{\*\listoverridetable");
        foreach (var spec in context.ListSpecs)
        {
            _ = output.Append(@"{\listoverride\listid").Append(spec.Id).Append(@"\listoverridecount0\ls").Append(spec.Id).Append('}');
        }

        _ = output.Append('}');
    }

    /// <summary>Writes one level of a list definition.</summary>
    /// <param name="output">The RTF output buffer.</param>
    /// <param name="spec">The list definition.</param>
    /// <param name="level">The level.</param>
    private static void WriteListLevel(StringBuilder output, WriterList spec, int level)
    {
        var source = spec.Resolve(level);
        var format = FormatOf(source.MarkerStyle);
        var start = source.StartIndex.ToString(CultureInfo.InvariantCulture);
        _ = output.Append(@"{\listlevel\levelnfc").Append(format).Append(@"\levelnfcn").Append(format);
        _ = output.Append(@"\leveljc0\leveljcn0\levelfollow0\levelstartat").Append(start).Append(@"\levelspace0\levelindent0");
        _ = output.Append(LevelText(format, source.MarkerStyle, level));
        _ = output.Append(@"\fi-").Append(ListHangingIndentTwips).Append(@"\li").Append((level + 1) * ListLevelIndentTwips).Append('}');
    }

    /// <summary>Writes the text and the number placeholders of a list level.</summary>
    /// <param name="format">The numbering format code.</param>
    /// <param name="style">The marker style of the level.</param>
    /// <param name="level">The level.</param>
    /// <returns>The <c>\leveltext</c> and <c>\levelnumbers</c> groups.</returns>
    private static string LevelText(int format, TextMarkerStyle style, int level) => format == NumberFormatBullet
        ? @"{\leveltext\'" + "01\\u" + BulletCodeOf(style).ToString(CultureInfo.InvariantCulture) + @"?;}{\levelnumbers;}"
        : @"{\leveltext\'02\'0" + level.ToString(CultureInfo.InvariantCulture) + @".;}{\levelnumbers\'01;}";

    /// <summary>Maps a marker style to the RTF numbering format code.</summary>
    /// <param name="style">The marker style.</param>
    /// <returns>The <c>\levelnfc</c> value.</returns>
    private static int FormatOf(TextMarkerStyle style) => style switch
    {
        TextMarkerStyle.Decimal => NumberFormatArabic,
        TextMarkerStyle.UpperRoman => NumberFormatUpperRoman,
        TextMarkerStyle.LowerRoman => NumberFormatLowerRoman,
        TextMarkerStyle.UpperLatin => NumberFormatUpperLetter,
        TextMarkerStyle.LowerLatin => NumberFormatLowerLetter,
        TextMarkerStyle.None => NumberFormatNone,
        _ => NumberFormatBullet,
    };

    /// <summary>Formats the marker text of a list item.</summary>
    /// <param name="style">The marker style.</param>
    /// <param name="number">The item number.</param>
    /// <returns>The marker text.</returns>
    private static string MarkerText(TextMarkerStyle style, int number) => style switch
    {
        TextMarkerStyle.Disc => "•",
        TextMarkerStyle.Circle => "◦",
        TextMarkerStyle.Square => "▪",
        TextMarkerStyle.Box => "□",
        TextMarkerStyle.None => string.Empty,
        _ => FlowListMarkers.GetText(style, number),
    };

    /// <summary>Writes paragraphs, sections, lists and tables under the selection limit.</summary>
    /// <param name = "output">The RTF output buffer.</param>
    /// <param name = "block">The block being serialized.</param>
    /// <param name = "context">The writer state.</param>
    /// <param name = "itap">The table nesting level; zero outside tables.</param>
    private static void WriteBlock(StringBuilder output, Block block, WriterContext context, int itap)
    {
        if (block is Section section)
        {
            foreach (var child in section.Blocks)
            {
                WriteBlock(output, child, context, itap);
            }

            return;
        }

        if (block is Paragraph paragraph)
        {
            WriteParagraph(output, paragraph, context, itap, null);
            return;
        }

        if (block is List list)
        {
            WriteList(output, list, context, itap);
            return;
        }

        if (block is Table table)
        {
            WriteTable(output, table, context, itap);
            return;
        }

        if (block is BlockUIContainer)
        {
            // RTF has no block level element: a container with an element that is not an image has no text to write.
            return;
        }

        throw new NotSupportedException("This block cannot be represented by RTF.");
    }

    /// <summary>Writes the items of a list.</summary>
    /// <param name="output">The RTF output buffer.</param>
    /// <param name="list">The list.</param>
    /// <param name="context">The writer state.</param>
    /// <param name="itap">The table nesting level.</param>
    private static void WriteList(StringBuilder output, List list, WriterContext context, int itap)
    {
        var placement = context.Lists[list];
        var number = list.StartIndex;
        foreach (var item in list.ListItems)
        {
            var first = true;
            foreach (var block in item.Blocks)
            {
                if (first && block is Paragraph paragraph)
                {
                    WriteParagraph(output, paragraph, context, itap, new(placement, MarkerText(list.MarkerStyle, number)));
                }
                else
                {
                    WriteBlock(output, block, context, itap);
                }

                first = false;
            }

            number++;
        }
    }

    /// <summary>Writes the paragraph properties that depend on its position.</summary>
    /// <param name="output">The RTF output buffer.</param>
    /// <param name="paragraph">The paragraph.</param>
    /// <param name="itap">The table nesting level.</param>
    /// <param name="marker">The list marker, when the paragraph starts a list item.</param>
    private static void WriteParagraphProperties(StringBuilder output, Paragraph paragraph, int itap, ListMarker? marker)
    {
        _ = output.Append(@"{\pard");
        if (itap > 0)
        {
            _ = output.Append(@"\intbl\itap").Append(itap);
        }

        _ = output.Append(paragraph.TextAlignment switch
        {
            TextAlignment.Center => @"\qc",
            TextAlignment.Right => @"\qr",
            TextAlignment.Justify => @"\qj",
            _ => @"\ql"
        });
        if (marker is not null)
        {
            _ = output.Append(@"\ls").Append(marker.Placement.Spec.Id).Append(@"\ilvl").Append(marker.Placement.Level);
            return;
        }

        WriteSpacing(output, paragraph);
    }

    /// <summary>Writes the indentation and spacing of a paragraph that has nondefault values.</summary>
    /// <param name="output">The RTF output buffer.</param>
    /// <param name="paragraph">The paragraph.</param>
    private static void WriteSpacing(StringBuilder output, Paragraph paragraph)
    {
        var margin = paragraph.Margin;
        AppendTwips(output, @"\li", margin.Left);
        AppendTwips(output, @"\ri", margin.Right);
        AppendTwips(output, @"\sb", margin.Top);
        AppendTwips(output, @"\sa", margin.Bottom);
        AppendTwips(output, @"\fi", paragraph.TextIndent);
        _ = output.Append(paragraph.FlowDirection == FlowDirection.RightToLeft ? @"\rtlpar" : string.Empty);
    }

    /// <summary>Writes a control word with a length in twips when the length is not zero.</summary>
    /// <param name="output">The RTF output buffer.</param>
    /// <param name="control">The control word including the backslash.</param>
    /// <param name="dips">The length in device-independent pixels.</param>
    private static void AppendTwips(StringBuilder output, string control, double dips)
    {
        if (dips == 0 || !double.IsFinite(dips))
        {
            return;
        }

        _ = output.Append(control).Append(Math.Round(dips * TwipsPerDip).ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Writes one paragraph.</summary>
    /// <param name="output">The RTF output buffer.</param>
    /// <param name="paragraph">The paragraph.</param>
    /// <param name="context">The writer state.</param>
    /// <param name="itap">The table nesting level.</param>
    /// <param name="marker">The list marker, when the paragraph starts a list item.</param>
    private static void WriteParagraph(StringBuilder output, Paragraph paragraph, WriterContext context, int itap, ListMarker? marker)
    {
        WriteParagraphProperties(output, paragraph, itap, marker);
        _ = output.Append(' ');
        if (marker is not null)
        {
            _ = output.Append(@"{\listtext\f0 ");
            Escape(output, marker.Text);
            _ = output.Append(@"\tab }");
        }

        foreach (var inline in paragraph.Inlines)
        {
            WriteInline(output, inline, context);
        }

        if (context.Remaining >= ParagraphBreakLength)
        {
            _ = output.Append(@"\par");
            context.Remaining -= ParagraphBreakLength;
        }

        _ = output.Append('}');
    }

    /// <summary>Writes the rows of a table.</summary>
    /// <param name="output">The RTF output buffer.</param>
    /// <param name="table">The table.</param>
    /// <param name="context">The writer state.</param>
    /// <param name="itap">The nesting level of the paragraph that contains the table.</param>
    private static void WriteTable(StringBuilder output, Table table, WriterContext context, int itap)
    {
        var level = itap + 1;
        var carry = new List<(int Remaining, int Merge)>();
        foreach (var group in table.RowGroups)
        {
            foreach (var row in group.Rows)
            {
                var slots = BuildSlots(table, row, carry);
                if (level == 1)
                {
                    WriteRowProperties(output, slots, context);
                }

                WriteCells(output, slots, context, level);
                if (level == 1)
                {
                    _ = output.Append(@"\row");
                    continue;
                }

                _ = output.Append(@"{\*\nesttableprops");
                WriteRowProperties(output, slots, context);
                _ = output.Append(@"\nestrow}");
            }
        }
    }

    /// <summary>Writes the content and terminator of every cell of a row.</summary>
    /// <param name="output">The RTF output buffer.</param>
    /// <param name="slots">The cell slots of the row.</param>
    /// <param name="context">The writer state.</param>
    /// <param name="level">The nesting level of the table.</param>
    private static void WriteCells(StringBuilder output, List<CellSlot> slots, WriterContext context, int level)
    {
        foreach (var slot in slots)
        {
            if (slot.Cell is { } cell)
            {
                foreach (var block in cell.Blocks)
                {
                    WriteBlock(output, block, context, level);
                }
            }

            _ = output.Append(level == 1 ? @"\cell" : @"\itap" + level + @"\nestcell");
        }
    }

    /// <summary>Lays the cells of a row out on the table columns, adding the cells that vertical merges continue.</summary>
    /// <param name="table">The table.</param>
    /// <param name="row">The row.</param>
    /// <param name="carry">The rows each column is still covered by a row span, updated for the next row.</param>
    /// <returns>One slot per column.</returns>
    private static List<CellSlot> BuildSlots(Table table, TableRow row, List<(int Remaining, int Merge)> carry)
    {
        var slots = new List<CellSlot>();
        var column = 0;
        var index = 0;
        while (true)
        {
            while (carry.Count <= column)
            {
                carry.Add((0, 0));
            }

            if (carry[column].Remaining > 0)
            {
                slots.Add(new(null, carry[column].Merge, WriterMergeContinue, ColumnTwips(table, column)));
                carry[column] = (carry[column].Remaining - 1, carry[column].Merge);
                column++;
                continue;
            }

            if (index >= row.Cells.Count)
            {
                return slots;
            }

            var cell = row.Cells[index];
            index++;
            column = AddCellSlots(table, cell, slots, carry, column);
        }
    }

    /// <summary>Adds the slots of one cell, one per spanned column.</summary>
    /// <param name="table">The table.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="slots">The slots of the row.</param>
    /// <param name="carry">The row span state of the columns.</param>
    /// <param name="column">The first column of the cell.</param>
    /// <returns>The first column after the cell.</returns>
    private static int AddCellSlots(Table table, TableCell cell, List<CellSlot> slots, List<(int Remaining, int Merge)> carry, int column)
    {
        var span = Math.Max(cell.ColumnSpan, 1);
        for (var offset = 0; offset < span; offset++)
        {
            var horizontal = HorizontalFlag(span, offset);
            var vertical = cell.RowSpan > 1 && offset == 0 ? WriterMergeFirst : 0;
            slots.Add(new(offset == 0 ? cell : null, horizontal, vertical, ColumnTwips(table, column + offset)));
            while (carry.Count <= column + offset)
            {
                carry.Add((0, 0));
            }

            carry[column + offset] = (Math.Max(cell.RowSpan - 1, 0), horizontal);
        }

        return column + span;
    }

    /// <summary>Gets the horizontal merge flag of one column of a cell.</summary>
    /// <param name="span">The column span of the cell.</param>
    /// <param name="offset">The column offset inside the cell.</param>
    /// <returns>The merge flag.</returns>
    private static int HorizontalFlag(int span, int offset)
    {
        if (span == 1)
        {
            return 0;
        }

        return offset == 0 ? WriterMergeFirst : WriterMergeContinue;
    }

    /// <summary>Gets the width of a table column in twips.</summary>
    /// <param name="table">The table.</param>
    /// <param name="column">The column index.</param>
    /// <returns>The width.</returns>
    private static int ColumnTwips(Table table, int column)
    {
        return column < table.Columns.Count && table.Columns[column].Width is { IsAbsolute: true } width && width.Value > 0
            ? (int)Math.Round(width.Value * TwipsPerDip)
            : DefaultColumnTwips;
    }

    /// <summary>Writes the row definition that precedes the cells of a top-level row or follows those of a nested row.</summary>
    /// <param name="output">The RTF output buffer.</param>
    /// <param name="slots">The cell slots of the row.</param>
    /// <param name="context">The writer state.</param>
    private static void WriteRowProperties(StringBuilder output, List<CellSlot> slots, WriterContext context)
    {
        _ = output.Append(@"\trowd\trgaph").Append(CellGapTwips).Append(@"\trleft0");
        var right = 0;
        foreach (var slot in slots)
        {
            right += slot.Width;
            WriteCellProperties(output, slot, context);
            _ = output.Append(@"\cellx").Append(right);
        }
    }

    /// <summary>Writes the merge, border and shading controls of one cell.</summary>
    /// <param name="output">The RTF output buffer.</param>
    /// <param name="slot">The cell slot.</param>
    /// <param name="context">The writer state.</param>
    private static void WriteCellProperties(StringBuilder output, CellSlot slot, WriterContext context)
    {
        _ = output.Append(slot.Horizontal switch
        {
            WriterMergeFirst => @"\clmgf",
            WriterMergeContinue => @"\clmrg",
            _ => string.Empty
        });
        _ = output.Append(slot.Vertical switch
        {
            WriterMergeFirst => @"\clvmgf",
            WriterMergeContinue => @"\clvmrg",
            _ => string.Empty
        });
        if (slot.Cell is not { } cell)
        {
            return;
        }

        WriteBorders(output, cell, context);
        if (cell.Background is not SolidColorBrush background)
        {
            return;
        }

        _ = output.Append(@"\clcbpat").Append(context.Colors.IndexOf(background.Color) + 1);
    }

    /// <summary>Writes the border controls of the sides of a cell that have a thickness.</summary>
    /// <param name="output">The RTF output buffer.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="context">The writer state.</param>
    private static void WriteBorders(StringBuilder output, TableCell cell, WriterContext context)
    {
        var thickness = cell.BorderThickness;
        var color = cell.BorderBrush is SolidColorBrush brush ? context.Colors.IndexOf(brush.Color) + 1 : 0;
        WriteBorder(output, @"\clbrdrl", thickness.Left, color);
        WriteBorder(output, @"\clbrdrt", thickness.Top, color);
        WriteBorder(output, @"\clbrdrr", thickness.Right, color);
        WriteBorder(output, @"\clbrdrb", thickness.Bottom, color);
    }

    /// <summary>Writes one cell border.</summary>
    /// <param name="output">The RTF output buffer.</param>
    /// <param name="side">The border side control word.</param>
    /// <param name="width">The thickness in device-independent pixels.</param>
    /// <param name="color">The color table index, or zero for the automatic color.</param>
    private static void WriteBorder(StringBuilder output, string side, double width, int color)
    {
        if (width <= 0 || !double.IsFinite(width))
        {
            return;
        }

        _ = output.Append(side).Append(@"\brdrs\brdrw").Append(Math.Round(width * TwipsPerDip).ToString(CultureInfo.InvariantCulture));
        _ = output.Append(color > 0 ? @"\brdrcf" + color.ToString(CultureInfo.InvariantCulture) : string.Empty);
    }

    /// <summary>Stores the marker style and first number of a list level.</summary>
    /// <param name="MarkerStyle">The marker style.</param>
    /// <param name="StartIndex">The first number.</param>
    private readonly record struct ListDefinition(TextMarkerStyle MarkerStyle, int StartIndex);

    /// <summary>Stores the state a serialization pass shares between blocks.</summary>
    private sealed class WriterContext
    {
        /// <summary>Gets the unique font families.</summary>
        internal List<string> Fonts { get; } = [];

        /// <summary>Gets the unique solid colors.</summary>
        internal List<Color> Colors { get; } = [];

        /// <summary>Gets the list definitions in order of appearance.</summary>
        internal List<WriterList> ListSpecs { get; } = [];

        /// <summary>Gets the definition and nesting level of every list.</summary>
        internal Dictionary<List, ListPlacement> Lists { get; } = [];

        /// <summary>Gets or sets the remaining selected fragment units.</summary>
        internal int Remaining { get; set; }

        /// <summary>Adds a solid color to the color table.</summary>
        /// <param name="brush">The brush, or null.</param>
        internal void AddColor(Brush? brush)
        {
            if (brush is SolidColorBrush solid)
            {
                if (!Colors.Contains(solid.Color))
                {
                    Colors.Add(solid.Color);
                }
            }
            else if (brush is not null)
            {
                throw new NotSupportedException("RTF requires solid color brushes.");
            }
        }

        /// <summary>Starts a list definition for a top-level list.</summary>
        /// <returns>The definition.</returns>
        internal WriterList AddList()
        {
            var spec = new WriterList(ListSpecs.Count + 1);
            ListSpecs.Add(spec);
            return spec;
        }
    }

    /// <summary>Stores the level definitions of one RTF list.</summary>
    private sealed class WriterList
    {
        /// <summary>Stores the first list found at each level.</summary>
        private readonly List?[] _levels = new List?[RtfListLevelCount];

        /// <summary>Initializes a new instance of the <see cref="WriterList"/> class.</summary>
        /// <param name="id">The list identifier.</param>
        internal WriterList(int id) => Id = id;

        /// <summary>Gets the list identifier, which is also the list override number.</summary>
        internal int Id { get; }

        /// <summary>Records the list that defines a level when none did before.</summary>
        /// <param name="level">The nesting level.</param>
        /// <param name="list">The list.</param>
        internal void Define(int level, List list)
        {
            if (level >= RtfListLevelCount)
            {
                return;
            }

            _levels[level] ??= list;
        }

        /// <summary>Gets the list that defines a level, falling back to the closest shallower level.</summary>
        /// <param name="level">The nesting level.</param>
        /// <returns>The defining list.</returns>
        internal ListDefinition Resolve(int level)
        {
            for (var index = level; index >= 0; index--)
            {
                if (_levels[index] is { } list)
                {
                    return new(list.MarkerStyle, list.StartIndex);
                }
            }

            return new(TextMarkerStyle.Decimal, 1);
        }
    }

    /// <summary>Stores the list definition and nesting level of a list.</summary>
    /// <param name="Spec">The definition of the top-level list.</param>
    /// <param name="Level">The nesting level.</param>
    private sealed record ListPlacement(WriterList Spec, int Level);

    /// <summary>Stores the marker of a list item.</summary>
    /// <param name="Placement">The list definition and nesting level.</param>
    /// <param name="Text">The marker text.</param>
    private sealed record ListMarker(ListPlacement Placement, string Text);

    /// <summary>Stores one column of a table row.</summary>
    /// <param name="Cell">The cell that starts in the column, or null for a merged continuation.</param>
    /// <param name="Horizontal">The horizontal merge flag.</param>
    /// <param name="Vertical">The vertical merge flag.</param>
    /// <param name="Width">The column width in twips.</param>
    private sealed record CellSlot(TableCell? Cell, int Horizontal, int Vertical, int Width);
}
