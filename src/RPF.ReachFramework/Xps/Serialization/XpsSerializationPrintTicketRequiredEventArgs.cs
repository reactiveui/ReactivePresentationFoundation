// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>Carries a request for the print ticket of a document sequence, a document or a page that is about to be serialized.</summary>
public class XpsSerializationPrintTicketRequiredEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="XpsSerializationPrintTicketRequiredEventArgs"/> class.</summary>
    /// <param name="printTicketLevel">The level the print ticket is requested for.</param>
    /// <param name="sequence">The one-based position of the document or page within its parent.</param>
    public XpsSerializationPrintTicketRequiredEventArgs(PrintTicketLevel printTicketLevel, int sequence)
    {
        PrintTicketLevel = printTicketLevel;
        Sequence = sequence;
    }

    /// <summary>Gets or sets the print ticket the handler supplies; null leaves the level without a print ticket.</summary>
    public PrintTicket PrintTicket { get; set; }

    /// <summary>Gets the level the print ticket is requested for.</summary>
    public PrintTicketLevel PrintTicketLevel { get; }

    /// <summary>Gets the one-based position of the document or page within its parent.</summary>
    public int Sequence { get; }
}
