// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedTextBuilder.cs.
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace System.Windows.Documents;

/// <summary>
/// Builds the flow view of the text of a range of fixed pages: a <see cref="FlowDocument"/> whose paragraphs, lists, tables, sections and images are the
/// flow elements that WPF gives the text of fixed pages (<see cref="Paragraph"/>, <see cref="List"/>, <see cref="Table"/> with <see cref="TableRowGroup"/>,
/// <see cref="TableRow"/> and <see cref="TableCell"/>, and an <see cref="InlineUIContainer"/> that holds an <see cref="Image"/>). Rich copy writes this document.
/// </summary>
internal static class FixedFlowDocumentBuilder
{
    /// <summary>Builds the flow view of the text of a range.</summary>
    /// <param name="container">The text container of the document.</param>
    /// <param name="range">The range.</param>
    /// <returns>The flow document; null when the range holds no text or image.</returns>
    internal static FlowDocument? Build(FixedTextContainer container, FixedTextRange range)
    {
        ArgumentNullException.ThrowIfNull(container);
        var document = new FlowDocument();
        for (var page = range.Start.Page; page <= range.End.Page; page++)
        {
            if (container.GetFlow(page) is { } flow)
            {
                AddChildren(flow.Root, new(flow, range, page), document.Blocks);
            }
        }

        return document.Blocks.Count == 0 ? null : document;
    }

    /// <summary>Gets the part of a run that a range covers.</summary>
    /// <param name="range">The range.</param>
    /// <param name="page">The page index of the run.</param>
    /// <param name="index">The index of the run on its page.</param>
    /// <param name="length">The number of characters of the run.</param>
    /// <returns>The first character and the end of the covered part; null when the range covers no character of the run.</returns>
    internal static (int From, int To)? GetCovered(FixedTextRange range, int page, int index, int length)
    {
        var runStart = new FixedTextPosition(page, index, 0);
        var runEnd = new FixedTextPosition(page, index, length);
        if (range.End <= runStart || range.Start >= runEnd)
        {
            return null;
        }

        return (range.Start > runStart ? range.Start.Offset : 0, range.End < runEnd ? range.End.Offset : length);
    }

    /// <summary>Gets the bitmap an image element draws.</summary>
    /// <param name="element">An image element or a path that an image brush fills.</param>
    /// <returns>The image source; null for another element and for an image without a source.</returns>
    internal static ImageSource? GetImageSource(UIElement element) => element switch
    {
        Image image => image.Source,
        Shape { Fill: ImageBrush brush } => brush.ImageSource,
        _ => null,
    };

    /// <summary>Adds the flow elements of the children of a flow element to a collection.</summary>
    /// <param name="node">The flow element of the page.</param>
    /// <param name="context">The page and the range.</param>
    /// <param name="target">The collection that receives the blocks.</param>
    private static void AddChildren(FixedFlowNode node, in Context context, BlockCollection target)
    {
        foreach (var child in node.Children)
        {
            AddBlock(child, context, target);
        }
    }

    /// <summary>Adds the flow element of a node to a collection, when the range covers anything of it.</summary>
    /// <param name="node">The node.</param>
    /// <param name="context">The page and the range.</param>
    /// <param name="target">The collection that receives the block.</param>
    private static void AddBlock(FixedFlowNode node, in Context context, BlockCollection target)
    {
        AddIfNotNull(target, node.Kind switch
        {
            FixedFlowKind.Paragraph => CreateParagraph(node, context),
            FixedFlowKind.Image => CreateImage(node, context),
            FixedFlowKind.List => CreateList(node, context),
            FixedFlowKind.Table => CreateTable(node, context),
            FixedFlowKind.Figure => CreateFigure(node, context),
            FixedFlowKind.Link => CreateLink(node, context),
            _ => CreateSection(node, context),
        });
    }

    /// <summary>Adds a block to a collection unless it is null.</summary>
    /// <param name="target">The collection.</param>
    /// <param name="block">The block, or null.</param>
    private static void AddIfNotNull(BlockCollection target, Block? block)
    {
        if (block is not null)
        {
            target.Add(block);
        }
    }

    /// <summary>Creates the section that holds the blocks of a container.</summary>
    /// <param name="node">The container.</param>
    /// <param name="context">The page and the range.</param>
    /// <returns>The section; null when the range covers nothing of it.</returns>
    private static Section? CreateSection(FixedFlowNode node, in Context context)
    {
        var section = new Section();
        AddChildren(node, context, section.Blocks);
        return section.Blocks.Count == 0 ? null : section;
    }

