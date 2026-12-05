// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextRangeEditLists.cs.
namespace System.Windows.Documents;

/// <summary>Applies a flow direction to paragraphs and splits the lists that the paragraphs share with their neighbours.</summary>
internal static partial class TextEditorLists
{
    /// <summary>The difference of the left and right margins under which they count as equal.</summary>
    private const double MarginTolerance = 1e-9;

    /// <summary>Sets the flow direction of the paragraphs of a range, and of the lists that hold them.</summary>
    /// <param name="document">The document.</param>
    /// <param name="range">The first and last paragraph.</param>
    /// <param name="value">The new flow direction.</param>
    internal static void ApplyFlowDirection(FlowDocument document, ParagraphRange range, FlowDirection value)
    {
        var paragraphs = ParagraphsOf(document, range);
        var lists = new List<List>();
        foreach (var paragraph in paragraphs)
        {
            if (OutermostList(paragraph) is not { } list)
            {
                SetBlockFlowDirection(paragraph, value);
            }
            else if (!lists.Contains(list))
            {
                lists.Add(list);
            }
        }

        foreach (var list in lists)
        {
            ApplyFlowDirectionToItems(list, paragraphs, value);
        }
    }

    /// <summary>Finds the list that holds a paragraph and is not nested in another list.</summary>
    /// <param name="paragraph">The paragraph.</param>
    /// <returns>The list, or null when the paragraph is in no list.</returns>
    private static List? OutermostList(Paragraph paragraph)
    {
        List? outermost = null;
        for (var parent = paragraph.Parent; parent is TextElement element; parent = element.Parent)
        {
            if (element is List list)
            {
                outermost = list;
            }
        }

        return outermost;
    }

    /// <summary>Finds the item of a list that holds a paragraph, possibly in a nested list.</summary>
    /// <param name="paragraph">The paragraph.</param>
    /// <param name="list">The list.</param>
    /// <returns>The item whose parent is the list, or null.</returns>
    private static ListItem? ItemOf(Paragraph paragraph, List list)
    {
        for (var parent = paragraph.Parent; parent is TextElement element; parent = element.Parent)
        {
            if (element is ListItem item && ReferenceEquals(item.Parent, list))
            {
                return item;
            }
        }

        return null;
    }

    /// <summary>Gives the items of a list that hold paragraphs of the range the new flow direction, splitting the list before the first and after the last of them.</summary>
    /// <param name="list">The list.</param>
    /// <param name="paragraphs">The paragraphs of the range.</param>
    /// <param name="value">The new flow direction.</param>
    private static void ApplyFlowDirectionToItems(List list, List<Paragraph> paragraphs, FlowDirection value)
    {
        if (list.FlowDirection == value)
        {
            return;
        }

        var first = int.MaxValue;
        var last = -1;
        foreach (var paragraph in paragraphs)
        {
            if (ItemOf(paragraph, list) is not { } item)
            {
                continue;
            }

            var index = list.ListItems.IndexOf(item);
            first = Math.Min(first, index);
            last = Math.Max(last, index);
        }

        if (last < 0)
        {
            return;
        }

        if (last + 1 < list.ListItems.Count)
        {
            _ = SplitListAt(list, last + 1);
        }

        var covered = first > 0 ? SplitListAt(list, first) : list;
        SetBlockFlowDirection(covered, value);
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
                foreach (var child in item.Blocks)
                {
                    SetBlockFlowDirection(child, value);
                }
            }
        }

        if (block.FlowDirection == value)
        {
            return;
        }

        block.FlowDirection = value;
        var margin = block.Margin;
        if (Math.Abs(margin.Left - margin.Right) > MarginTolerance)
        {
            block.Margin = new(margin.Right, margin.Top, margin.Left, margin.Bottom);
        }
    }
}
