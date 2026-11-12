// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents the validation result.</summary>
[SuppressMessage("Design", "CA1066", Justification = "WPF declares this structure without IEquatable.")]
public readonly struct ValidationResult
{
    /// <summary>Gets the conflict status.</summary>
    public ConflictStatus ConflictStatus { get; }

    /// <summary>Gets the validated print ticket.</summary>
    public PrintTicket ValidatedPrintTicket { get; }

    /// <summary>Performs the op  equality operation.</summary>
    /// <param name="a">The a.</param>
    /// <param name="b">The b.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public static bool operator ==(ValidationResult a, ValidationResult b) => Equals(a, b);

    /// <summary>Performs the op  inequality operation.</summary>
    /// <param name="a">The a.</param>
    /// <param name="b">The b.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(ValidationResult a, ValidationResult b) => !Equals(a, b);

    /// <summary>Performs the equals operation.</summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public override bool Equals(object obj) => throw new NotSupportedException("ValidationResult.Equals is not implemented by RPF yet.");

    /// <summary>Gets the hash code.</summary>
    /// <returns>The int32.</returns>
    public override int GetHashCode() => throw new NotSupportedException("ValidationResult.GetHashCode is not implemented by RPF yet.");
}