    /// <summary>Creates the paragraph of a leaf: one run of text for each text run of the page that the range covers, in a hyperlink where the run is a link.</summary>
    /// <param name="node">The leaf.</param>
    /// <param name="context">The page and the range.</param>
    /// <returns>The paragraph; null when the range covers no character of it.</returns>
    private static Paragraph? CreateParagraph(FixedFlowNode node, in Context context)
    {
        Paragraph? paragraph = null;
        Hyperlink? link = null;
        Uri? currentUri = null;
        var runs = context.Flow.Runs;
        for (var index = node.FirstRun; index < node.FirstRun + node.RunCount; index++)
        {
            if (GetCovered(context.Range, context.Page, index, runs[index].Text.Length) is not var (from, to) || to <= from)
            {
                continue;
            }

            var run = new Run(runs[index].Text[from..to]);
            if (runs[index].Glyphs is { } glyphs)
            {
                run.FontSize = glyphs.FontRenderingEmSize;
                run.Foreground = glyphs.Fill;
            }

            paragraph ??= new();
            if (!FixedLogicalLinks.IsSame(currentUri, runs[index].NavigateUri))
            {
                currentUri = runs[index].NavigateUri;
                link = CreateHyperlink(runs[index]);
                AddInlineIfNotNull(paragraph.Inlines, link);
            }

            (link is null ? paragraph.Inlines : link.Inlines).Add(run);
        }

        return paragraph;
    }

    /// <summary>Adds an inline to a collection unless it is null.</summary>
    /// <param name="target">The collection.</param>
    /// <param name="inline">The inline, or null.</param>
    private static void AddInlineIfNotNull(InlineCollection target, Inline? inline)
    {
        if (inline is not null)
        {
            target.Add(inline);
        }
    }

    /// <summary>Gets whether the clipboard formats can hold a destination: a relative one, or an HTTP, HTTPS or mailto address.</summary>
    /// <param name="uri">The destination.</param>
    /// <returns>True when the destination can be written.</returns>
    private static bool IsCopyable(Uri uri) => !uri.IsAbsoluteUri || uri.Scheme is "http" or "https" or "mailto";

    /// <summary>Creates the hyperlink of a run, with the name and help text that its element has for automation.</summary>
    /// <param name="run">The run.</param>
    /// <returns>The hyperlink; null when the run is not a link.</returns>
    private static Hyperlink? CreateHyperlink(FixedTextRun run)
    {
        if (run.NavigateUri is not { } uri || !IsCopyable(uri))
        {
            return null;
        }

        var link = new Hyperlink { NavigateUri = uri };
        SetAutomation(link, (string?)run.Element.GetValue(AutomationProperties.NameProperty), (string?)run.Element.GetValue(AutomationProperties.HelpTextProperty));
        return link;
    }

    /// <summary>Sets the name and help text of a hyperlink for automation, where it has them.</summary>
    /// <param name="link">The hyperlink.</param>
    /// <param name="name">The name, or null.</param>
    /// <param name="helpText">The help text, or null.</param>
    private static void SetAutomation(Hyperlink link, string? name, string? helpText)
    {
        if (name is not null)
        {
            AutomationProperties.SetName(link, name);
        }

        if (helpText is not null)
        {
            AutomationProperties.SetHelpText(link, helpText);
        }
    }

    /// <summary>Creates the paragraph of an image: an inline UI container that holds an image of the size the element has on the page.</summary>
    /// <param name="node">The leaf of the image.</param>
    /// <param name="context">The page and the range.</param>
    /// <returns>The paragraph; null when the range does not cover the image.</returns>
    private static Paragraph? CreateImage(FixedFlowNode node, in Context context)
    {
        var run = context.Flow.Runs[node.FirstRun];
        if (GetCovered(context.Range, context.Page, node.FirstRun, run.Text.Length) is null)
        {
            return null;
        }

        var container = new InlineUIContainer(CreateImageElement(run));
        if (CreateHyperlink(run) is not { } link)
        {
            return new(container);
        }

        link.Inlines.Add(container);
        return new(link);
    }

    /// <summary>Creates the image of a run, as WPF copies it: a bitmap is copied; any other source (a drawing, for instance) leaves the container without an image.</summary>
    /// <param name="run">The run of the image.</param>
    /// <returns>The image; null when the source is not a bitmap.</returns>
    private static Image? CreateImageElement(FixedTextRun run)
    {
        if (GetImageSource(run.Element) is not BitmapSource source)
        {
            return null;
        }

        var area = FixedSomImage.GetArea(run.Element);
        var image = new Image { Source = source, Stretch = Stretch.Fill };
        if (!area.IsEmpty)
        {
            image.Width = area.Width;
            image.Height = area.Height;
        }

        return image;
    }

