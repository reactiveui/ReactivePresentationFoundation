// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Documents;

namespace MS.Internal.Documents;

/// <summary>The face of a paginated viewer of a flow document that the find tool bar searches: it finds in the shared selection and brings the page of a match into view.</summary>
/// <param name="owner">The viewer.</param>
/// <param name="selection">The controller of the selection of the viewer.</param>
internal sealed class FlowViewerFindSurface(DocumentViewerBase owner, FlowPageSelectionController selection) : IFindSurface
{
    /// <inheritdoc/>
    public TextSelection? FindSelection => selection.Selection;

    /// <inheritdoc/>
    public bool IsInView(TextPointer position)
    {
        if (GetPaginator() is not { } paginator)
        {
            return false;
        }

        var page = paginator.GetPageNumber(position) + 1;
        return page >= owner.MasterPageNumber && page < owner.MasterPageNumber + owner.PageViews.Count;
    }

    /// <inheritdoc/>
    public TextPointer? GetViewAnchor(bool searchUp)
    {
        if (GetPaginator() is not { } paginator || owner.PageViews.Count == 0)
        {
            return null;
        }

        // The search goes from the first visible page down, and up from the page behind the last visible one.
        var views = owner.PageViews;
        if (!searchUp)
        {
            return paginator.GetPagePosition(views[0].DocumentPage) as TextPointer;
        }

        var next = owner.MasterPageNumber - 1 + views.Count;
        return next < paginator.PageCount ? paginator.GetPagePosition(paginator.GetPage(next)) as TextPointer : null;
    }

    /// <inheritdoc/>
    public void ShowFindResult(TextRange result)
    {
        if (GetPaginator() is not { } paginator)
        {
            return;
        }

        owner.GoToPage(paginator.GetPageNumber(result.Start) + 1);
    }

    /// <inheritdoc/>
    public void FocusForFind() => _ = owner.Focus();

    /// <summary>Gets the paginator of the document, when it can say where a position is.</summary>
    /// <returns>The paginator, or null.</returns>
    private DynamicDocumentPaginator? GetPaginator() => owner.Document?.DocumentPaginator as DynamicDocumentPaginator;
}
