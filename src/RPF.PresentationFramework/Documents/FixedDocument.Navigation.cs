// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedDocument.cs.
using System.Globalization;

namespace System.Windows.Documents;

/// <content>Navigation to numbered pages and named elements of the document.</content>
public partial class FixedDocument
{
    /// <summary>Stores whether a fragment navigation waits for the end of pagination.</summary>
    private bool _navigateAfterPagination;

    /// <summary>Stores the fragment that waits for the end of pagination.</summary>
    private string? _navigateFragment;

    /// <summary>Gets the fixed page of a page number, laid out at its page size.</summary>
    /// <param name="pageNumber">The zero-based page number.</param>
    /// <returns>The page, or null when the number is outside the document or the page is missing.</returns>
    internal FixedPage? GetFixedPage(int pageNumber) => Paginator.GetPage(pageNumber).Visual as FixedPage;

    /// <inheritdoc/>
    void IFixedNavigate.Navigate(string elementID)
    {
        if (IsInitialized)
        {
            FixedHyperLink.NavigateToElement(this, elementID);
            return;
        }

        _navigateAfterPagination = true;
        _navigateFragment = elementID;
    }

    /// <inheritdoc/>
    UIElement? IFixedNavigate.FindElementByID(string elementID, out FixedPage rootFixedPage)
    {
        rootFixedPage = null!;
        if (char.IsDigit(elementID[0]))
        {
            // External page numbers are one based; internal ones are zero based.
            var pageNumber = Convert.ToInt32(elementID, CultureInfo.InvariantCulture) - 1;
            rootFixedPage = GetFixedPage(pageNumber)!;
            return GetFixedPage(pageNumber);
        }

        var pages = Pages;
        for (int i = 0, n = pages.Count; i < n; i++)
        {
            if (FindInPage(pages[i], i, elementID, out rootFixedPage) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Navigates to the fragment that was requested before pagination ended.</summary>
    private void NavigateAfterPagination()
    {
        if (!_navigateAfterPagination)
        {
            return;
        }

        FixedHyperLink.NavigateToElement(this, _navigateFragment!);
        _navigateAfterPagination = false;
    }

    /// <summary>Looks for a named element in one page, using the link targets of pages that are not loaded inline.</summary>
    /// <param name="pageContent">The page content.</param>
    /// <param name="index">The zero-based page index.</param>
    /// <param name="elementID">The element name.</param>
    /// <param name="rootFixedPage">Receives the page that holds the element.</param>
    /// <returns>The element, the page itself when only its link target matches, or null.</returns>
    private UIElement? FindInPage(PageContent pageContent, int index, string elementID, out FixedPage rootFixedPage)
    {
        rootFixedPage = null!;
        if (pageContent.PageStream is null && !pageContent.ContainsID(elementID))
        {
            return null;
        }

        if (GetFixedPage(index) is not { } fixedPage)
        {
            return null;
        }

        // The link target names the page, so the page is returned when the named element cannot be found.
        var found = ((IFixedNavigate)fixedPage).FindElementByID(elementID, out rootFixedPage);
        return found is null && pageContent.PageStream is null ? fixedPage : found;
    }
}
