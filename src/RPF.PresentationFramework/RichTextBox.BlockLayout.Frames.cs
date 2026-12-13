// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <content>Lays out sections, lists and list items with a stack of frames instead of recursion, so that a layout built in slices of time can stop and go on inside them.</content>
public partial class RichTextBox
{
    /// <summary>Lays out the containers of blocks with a stack of frames.</summary>
    private sealed partial class FlowBlockLayoutBuilder
    {
        /// <summary>The containers that are being laid out, the innermost last.</summary>
        private readonly List<ContainerFrame> _frames = [];

        /// <summary>Checks whether a block is laid out as a container of other blocks: a section or a list.</summary>
        /// <param name="block">The block.</param>
        /// <returns>Whether the block holds blocks or list items.</returns>
        private static bool IsContainerBlock(Block block) => block is not (Paragraph or Table or BlockUIContainer);

        /// <summary>Lays out a block that holds other blocks or list items: a section, a list or a list item.</summary>
        /// <param name="element">The container.</param>
        /// <param name="parent">The box that receives the box of the container.</param>
        /// <param name="x">The left edge of the area of the container.</param>
        /// <param name="width">The width of the area of the container.</param>
        /// <param name="y">The bottom of the content so far.</param>
        /// <param name="pending">The pending bottom margin.</param>
        private void LayoutContainer(TextElement element, FlowBlockBox parent, double x, double width, ref double y, ref double pending)
        {
            var baseCount = _frames.Count;
            BeginContainer(element, parent, x, width, null, ref y, ref pending);
            _ = RunFrames(baseCount, long.MaxValue, ref y, ref pending);
        }

        /// <summary>Starts a top level block of the document.</summary>
        /// <param name="block">The block.</param>
        private void StartTopLevelBlock(Block block)
        {
            if (IsContainerBlock(block))
            {
                BeginContainer(block, _root, 0, _width, null, ref _blockBottom, ref _blockPending);
                return;
            }

            LayoutBlock(block, _root, 0, _width, ref _blockBottom, ref _blockPending);
        }

