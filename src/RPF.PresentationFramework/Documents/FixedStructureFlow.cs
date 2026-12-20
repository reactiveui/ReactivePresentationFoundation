// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedDSBuilder.cs.
using System.Runtime.InteropServices;
using System.Windows.Documents.DocumentStructures;

namespace System.Windows.Documents;

/// <summary>
/// Orders the text runs of a fixed page by the story fragments of its structure part, as <c>FixedDSBuilder</c> does: the elements that a named element
/// refers to are read in the order of the structure, a paragraph structure makes one paragraph, and the elements that no structure refers to follow at the end.
/// </summary>
/// <param name="markupRuns">The runs of the page in markup order.</param>
/// <param name="page">The page.</param>
internal sealed class FixedStructureFlow(List<FixedTextRun> markupRuns, FixedPage page)
{
    /// <summary>The page that receives the runs and the flow elements.</summary>
    private readonly FixedFlowPage _flow = new() { Language = page.Language };

    /// <summary>The first element that has a name and the indices of its runs, by that name.</summary>
    private readonly Dictionary<string, NamedRuns> _names = [with(StringComparer.Ordinal)];

    /// <summary>The ruling lines of the page; the structure divides the text, so no line splits a run.</summary>
    private readonly FixedSomLineCollection _lines = new();

    /// <summary>The runs that the structure used, by index in markup order.</summary>
    private readonly bool[] _visited = new bool[markupRuns.Count];

    /// <summary>The text runs of the paragraph that is being built.</summary>
    private readonly List<FixedSomTextRun> _parts = [];

    /// <summary>Orders the runs of a page by the structure of its story fragments.</summary>
    /// <param name="markupRuns">The runs in markup order.</param>
    /// <param name="page">The page.</param>
    /// <param name="structure">The story fragments of the page.</param>
    /// <returns>The runs and flow elements; the runs that no named element refers to follow in markup order as one paragraph, even when none is referred to, as in WPF.</returns>
    internal static FixedFlowPage Build(List<FixedTextRun> markupRuns, FixedPage page, StoryFragments structure)
    {
        var builder = new FixedStructureFlow(markupRuns, page);
        builder.IndexNames();
        foreach (var fragment in structure.StoryFragmentList)
        {
            foreach (var block in fragment.BlockElementList)
            {
                builder.AddElement(block, builder._flow.Root);
            }
        }

        builder.AddUnreferenced();
        return builder._flow;
    }

    /// <summary>Gets the kind of flow element that a semantic element of the structure makes.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The kind.</returns>
    private static FixedFlowKind GetKind(SemanticBasicElement element) => element switch
    {
        ListStructure => FixedFlowKind.List,
        ListItemStructure => FixedFlowKind.ListItem,
        TableStructure => FixedFlowKind.Table,
        TableRowGroupStructure => FixedFlowKind.TableRowGroup,
        TableRowStructure => FixedFlowKind.TableRow,
        TableCellStructure => FixedFlowKind.TableCell,
        FigureStructure => FixedFlowKind.Figure,
        _ => FixedFlowKind.Section,
    };

    /// <summary>Collects the names of the elements of the page and the runs below each of them.</summary>
    private void IndexNames()
    {
        for (var index = 0; index < markupRuns.Count; index++)
        {
            DependencyObject? current = markupRuns[index].Element;
            while (current is not null && !ReferenceEquals(current, page))
            {
                if (current is FrameworkElement { Name: { Length: > 0 } name } element)
                {
                    IndexName(name, element, index);
                }

                current = LogicalTreeHelper.GetParent(current);
            }
        }
    }

    /// <summary>Adds a run to the runs of the element with a name, unless another element has the name.</summary>
    /// <param name="name">The name.</param>
    /// <param name="element">The element that has the name.</param>
    /// <param name="index">The index of the run in markup order.</param>
    private void IndexName(string name, FrameworkElement element, int index)
    {
        ref var slot = ref CollectionsMarshal.GetValueRefOrAddDefault(_names, name, out _);
        var named = slot ??= new(element);

        if (ReferenceEquals(named.Owner, element))
        {
            named.Indices.Add(index);
        }
    }

