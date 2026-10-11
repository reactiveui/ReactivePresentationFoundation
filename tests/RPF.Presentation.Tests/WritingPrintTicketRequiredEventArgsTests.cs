// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Windows.Documents.Serialization;
using System.Windows.Xps.Serialization;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the print ticket request payload and delegate.</summary>
public sealed class WritingPrintTicketRequiredEventArgsTests
{
    /// <summary>The constructor preserves the level and sequence without validation.</summary>
    /// <param name="level">The supplied print ticket level.</param>
    /// <param name="sequence">The supplied sequence.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(PrintTicketLevel.None, 0)]
    [Arguments(PrintTicketLevel.FixedDocumentSequencePrintTicket, 1)]
    [Arguments(PrintTicketLevel.FixedDocumentPrintTicket, -1)]
    [Arguments(PrintTicketLevel.FixedPagePrintTicket, int.MaxValue)]
    [Arguments((PrintTicketLevel)(-1), int.MinValue)]
    [Arguments((PrintTicketLevel)999, 42)]
    public async Task ConstructorPreservesLevelAndSequence(PrintTicketLevel level, int sequence)
    {
        var args = new WritingPrintTicketRequiredEventArgs(level, sequence);

        await Assert.That(args.CurrentPrintTicketLevel).IsEqualTo(level);
        await Assert.That(args.Sequence).IsEqualTo(sequence);
        await Assert.That(args.CurrentPrintTicket).IsNull();
    }

    /// <summary>The ticket may be replaced and reset to null without affecting request details.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrentPrintTicketRetainsAssignedReference()
    {
        const int sequence = 3;
        var args = new WritingPrintTicketRequiredEventArgs(PrintTicketLevel.FixedPagePrintTicket, sequence);
        var first = new PrintTicket();
        var second = new PrintTicket();

        args.CurrentPrintTicket = first;
        await Assert.That(ReferenceEquals(args.CurrentPrintTicket, first)).IsTrue();
        args.CurrentPrintTicket = second;
        await Assert.That(ReferenceEquals(args.CurrentPrintTicket, second)).IsTrue();
        args.CurrentPrintTicket = null!;
        await Assert.That(args.CurrentPrintTicket).IsNull();
        await Assert.That(args.CurrentPrintTicketLevel).IsEqualTo(PrintTicketLevel.FixedPagePrintTicket);
        await Assert.That(args.Sequence).IsEqualTo(sequence);
    }

    /// <summary>The delegate transports the same sender and mutable request to a handler.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DelegateTransportsSenderAndRequest()
    {
        const int sequence = 8;
        var sender = new object();
        var args = new WritingPrintTicketRequiredEventArgs(PrintTicketLevel.FixedDocumentPrintTicket, sequence);
        var ticket = new PrintTicket();
        object? observedSender = null;
        WritingPrintTicketRequiredEventArgs? observedArgs = null;
        void Handle(object source, WritingPrintTicketRequiredEventArgs request)
        {
            observedSender = source;
            observedArgs = request;
            request.CurrentPrintTicket = ticket;
        }

        ((WritingPrintTicketRequiredEventHandler)Handle)(sender, args);

        await Assert.That(ReferenceEquals(observedSender, sender)).IsTrue();
        await Assert.That(ReferenceEquals(observedArgs, args)).IsTrue();
        await Assert.That(ReferenceEquals(args.CurrentPrintTicket, ticket)).IsTrue();
    }
}
