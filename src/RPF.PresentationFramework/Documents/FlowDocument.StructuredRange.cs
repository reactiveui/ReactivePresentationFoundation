// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <content>Copies a range that starts or ends inside a list or a table with the list items, rows and cells it crosses.</content>
public partial class FlowDocument
{
    /// <summary>The properties of list items that a copy keeps.</summary>
    private static readonly DependencyProperty[] ListItemProperties =
    [
        ListItem.BorderBrushProperty,
        ListItem.BorderThicknessProperty,
        ListItem.FlowDirectionProperty,
        ListItem.LineHeightProperty,
        ListItem.LineStackingStrategyProperty,
        ListItem.MarginProperty,
        ListItem.PaddingProperty,
        ListItem.TextAlignmentProperty,
    ];

    /// <summary>Copies the formatting and the box properties of a block, but not its content.</summary>
    /// <param name="source">The block.</param>
    /// <param name="target">Its empty copy.</param>
    private static void CopyBlockShell(Block source, Block target)
    {
        source.CopyLocalFormattingTo(target);
        CopyBlockProperties(source, target);
        if (source.HasLocalValue(Block.TextAlignmentProperty))
        {
            target.TextAlignment = source.TextAlignment;
        }
    }

    /// <summary>Removes the lists, tables and sections around a range inside one item, cell or section, as WPF writes only the elements below the common ancestor.</summary>
    /// <param name="blocks">The copied blocks of the range.</param>
    /// <returns>The blocks of the common ancestor.</returns>
    private static List<Block> UnwrapCommonAncestor(List<Block> blocks)
    {
        while (blocks.Count == 1)
        {
            var inner = blocks[0] switch
            {
                Section section => TakeBlocks(section.Blocks),
                List list => TakeSingleItemBlocks(list),
                Table table => TakeSingleCellBlocks(table),
                _ => null,
            };
            if (inner is null)
            {
                break;
            }

            blocks = inner;
        }

        return blocks;
    }

    /// <summary>Takes the blocks of a list that has one item.</summary>
    /// <param name="list">The list.</param>
    /// <returns>The blocks of the item, or null when the list has more than one item.</returns>
    private static List<Block>? TakeSingleItemBlocks(List list)
    {
        ListItem? single = null;
        foreach (var item in list.ListItems)
        {
            if (single is not null)
            {
                return null;
            }

            single = item;
        }

        return single is null ? null : TakeBlocks(single.Blocks);
    }

    /// <summary>Takes the blocks of a table that has one cell.</summary>
    /// <param name="table">The table.</param>
    /// <returns>The blocks of the cell, or null when the table has more than one cell.</returns>
    private static List<Block>? TakeSingleCellBlocks(Table table)
    {
        TableCell? single = null;
        foreach (var group in table.RowGroups)
        {
            foreach (var row in group.Rows)
            {
                foreach (var cell in row.Cells)
                {
                    if (single is not null)
                    {
                        return null;
                    }

                    single = cell;
                }
            }
        }

        return single is null ? null : TakeBlocks(single.Blocks);
    }

    /// <summary>Detaches the blocks of a collection.</summary>
    /// <param name="blocks">The collection.</param>
    /// <returns>The blocks, which have no parent.</returns>
    private static List<Block> TakeBlocks(BlockCollection blocks)
    {
        var taken = new List<Block>(blocks);
        blocks.Clear();
        return taken;
    }

    /// <summary>Moves blocks from a list into a block collection.</summary>
    /// <param name="target">The collection that receives the blocks.</param>
    /// <param name="blocks">The blocks.</param>
    private static void AddBlocks(BlockCollection target, List<Block> blocks)
    {
        foreach (var block in blocks)
        {
            target.Add(block);
        }
    }

