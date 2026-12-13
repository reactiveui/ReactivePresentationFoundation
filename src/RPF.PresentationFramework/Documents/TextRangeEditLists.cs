// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextRangeEditLists.cs.
namespace System.Windows.Documents;

/// <summary>Joins two paragraphs that follow one another across the sections, lists and list items between them, as TextRangeEditLists.MergeParagraphs does.</summary>
internal static class TextRangeEditLists
{
    /// <summary>Moves the second of two following paragraphs to the end of the first one and merges their content.</summary>
    /// <param name="first">The first paragraph.</param>
    /// <param name="second">The paragraph that follows it in the reading order.</param>
    /// <param name="removed">Receives the paragraph that no longer exists after the merge: the second, or the first when it was empty.</param>
    /// <returns>Whether the paragraphs were merged; false when something other than sections, lists and list items separates them.</returns>
    internal static bool MergeParagraphs(Paragraph first, Paragraph second, out Paragraph removed)
    {
        removed = second;
        if (!TryFindJoin(first, second, out var top, out var lowestCommon))
        {
            return false;
        }

        var secondItem = DetachSecond(second);
        var target = TextEditorLists.BlocksOf(first.Parent);
        if (target is null)
        {
            return false;
        }

        target.InsertAfter(first, second);
        var removedFirst = JoinContent(target, first, second);
        removed = removedFirst ? first : second;
        JoinNeighbours(removedFirst && ReferenceEquals(top, first) ? null : top, lowestCommon, secondItem);
        return true;
    }

    /// <summary>Takes the second paragraph out of its wrappers and removes the wrappers that stay empty.</summary>
    /// <param name="second">The paragraph.</param>
    /// <returns>The list item that the paragraph started and that still holds other content, or null.</returns>
    private static ListItem? DetachSecond(Paragraph second)
    {
        var secondItem = StartedItem(second);
        if (secondItem is { List: not null } && secondItem.PreviousListItem is null && second.NextBlock is List sublist)
        {
            HoistSublist(secondItem, second, sublist);
            secondItem = null;
        }

        if (second.Parent is { } parent)
        {
            _ = TextEditorLists.BlocksOf(parent)?.Remove(second);
            PruneEmptied(parent);
        }

        return secondItem;
    }

    /// <summary>Gets the list item that a paragraph starts.</summary>
    /// <param name="paragraph">The paragraph.</param>
    /// <returns>The list item, or null when the paragraph is not the first block of one.</returns>
    private static ListItem? StartedItem(Paragraph paragraph) =>
        paragraph.Parent is ListItem holder && ReferenceEquals(holder.Blocks.FirstBlock, paragraph) ? holder : null;

    /// <summary>Checks that nothing but the closing and opening tags of sections, lists and list items lies between two paragraphs, and finds where the two chains of ancestors meet.</summary>
    /// <param name="first">The first paragraph.</param>
    /// <param name="second">The second paragraph.</param>
    /// <param name="top">Receives the element below the common ancestor that holds the first paragraph, which is the paragraph itself when both have the same parent.</param>
    /// <param name="lowestCommon">Receives the lowest common ancestor.</param>
    /// <returns>Whether the paragraphs can be merged.</returns>
    private static bool TryFindJoin(Paragraph first, Paragraph second, out TextElement top, out DependencyObject? lowestCommon)
    {
        top = first;
        lowestCommon = FindLowestCommonAncestor(first, second);
        if (ReferenceEquals(first, second) || lowestCommon is null)
        {
            return false;
        }

        while (!ReferenceEquals(top.Parent, lowestCommon))
        {
            if (top.Parent is not TextElement closed || !AllowsParagraphMerging(closed) || !IsLastChild(top, closed))
            {
                return false;
            }

            top = closed;
        }

        var next = NextSibling(top);
        while (next is not null && !ReferenceEquals(next, second))
        {
            if (!AllowsParagraphMerging(next))
            {
                return false;
            }

            next = FirstChild(next);
        }

        return next is not null;
    }

