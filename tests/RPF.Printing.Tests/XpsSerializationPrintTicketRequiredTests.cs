// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Windows.Xps.Serialization;

namespace RPF.Printing.Tests;

/// <summary>Tests the print ticket request raised during XPS serialization.</summary>
public sealed class XpsSerializationPrintTicketRequiredTests
{
    /// <summary>The position of the page the ticket is requested for.</summary>
    private const int Sequence = 3;

    /// <summary>Verifies the request carries its level and position and accepts a print ticket.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RequestCarriesLevelSequenceAndTicket()
    {
        var request = new XpsSerializationPrintTicketRequiredEventArgs(PrintTicketLevel.FixedPagePrintTicket, Sequence);
        var ticket = new PrintTicket();
        var initial = request.PrintTicket;
        request.PrintTicket = ticket;

        await Assert.That(initial).IsNull();
        await Assert.That(request.PrintTicketLevel).IsEqualTo(PrintTicketLevel.FixedPagePrintTicket);
        await Assert.That(request.Sequence).IsEqualTo(Sequence);
        await Assert.That(request.PrintTicket).IsSameReferenceAs(ticket);
    }

    /// <summary>Verifies a handler receives the sender and the request.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HandlerReceivesSenderAndRequest()
    {
        object? seenSender = null;
        var ticket = new PrintTicket();
        var handler = new XpsSerializationPrintTicketRequiredEventHandler(Supply);
        var request = new XpsSerializationPrintTicketRequiredEventArgs(PrintTicketLevel.FixedDocumentPrintTicket, 1);
        handler(this, request);

        await Assert.That(seenSender).IsSameReferenceAs(this);
        await Assert.That(request.PrintTicket).IsSameReferenceAs(ticket);

        void Supply(object sender, XpsSerializationPrintTicketRequiredEventArgs e)
        {
            seenSender = sender;
            e.PrintTicket = ticket;
        }
    }
}
