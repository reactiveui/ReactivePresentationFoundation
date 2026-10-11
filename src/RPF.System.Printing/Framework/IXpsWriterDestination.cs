// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Windows.Xps.Serialization;

namespace System.Windows.Xps;

#nullable disable annotations

/// <summary>The place an <see cref="XpsDocumentWriter"/> writes to: an XPS document or a print queue.</summary>
internal interface IXpsWriterDestination
{
    /// <summary>Gets the identifier of the print job of the last write; zero for a destination that is no print queue.</summary>
    int JobIdentifier { get; }

    /// <summary>Starts a write and creates the manager that serializes into the destination.</summary>
    /// <param name="isBatch">Whether a batch of visuals is written.</param>
    /// <param name="isAsync">Whether the write runs in the background.</param>
    /// <param name="jobPrintTicket">The print ticket of the whole write, which a print queue starts its job with; may be null.</param>
    /// <returns>The manager.</returns>
    XpsSerializationManager CreateManager(bool isBatch, bool isAsync, PrintTicket jobPrintTicket);

    /// <summary>Ends the write that <see cref="CreateManager"/> started.</summary>
    /// <param name="abort">True to give the written content up, which cancels the job of a print queue.</param>
    void EndWrite(bool abort);

    /// <summary>Hands an XPS file to the destination as it is.</summary>
    /// <param name="documentPath">The path of the XPS file.</param>
    /// <exception cref="NotSupportedException">The destination cannot take a file as it is.</exception>
    void PassOn(string documentPath);
}