    /// <summary>Finds the lowest element, or the document, that holds both paragraphs.</summary>
    /// <param name="first">The first paragraph.</param>
    /// <param name="second">The second paragraph.</param>
    /// <returns>The common ancestor, or null when there is none.</returns>
    private static DependencyObject? FindLowestCommonAncestor(Paragraph first, Paragraph second)
    {
        for (var candidate = second.Parent; candidate is not null; candidate = (candidate as TextElement)?.Parent)
        {
            for (var chain = first.Parent; chain is not null; chain = (chain as TextElement)?.Parent)
            {
                if (ReferenceEquals(chain, candidate))
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    /// <summary>Gets whether a container lets paragraphs merge across its boundary: paragraphs, list items, lists and sections do.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether paragraphs merge across it.</returns>
    private static bool AllowsParagraphMerging(TextElement element) => element is Paragraph or ListItem or List or Section;

    /// <summary>Gets whether nothing follows an element in its parent.</summary>
    /// <param name="element">The element.</param>
    /// <param name="parent">The parent.</param>
    /// <returns>Whether the element is the last child.</returns>
    private static bool IsLastChild(TextElement element, TextElement parent) => parent switch
    {
        List list => ReferenceEquals(list.ListItems.LastListItem, element),
        ListItem item => ReferenceEquals(item.Blocks.LastBlock, element),
        Section section => ReferenceEquals(section.Blocks.LastBlock, element),
        _ => false,
    };

    /// <summary>Finds the element that follows an element in the list or block collection that holds it.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The next sibling, or null.</returns>
    private static TextElement? NextSibling(TextElement element) => element switch
    {
        ListItem item => item.NextListItem,
        Block block => block.NextBlock,
        _ => null,
    };

    /// <summary>Finds the first list item or block of a container.</summary>
    /// <param name="element">The container.</param>
    /// <returns>The first child, or null.</returns>
    private static TextElement? FirstChild(TextElement element) => element switch
    {
        List list => list.ListItems.FirstListItem,
        ListItem item => item.Blocks.FirstBlock,
        Section section => section.Blocks.FirstBlock,
        _ => null,
    };

    /// <summary>Takes the sublist of the first list item out when its paragraph is merged away, so the items of the sublist stay in the list in its place and no item shows two markers.</summary>
    /// <param name="item">The first list item of its list.</param>
    /// <param name="second">The paragraph that starts the item.</param>
    /// <param name="sublist">The list that follows the paragraph.</param>
    private static void HoistSublist(ListItem item, Paragraph second, List sublist)
    {
        var host = item.List!;
        var position = host.ListItems.IndexOf(item);
        var rest = new List<Block>();
        for (var next = sublist.NextBlock; next is not null; next = next.NextBlock)
        {
            rest.Add(next);
        }

        _ = item.Blocks.Remove(second);
        _ = item.Blocks.Remove(sublist);
        foreach (var block in rest)
        {
            _ = item.Blocks.Remove(block);
        }

        for (var moved = sublist.ListItems.FirstListItem; moved is not null; moved = sublist.ListItems.FirstListItem)
        {
            _ = sublist.ListItems.Remove(moved);
            host.ListItems.Insert(position, moved);
            position++;
        }

        if (rest.Count == 0)
        {
            _ = host.ListItems.Remove(item);
        }
        else
        {
            foreach (var block in rest)
            {
                item.Blocks.Add(block);
            }
        }

        PruneEmptied(host);
    }

    /// <summary>Removes the sections, list items and lists that have no content left, from the innermost outwards.</summary>
    /// <param name="container">The container that lost a child.</param>
    private static void PruneEmptied(DependencyObject container)
    {
        while (true)
        {
            if (container is ListItem { Blocks.Count: 0, List: { } list } item)
            {
                _ = list.ListItems.Remove(item);
                container = list;
            }
            else if (container is List { ListItems.Count: 0, Parent: { } listParent } emptyList)
            {
                _ = TextEditorLists.BlocksOf(listParent)?.Remove(emptyList);
                container = listParent;
            }
            else if (container is Section { Blocks.Count: 0, Parent: { } sectionParent } section)
            {
                _ = TextEditorLists.BlocksOf(sectionParent)?.Remove(section);
                container = sectionParent;
            }
            else
            {
                return;
            }
        }
    }

    /// <summary>Merges the content of two following paragraphs: an empty one goes away and the other keeps its formatting, otherwise the second one is moved into the first.</summary>
    /// <param name="blocks">The blocks that hold both paragraphs.</param>
    /// <param name="first">The first paragraph.</param>
    /// <param name="second">The second paragraph.</param>
    /// <returns>Whether the first paragraph was removed.</returns>
    private static bool JoinContent(BlockCollection blocks, Paragraph first, Paragraph second)
    {
        if (TextEditorLists.HasNoTextContent(second))
        {
            _ = blocks.Remove(second);
            return false;
        }

        if (TextEditorLists.HasNoTextContent(first))
        {
            _ = blocks.Remove(first);
            return true;
        }

        var moved = new List<Inline>(second.Inlines);
        foreach (var inline in moved)
        {
            _ = second.Inlines.Remove(inline);
            first.Inlines.Add(inline);
        }

        _ = blocks.Remove(second);
        return false;
    }

    /// <summary>Joins the list item that held the second paragraph, and the lists that now touch, where the paragraphs were merged.</summary>
    /// <param name="top">The element below the common ancestor that ends at the join, or null when the first paragraph was removed.</param>
    /// <param name="lowestCommon">The lowest common ancestor.</param>
    /// <param name="secondItem">The list item that the second paragraph started, or null.</param>
    private static void JoinNeighbours(TextElement? top, DependencyObject? lowestCommon, ListItem? secondItem)
    {
        if (top is null || !ReferenceEquals(top.Parent, lowestCommon))
        {
            return;
        }

        var following = NextSibling(top);
        if (top is ListItem preceding && following is ListItem item && ReferenceEquals(item, secondItem))
        {
            MergeItemRemainder(preceding, item);
            return;
        }

        if (top is List one && following is List two)
        {
            TextEditorLists.MergeLists(one, two);
        }
    }

    /// <summary>Moves the blocks of a list item to the end of the item before it and joins the lists that now touch.</summary>
    /// <param name="preceding">The list item that takes the blocks.</param>
    /// <param name="item">The list item that is emptied and removed.</param>
    private static void MergeItemRemainder(ListItem preceding, ListItem item)
    {
        var before = preceding.Blocks.LastBlock;
        var first = item.Blocks.FirstBlock;
        var moved = new List<Block>(item.Blocks);
        foreach (var block in moved)
        {
            _ = item.Blocks.Remove(block);
            preceding.Blocks.Add(block);
        }

        _ = item.List?.ListItems.Remove(item);
        if (before is List left && first is List right)
        {
            TextEditorLists.MergeLists(left, right);
        }
    }
}
