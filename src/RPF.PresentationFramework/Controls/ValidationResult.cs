// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13, commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls;

#nullable disable

/// <summary>Represents the result of validating a value.</summary>
[SuppressMessage("Design", "CA1046", Justification = "Pinned WPF ValidationResult declares reference-type equality operators.")]
public class ValidationResult
{
    /// <summary>The shared successful result with no error content.</summary>
    private static readonly ValidationResult s_valid = new(true, null);

    /// <summary>Whether the validated value is valid.</summary>
    private readonly bool _isValid;

    /// <summary>The original error content, retained by reference.</summary>
    private readonly object _errorContent;

    /// <summary>Initializes a new instance of the <see cref="ValidationResult"/> class.</summary>
    /// <param name="isValid">Whether validation succeeded.</param>
    /// <param name="errorContent">Additional information about the validation result.</param>
    [SuppressMessage("Style", "SST2241", Justification = "Preserves the canonical constructor and explicit property accessors.")]
    public ValidationResult(bool isValid, object errorContent)
    {
        _isValid = isValid;
        _errorContent = errorContent;
    }

    /// <summary>Gets the shared successful validation result.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Canonical WPF getter has no CompilerGeneratedAttribute.")]
    public static ValidationResult ValidResult => s_valid;

    /// <summary>Gets a value indicating whether validation succeeded.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Canonical WPF getter has no CompilerGeneratedAttribute.")]
    public bool IsValid => _isValid;

    /// <summary>Gets additional information about the validation result.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Canonical WPF getter has no CompilerGeneratedAttribute.")]
    public object ErrorContent => _errorContent;

    /// <summary>Compares two results for equality.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns>Whether the results are equal.</returns>
    public static bool operator ==(ValidationResult left, ValidationResult right) => Equals(left, right);

    /// <summary>Compares two results for inequality.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns>Whether the results differ.</returns>
    public static bool operator !=(ValidationResult left, ValidationResult right) => !Equals(left, right);

    /// <summary>Compares validity and error content identity with another result.</summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns>Whether the object is this instance, or a result with the same validity and error content reference.</returns>
    public override bool Equals(object obj)
    {
        if (ReferenceEquals(obj, this))
        {
            return true;
        }

        return obj is ValidationResult vr && IsValid == vr.IsValid && ErrorContent == vr.ErrorContent;
    }

    /// <summary>Combines validity with the error content hash code.</summary>
    /// <returns>The validity hash XOR the payload hash, using <see cref="int.MinValue"/> for null content.</returns>
    public override int GetHashCode() => IsValid.GetHashCode() ^ (ErrorContent ?? int.MinValue).GetHashCode();
}

#nullable restore
