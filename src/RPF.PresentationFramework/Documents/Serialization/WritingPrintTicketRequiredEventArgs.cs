// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, SerializerWriterEventHandlers.cs.
using System.Printing;
using System.Windows.Xps.Serialization;

namespace System.Windows.Documents.Serialization;

#nullable disable annotations

/// <summary>Provides the scope and sequence for a print ticket request.</summary>
public class WritingPrintTicketRequiredEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="WritingPrintTicketRequiredEventArgs"/> class.</summary>
    /// <param name="printTicketLevel">The scope of the requested ticket.</param>
    /// <param name="sequence">The sequence number.</param>
    public WritingPrintTicketRequiredEventArgs(PrintTicketLevel printTicketLevel, int sequence)
    {
        CurrentPrintTicketLevel = printTicketLevel;
        Sequence = sequence;
    }

    /// <summary>Gets or sets the requested print ticket.</summary>
    public PrintTicket CurrentPrintTicket { get; set; }

    /// <summary>Gets the scope of the requested ticket.</summary>
    public PrintTicketLevel CurrentPrintTicketLevel { get; }

    /// <summary>Gets the sequence number.</summary>
    public int Sequence { get; }
}

#nullable restore annotations
