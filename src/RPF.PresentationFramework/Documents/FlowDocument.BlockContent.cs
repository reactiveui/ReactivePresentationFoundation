// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <content>Gives lists, tables and block containers a place in the text segments of the document and in its copies.</content>
public partial class FlowDocument
{
    /// <summary>The box model, flow and pagination properties of blocks that a copy keeps.</summary>
    private static readonly DependencyProperty[] BlockProperties =
    [
        Block.MarginProperty,
        Block.PaddingProperty,
        Block.BorderThicknessProperty,
        Block.BorderBrushProperty,
        Block.LineHeightProperty,
        Block.LineStackingStrategyProperty,
        Block.FlowDirectionProperty,
        Block.BreakPageBeforeProperty,
        Block.BreakColumnBeforeProperty,
        Block.ClearFloatersProperty,
        Block.IsHyphenationEnabledProperty,
        Paragraph.TextIndentProperty,
        Paragraph.KeepTogetherProperty,
        Paragraph.KeepWithNextProperty,
        Paragraph.MinWidowLinesProperty,
        Paragraph.MinOrphanLinesProperty,
        List.MarkerStyleProperty,
        List.MarkerOffsetProperty,
        List.StartIndexProperty,
        Table.CellSpacingProperty,
    ];

    /// <summary>The properties of table cells that a copy keeps.</summary>
    private static readonly DependencyProperty[] TableCellProperties =
    [
        TableCell.PaddingProperty,
        TableCell.BorderThicknessProperty,
        TableCell.BorderBrushProperty,
        TableCell.ColumnSpanProperty,
        TableCell.RowSpanProperty,
        TableCell.LineHeightProperty,
        TableCell.LineStackingStrategyProperty,
        TableCell.FlowDirectionProperty,
        TableCell.TextAlignmentProperty,
    ];

    /// <summary>Copies a table cell with its blocks for a clipboard or editing copy.</summary>
    /// <param name="cell">The cell.</param>
    /// <returns>The copy.</returns>
    internal static TableCell CloneTableCell(TableCell cell) => CloneCell(cell, null);

    /// <summary>Copies the formatting and the box properties of a table cell to another cell, without its blocks.</summary>
    /// <param name="source">The cell.</param>
    /// <param name="target">The cell that receives the properties.</param>
    /// <param name="copyRowSpan">Whether the row span is copied.</param>
    /// <param name="copyColumnSpan">Whether the column span is copied.</param>
    internal static void CopyTableCellProperties(TableCell source, TableCell target, bool copyRowSpan, bool copyColumnSpan)
    {
        source.CopyLocalFormattingTo(target);
        CopyLocalValues(source, target, TableCellProperties);
        if (!copyRowSpan)
        {
            target.ClearValue(TableCell.RowSpanProperty);
        }

        if (!copyColumnSpan)
        {
            target.ClearValue(TableCell.ColumnSpanProperty);
        }
    }

    /// <summary>Creates an empty paragraph with the formatting and the block properties that a paragraph has set on itself.</summary>
    /// <param name="source">The paragraph.</param>
    /// <returns>The new paragraph.</returns>
    internal static Paragraph CreateEmptyParagraphLike(Paragraph source)
    {
        var copy = new Paragraph();
        source.CopyLocalFormattingTo(copy);
        CopyBlockProperties(source, copy);
        CopyLocalValue(source, copy, Block.TextAlignmentProperty);
        return copy;
    }

    /// <summary>Lists the elements that need user interface hosting in the order of the segments of the document: anchored blocks and embedded containers that hold an element.</summary>
    /// <param name="elements">Receives the elements.</param>
    internal void CollectEmbeddedElements(List<TextElement> elements) => CollectFromBlocks(Blocks, elements);

    /// <summary>Lists the elements that need user interface hosting in some blocks.</summary>
    /// <param name="blocks">The blocks.</param>
    /// <param name="elements">Receives the elements.</param>
    private static void CollectFromBlocks(BlockCollection blocks, List<TextElement> elements)
    {
        for (var index = 0; index < blocks.Count; index++)
        {
            CollectFromBlock(blocks[index], elements);
        }
    }

    /// <summary>Lists the elements that need user interface hosting in a block.</summary>
    /// <param name="block">The block.</param>
    /// <param name="elements">Receives the elements.</param>
    private static void CollectFromBlock(Block block, List<TextElement> elements)
    {
        if (block is Paragraph paragraph)
        {
            CollectFromInlines(paragraph.InlineItems, elements);
        }
        else if (block is Section section)
        {
            CollectFromBlocks(section.Blocks, elements);
        }
        else if (block is List list)
        {
            for (var index = 0; index < list.ListItems.Count; index++)
            {
                CollectFromBlocks(list.ListItems[index].Blocks, elements);
            }
        }
        else if (block is Table table)
        {
            CollectFromTable(table, elements);
        }
    }

    /// <summary>Lists the elements that need user interface hosting in the cells of a table.</summary>
    /// <param name="table">The table.</param>
    /// <param name="elements">Receives the elements.</param>
    private static void CollectFromTable(Table table, List<TextElement> elements)
    {
        for (var group = 0; group < table.RowGroups.Count; group++)
        {
            var rows = table.RowGroups[group].Rows;
            for (var row = 0; row < rows.Count; row++)
            {
                var cells = rows[row].Cells;
                for (var cell = 0; cell < cells.Count; cell++)
                {
                    CollectFromBlocks(cells[cell].Blocks, elements);
                }
            }
        }
    }

