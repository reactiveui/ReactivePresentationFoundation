// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Retains a page boundary for opaque pagination lookups, without representing a fixed-text offset.</summary>
/// <param name="document">The document whose page boundary was requested.</param>
/// <param name="pageNumber">The zero-based page number.</param>
internal sealed class FixedDocumentPaginationPosition(FixedDocument document, int pageNumber) : ContentPosition
{
    /// <summary>Gets the originating document.</summary>
    internal FixedDocument Document { get; } = document;

    /// <summary>Gets the zero-based page number in the originating document.</summary>
    internal int PageNumber { get; } = pageNumber;
}
