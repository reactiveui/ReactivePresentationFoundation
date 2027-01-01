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
            _frames.Push(new(source, target, target.Blocks.Count));
        }

        /// <summary>Advances by at least one unit, then yields at the timestamp deadline.</summary>
        /// <param name="deadline">The stopwatch timestamp deadline.</param>
        /// <returns>Whether every top level block is attached.</returns>
        internal bool Advance(long deadline)
        {
            while (_frames.TryPop(out var frame))
            {
                if (frame.Source is List list)
                {
                    CopyNextItem(frame, list);
                }
                else
                {
                    CopyNextBlock(frame, GetBlocks(frame.Source));
                }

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
            FlowDocument document => document.Blocks,
            Section section => section.Blocks,
            ListItem item => item.Blocks,
            _ => throw new InvalidOperationException("The pagination copy frame does not contain blocks."),
        };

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
            if (block is Section or List)
            {
                Block shell = block is Section ? new Section() : new List();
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

            if (frame.Target is ListItem item)
            {
                ((List)parent.Target).ListItems.Add(item);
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