    /// <summary>Lists the elements that need user interface hosting in some inlines.</summary>
    /// <param name="inlines">The inlines.</param>
    /// <param name="elements">Receives the elements.</param>
    private static void CollectFromInlines(InlineCollection inlines, List<TextElement> elements)
    {
        for (var index = 0; index < inlines.Count; index++)
        {
            CollectFromInline(inlines[index], elements);
        }
    }

    /// <summary>Lists the elements that need user interface hosting in an inline and in the content of it.</summary>
    /// <param name="inline">The inline.</param>
    /// <param name="elements">Receives the elements.</param>
    private static void CollectFromInline(Inline inline, List<TextElement> elements)
    {
        if (inline is Span span)
        {
            CollectFromInlines(span.Inlines, elements);
        }
        else if (inline is AnchoredBlock anchored)
        {
            elements.Add(anchored);
            CollectFromBlocks(anchored.Blocks, elements);
        }
        else
        {
            if (inline is InlineUIContainer { Child: not null })
            {
                elements.Add(inline);
            }

            if (inline is Run { EditingSplitChild: { } child })
            {
                CollectFromInline(child, elements);
            }
        }
    }

    /// <summary>Adds the text of the paragraphs of a list or a table.</summary>
    /// <param name="block">The block.</param>
    /// <param name="segments">Receives the segments.</param>
    /// <param name="offset">The offset of the next segment.</param>
    private static void AppendContainerBlocks(Block block, List<DocumentSegment> segments, ref int offset)
    {
        if (block is BlockUIContainer container)
        {
            segments.Add(new(container, container.SegmentParagraph, offset, EmbeddedObjectText, false));
            offset += EmbeddedObjectText.Length;
            return;
        }

        if (block is not Table table)
        {
            return;
        }

        foreach (var group in table.RowGroups)
        {
            foreach (var row in group.Rows)
            {
                foreach (var cell in row.Cells)
                {
                    AppendBlocks(cell.Blocks, segments, ref offset);
                }
            }
        }
    }

    /// <summary>Copies the box model and pagination properties of a block that were set on it.</summary>
    /// <param name="source">The block.</param>
    /// <param name="target">Its copy.</param>
    private static void CopyBlockProperties(Block source, Block target) => CopyLocalValues(source, target, BlockProperties);

    /// <summary>Copies the properties of an element that were set on it.</summary>
    /// <param name="source">The element.</param>
    /// <param name="target">Its copy.</param>
    /// <param name="properties">The properties to copy.</param>
    private static void CopyLocalValues(DependencyObject source, DependencyObject target, DependencyProperty[] properties)
    {
        foreach (var property in properties)
        {
            CopyLocalValue(source, target, property);
        }
    }

    /// <summary>Copies one property of an element if it was set on it.</summary>
    /// <param name="source">The element.</param>
    /// <param name="target">Its copy.</param>
    /// <param name="property">The property.</param>
    private static void CopyLocalValue(DependencyObject source, DependencyObject target, DependencyProperty property)
    {
        if (!source.HasLocalValue(property))
        {
            return;
        }

        target.SetValue(property, source.GetValue(property));
    }

    /// <summary>Copies a list, a table or a block container.</summary>
    /// <param name="block">The block.</param>
    /// <param name="cloneEmbedded">The optional embedded-object snapshot strategy.</param>
    /// <returns>The copy, or null when the block is of another type.</returns>
    private static Block? CloneContainerBlock(Block block, Func<InlineUIContainer, InlineUIContainer>? cloneEmbedded) => block switch
    {
        List list => CloneList(list, cloneEmbedded),
        Table table => CloneTable(table, cloneEmbedded),
        BlockUIContainer container => new BlockUIContainer(container.Child),
        _ => null,
    };

    /// <summary>Copies a table with its columns, row groups, rows and cells.</summary>
    /// <param name="table">The table.</param>
    /// <param name="cloneEmbedded">The optional embedded-object snapshot strategy.</param>
    /// <returns>The copy.</returns>
    private static Table CloneTable(Table table, Func<InlineUIContainer, InlineUIContainer>? cloneEmbedded)
    {
        var copy = new Table();
        foreach (var column in table.Columns)
        {
            copy.Columns.Add(new TableColumn { Width = column.Width, Background = column.Background });
        }

        foreach (var group in table.RowGroups)
        {
            var groupCopy = new TableRowGroup();
            group.CopyLocalFormattingTo(groupCopy);
            foreach (var row in group.Rows)
            {
                var rowCopy = new TableRow();
                row.CopyLocalFormattingTo(rowCopy);
                foreach (var cell in row.Cells)
                {
                    rowCopy.Cells.Add(CloneCell(cell, cloneEmbedded));
                }

                groupCopy.Rows.Add(rowCopy);
            }

            copy.RowGroups.Add(groupCopy);
        }

        return copy;
    }

    /// <summary>Copies a table cell with its blocks.</summary>
    /// <param name="cell">The cell.</param>
    /// <param name="cloneEmbedded">The optional embedded-object snapshot strategy.</param>
    /// <returns>The copy.</returns>
    private static TableCell CloneCell(TableCell cell, Func<InlineUIContainer, InlineUIContainer>? cloneEmbedded)
    {
        var copy = new TableCell();
        cell.CopyLocalFormattingTo(copy);
        CopyLocalValues(cell, copy, TableCellProperties);
        foreach (var child in cell.Blocks)
        {
            copy.Blocks.Add(CloneBlock(child, cloneEmbedded));
        }

        return copy;
    }
}
