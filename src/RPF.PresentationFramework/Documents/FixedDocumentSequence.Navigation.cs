// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/DocumentSequence.cs.
using System.Globalization;

namespace System.Windows.Documents;

/// <content>Navigation to numbered pages and named elements of the child documents.</content>
public partial class FixedDocumentSequence
{
    /// <summary>Stores whether a fragment navigation waits for the end of pagination.</summary>
    private bool _navigateAfterPagination;

    /// <summary>Stores the fragment that waits for the end of pagination.</summary>
    private string? _navigateFragment;

    /// <inheritdoc/>
    void IFixedNavigate.Navigate(string elementID)
    {
        if (Paginator.IsPageCountValid)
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
            var translated = Paginator.TranslatePageNumber(pageNumber, out var childPaginator, out var childPageNumber);
            return translated && childPaginator?.Source is FixedDocument document ? document.GetFixedPage(childPageNumber) : null;
        }

        foreach (var reference in References)
        {
            if (Paginator.GetPaginator(reference)?.Source is FixedDocument childDocument
                && ((IFixedNavigate)childDocument).FindElementByID(elementID, out rootFixedPage) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Navigates to the fragment that was requested before pagination ended.</summary>
    internal void NavigateAfterPagination()
    {
        if (!_navigateAfterPagination)
        {
            return;
        }

        FixedHyperLink.NavigateToElement(this, _navigateFragment!);
        _navigateAfterPagination = false;
    }
}
