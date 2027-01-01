// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <content>Copies nested pagination containers incrementally.</content>
public partial class FlowDocument
{
    /// <summary>Keeps detached containers until all their children have been copied.</summary>
    internal sealed class PaginationCopy
    {
        /// <summary>Unfinished parents with the index of each next child.</summary>
        private readonly Stack<Frame> _frames = new();

        /// <summary>Creates an inline measurement stand-in.</summary>
        private readonly Func<InlineUIContainer, InlineUIContainer> _cloneEmbedded;

        /// <summary>Replaces block measurement children in a copied leaf.</summary>
        private readonly Action<Block> _replaceElements;

        /// <summary>Initializes a new instance of the <see cref="PaginationCopy"/> class.</summary>
        /// <param name="source">The source.</param>
        /// <param name="target">The destination with any completed prefix.</param>
        /// <param name="cloneEmbedded">The inline snapshot factory.</param>
        /// <param name="replaceElements">The leaf block proxy replacement.</param>
        internal PaginationCopy(FlowDocument source, FlowDocument target, Func<InlineUIContainer, InlineUIContainer> cloneEmbedded, Action<Block> replaceElements)
        {
            _cloneEmbedded = cloneEmbedded;
            _replaceElements = replaceElements;
            _frames.Push(new(source, target, target.BlockItems.Count));
        }

        /// <summary>Checks whether a single block can contain an unbounded number of descendants.</summary>
        /// <param name="block">The next source block.</param>
        /// <returns>Whether to use a resumable frame.</returns>
        internal static bool NeedsCursor(Block block) => block is Section or List or Table ||
            (block is Paragraph paragraph && (paragraph.InlineItems.Count > 1 || paragraph.InlineItems.FirstInline is Span or AnchoredBlock));

        /// <summary>Advances by at least one unit, then yields at the timestamp deadline.</summary>
        /// <param name="deadline">The stopwatch timestamp deadline.</param>
        /// <returns>Whether every top level block is attached.</returns>
        internal bool Advance(long deadline)
        {
            while (_frames.TryPop(out var frame))
            {
                Step(frame);

                if (deadline != long.MaxValue && System.Diagnostics.Stopwatch.GetTimestamp() >= deadline)
                {
                    break;
                }
            }

            return _frames.Count == 0;
        }

        /// <summary>Gets the child blocks of a document, section or list item.</summary>
        /// <param name="element">The container.</param>
        /// <returns>Its child blocks.</returns>
        private static BlockCollection GetBlocks(TextElement element) => element switch
        {
            FlowDocument document => document.BlockItems,
            Section section => section.BlockItems,
            AnchoredBlock anchor => anchor.Blocks,
            TableCell cell => cell.Blocks,
            ListItem item => item.Blocks,
            _ => throw new InvalidOperationException("The pagination copy frame does not contain blocks."),
        };

        /// <summary>Gets inline storage without allocating a new public collection view.</summary>
        /// <param name="parent">A paragraph or span.</param>
        /// <returns>The inline children.</returns>
        private static InlineCollection GetInlines(TextElement parent) =>
            parent is Paragraph paragraph ? paragraph.InlineItems : ((Span)parent).InlineItems;

        /// <summary>Copies one edge in the source tree.</summary>
        /// <param name="frame">The current container.</param>
        private void Step(Frame frame)
        {
            if (frame.Source is List list)
            {
                CopyNextItem(frame, list);
                return;
            }

            if (frame.Source is Paragraph or Span)
            {
                CopyNextInline(frame, GetInlines(frame.Source));
                return;
            }

            if (frame.Source is Table table)
            {
                CopyTableChild(frame, table);
                return;
            }

            if (frame.Source is TableRowGroup group)
            {
                CopyRow(frame, group);
                return;
            }

            if (frame.Source is TableRow row)
            {
                CopyCell(frame, row);
                return;
            }

            CopyNextBlock(frame, GetBlocks(frame.Source));
        }

        /// <summary>Copies a single inline, deferring nested spans and anchored blocks.</summary>
        /// <param name="frame">The inline parent.</param>
        /// <param name="inlines">Its children.</param>
        private void CopyNextInline(Frame frame, InlineCollection inlines)
        {
            if (frame.Index == inlines.Count)
            {
                Attach(frame);
                return;
            }

            var inline = inlines[frame.Index];
            _frames.Push(frame with { Index = frame.Index + 1 });
            if (inline is AnchoredBlock anchor and (Figure or Floater))
            {
                anchor.CompleteInitialization();
                AnchoredBlock shell = anchor is Figure ? new Figure() : new Floater();
                CopyLocalValues(anchor, shell, AnchoredProperties);
                _frames.Push(new(anchor, shell, 0));
                return;
            }

            var copy = CloneInlineWithoutSpanChildren(inline, null, false, _cloneEmbedded);
            if (inline is Span)
            {
                _frames.Push(new(inline, copy, 0));
                return;
            }

            GetInlines(frame.Target).Add(copy);
        }