    /// <summary>Creates a figure of the blocks and images that a figure of the page structure holds, in a paragraph that anchors it.</summary>
    /// <param name="node">The figure.</param>
    /// <param name="context">The page and the range.</param>
    /// <returns>The paragraph; null when the range covers nothing of the figure.</returns>
    private static Paragraph? CreateFigure(FixedFlowNode node, in Context context)
    {
        var figure = new Figure();
        AddChildren(node, context, figure.Blocks);
        return figure.Blocks.Count == 0 ? null : new Paragraph(figure);
    }

    /// <summary>Creates the paragraph of a hyperlink that no run of the page matched, which holds an empty hyperlink.</summary>
    /// <param name="node">The link.</param>
    /// <param name="context">The page and the range.</param>
    /// <returns>The paragraph; null when the range does not reach the end of the page, where WPF puts these links.</returns>
    private static Paragraph? CreateLink(FixedFlowNode node, in Context context)
    {
        var runs = context.Flow.Runs;
        if (runs.Count > 0)
        {
            var end = new FixedTextPosition(context.Page, runs.Count - 1, runs[^1].Text.Length);
            if (context.Range.End < end || context.Range.Start >= end)
            {
                return null;
            }
        }

        if (node.NavigateUri is not { } uri || !IsCopyable(uri))
        {
            return null;
        }

        var link = new Hyperlink { NavigateUri = uri };
        SetAutomation(link, node.Name, node.HelpText);
        return new(link);
    }

    /// <summary>Creates the list of a container: one list item for each of its items.</summary>
    /// <param name="node">The list.</param>
    /// <param name="context">The page and the range.</param>
    /// <returns>The list; null when the range covers nothing of it.</returns>
    private static List? CreateList(FixedFlowNode node, in Context context)
    {
        var list = new List();
        foreach (var child in node.Children)
        {
            var item = new ListItem();
            if (child.Kind == FixedFlowKind.ListItem)
            {
                AddChildren(child, context, item.Blocks);
            }
            else
            {
                AddBlock(child, context, item.Blocks);
            }

            if (item.Blocks.Count > 0)
            {
                list.ListItems.Add(item);
            }
        }

        return list.ListItems.Count == 0 ? null : list;
    }

    /// <summary>Creates the table of a container: its row groups, rows and cells, and a column for each cell of its widest row.</summary>
    /// <param name="node">The table.</param>
    /// <param name="context">The page and the range.</param>
    /// <returns>The table; null when the range covers nothing of it.</returns>
    private static Table? CreateTable(FixedFlowNode node, in Context context)
    {
        var table = new Table();
        var columns = 0;
        foreach (var groupNode in node.Children)
        {
            var group = new TableRowGroup();
            foreach (var rowNode in groupNode.Children)
            {
                var row = CreateRow(rowNode, context, out var width);
                if (row is null)
                {
                    continue;
                }

                columns = Math.Max(columns, width);
                group.Rows.Add(row);
            }

            if (group.Rows.Count > 0)
            {
                table.RowGroups.Add(group);
            }
        }

        if (table.RowGroups.Count == 0)
        {
            return null;
        }

        for (var column = 0; column < columns; column++)
        {
            table.Columns.Add(new());
        }

        return table;
    }

    /// <summary>Creates the row of a table: one cell for each cell of the row, with only the blocks that the range covers.</summary>
    /// <param name="node">The row.</param>
    /// <param name="context">The page and the range.</param>
    /// <param name="width">Receives the number of columns the row spans.</param>
    /// <returns>The row; null when the range covers nothing of any cell of the row.</returns>
    private static TableRow? CreateRow(FixedFlowNode node, in Context context, out int width)
    {
        var row = new TableRow();
        var covered = false;
        width = 0;
        foreach (var cellNode in node.Children)
        {
            var cell = new TableCell { ColumnSpan = cellNode.ColumnSpan, RowSpan = cellNode.RowSpan };
            AddChildren(cellNode, context, cell.Blocks);
            covered |= cell.Blocks.Count > 0;
            width += cellNode.ColumnSpan;
            row.Cells.Add(cell);
        }

        return covered ? row : null;
    }

    /// <summary>The page and the range that a flow view is built for.</summary>
    /// <param name="Flow">The flow elements and text runs of the page.</param>
    /// <param name="Range">The range.</param>
    /// <param name="Page">The index of the page.</param>
    private readonly record struct Context(FixedFlowPage Flow, FixedTextRange Range, int Page);
}
