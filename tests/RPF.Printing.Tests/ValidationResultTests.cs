// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Reflection;

namespace RPF.Printing.Tests;

/// <summary>Tests the result of print ticket validation.</summary>
public sealed class ValidationResultTests
{
    /// <summary>Verifies a result exposes its status and creates its ticket from its stream once.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ResultCreatesTicketFromStreamOnce()
    {
        var source = new PrintTicket { PageOrientation = PageOrientation.Landscape };
        await using var stream = source.GetXmlStream();
        var result = Create(stream, ConflictStatus.ConflictResolved);
        var ticket = result.ValidatedPrintTicket;

        await Assert.That(result.ConflictStatus).IsEqualTo(ConflictStatus.ConflictResolved);
        await Assert.That(ticket.PageOrientation).IsEqualTo(PageOrientation.Landscape);
        await Assert.That(result.ValidatedPrintTicket).IsSameReferenceAs(ticket);
        await Assert.That(result.GetHashCode()).IsEqualTo(result.GetHashCode());
    }

    /// <summary>Verifies equality compares the status, the stream and the created ticket, as WPF does.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EqualityComparesStatusStreamAndCreatedTicket()
    {
        await using var stream = new PrintTicket().GetXmlStream();
        await using var otherStream = new PrintTicket().GetXmlStream();
        var first = Create(stream, ConflictStatus.NoConflict);
        var copy = first;
        var otherStatus = Create(stream, ConflictStatus.ConflictResolved);
        var otherSource = Create(otherStream, ConflictStatus.NoConflict);
        var equalBefore = first == copy;
        _ = first.ValidatedPrintTicket;

        await Assert.That(equalBefore).IsTrue();
        await Assert.That(first != copy).IsTrue();
        await Assert.That(first.Equals(first)).IsTrue();
        await Assert.That(copy == otherStatus).IsFalse();
        await Assert.That(copy == otherSource).IsFalse();
        await Assert.That(copy.Equals(stream)).IsFalse();
        await Assert.That(copy.Equals(null)).IsFalse();
    }

    /// <summary>Verifies a default result has no conflict status of its own and no stream to create a ticket from.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultResultHasNoTicket()
    {
        var result = default(ValidationResult);

        await Assert.That(result.ConflictStatus).IsEqualTo(default(ConflictStatus));
        await Assert.That(result == default).IsTrue();
        await Assert.That(static () => default(ValidationResult).ValidatedPrintTicket).Throws<ArgumentNullException>();
    }

    /// <summary>Creates a result through its internal constructor, as the print system does.</summary>
    /// <param name="stream">The stream that holds the validated print ticket.</param>
    /// <param name="status">The conflict status.</param>
    /// <returns>The result.</returns>
    private static ValidationResult Create(MemoryStream stream, ConflictStatus status)
    {
        var constructor = typeof(ValidationResult).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, [typeof(MemoryStream), typeof(ConflictStatus)])!;
        return (ValidationResult)constructor.Invoke([stream, status]);
    }
}