    /// <summary>Adds an element of the structure, and what it holds, to a flow element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="parent">The flow element that holds it.</param>
    private void AddElement(BlockElement element, FixedFlowNode parent)
    {
        if (element is NamedElement named)
        {
            AddRuns(named, parent);
        }
        else if (element is ParagraphStructure paragraph)
        {
            AddParagraph(paragraph.BlockElementList, parent);
        }
        else if (element is SemanticBasicElement semantic)
        {
            if (semantic is ListItemStructure { Marker: { } marker } && _names.TryGetValue(marker, out var markerRuns))
            {
                // The marker of a list item is drawn by the list, not read as text.
                for (var index = 0; index < markerRuns.Indices.Count; index++)
                {
                    _visited[markerRuns.Indices[index]] = true;
                }
            }

            // FixedDSBuilder sets the language of the page on the start node of each semantic element.
            var node = parent.Add(new(GetKind(semantic)) { TakesPageLanguage = true });
            if (semantic is TableCellStructure cell)
            {
                node.ColumnSpan = cell.ColumnSpan;
                node.RowSpan = cell.RowSpan;
            }

            foreach (var child in semantic.BlockElementList)
            {
                AddElement(child, node);
            }
        }
    }

    /// <summary>Adds the runs that the named elements of a paragraph refer to as paragraphs of a flow element.</summary>
    /// <param name="elements">The elements of the paragraph.</param>
    /// <param name="parent">The flow element that holds the paragraph.</param>
    private void AddParagraph(List<BlockElement> elements, FixedFlowNode parent)
    {
        // The paragraphs of a paragraph structure take the language of the page, as FixedDSBuilder sets it on the start node of each semantic element.
        var first = parent.Children.Count;
        FixedSomBlock? text = null;
        foreach (var element in elements)
        {
            if (element is NamedElement { NameReference: { } name } && _names.TryGetValue(name, out var named))
            {
                AddIndices(named.Indices, parent, ref text);
            }
        }

        FlushText(parent, ref text);
        for (var index = first; index < parent.Children.Count; index++)
        {
            parent.Children[index].TakesPageLanguage = true;
        }
    }

    /// <summary>Adds the runs that a named element refers to as a paragraph of a flow element.</summary>
    /// <param name="element">The named element.</param>
    /// <param name="parent">The flow element that holds the paragraph.</param>
    private void AddRuns(NamedElement element, FixedFlowNode parent)
    {
        if (element.NameReference is not { } name || !_names.TryGetValue(name, out var named))
        {
            return;
        }

        FixedSomBlock? text = null;
        AddIndices(named.Indices, parent, ref text);
        FlushText(parent, ref text);
    }

    /// <summary>Adds runs to the paragraph that is being built; an image ends the paragraph and is an element of its own.</summary>
    /// <param name="indices">The indices of the runs in markup order.</param>
    /// <param name="parent">The flow element that holds the paragraph.</param>
    /// <param name="text">The block of the paragraph that is being built, or null.</param>
    private void AddIndices(List<int> indices, FixedFlowNode parent, ref FixedSomBlock? text)
    {
        foreach (var index in indices)
        {
            if (_visited[index])
            {
                continue;
            }

            _visited[index] = true;
            var run = markupRuns[index];
            if (run.Glyphs is null)
            {
                FlushText(parent, ref text);
                AddImage(run, index, parent);
                continue;
            }

            _parts.Clear();
            FixedSomTextRun.CreateAll(run, index, page, _lines, _parts);
            text ??= new();
            for (var part = 0; part < _parts.Count; part++)
            {
                text.AddRun(_parts[part]);
            }
        }
    }

    /// <summary>Adds the image of a run as an element of its own.</summary>
    /// <param name="run">The run of the image.</param>
    /// <param name="index">The index of the run in markup order.</param>
    /// <param name="parent">The flow element that holds the image.</param>
    private void AddImage(FixedTextRun run, int index, FixedFlowNode parent)
    {
        if (FixedSomImage.Create(run, index, page) is not { } image)
        {
            return;
        }

        var block = new FixedSomBlock();
        block.AddImage(image);
        _ = _flow.AddBlock(parent, block);
    }

    /// <summary>Ends the paragraph that is being built.</summary>
    /// <param name="parent">The flow element that holds the paragraph.</param>
    /// <param name="text">The block of the paragraph, or null; cleared.</param>
    private void FlushText(FixedFlowNode parent, ref FixedSomBlock? text)
    {
        if (text is { Runs.Count: > 0 })
        {
            _ = _flow.AddBlock(parent, text);
        }

        text = null;
    }

    /// <summary>Adds the runs that no element of the structure refers to, in markup order, at the end of the page.</summary>
    private void AddUnreferenced()
    {
        FixedSomBlock? text = null;
        for (var index = 0; index < _visited.Length; index++)
        {
            if (!_visited[index])
            {
                AddIndices([index], _flow.Root, ref text);
            }
        }

        FlushText(_flow.Root, ref text);
    }

    /// <summary>The first element that has a name and the indices of the runs below it.</summary>
    /// <param name="Owner">The element.</param>
    private sealed record NamedRuns(FrameworkElement Owner)
    {
        /// <summary>Gets the indices of the runs of the element in markup order.</summary>
        public List<int> Indices { get; } = [];
    }
}
