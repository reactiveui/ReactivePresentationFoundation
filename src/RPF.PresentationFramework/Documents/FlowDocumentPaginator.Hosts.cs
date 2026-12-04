// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <content>Creates the editors that lay out a copy of the document.</content>
internal sealed partial class FlowDocumentPaginator
{
    /// <summary>Creates a read-only editor with an independent copy of the document, whose user interface elements are replaced by stand-ins that only take their room.</summary>
    /// <param name="document">The document to copy.</param>
    /// <returns>The editor.</returns>
    internal static RichTextBox CreateDocumentHost(FlowDocument document)
    {
        var copy = document.Clone();
        ReplaceElements(copy.Blocks);
        return CreateHost(copy);
    }

    /// <summary>Replaces the user interface elements of block containers by stand-ins.</summary>
    /// <param name="blocks">The blocks.</param>
    private static void ReplaceElements(BlockCollection blocks)
    {
        foreach (var block in blocks)
        {
            ReplaceElements(block);
        }
    }

    /// <summary>Replaces the user interface elements of a block and of the blocks inside it.</summary>
    /// <param name="block">The block.</param>
    private static void ReplaceElements(Block block)
    {
        if (block is BlockUIContainer { Child: { } child } container)
        {
            container.Child = new FlowMeasureProxy(child);
        }
        else if (block is Section section)
        {
            ReplaceElements(section.Blocks);
        }
        else if (block is List list)
        {
            ReplaceListElements(list);
        }
        else if (block is Table table)
        {
            ReplaceTableElements(table);
        }
        else if (block is Paragraph paragraph)
        {
            ReplaceInlineElements(paragraph.Inlines);
        }
    }

    /// <summary>Replaces the user interface elements in the items of a list.</summary>
    /// <param name="list">The list.</param>
    private static void ReplaceListElements(List list)
    {
        foreach (var item in list.ListItems)
        {
            ReplaceElements(item.Blocks);
        }
    }

    /// <summary>Replaces the user interface elements in the cells of a table.</summary>
    /// <param name="table">The table.</param>
    private static void ReplaceTableElements(Table table)
    {
        foreach (var group in table.RowGroups)
        {
            foreach (var row in group.Rows)
            {
                foreach (var cell in row.Cells)
                {
                    ReplaceElements(cell.Blocks);
                }
            }
        }
    }

    /// <summary>Replaces the user interface elements in the floaters and figures of a paragraph.</summary>
    /// <param name="inlines">The inlines.</param>
    private static void ReplaceInlineElements(InlineCollection inlines)
    {
        foreach (var inline in inlines)
        {
            if (inline is AnchoredBlock anchored)
            {
                ReplaceElements(anchored.Blocks);
            }
            else if (inline is Span span)
            {
                ReplaceInlineElements(span.Inlines);
            }
        }
    }

    /// <summary>Creates the editor that shows one column: a view of the shared layout, or an editor with its own copy of the document when the layout cannot be shared.</summary>
    /// <param name="slab">The band of the document the column shows.</param>
    /// <returns>The editor.</returns>
    private RichTextBox CreateColumnHost(in FlowSlab slab)
    {
        if (!_sharesLayout || _layoutHost is not { } source)
        {
            var own = CreateDocumentHost(_document);
            own.PageContext = GetPageContext();
            return own;
        }

        var view = new RichTextBox { IsReadOnly = true, IsDocumentEnabled = true, Template = HostTemplate, Background = _document.Background };
        view.LayoutSource = source;
        view.SetRenderBand(slab.Top, slab.Bottom);
        return view;
    }
}