    /// <summary>Copies a range with the sections, lists and tables that it crosses, holding only the paragraphs, items, rows and cells that it touches.</summary>
    /// <param name="start">The first selected UTF-16 offset.</param>
    /// <param name="length">The selected UTF-16 length, which is more than zero.</param>
    /// <returns>The fragment, or null when the range crosses no list and no table.</returns>
    private FlowDocument? ExtractStructuredRange(int start, int length)
    {
        var blocks = UnwrapCommonAncestor(new RangeExtraction(start, start + length, PlainText.Length).ExtractBlocks(Blocks));
        var structured = false;
        foreach (var block in blocks)
        {
            structured |= HasListContent(block);
        }

        if (!structured)
        {
            return null;
        }

        var document = new FlowDocument();
        CopyFormattingTo(document);
        foreach (var block in blocks)
        {
            document.Blocks.Add(block);
        }

        document.FragmentLength = length;
        return document;
    }

    /// <summary>Walks the blocks of a document in text order and copies those that a range touches.</summary>
    private sealed class RangeExtraction
    {
        /// <summary>The scratch document that builds the paragraphs of a copied paragraph.</summary>
        private readonly FlowDocument _scratch = new();

        /// <summary>The first offset of the range.</summary>
        private readonly int _start;

        /// <summary>The offset after the range.</summary>
        private readonly int _end;

        /// <summary>The length of the text of the document.</summary>
        private readonly int _total;

        /// <summary>The offset of the next paragraph in the document.</summary>
        private int _offset;

        /// <summary>Initializes a new instance of the <see cref="RangeExtraction"/> class.</summary>
        /// <param name="start">The first offset of the range.</param>
        /// <param name="end">The offset after the range.</param>
        /// <param name="total">The length of the text of the document.</param>
        internal RangeExtraction(int start, int end, int total)
        {
            _start = start;
            _end = end;
            _total = total;
        }

        /// <summary>Copies the blocks of a collection that the range touches.</summary>
        /// <param name="source">The blocks of the document, a section, a list item or a table cell.</param>
        /// <returns>The copies.</returns>
        internal List<Block> ExtractBlocks(BlockCollection source)
        {
            var result = new List<Block>();
            foreach (var block in source)
            {
                if (_offset >= _end && block is not BlockUIContainer)
                {
                    break;
                }

                AppendBlock(block, result);
            }

            return result;
        }

        /// <summary>Copies one block if the range touches it.</summary>
        /// <param name="block">The block.</param>
        /// <param name="result">Receives the copy.</param>
        private void AppendBlock(Block block, List<Block> result)
        {
            if (block is Paragraph paragraph)
            {
                AppendParagraph(paragraph, result);
            }
            else if (block is Section section)
            {
                AppendSection(section, result);
            }
            else if (block is List list)
            {
                AppendList(list, result);
            }
            else if (block is Table table)
            {
                AppendTable(table, result);
            }
            else if (block is BlockUIContainer container)
            {
                AppendContainer(container, result);
            }
        }

        /// <summary>Copies a block container when the range contains its place: the range starts before it and ends after it, or reaches the start or end of the document there.</summary>
        /// <param name="container">The block container.</param>
        /// <param name="result">Receives the copy, which holds the same element.</param>
        private void AppendContainer(BlockUIContainer container, List<Block> result)
        {
            var startsBefore = _start < _offset || (_start == 0 && _offset == 0);
            var endsAfter = _offset < _end || (_end == _total && _offset == _total);
            if (!startsBefore || !endsAfter)
            {
                return;
            }

            var copy = new BlockUIContainer(container.Child);
            CopyBlockShell(container, copy);
            result.Add(copy);
        }