        /// <summary>Copies a column or starts a detached row group.</summary>
        /// <param name="frame">The table position.</param>
        /// <param name="table">The source table.</param>
        private void CopyTableChild(Frame frame, Table table)
        {
            var groupIndex = frame.Index - table.Columns.Count;
            if (groupIndex == table.RowGroups.Count)
            {
                Attach(frame);
                return;
            }

            _frames.Push(frame with { Index = frame.Index + 1 });
            if (groupIndex < 0)
            {
                var column = table.Columns[frame.Index];
                ((Table)frame.Target).Columns.Add(new() { Width = column.Width, Background = column.Background });
                return;
            }

            var group = table.RowGroups[groupIndex];
            var copy = new TableRowGroup();
            group.CopyLocalFormattingTo(copy);
            _frames.Push(new(group, copy, 0));
        }

        /// <summary>Starts one detached row.</summary>
        /// <param name="frame">The row group position.</param>
        /// <param name="group">The source group.</param>
        private void CopyRow(Frame frame, TableRowGroup group)
        {
            if (frame.Index == group.Rows.Count)
            {
                Attach(frame);
                return;
            }

            var row = group.Rows[frame.Index];
            var copy = new TableRow();
            row.CopyLocalFormattingTo(copy);
            _frames.Push(frame with { Index = frame.Index + 1 });
            _frames.Push(new(row, copy, 0));
        }

        /// <summary>Starts a detached cell with the same local formatting and spans.</summary>
        /// <param name="frame">The row position.</param>
        /// <param name="row">The source row.</param>
        private void CopyCell(Frame frame, TableRow row)
        {
            if (frame.Index == row.Cells.Count)
            {
                Attach(frame);
                return;
            }

            var cell = row.Cells[frame.Index];
            var copy = new TableCell();
            cell.CopyLocalFormattingTo(copy);
            CopyLocalValues(cell, copy, TableCellProperties);
            _frames.Push(frame with { Index = frame.Index + 1 });
            _frames.Push(new(cell, copy, 0));
        }

        /// <summary>Starts a detached list item or attaches a finished list.</summary>
        /// <param name="frame">The list being copied.</param>
        /// <param name="list">Its source.</param>
        private void CopyNextItem(Frame frame, List list)
        {
            if (frame.Index == list.ListItems.Count)
            {
                Attach(frame);
                return;
            }

            var item = list.ListItems[frame.Index];
            var copy = new ListItem();
            item.CopyLocalFormattingTo(copy);
            CopyLocalValues(item, copy, ListItemProperties);
            _frames.Push(frame with { Index = frame.Index + 1 });
            _frames.Push(new(item, copy, 0));
        }

        /// <summary>Starts one block or finishes its parent.</summary>
        /// <param name="frame">The parent.</param>
        /// <param name="blocks">Its child blocks.</param>
        private void CopyNextBlock(Frame frame, BlockCollection blocks)
        {
            if (frame.Index == blocks.Count)
            {
                Attach(frame);
                return;
            }

            var block = blocks[frame.Index];
            _frames.Push(frame with { Index = frame.Index + 1 });
            if (NeedsCursor(block))
            {
                Block shell = block switch
                {
                    Section => new Section(),
                    List => new List(),
                    Table => new Table(),
                    _ => new Paragraph(),
                };
                _frames.Push(new(block, shell, 0));
                return;
            }

            var copy = CloneTopLevelBlock(block, _cloneEmbedded);
            _replaceElements(copy);
            GetBlocks(frame.Target).Add(copy);
        }

        /// <summary>Publishes a completed container to its parent, if any.</summary>
        /// <param name="frame">The completed container.</param>
        private void Attach(Frame frame)
        {
            if (!_frames.TryPeek(out var parent))
            {
                return;
            }

            if (frame.Target is TableRowGroup group)
            {
                ((Table)parent.Target).RowGroups.Add(group);
                return;
            }

            if (frame.Target is TableRow row)
            {
                ((TableRowGroup)parent.Target).Rows.Add(row);
                return;
            }

            if (frame.Target is TableCell cell)
            {
                ((TableRow)parent.Target).Cells.Add(cell);
                return;
            }

            if (frame.Target is ListItem item)
            {
                ((List)parent.Target).ListItems.Add(item);
                return;
            }

            if (frame.Target is Inline inline)
            {
                if (inline is AnchoredBlock)
                {
                    inline.CompleteInitialization();
                    CopyBaseline((Inline)frame.Source, inline);
                    frame.Source.CopyLocalFormattingTo(inline);
                }

                GetInlines(parent.Target).Add(inline);
                return;
            }

            var copy = (Block)frame.Target;
            CopyBlockShell((Block)frame.Source, copy);
            GetBlocks(parent.Target).Add(copy);
        }

        /// <summary>One ancestor position in the unfinished copy.</summary>
        /// <param name="Source">Original container.</param>
        /// <param name="Target">Detached copy.</param>
        /// <param name="Index">Next child to copy.</param>
        private readonly record struct Frame(TextElement Source, TextElement Target, int Index);
    }
}
