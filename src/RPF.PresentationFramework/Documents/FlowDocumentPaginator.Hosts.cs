// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <content>Creates the editors that lay out a copy of the document.</content>
internal sealed partial class FlowDocumentPaginator
{
    /// <summary>Stores the number of editors with a copy of a document that were created on the current thread, which the tests of the figure passes read.</summary>
    [ThreadStatic]
    private static long _documentHostCount;

    /// <summary>Gets the number of editors with a copy of a document that were created on the current thread.</summary>
    internal static long DocumentHostCount => _documentHostCount;

    /// <summary>Gets the function that copies an inline user interface container as a container with a stand-in for its element.</summary>
    private static Func<InlineUIContainer, InlineUIContainer> InlineStandIn { get; } = CreateInlineStandIn;

    /// <summary>Creates a read-only editor with an independent copy of the document, whose user interface elements are replaced by stand-ins that only take their room.</summary>
    /// <param name="document">The document to copy.</param>
    /// <returns>The editor.</returns>
    internal static RichTextBox CreateDocumentHost(FlowDocument document) => CreateHost(CopyDocument(document));

    /// <summary>Creates an independent copy of a document, whose user interface elements are replaced by stand-ins that only take their room.</summary>
    /// <param name="document">The document to copy.</param>
    /// <returns>The copy, which no editor holds yet.</returns>
    internal static FlowDocument CopyDocument(FlowDocument document)
    {
        var copy = StartCopy(document);
        FlowDocument.PaginationCopy? cursor = null;
        _ = ContinueCopy(document, copy, long.MaxValue, ref cursor);
        return copy;
    }

    /// <summary>Copies inherited options before the first block joins the new tree.</summary>
    /// <param name="document">The source document.</param>
    /// <returns>An independent document without blocks.</returns>
    internal static FlowDocument StartCopy(FlowDocument document)
    {
        _documentHostCount++;
        var copy = document.BeginPaginationCopy();
        CopyInheritedTextOptions(document, copy);
        return copy;
    }

    /// <summary>Copies a block or advances a detached section or list before checking the deadline.</summary>
    /// <param name="document">The unchanged source revision.</param>
    /// <param name="copy">The copy in progress.</param>
    /// <param name="deadline">The last timestamp at which another block can start.</param>
    /// <param name="cursor">The nested copy in progress, if needed.</param>
    /// <returns>Whether the copy is complete.</returns>
    internal static bool ContinueCopy(FlowDocument document, FlowDocument copy, long deadline, ref FlowDocument.PaginationCopy? cursor)
    {
        var blocks = document.BlockItems;
        var target = copy.BlockItems;
        while (target.Count < blocks.Count)
        {
            if (cursor is not null || (deadline != long.MaxValue && FlowDocument.PaginationCopy.NeedsCursor(blocks[target.Count])))
            {
                var before = target.Count;
                cursor ??= new(document, copy, InlineStandIn, ReplaceElements);
                var complete = cursor.Advance(deadline);
                _copiedBlockCount += target.Count - before;
                return complete || target.Count == blocks.Count;
            }

            var block = FlowDocument.CloneTopLevelBlock(blocks[target.Count], InlineStandIn);
            target.Add(block);
            ReplaceElements(block);
            _copiedBlockCount++;
            if (deadline != long.MaxValue && System.Diagnostics.Stopwatch.GetTimestamp() >= deadline)
            {
                break;
            }
        }

        return target.Count == blocks.Count;
    }

    /// <summary>Reads a text option of a document: the value of the document, which is the value of the viewer that holds it when the document sets none itself.</summary>
    /// <param name="document">The document.</param>
    /// <param name="property">The text option.</param>
    /// <returns>The value.</returns>
    internal static object? ReadTextOption(FlowDocument document, DependencyProperty property) => FindTextOptionHolder(document, property).GetValue(property);

    /// <summary>Checks whether a property is one of the text options that a viewer passes to the text of its pages.</summary>
    /// <param name="property">The property.</param>
    /// <returns>Whether the property is a text option.</returns>
    internal static bool IsTextOption(DependencyProperty property) => Array.IndexOf(InheritedTextOptions, property) >= 0;

    /// <summary>Reports the pages as changed when the text options of the document are not those that the pages were made with.</summary>
    internal void RefreshTextOptions()
    {
        if (_paginatedRevision >= 0 && _paginatedKey.TextOptions != FlowTextOptionsKey.Read(_document))
        {
            ReportAllPages();
        }
    }

    /// <summary>Gives a copy of a document the metrics mode, number substitution and language that the document inherits from its viewer, which a copy without a parent cannot inherit.</summary>
    /// <param name="source">The document of the viewer.</param>
    /// <param name="copy">Its copy, which keeps the values that the document set on itself.</param>
    private static void CopyInheritedTextOptions(FlowDocument source, FlowDocument copy)
    {
        foreach (var property in InheritedTextOptions)
        {
            var holder = FindTextOptionHolder(source, property);
            if (!copy.HasLocalValue(property) && DependencyPropertyHelper.GetValueSource(holder, property).BaseValueSource != BaseValueSource.Default)
            {
                copy.SetValue(property, holder.GetValue(property));
            }
        }
    }

    /// <summary>Finds the element whose value of a text option the text of a document uses.</summary>
    /// <param name="document">The document.</param>
    /// <param name="property">The text option.</param>
    /// <returns>The document when it sets the option itself or has no owner, otherwise the owner.</returns>
    private static DependencyObject FindTextOptionHolder(FlowDocument document, DependencyProperty property) =>
        !document.HasLocalValue(property) && document.Parent is { } owner ? owner : document;

    /// <summary>Copies an inline user interface container as a container whose element is a stand-in for the element of the container.</summary>
    /// <param name="container">The container of the document.</param>
    /// <returns>The container of the copy, without formatting.</returns>
    private static InlineUIContainer CreateInlineStandIn(InlineUIContainer container) =>
        container.Child is { } child ? new InlineUIContainer(new FlowMeasureProxy(child)) : new InlineUIContainer();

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
            own.SetPageColumnBand(slab.Top, slab.Bottom);
            return own;
        }

        var view = new RichTextBox { IsReadOnly = true, IsDocumentEnabled = true, Template = HostTemplate, Background = _document.Background };
        view.LayoutSource = source;
        view.SetRenderBand(slab.Top, slab.Bottom);
        return view;
    }
}
