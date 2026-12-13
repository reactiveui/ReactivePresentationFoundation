// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextRangeEditLists.cs.
namespace System.Windows.Documents;

/// <summary>Changes the structure of lists, list items and paragraphs on the block tree.</summary>
internal static partial class TextEditorLists
{
    /// <summary>Gets the blocks of an element that holds blocks.</summary>
    /// <param name="parent">The element.</param>
    /// <returns>The block collection, or null when the element holds no blocks.</returns>
    internal static BlockCollection? BlocksOf(DependencyObject? parent) => parent switch
    {
        FlowDocument document => document.Blocks,
        Section section => section.Blocks,
        ListItem item => item.Blocks,
        TableCell cell => cell.Blocks,
        AnchoredBlock anchored => anchored.Blocks,
        _ => null,
    };

    /// <summary>Merges two lists that stand next to each other whatever their marker styles, and gives the content the flow direction of the first (TextRangeEditLists.MergeLists).</summary>
    /// <param name="target">The first list.</param>
    /// <param name="source">The list that follows it.</param>
    internal static void MergeLists(List target, List source) => AppendItems(target, source);

    /// <summary>Gets the list item that holds a block directly, as TextPointerBase.GetListItem does for the paragraph of a position.</summary>
    /// <param name="block">The block.</param>
    /// <returns>The list item, or null when the parent of the block is no list item.</returns>
    private static ListItem? ParentListItem(Block block) => block.Parent as ListItem;

    /// <summary>Finds the list item that a paragraph starts, which the marker of the item stands before.</summary>
    /// <param name="block">The block.</param>
    /// <returns>The list item, or null when the block is not the first block of a list item.</returns>
    private static ListItem? ImmediateListItem(Block block) =>
        block.Parent is ListItem item && ReferenceEquals(item.Blocks.FirstBlock, block) ? item : null;