        /// <summary>Lays out the open containers above a depth of the stack, one step at a time, until they are done or a time has passed.</summary>
        /// <param name="baseCount">The number of frames that belong to an outer drive and are not touched.</param>
        /// <param name="deadline">The timestamp after which no further step is started, or the largest value for no limit.</param>
        /// <param name="y">The bottom of the content so far.</param>
        /// <param name="pending">The pending bottom margin.</param>
        /// <returns>Whether containers remain open because the time has passed.</returns>
        private bool RunFrames(int baseCount, long deadline, ref double y, ref double pending)
        {
            while (_frames.Count > baseCount)
            {
                if (_cancelled)
                {
                    _frames.RemoveRange(baseCount, _frames.Count - baseCount);
                    return false;
                }

                StepFrame(_frames[^1], ref y, ref pending);
                if (_frames.Count > baseCount && deadline != long.MaxValue && Stopwatch.GetTimestamp() >= deadline)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Does the next piece of work of the innermost container: lays out its next child, opens a container that is its next child, or completes it.</summary>
        /// <param name="frame">The innermost container.</param>
        /// <param name="y">The bottom of the content so far.</param>
        /// <param name="pending">The pending bottom margin.</param>
        private void StepFrame(ContainerFrame frame, ref double y, ref double pending)
        {
            var child = frame.TakeNext();
            if (child is null)
            {
                EndContainer(frame, ref y, ref pending);
                _frames.RemoveAt(_frames.Count - 1);
                if (frame.Owner is { } owner)
                {
                    FinishListItem(owner);
                }

                return;
            }

            if (frame.Element is List list)
            {
                frame.Waiting = new(list, frame.Number);
                _pendingMarker = frame.Waiting;
                BeginContainer(child, frame.Box, frame.ContentLeft, frame.ContentWidth, frame, ref y, ref pending);
                return;
            }

            if (child is Block block && !IsContainerBlock(block))
            {
                LayoutBlock(block, frame.Box, frame.ContentLeft, frame.ContentWidth, ref y, ref pending);
                return;
            }

            BeginContainer(child, frame.Box, frame.ContentLeft, frame.ContentWidth, null, ref y, ref pending);
        }

        /// <summary>Opens a container: resolves its box model, takes the space above it and pushes its frame.</summary>
        /// <param name="element">The container.</param>
        /// <param name="parent">The box that receives the box of the container.</param>
        /// <param name="x">The left edge of the area of the container.</param>
        /// <param name="width">The width of the area of the container.</param>
        /// <param name="owner">The frame of the list that the container is an item of, or null.</param>
        /// <param name="y">The bottom of the content so far.</param>
        /// <param name="pending">The pending bottom margin.</param>
        private void BeginContainer(TextElement element, FlowBlockBox parent, double x, double width, ContainerFrame? owner, ref double y, ref double pending)
        {
            var box = CreateBox(element, ResolveKind(element));
            var margin = box.Margin;
            var border = box.Border;
            var padding = box.Padding;
            var left = x + margin.Left;
            var boxWidth = Math.Max(0, width - margin.Left - margin.Right);
            var insetLeft = border.Left + padding.Left;
            var contentWidth = Math.Max(0, boxWidth - insetLeft - border.Right - padding.Right);
            var topOpen = border.Top == 0 && padding.Top == 0;
            if (owner?.Waiting is { } waiting)
            {
                waiting.ItemLeft = left;
                waiting.ItemRight = left + boxWidth;
            }

            pending = Math.Max(pending, margin.Top);
            var top = y + pending;
            if (!topOpen)
            {
                top = y + TakePending(pending);
                y = top + border.Top + padding.Top;
                pending = 0;
            }

            var frame = new ContainerFrame(element, parent, box, owner)
            {
                Left = left,
                BoxWidth = boxWidth,
                ContentLeft = left + insetLeft,
                ContentWidth = contentWidth,
                Top = top,
                TopOpen = topOpen,
                BottomOpen = border.Bottom == 0 && padding.Bottom == 0,
                TextStart = NextOffset(),
            };
            if (element is List)
            {
                FlushMarker(frame.ContentLeft, y + pending);
            }

            _frames.Add(frame);
        }

        /// <summary>Completes a container whose children were all laid out: takes the space below it and fixes its box.</summary>
        /// <param name="frame">The container.</param>
        /// <param name="y">The bottom of the content so far.</param>
        /// <param name="pending">The pending bottom margin.</param>
        private void EndContainer(ContainerFrame frame, ref double y, ref double pending)
        {
            var box = frame.Box;
            var margin = box.Margin;
            if (frame.BottomOpen)
            {
                pending = Math.Max(pending, margin.Bottom);
            }
            else
            {
                y += pending + box.Padding.Bottom + box.Border.Bottom;
                pending = margin.Bottom;
            }

            var top = frame.Top;
            if (frame.TopOpen && box.Children.Count > 0)
            {
                top = box.Children[0].Bounds.Y;
            }

            box.Bounds = new(frame.Left, top, frame.BoxWidth, Math.Max(0, y - top));
            box.TextStart = frame.TextStart;
            box.TextEnd = NextOffset();
            frame.Parent.Children.Add(box);
        }

        /// <summary>Places the marker of a list item that was laid out without a paragraph and gives the box of the item its marker.</summary>
        /// <param name="list">The frame of the list.</param>
        private void FinishListItem(ContainerFrame list)
        {
            var box = list.Box;
            if (box.Children.Count > 0)
            {
                var item = box.Children[^1];
                if (_pendingMarker is not null && item.Children.Count > 0)
                {
                    var content = item.ContentBounds;
                    FlushMarker(content.X, content.Y);
                }

                item.Marker = list.Waiting?.Placed;
            }

            _pendingMarker = null;
            list.Number++;
        }

        /// <summary>A container that is being laid out: where it is, and which of its children comes next.</summary>
        private sealed class ContainerFrame
        {
            /// <summary>Initializes a new instance of the <see cref="ContainerFrame"/> class.</summary>
            /// <param name="element">The container.</param>
            /// <param name="parent">The box that receives the box of the container.</param>
            /// <param name="box">The box of the container.</param>
            /// <param name="owner">The frame of the list that the container is an item of, or null.</param>
            internal ContainerFrame(TextElement element, FlowBlockBox parent, FlowBlockBox box, ContainerFrame? owner)
            {
                Element = element;
                Parent = parent;
                Box = box;
                Owner = owner;
                if (element is Section section)
                {
                    Blocks = section.Blocks;
                }
                else if (element is ListItem item)
                {
                    Blocks = item.Blocks;
                }
                else if (element is List list)
                {
                    Items = list.ListItems;
                    Number = list.StartIndex;
                }
            }

            /// <summary>Gets the container.</summary>
            internal TextElement Element { get; }

            /// <summary>Gets the box that receives the box of the container.</summary>
            internal FlowBlockBox Parent { get; }

            /// <summary>Gets the box of the container.</summary>
            internal FlowBlockBox Box { get; }

            /// <summary>Gets the frame of the list that the container is an item of, or null.</summary>
            internal ContainerFrame? Owner { get; }

            /// <summary>Gets or sets the left edge of the border box.</summary>
            internal double Left { get; set; }

            /// <summary>Gets or sets the width of the border box.</summary>
            internal double BoxWidth { get; set; }

            /// <summary>Gets or sets the left edge of the content.</summary>
            internal double ContentLeft { get; set; }

            /// <summary>Gets or sets the width of the content.</summary>
            internal double ContentWidth { get; set; }

            /// <summary>Gets or sets the top of the box.</summary>
            internal double Top { get; set; }

            /// <summary>Gets or sets a value indicating whether neither border nor padding separates the top margin from the first child.</summary>
            internal bool TopOpen { get; set; }

            /// <summary>Gets or sets a value indicating whether neither border nor padding separates the last child from the bottom margin.</summary>
            internal bool BottomOpen { get; set; }

            /// <summary>Gets or sets the first UTF-16 offset of the text of the container.</summary>
            internal int TextStart { get; set; }

            /// <summary>Gets or sets the number of the next item of a list.</summary>
            internal int Number { get; set; }

            /// <summary>Gets or sets the marker that waits for the first line of the item that is laid out.</summary>
            internal PendingMarker? Waiting { get; set; }

            /// <summary>Gets the blocks of a section or list item, or null.</summary>
            private BlockCollection? Blocks { get; }

            /// <summary>Gets the items of a list, or null.</summary>
            private ListItemCollection? Items { get; }

            /// <summary>Gets or sets the index of the next child.</summary>
            private int Index { get; set; }

            /// <summary>Takes the next child of the container.</summary>
            /// <returns>The next block or list item, or null when all were taken.</returns>
            internal TextElement? TakeNext()
            {
                var index = Index;
                TextElement? next = null;
                if (Items is { } items)
                {
                    next = index < items.Count ? items[index] : null;
                }
                else if (Blocks is { } blocks)
                {
                    next = index < blocks.Count ? blocks[index] : null;
                }

                Index = index + 1;
                return next;
            }
        }
    }
}
