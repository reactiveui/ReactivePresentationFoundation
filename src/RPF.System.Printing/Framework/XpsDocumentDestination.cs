// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Windows.Xps.Packaging;
using System.Windows.Xps.Serialization;

namespace System.Windows.Xps;

#nullable disable annotations

/// <summary>Writes into an XPS document the caller owns and closes.</summary>
internal sealed class XpsDocumentDestination : IXpsWriterDestination
{
    /// <summary>The document.</summary>
    private readonly XpsDocument _document;

    /// <summary>Initializes a new instance of the <see cref="XpsDocumentDestination"/> class.</summary>
    /// <param name="document">The document.</param>
    internal XpsDocumentDestination(XpsDocument document) => _document = document;

    /// <inheritdoc/>
    public int JobIdentifier => 0;

    /// <inheritdoc/>
    public XpsSerializationManager CreateManager(bool isBatch, bool isAsync, PrintTicket jobPrintTicket)
    {
        _ = jobPrintTicket;
        var policy = new XpsPackagingPolicy(_document);
        return isAsync ? new XpsSerializationManagerAsync(policy, isBatch) : new XpsSerializationManager(policy, isBatch);
    }

    /// <inheritdoc/>
    public void EndWrite(bool abort)
    {
        // The caller closes the document, also after a write that was canceled.
    }

    /// <inheritdoc/>
    public void PassOn(string documentPath) => throw new NotSupportedException();
}
