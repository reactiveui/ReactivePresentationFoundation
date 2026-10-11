// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/RowCache.cs.
using System.Windows;

namespace MS.Internal.Documents;

/// <summary>One row of the layout of a document: the pages on it, its size and where it starts.</summary>
internal sealed class RowInfo
{
    /// <summary>The size of the row, which is the sum of the page widths and the tallest page.</summary>
    private Size _rowSize = new(0, 0);

    /// <summary>Gets the size of the row.</summary>
    internal Size RowSize => _rowSize;

    /// <summary>Gets or sets the vertical offset at which the row starts in the document.</summary>
    internal double VerticalOffset { get; set; }

    /// <summary>Gets or sets the number of the first page on the row.</summary>
    internal int FirstPage { get; set; }

    /// <summary>Gets the number of pages on the row.</summary>
    internal int PageCount { get; private set; }

    /// <summary>Adds a page to the row and grows the size of the row.</summary>
    /// <param name="pageSize">The size of the page, with its spacing.</param>
    internal void AddPage(Size pageSize)
    {
        PageCount++;
        _rowSize.Width += pageSize.Width;
        _rowSize.Height = Math.Max(pageSize.Height, _rowSize.Height);
    }

    /// <summary>Removes all pages from the row.</summary>
    internal void ClearPages()
    {
        PageCount = 0;
        _rowSize.Width = 0.0;
        _rowSize.Height = 0.0;
    }
}
