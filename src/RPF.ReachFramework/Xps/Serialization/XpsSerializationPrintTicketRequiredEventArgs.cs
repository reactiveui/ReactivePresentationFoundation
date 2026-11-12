// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>Represents the xps serialization print ticket required event args.</summary>
public class XpsSerializationPrintTicketRequiredEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="XpsSerializationPrintTicketRequiredEventArgs"/> class.</summary>
    /// <param name="printTicketLevel">The print ticket level.</param>
    /// <param name="sequence">The sequence.</param>
    public XpsSerializationPrintTicketRequiredEventArgs(PrintTicketLevel printTicketLevel, int sequence)
    {
        PrintTicketLevel = printTicketLevel;
        Sequence = sequence;
    }

    /// <summary>Gets or sets the print ticket.</summary>
    public PrintTicket PrintTicket { get; set; }

    /// <summary>Gets the print ticket level.</summary>
    public PrintTicketLevel PrintTicketLevel { get; }

    /// <summary>Gets the sequence.</summary>
    public int Sequence { get; }
}
