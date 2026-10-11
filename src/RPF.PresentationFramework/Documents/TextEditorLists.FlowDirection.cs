// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextRangeEditLists.cs.
namespace System.Windows.Documents;

/// <summary>Applies a flow direction to paragraphs and splits the lists that the paragraphs share with their neighbours.</summary>
internal static partial class TextEditorLists
{
    /// <summary>Sets the flow direction of the paragraphs of a range, and of the lists that hold them (TextRangeEdit.SetParagraphProperty for the flow direction).</summary>
    /// <param name="document">The document.</param>
    /// <param name="range">The first and last paragraph.</param>
    /// <param name="value">The new flow direction.</param>
    internal static void ApplyFlowDirection(FlowDocument document, ParagraphRange range, FlowDirection value)
    {
        if (!SplitListsForFlowDirectionChange(range, value))
        {
            return;
        }

        var startList = AncestorListItem(range.First)?.List;
        var processed = new List<List>();
        foreach (var paragraph in ParagraphsOf(document, range))
        {
            if (FindWalkedList(paragraph, startList) is not { } list)
            {
                SetBlockFlowDirection(paragraph, value);
            }
            else if (!processed.Contains(list))
            {
                processed.Add(list);
                SetBlockFlowDirection(list, value);
            }
        }
    }

    /// <summary>Gets the closest list item that holds a block, crossing sections, table cells and anchored blocks (TextPointer.GetListAncestor).</summary>
    /// <param name="block">The block.</param>
    /// <returns>The list item, or null when the block is in no list item.</returns>
    private static ListItem? AncestorListItem(Block block)
    {
        for (var parent = block.Parent; parent is TextElement element; parent = element.Parent)
        {
            if (element is ListItem item)
            {
                return item;
            }
        }

        return null;
    }

    /// <summary>Finds the outermost list around a paragraph that does not surround the list at the start of the range.</summary>
    /// <param name="paragraph">The paragraph.</param>
    /// <param name="startList">The list that holds the start of the range, or null.</param>
    /// <returns>The list, or null when the walk reaches the paragraph itself.</returns>
    private static List? FindWalkedList(Paragraph paragraph, List? startList)
    {
        List? walked = null;
        for (var parent = paragraph.Parent; parent is TextElement element; parent = element.Parent)
        {
            if (element is List list && (startList is null || !Surrounds(list, startList)))
            {
                walked = list;
            }
        }

        return walked;
    }