    /// <summary>Gets whether the first and last block lie in one list (TextRangeEditLists.IsRangeWithinSingleList).</summary>
    /// <param name="range">The paragraphs.</param>
    /// <returns>Whether the range is within a single list.</returns>
    private static bool IsRangeWithinSingleList(ParagraphRange range)
    {
        var start = ParentListItem(range.First);
        var end = ParentListItem(range.Last);
        if (start is null || end is null)
        {
            return false;
        }

        if (ReferenceEquals(start.Parent, end.Parent))
        {
            return true;
        }

        if (!range.EndsAtParagraphEnd)
        {
            return false;
        }

        for (TextElement current = range.Last; current.Parent is TextElement parent && IsLastChild(current, parent); current = parent)
        {
            if (ReferenceEquals(parent, start.Parent))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets whether nothing follows an element in its parent.</summary>
    /// <param name="element">The element.</param>
    /// <param name="parent">The parent of the element.</param>
    /// <returns>Whether the element is the last block, list item or inline of the parent.</returns>
    private static bool IsLastChild(TextElement element, TextElement parent) => parent switch
    {
        List list => ReferenceEquals(list.ListItems.LastListItem, element),
        ListItem item => ReferenceEquals(item.Blocks.LastBlock, element),
        Section section => ReferenceEquals(section.Blocks.LastBlock, element),
        TableCell cell => ReferenceEquals(cell.Blocks.LastBlock, element),
        AnchoredBlock anchored => ReferenceEquals(anchored.Blocks.LastBlock, element),
        _ => false,
    };

    /// <summary>Makes the blocks of a range list items of a new list, or splits the list item that holds them.</summary>
    /// <param name="range">The paragraphs.</param>
    /// <param name="style">The marker style of the new list.</param>
    /// <returns>Whether the blocks were converted.</returns>
    private static bool ConvertParagraphsToListItems(ParagraphRange range, TextMarkerStyle style)
    {
        var parent = range.First.Parent;
        var blocks = BlocksOf(parent);
        if (blocks is null || !ReferenceEquals(parent, range.Last.Parent) || (parent is ListItem && ReferenceEquals(blocks.FirstBlock, range.First)))
        {
            return false;
        }

        var first = blocks.IndexOf(range.First);
        var last = blocks.IndexOf(range.Last);
        if (first < 0 || last < first || ContainsStructure(blocks, first, last))
        {
            return false;
        }

        if (parent is ListItem)
        {
            SplitItemAtBlocks(blocks, first, last);
        }
        else
        {
            WrapInList(blocks, first, last, style);
        }

        return true;
    }

    /// <summary>Gets whether a run of blocks holds a table or a section, which are not turned into list items.</summary>
    /// <param name="blocks">The blocks.</param>
    /// <param name="first">The index of the first block.</param>
    /// <param name="last">The index of the last block.</param>
    /// <returns>Whether a table or section is among them.</returns>
    private static bool ContainsStructure(BlockCollection blocks, int first, int last)
    {
        for (var index = first; index <= last; index++)
        {
            if (blocks[index] is Table or Section)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Splits a list item so that each of the blocks of a run starts a list item of its own.</summary>
    /// <param name="blocks">The blocks of the list item.</param>
    /// <param name="first">The index of the first block.</param>
    /// <param name="last">The index of the last block.</param>
    private static void SplitItemAtBlocks(BlockCollection blocks, int first, int last)
    {
        var run = new List<Block>(last - first + 1);
        for (var index = first; index <= last; index++)
        {
            run.Add(blocks[index]);
        }

        foreach (var block in run)
        {
            SplitItemBefore(block);
        }
    }

    /// <summary>Moves a block and the blocks after it from their list item to a new list item that follows it.</summary>
    /// <param name="block">The block that starts the new item.</param>
    private static void SplitItemBefore(Block block)
    {
        if (block.Parent is not ListItem item || item.List is not { } list)
        {
            return;
        }

        var index = item.Blocks.IndexOf(block);
        if (index <= 0)
        {
            return;
        }

        var tail = new ListItem();
        CopyItemShell(item, tail);
        MoveBlocks(item.Blocks, index, tail.Blocks);
        list.ListItems.InsertAfter(item, tail);
    }

    /// <summary>Wraps a run of sibling blocks in a new list with one list item for each block.</summary>
    /// <param name="blocks">The blocks that hold the run.</param>
    /// <param name="first">The index of the first block.</param>
    /// <param name="last">The index of the last block.</param>
    /// <param name="style">The marker style of the list.</param>
    private static void WrapInList(BlockCollection blocks, int first, int last, TextMarkerStyle style)
    {
        var flowDirection = blocks[first].FlowDirection;
        var list = new List { MarkerStyle = style };
        var run = new List<Block>(last - first + 1);
        for (var index = first; index <= last; index++)
        {
            run.Add(blocks[index]);
        }

        foreach (var block in run)
        {
            _ = blocks.Remove(block);
        }

        blocks.Insert(first, list);
        foreach (var block in run)
        {
            AddAsListItem(list, block);
        }

        SetBlockFlowDirection(list, flowDirection);
    }

    /// <summary>Adds a block to a list as a new list item, or as a sublist of the item before it when the block is a list.</summary>
    /// <param name="list">The list.</param>
    /// <param name="block">The block.</param>
    private static void AddAsListItem(List list, Block block)
    {
        if (block is List && list.ListItems.LastListItem is { } previous)
        {
            previous.Blocks.Add(block);
            return;
        }

        // A paragraph loses its own margin, padding and text indent, as in Word, because the list gives the item its indentation.
        if (block is not List)
        {
            block.ClearValue(Block.MarginProperty);
            block.ClearValue(Block.PaddingProperty);
            block.ClearValue(Paragraph.TextIndentProperty);
        }

        var item = new ListItem();
        item.Blocks.Add(block);
        list.ListItems.Add(item);
    }

    /// <summary>Makes the list items of a range paragraphs, in the previous list item, or in place of the list when the range starts the list.</summary>
    /// <param name="range">The paragraphs.</param>
    private static void ConvertListItemsToParagraphs(ParagraphRange range)
    {
        var first = ParentListItem(range.First);
        var last = ParentListItem(range.Last);
        if (first is null || last is null || !ReferenceEquals(first.Parent, last.Parent) || first.Parent is not List list)
        {
            return;
        }

        var firstIndex = list.ListItems.IndexOf(first);
        var lastIndex = list.ListItems.IndexOf(last);
        var items = ItemsBetween(list, firstIndex, lastIndex);
        if (firstIndex > 0)
        {
            var leading = list.ListItems[firstIndex - 1];
            MoveItemBlocks(items, leading.Blocks, list);
            return;
        }

        if (lastIndex + 1 < list.ListItems.Count)
        {
            _ = SplitListAt(list, lastIndex + 1);
        }

        var parentBlocks = BlocksOf(list.Parent);
        if (parentBlocks is null)
        {
            return;
        }

        var position = parentBlocks.IndexOf(list);
        var flowDirection = list.FlowDirection;
        parentBlocks.RemoveAt(position);
        foreach (var item in items)
        {
            position = InsertItemBlocks(item, parentBlocks, position, flowDirection);
        }
    }

    /// <summary>Takes the list items from a list.</summary>
    /// <param name="list">The list.</param>
    /// <param name="first">The index of the first item.</param>
    /// <param name="last">The index of the last item.</param>
    /// <returns>The items.</returns>
    private static List<ListItem> ItemsBetween(List list, int first, int last)
    {
        var items = new List<ListItem>(last - first + 1);
        for (var index = first; index <= last; index++)
        {
            items.Add(list.ListItems[index]);
        }

        return items;
    }

    /// <summary>Moves the blocks of list items to the end of another collection and removes the items from their list.</summary>
    /// <param name="items">The items.</param>
    /// <param name="target">The collection that takes the blocks.</param>
    /// <param name="list">The list that holds the items.</param>
    private static void MoveItemBlocks(List<ListItem> items, BlockCollection target, List list)
    {
        foreach (var item in items)
        {
            _ = list.ListItems.Remove(item);
            if (item.Blocks.Count == 0)
            {
                target.Add(new Paragraph());
                continue;
            }

            MoveBlocks(item.Blocks, 0, target);
        }
    }

    /// <summary>Inserts the blocks of a list item into a collection, as a paragraph when the item is empty.</summary>
    /// <param name="item">The list item.</param>
    /// <param name="target">The collection.</param>
    /// <param name="position">The index to insert at.</param>
    /// <param name="flowDirection">The flow direction of the list that held the item.</param>
    /// <returns>The index after the inserted blocks.</returns>
    private static int InsertItemBlocks(ListItem item, BlockCollection target, int position, FlowDirection flowDirection)
    {
        if (item.Blocks.Count == 0)
        {
            target.Insert(position, new Paragraph());
            return position + 1;
        }

        var blocks = new List<Block>(item.Blocks);
        item.Blocks.Clear();
        foreach (var block in blocks)
        {
            if (block.FlowDirection != flowDirection)
            {
                block.FlowDirection = flowDirection;
            }

            target.Insert(position, block);
            position++;
        }

        return position;
    }

    /// <summary>Moves the blocks of a collection from an index on to the end of another collection.</summary>
    /// <param name="source">The source blocks.</param>
    /// <param name="from">The first index to move.</param>
    /// <param name="target">The collection that takes the blocks.</param>
    private static void MoveBlocks(BlockCollection source, int from, BlockCollection target)
    {
        var moved = new List<Block>(source.Count - from);
        for (var index = from; index < source.Count; index++)
        {
            moved.Add(source[index]);
        }

        foreach (var block in moved)
        {
            _ = source.Remove(block);
            target.Add(block);
        }
    }

    /// <summary>Moves the list items from an index on to a new list of the same kind that follows the list.</summary>
    /// <param name="list">The list.</param>
    /// <param name="index">The index of the first item that moves.</param>
    /// <returns>The new list.</returns>
    private static List SplitListAt(List list, int index)
    {
        var tail = CloneListShell(list);
        foreach (var item in ItemsBetween(list, index, list.ListItems.Count - 1))
        {
            _ = list.ListItems.Remove(item);
            tail.ListItems.Add(item);
        }

        BlocksOf(list.Parent)?.InsertAfter(list, tail);
        return tail;
    }

    /// <summary>Creates an empty list with every local value of another list, as TextRangeEdit.InsertElementClone does.</summary>
    /// <param name="list">The list to copy.</param>
    /// <returns>The new list.</returns>
    private static List CloneListShell(List list)
    {
        var copy = new List();
        list.CopyLocalEditingValuesTo(copy);
        return copy;
    }

    /// <summary>Copies every local value of a list item to the item that continues it, as TextRangeEdit.InsertElementClone does.</summary>
    /// <param name="source">The item.</param>
    /// <param name="target">The continuation.</param>
    private static void CopyItemShell(ListItem source, ListItem target)
    {
        source.CopyLocalEditingValuesTo(target);
    }

    /// <summary>Moves the items of a list to the end of another list and removes the emptied list.</summary>
    /// <param name="target">The list that takes the items.</param>
    /// <param name="source">The list that is merged into it.</param>
    private static void AppendItems(List target, List source)
    {
        foreach (var item in ItemsBetween(source, 0, source.ListItems.Count - 1))
        {
            _ = source.ListItems.Remove(item);
            target.ListItems.Add(item);
            SetBlocksFlowDirection(item.Blocks, target.FlowDirection);
        }

        _ = BlocksOf(source.Parent)?.Remove(source);
    }

    /// <summary>Moves the list items of a range into a nested list of the item before them.</summary>
    /// <param name="range">The paragraphs.</param>
    private static void IndentListItems(ParagraphRange range)
    {
        var first = ImmediateListItem(range.First);
        var last = ImmediateListItem(range.Last);
        if (first is null || last is null || !ReferenceEquals(first.Parent, last.Parent) || first.Parent is not List list)
        {
            return;
        }

        var firstIndex = list.ListItems.IndexOf(first);
        if (firstIndex == 0)
        {
            return;
        }

        var leading = list.ListItems[firstIndex - 1];
        var indented = CloneListShell(list);
        foreach (var item in ItemsBetween(list, firstIndex, list.ListItems.IndexOf(last)))
        {
            _ = list.ListItems.Remove(item);
            indented.ListItems.Add(item);
        }

        leading.Blocks.Add(indented);
        FlattenTrailingSublist(last, indented);
        if (PrecedingList(leading.Blocks, indented) is not { } preceding)
        {
            return;
        }

        AppendItems(preceding, indented);
    }

    /// <summary>Finds the list that stands right before a block.</summary>
    /// <param name="blocks">The blocks that hold the block.</param>
    /// <param name="block">The block.</param>
    /// <returns>The list, or null when the block before is no list or there is none.</returns>
    private static List? PrecedingList(BlockCollection blocks, Block block)
    {
        var index = blocks.IndexOf(block);
        return index > 0 ? blocks[index - 1] as List : null;
    }

    /// <summary>Turns the sublist at the end of the last indented item into items that follow it in the indented list.</summary>
    /// <param name="last">The last indented item.</param>
    /// <param name="indented">The indented list.</param>
    private static void FlattenTrailingSublist(ListItem last, List indented)
    {
        if (last.Blocks.Count != 2 || last.Blocks[0] is not Paragraph || last.Blocks[1] is not List nested)
        {
            return;
        }

        var position = indented.ListItems.IndexOf(last);
        _ = last.Blocks.Remove(nested);
        foreach (var item in ItemsBetween(nested, 0, nested.ListItems.Count - 1))
        {
            _ = nested.ListItems.Remove(item);
            position++;
            indented.ListItems.Insert(position, item);
        }
    }

    /// <summary>Moves the list items of a range out of their list by one level.</summary>
    /// <param name="range">The paragraphs.</param>
    /// <returns>Whether the items moved.</returns>
    private static bool UnindentListItems(ParagraphRange range)
    {
        if (!IsRangeWithinSingleList(range))
        {
            return false;
        }

        var first = ParentListItem(range.First);
        var last = ParentListItem(range.Last);
        if (first is null || last is null)
        {
            return false;
        }

        last = AncestorUnder(last, first.Parent);
        if (last is null || first.Parent is not List list)
        {
            return false;
        }

        var firstIndex = list.ListItems.IndexOf(first);
        var lastIndex = list.ListItems.IndexOf(last);
        if (lastIndex + 1 < list.ListItems.Count)
        {
            _ = SplitListAt(list, lastIndex + 1);
        }

        if (firstIndex > 0)
        {
            list = SplitListAt(list, firstIndex);
        }

        if (list.Parent is ListItem outer)
        {
            UnindentIntoOuterList(list, outer, last);
        }
        else
        {
            UnwrapList(list);
        }

        return true;
    }

    /// <summary>Finds the item of a list that holds an item, possibly through nested lists.</summary>
    /// <param name="item">The item.</param>
    /// <param name="parent">The list.</param>
    /// <returns>The item whose parent is the list, or null.</returns>
    private static ListItem? AncestorUnder(ListItem item, DependencyObject? parent)
    {
        for (var current = item; current is not null; current = current.List?.Parent as ListItem)
        {
            if (ReferenceEquals(current.Parent, parent))
            {
                return current;
            }
        }

        return null;
    }

    /// <summary>Moves the items of a nested list to the list of the item that holds it, after that item.</summary>
    /// <param name="list">The nested list, which holds only the items to move.</param>
    /// <param name="outer">The item that holds the list.</param>
    /// <param name="last">The last item that moves.</param>
    private static void UnindentIntoOuterList(List list, ListItem outer, ListItem last)
    {
        if (outer.List is not { } outerList)
        {
            return;
        }

        var blocks = outer.Blocks;
        var listIndex = blocks.IndexOf(list);
        var trailing = new List<Block>(blocks.Count - listIndex);
        for (var index = listIndex + 1; index < blocks.Count; index++)
        {
            trailing.Add(blocks[index]);
        }

        _ = blocks.Remove(list);
        foreach (var block in trailing)
        {
            _ = blocks.Remove(block);
        }

        var position = outerList.ListItems.IndexOf(outer);
        if (blocks.Count == 0)
        {
            _ = outerList.ListItems.Remove(outer);
        }
        else
        {
            position++;
        }

        foreach (var item in ItemsBetween(list, 0, list.ListItems.Count - 1))
        {
            _ = list.ListItems.Remove(item);
            outerList.ListItems.Insert(position, item);
            position++;
        }

        AppendTrailingBlocks(last, trailing);
    }

    /// <summary>Adds the blocks that followed a nested list to the last item that left it, and joins the lists that then touch.</summary>
    /// <param name="last">The last item.</param>
    /// <param name="trailing">The blocks.</param>
    private static void AppendTrailingBlocks(ListItem last, List<Block> trailing)
    {
        foreach (var block in trailing)
        {
            var previous = last.Blocks.LastBlock;
            if (previous is List before && block is List after)
            {
                AppendItems(before, after);
                continue;
            }

            last.Blocks.Add(block);
        }
    }

    /// <summary>Replaces a list that sits among plain blocks by the blocks of its items.</summary>
    /// <param name="list">The list.</param>
    private static void UnwrapList(List list)
    {
        var blocks = BlocksOf(list.Parent);
        if (blocks is null)
        {
            return;
        }

        var items = ItemsBetween(list, 0, list.ListItems.Count - 1);
        var position = blocks.IndexOf(list);
        var flowDirection = list.FlowDirection;
        blocks.RemoveAt(position);
        foreach (var item in items)
        {
            position = InsertItemBlocks(item, blocks, position, flowDirection);
        }
    }
}
