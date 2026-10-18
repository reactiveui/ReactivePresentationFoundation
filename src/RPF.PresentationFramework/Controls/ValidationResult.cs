// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Describes the result returned by a binding validation rule.</summary>
public class ValidationResult
{
    /// <summary>Initializes a new instance of the <see cref="ValidationResult"/> class.</summary>
    /// <param name="isValid">Whether the proposed value is valid.</param>
    /// <param name="errorContent">The optional validation message or application payload.</param>
    public ValidationResult(bool isValid, object? errorContent)
    {
        IsValid = isValid;
        ErrorContent = errorContent;
    }

    /// <summary>Gets the shared successful result.</summary>
    public static ValidationResult ValidResult { get; } = new(true, null);

    /// <summary>Gets whether the proposed value is valid.</summary>
    public bool IsValid { get; }

    /// <summary>Gets the validation message or application payload.</summary>
    public object? ErrorContent { get; }

    /// <summary>Compares two validation results for value equality.</summary>
    /// <param name="left">The left result.</param>
    /// <param name="right">The right result.</param>
    /// <returns>Whether both results have the same validity and error-content identity.</returns>
    public static bool operator ==(ValidationResult? left, ValidationResult? right) => Equals(left, right);

    /// <summary>Compares two validation results for value inequality.</summary>
    /// <param name="left">The left result.</param>
    /// <param name="right">The right result.</param>
    /// <returns>Whether the results differ.</returns>
    public static bool operator !=(ValidationResult? left, ValidationResult? right) => !Equals(left, right);

    /// <inheritdoc/>
    public override bool Equals(object? obj) =>
        ReferenceEquals(this, obj) ||
        (obj is ValidationResult other && IsValid == other.IsValid && ReferenceEquals(ErrorContent, other.ErrorContent));

    /// <inheritdoc/>
    public override int GetHashCode() => IsValid.GetHashCode() ^ (ErrorContent?.GetHashCode() ?? int.MinValue);
}