        /// <summary>Copies the part of a paragraph that the range selects.</summary>
        /// <param name="paragraph">The paragraph.</param>
        /// <param name="result">Receives the copy.</param>
        private void AppendParagraph(Paragraph paragraph, List<Block> result)
        {
            var first = _offset;
            var segments = new List<DocumentSegment>();
            AppendInlines(paragraph.Inlines, paragraph, segments, ref _offset);
            segments.Add(new(paragraph, paragraph, _offset, ParagraphSeparator, true));
            _offset += ParagraphSeparator.Length;
            if (_offset <= _start || first >= _end)
            {
                return;
            }

            var fragments = new List<DocumentFragment>();
            AddFragments(segments, _start, _end, fragments);
            _scratch.Rebuild(fragments);
            var pieces = new List<Block>(_scratch.Blocks);
            _scratch.Blocks.Clear();
            if (pieces.Count > 0)
            {
                CopyBlockShell(paragraph, pieces[0]);
            }

            result.AddRange(pieces);
        }

        /// <summary>Copies a section with the blocks that the range touches.</summary>
        /// <param name="section">The section.</param>
        /// <param name="result">Receives the copy.</param>
        private void AppendSection(Section section, List<Block> result)
        {
            var children = ExtractBlocks(section.Blocks);
            if (children.Count == 0)
            {
                return;
            }

            var copy = new Section();
            CopyBlockShell(section, copy);
            AddBlocks(copy.Blocks, children);
            result.Add(copy);
        }

        /// <summary>Copies a list with the items that the range touches.</summary>
        /// <param name="list">The list.</param>
        /// <param name="result">Receives the copy.</param>
        private void AppendList(List list, List<Block> result)
        {
            var copy = new List();
            foreach (var item in list.ListItems)
            {
                if (_offset >= _end)
                {
                    break;
                }

                var children = ExtractBlocks(item.Blocks);
                if (children.Count == 0)
                {
                    continue;
                }

                var itemCopy = new ListItem();
                item.CopyLocalFormattingTo(itemCopy);
                CopyLocalValues(item, itemCopy, ListItemProperties);
                AddBlocks(itemCopy.Blocks, children);
                copy.ListItems.Add(itemCopy);
            }

            if (copy.ListItems.Count == 0)
            {
                return;
            }

            CopyBlockShell(list, copy);
            result.Add(copy);
        }

        /// <summary>Copies a table with the rows and cells that the range touches.</summary>
        /// <param name="table">The table.</param>
        /// <param name="result">Receives the copy.</param>
        private void AppendTable(Table table, List<Block> result)
        {
            var copy = new Table();
            foreach (var group in table.RowGroups)
            {
                if (_offset >= _end)
                {
                    break;
                }

                if (CopyRowGroup(group) is { } groupCopy)
                {
                    copy.RowGroups.Add(groupCopy);
                }
            }

            if (copy.RowGroups.Count == 0)
            {
                return;
            }

            foreach (var column in table.Columns)
            {
                copy.Columns.Add(new TableColumn { Width = column.Width, Background = column.Background });
            }

            CopyBlockShell(table, copy);
            result.Add(copy);
        }

        /// <summary>Copies a row group with the rows that the range touches.</summary>
        /// <param name="group">The row group.</param>
        /// <returns>The copy, or null when the range touches no row of the group.</returns>
        private TableRowGroup? CopyRowGroup(TableRowGroup group)
        {
            var copy = new TableRowGroup();
            group.CopyLocalFormattingTo(copy);
            foreach (var row in group.Rows)
            {
                if (_offset >= _end)
                {
                    break;
                }

                var rowCopy = new TableRow();
                row.CopyLocalFormattingTo(rowCopy);
                foreach (var cell in row.Cells)
                {
                    if (_offset >= _end)
                    {
                        break;
                    }

                    var children = ExtractBlocks(cell.Blocks);
                    if (children.Count == 0)
                    {
                        continue;
                    }

                    var cellCopy = new TableCell();
                    CopyTableCellProperties(cell, cellCopy, true, true);
                    AddBlocks(cellCopy.Blocks, children);
                    rowCopy.Cells.Add(cellCopy);
                }

                if (rowCopy.Cells.Count != 0)
                {
                    copy.Rows.Add(rowCopy);
                }
            }

            return copy.Rows.Count == 0 ? null : copy;
        }
    }
}
