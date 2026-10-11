// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows.Documents;

/// <summary>Provides the ordered, append-only page contents of a fixed document.</summary>
public sealed class PageContentCollection : IEnumerable<PageContent>
{
    /// <summary>Retains the logical owner.</summary>
    private readonly FixedDocument _owner;

    /// <summary>Stores page contents in document order.</summary>
    private readonly List<PageContent> _pages = [];

    /// <summary>Initializes a new instance of the <see cref="PageContentCollection"/> class.</summary>
    /// <param name="owner">The logical owner.</param>
    internal PageContentCollection(FixedDocument owner) => _owner = owner;

    /// <summary>Gets the number of page contents.</summary>
    public int Count => _pages.Count;

    /// <summary>Gets a page content by its zero-based index.</summary>
    /// <param name="pageIndex">The zero-based index.</param>
    /// <returns>The page content.</returns>
    public PageContent this[int pageIndex] => _pages[pageIndex];

    /// <summary>Appends a page content and establishes its logical ownership.</summary>
    /// <param name="newPageContent">The page content to append.</param>
    /// <returns>The appended index.</returns>
    public int Add(PageContent newPageContent)
    {
        ArgumentNullException.ThrowIfNull(newPageContent);
        _owner.AddLogicalChild(newPageContent);
        _pages.Add(newPageContent);
        var index = _pages.Count - 1;
        _owner.OnPageContentAppended(index);
        return index;
    }

    /// <summary>Returns an enumerator in document order.</summary>
    /// <returns>The page enumerator.</returns>
    public IEnumerator<PageContent> GetEnumerator() => _pages.GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
