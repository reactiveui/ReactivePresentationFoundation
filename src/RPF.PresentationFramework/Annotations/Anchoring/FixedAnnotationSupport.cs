// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;

namespace MS.Internal.Annotations.Anchoring;

/// <summary>Finds the pages, the page views and the text container of the fixed document that an annotated viewer shows.</summary>
internal static class FixedAnnotationSupport
{
    /// <summary>Finds the viewer that shows a node.</summary>
    /// <param name="node">The node: the viewer, a page view, a page or any element in them.</param>
    /// <returns>The viewer, or null when the node is not in a document viewer.</returns>
    internal static DocumentViewerBase? GetViewer(DependencyObject? node)
    {
        for (var current = node; current is not null; current = current is Visual ? VisualTreeHelper.GetParent(current) : PathNode.GetParent(current))
        {
            if (current is DocumentViewerBase viewer)
            {
                return viewer;
            }
        }

        return null;
    }

    /// <summary>Gets the text container of the fixed document that a node is shown in.</summary>
    /// <param name="node">The node: the viewer, a page view, a page or any element in them.</param>
    /// <returns>The container, or null when the viewer does not show a fixed document.</returns>
    internal static FixedTextContainer? GetContainer(DependencyObject? node)
    {
        for (var current = node; current is not null; current = current is Visual ? VisualTreeHelper.GetParent(current) : PathNode.GetParent(current))
        {
            var source = current switch
            {
                DocumentPageView view => view.DocumentPaginator?.Source,
                DocumentViewerBase viewer => viewer.Document,
                FixedDocument or FixedDocumentSequence => current as IDocumentPaginatorSource,
                _ => null,
            };
            if (source is IServiceProvider provider)
            {
                return provider.GetService(typeof(FixedTextContainer)) as FixedTextContainer;
            }
        }

        return null;
    }

    /// <summary>Finds the text container and the index of a page that belongs to a fixed document, through the logical parents of the page.</summary>
    /// <param name="page">The page.</param>
    /// <param name="container">The text container of the outermost fixed document of the page.</param>
    /// <param name="index">The index of the page in the container.</param>
    /// <returns>True when the page belongs to a fixed document.</returns>
    internal static bool TryGetLogicalPage(FixedPage page, [NotNullWhen(true)] out FixedTextContainer? container, out int index)
    {
        DependencyObject? document = null;
        for (var current = LogicalTreeHelper.GetParent(page); current is not null; current = LogicalTreeHelper.GetParent(current))
        {
            if (current is FixedDocument or FixedDocumentSequence)
            {
                document = current;
            }
        }

        container = document is not null ? GetContainer(document) : null;
        index = -1;
        if (container is null)
        {
            return false;
        }

        var count = container.PageCount;
        for (var i = 0; i < count; i++)
        {
            if (ReferenceEquals(container.GetPage(i), page))
            {
                index = i;
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the page view that shows a page.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="pageNumber">The page index.</param>
    /// <returns>The page view, or null when the page is not shown.</returns>
    internal static DocumentPageView? FindView(DocumentViewerBase viewer, int pageNumber)
    {
        foreach (var view in viewer.PageViews)
        {
            if (view.PageNumber == pageNumber && view.DocumentPage != DocumentPage.Missing)
            {
                return view;
            }
        }

        return null;
    }

    /// <summary>Finds the page view that a fixed page is shown in.</summary>
    /// <param name="page">The page.</param>
    /// <returns>The page view, or null when the page is not shown in one.</returns>
    internal static DocumentPageView? GetView(FixedPage page)
    {
        for (var visual = VisualTreeHelper.GetParent(page); visual is not null; visual = VisualTreeHelper.GetParent(visual))
        {
            if (visual is DocumentPageView view)
            {
                return view;
            }
        }

        return null;
    }

    /// <summary>Finds the fixed page that a page view shows.</summary>
    /// <param name="view">The page view.</param>
    /// <returns>The page, or null when the view shows no fixed page.</returns>
    internal static FixedPage? GetFixedPage(DocumentPageView view) => view.DocumentPage == DocumentPage.Missing ? null : FindFixedPage(view.DocumentPage.Visual);

    /// <summary>Finds the fixed page in the visual of a document page.</summary>
    /// <param name="visual">The visual.</param>
    /// <returns>The page, or null when there is none.</returns>
    internal static FixedPage? FindFixedPage(Visual? visual)
    {
        if (visual is FixedPage page)
        {
            return page;
        }

        for (var index = 0; visual is not null && index < VisualTreeHelper.GetChildrenCount(visual); index++)
        {
            if (FindFixedPage(VisualTreeHelper.GetChild(visual, index) as Visual) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
