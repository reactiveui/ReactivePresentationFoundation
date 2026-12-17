// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/PageCache.cs.
using System.Windows.Documents;

namespace MS.Internal.Documents;

/// <summary>Remembers which of the pages that are being watched were destroyed.</summary>
internal sealed class PageDestroyedWatcher
{
    /// <summary>The number of pages the watcher has room for at first.</summary>
    private const int InitialCapacity = 16;

    /// <summary>Maps each watched page to whether it was destroyed.</summary>
    private readonly Dictionary<DocumentPage, bool> _table = [with(capacity: InitialCapacity)];

    /// <summary>Starts to watch a page, or marks a page that is already watched as not destroyed.</summary>
    /// <param name="page">The page.</param>
    internal void AddPage(DocumentPage page)
    {
        if (_table.TryAdd(page, false))
        {
            page.PageDestroyed += OnPageDestroyed;
        }
        else
        {
            _table[page] = false;
        }
    }

    /// <summary>Stops watching a page.</summary>
    /// <param name="page">The page.</param>
    internal void RemovePage(DocumentPage page)
    {
        if (_table.Remove(page))
        {
            page.PageDestroyed -= OnPageDestroyed;
        }
    }

    /// <summary>Gets whether a page was destroyed. A page that is not watched counts as destroyed.</summary>
    /// <param name="page">The page.</param>
    /// <returns>Whether the page was destroyed.</returns>
    internal bool IsDestroyed(DocumentPage page) => !_table.TryGetValue(page, out var destroyed) || destroyed;

    /// <summary>Marks a page as destroyed.</summary>
    /// <param name="sender">The page.</param>
    /// <param name="e">The event data.</param>
    private void OnPageDestroyed(object? sender, EventArgs e)
    {
        if (sender is DocumentPage page && _table.ContainsKey(page))
        {
            _table[page] = true;
        }
    }
}
