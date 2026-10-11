// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/PrintConfig/PTManager.cs.
using System.Diagnostics.CodeAnalysis;
using System.IO;

namespace System.Printing;

#nullable disable annotations

/// <summary>Holds the outcome of merging and validating print tickets: the validated ticket and whether conflicts were resolved.</summary>
/// <remarks>
/// As in WPF, the validated ticket is created from the result's stream on first access and equality compares the stream and
/// the created ticket by reference, so two copies of a result differ once only one of them has created its ticket.
/// </remarks>
[SuppressMessage("Design", "CA1066", Justification = "WPF declares this structure without IEquatable.")]
public struct ValidationResult
{
    /// <summary>The hash seed, also used in place of the hash of a missing stream.</summary>
    private const int NullHashCode = 0x61E0_4917;

    /// <summary>The number of bits the running hash is shifted by before the next part is added.</summary>
    private const int HashShift = 5;

    /// <summary>Stores the stream that holds the validated print ticket.</summary>
    private readonly MemoryStream _stream;

    /// <summary>Stores the validated print ticket once it has been created.</summary>
    private PrintTicket _printTicket;

    /// <summary>Initializes a new instance of the <see cref="ValidationResult"/> struct.</summary>
    /// <param name="validatedPrintTicketStream">The stream that holds the validated print ticket.</param>
    /// <param name="conflictStatus">Whether conflicts were resolved during validation.</param>
    internal ValidationResult(MemoryStream validatedPrintTicketStream, ConflictStatus conflictStatus)
    {
        _stream = validatedPrintTicketStream;
        ConflictStatus = conflictStatus;
    }

    /// <summary>Gets a value that says whether conflicts were resolved during validation.</summary>
    public readonly ConflictStatus ConflictStatus { get; }

    /// <summary>Gets the validated print ticket, creating it from the result's stream on first access.</summary>
    public PrintTicket ValidatedPrintTicket => _printTicket ??= new(_stream);

    /// <summary>Compares two results.</summary>
    /// <param name="a">The first result.</param>
    /// <param name="b">The second result.</param>
    /// <returns>Whether the results are equal.</returns>
    public static bool operator ==(ValidationResult a, ValidationResult b) => a.Equals(b);

    /// <summary>Compares two results.</summary>
    /// <param name="a">The first result.</param>
    /// <param name="b">The second result.</param>
    /// <returns>Whether the results differ.</returns>
    public static bool operator !=(ValidationResult a, ValidationResult b) => !a.Equals(b);

    /// <summary>Compares this result with an object.</summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns>Whether the object is a result with the same status, stream and created ticket.</returns>
    public override readonly bool Equals(object obj) => obj is ValidationResult other && Equals(other);

    /// <summary>Computes a hash from the stream and the validated print ticket, creating the ticket when needed.</summary>
    /// <returns>The hash.</returns>
    public override int GetHashCode()
    {
        unchecked
        {
            var hash = (NullHashCode << HashShift) + (_stream?.GetHashCode() ?? NullHashCode);
            return (hash << HashShift) + ValidatedPrintTicket.GetHashCode();
        }
    }

    /// <summary>Compares this result with another result.</summary>
    /// <param name="other">The other result.</param>
    /// <returns>Whether both have the same status, stream and created ticket.</returns>
    private readonly bool Equals(ValidationResult other) =>
        ConflictStatus == other.ConflictStatus && ReferenceEquals(_stream, other._stream) && ReferenceEquals(_printTicket, other._printTicket);
}
