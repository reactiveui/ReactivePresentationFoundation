// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Printing;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Defines the i xps fixed document reader contract.</summary>
public interface IXpsFixedDocumentReader : IDocumentStructureProvider
{
    /// <summary>Gets the document number.</summary>
    int DocumentNumber { get; }

    /// <summary>Gets the document structure.</summary>
    XpsStructure DocumentStructure { get; }

    /// <summary>Gets the fixed pages.</summary>
    ReadOnlyCollection<IXpsFixedPageReader> FixedPages { get; }

    /// <summary>Gets the print ticket.</summary>
    PrintTicket PrintTicket { get; }

    /// <summary>Gets the signature definitions.</summary>
    ICollection<XpsSignatureDefinition> SignatureDefinitions { get; }

    /// <summary>Gets the thumbnail.</summary>
    XpsThumbnail Thumbnail { get; }

    /// <summary>Gets the uri.</summary>
    Uri Uri { get; }

    /// <summary>Performs the add signature definition operation.</summary>
    /// <param name="signatureDefinition">The signature definition.</param>
    void AddSignatureDefinition(XpsSignatureDefinition signatureDefinition);

    /// <summary>Performs the commit signature definition operation.</summary>
    void CommitSignatureDefinition();

    /// <summary>Gets the fixed page.</summary>
    /// <param name="pageSource">The page source.</param>
    /// <returns>The i xps fixed page reader.</returns>
    IXpsFixedPageReader GetFixedPage(Uri pageSource);

    /// <summary>Performs the remove signature definition operation.</summary>
    /// <param name="signatureDefinition">The signature definition.</param>
    void RemoveSignatureDefinition(XpsSignatureDefinition signatureDefinition);
}
