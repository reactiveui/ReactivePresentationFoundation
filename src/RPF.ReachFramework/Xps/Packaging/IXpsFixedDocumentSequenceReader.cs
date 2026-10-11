// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Printing;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Defines the i xps fixed document sequence reader contract.</summary>
public interface IXpsFixedDocumentSequenceReader
{
    /// <summary>Gets the fixed documents.</summary>
    ReadOnlyCollection<IXpsFixedDocumentReader> FixedDocuments { get; }

    /// <summary>Gets the print ticket.</summary>
    PrintTicket PrintTicket { get; }

    /// <summary>Gets the thumbnail.</summary>
    XpsThumbnail Thumbnail { get; }

    /// <summary>Gets the uri.</summary>
    Uri Uri { get; }

    /// <summary>Gets the fixed document.</summary>
    /// <param name="documentSource">The document source.</param>
    /// <returns>The i xps fixed document reader.</returns>
    IXpsFixedDocumentReader GetFixedDocument(Uri documentSource);
}