    /// <summary>Gets whether a list holds another list, however deep.</summary>
    /// <param name="outer">The outer list.</param>
    /// <param name="inner">The inner list.</param>
    /// <returns>Whether the outer list is a proper ancestor of the inner list.</returns>
    private static bool Surrounds(List outer, List inner)
    {
        for (var parent = inner.Parent; parent is TextElement element; parent = element.Parent)
        {
            if (ReferenceEquals(element, outer))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Takes nested lists at the ends of a range out of their nesting when their direction differs, and splits the lists (TextRangeEditLists.SplitListsForFlowDirectionChange).</summary>
    /// <param name="range">The first and last paragraph.</param>
    /// <param name="value">The new flow direction.</param>
    /// <returns>Whether the lists could be split; false when a nested list cannot be unindented.</returns>
    private static bool SplitListsForFlowDirectionChange(ParagraphRange range, FlowDirection value)
    {
        var startItem = AncestorListItem(range.First);
        if (startItem?.List is { } startList && startList.FlowDirection != value)
        {
            while (startItem?.List is { Parent: ListItem } nested)
            {
                if (!UnindentListItems(new(range.First, LastParagraphOf(nested) ?? range.First)))
                {
                    return false;
                }

                startItem = AncestorListItem(range.First);
            }
        }

        if (!UnindentNestedEnd(range, startItem, value))
        {
            return false;
        }

        SplitAtStart(range, value);
        SplitAtEnd(range, value);
        return true;
    }

    /// <summary>Takes the nested list that holds the end of a range out of its nesting when its direction differs and it is not inside the list of the start.</summary>
    /// <param name="range">The first and last paragraph.</param>
    /// <param name="startItem">The list item that holds the start, after its own unindenting.</param>
    /// <param name="value">The new flow direction.</param>
    /// <returns>Whether the unindenting succeeded.</returns>
    private static bool UnindentNestedEnd(ParagraphRange range, ListItem? startItem, FlowDirection value)
    {
        var endItem = AncestorListItem(range.Last);
        if (endItem?.List is not { } endList || endList.FlowDirection == value || (startItem?.List is { } startList && Surrounds(startList, endList)))
        {
            return true;
        }

        while (endItem?.List is { Parent: ListItem } nested)
        {
            if (!UnindentWholeList(nested))
            {
                return false;
            }

            endItem = AncestorListItem(range.Last);
        }

        return true;
    }

    /// <summary>Takes a nested list out of the item that holds it, from its first paragraph to its last.</summary>
    /// <param name="nested">The nested list.</param>
    /// <returns>Whether the items moved.</returns>
    private static bool UnindentWholeList(List nested) =>
        FirstParagraphOf(nested) is { } first && LastParagraphOf(nested) is { } last && UnindentListItems(new(first, last));

    /// <summary>Splits the list before the item that holds the start of a range when the list has another direction.</summary>
    /// <param name="range">The first and last paragraph.</param>
    /// <param name="value">The new flow direction.</param>
    private static void SplitAtStart(ParagraphRange range, FlowDirection value)
    {
        if (AncestorListItem(range.First) is { PreviousListItem: not null, List: { } list } item && list.FlowDirection != value)
        {
            _ = SplitListAt(list, list.ListItems.IndexOf(item));
        }
    }

    /// <summary>Splits the top level list after the item that holds the end of a range when the list has another direction.</summary>
    /// <param name="range">The first and last paragraph.</param>
    /// <param name="value">The new flow direction.</param>
    private static void SplitAtEnd(ParagraphRange range, FlowDirection value)
    {
        if (AncestorListItem(range.Last) is not { List: { } list } item || list.FlowDirection == value)
        {
            return;
        }

        while (list.Parent is ListItem outer && outer.List is { } outerList)
        {
            item = outer;
            list = outerList;
        }

        if (item.NextListItem is not null)
        {
            _ = SplitListAt(list, list.ListItems.IndexOf(item) + 1);
        }
    }

    /// <summary>Finds the first paragraph of a list in reading order.</summary>
    /// <param name="list">The list.</param>
    /// <returns>The paragraph, or null when the list holds none.</returns>
    private static Paragraph? FirstParagraphOf(List list)
    {
        foreach (var item in list.ListItems)
        {
            foreach (var block in item.Blocks)
            {
                if (block is Paragraph paragraph)
                {
                    return paragraph;
                }

                if (block is List nested && FirstParagraphOf(nested) is { } found)
                {
                    return found;
                }
            }
        }

        return null;
    }

    /// <summary>Finds the last paragraph of a list in reading order.</summary>
    /// <param name="list">The list.</param>
    /// <returns>The paragraph, or null when the list holds none.</returns>
    private static Paragraph? LastParagraphOf(List list)
    {
        for (var item = list.ListItems.LastListItem; item is not null; item = item.PreviousListItem)
        {
            for (var block = item.Blocks.LastBlock; block is not null; block = block.PreviousBlock)
            {
                if (block is Paragraph paragraph)
                {
                    return paragraph;
                }

                if (block is List nested && LastParagraphOf(nested) is { } found)
                {
                    return found;
                }
            }
        }

        return null;
    }

    /// <summary>Sets the flow direction of a block, which a list passes on to the blocks of its items first, and mirrors the left and right margin when the direction changes.</summary>
    /// <param name="block">The block.</param>
    /// <param name="value">The new flow direction.</param>
    private static void SetBlockFlowDirection(Block block, FlowDirection value)
    {
        if (block is List list)
        {
            foreach (var item in list.ListItems)
            {
                SetBlocksFlowDirection(item.Blocks, value);
            }
        }

        if (block.FlowDirection == value)
        {
            return;
        }

        block.FlowDirection = value;
        var margin = block.Margin;
        if (!IsMarginAuto(margin))
        {
            block.Margin = new(margin.Right, margin.Top, margin.Left, margin.Bottom);
        }
    }

    /// <summary>Sets the flow direction of the paragraphs and lists among blocks, entering sections and tables on the way as the walk of WPF does.</summary>
    /// <param name="blocks">The blocks.</param>
    /// <param name="value">The new flow direction.</param>
    private static void SetBlocksFlowDirection(BlockCollection blocks, FlowDirection value)
    {
        foreach (var child in blocks)
        {
            if (child is Section section)
            {
                SetBlocksFlowDirection(section.Blocks, value);
            }
            else if (child is Table table)
            {
                SetTableFlowDirection(table, value);
            }
            else if (child is Paragraph or List or BlockUIContainer)
            {
                SetBlockFlowDirection(child, value);
            }
        }
    }

    /// <summary>Sets the flow direction of the paragraphs and lists in the cells of a table.</summary>
    /// <param name="table">The table.</param>
    /// <param name="value">The new flow direction.</param>
    private static void SetTableFlowDirection(Table table, FlowDirection value)
    {
        foreach (var group in table.RowGroups)
        {
            foreach (var row in group.Rows)
            {
                foreach (var cell in row.Cells)
                {
                    SetBlocksFlowDirection(cell.Blocks, value);
                }
            }
        }
    }

    /// <summary>Gets whether every side of a margin is automatic, which Paragraph.IsMarginAuto tests and which keeps the margin from being mirrored.</summary>
    /// <param name="margin">The margin.</param>
    /// <returns>Whether all four sides are not a number.</returns>
    private static bool IsMarginAuto(Thickness margin) =>
        double.IsNaN(margin.Left) && double.IsNaN(margin.Right) && double.IsNaN(margin.Top) && double.IsNaN(margin.Bottom);
}
