// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

#nullable disable annotations

/// <summary>Reports that a requested value is unavailable.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "StyleSharp",
    "SST1426",
    Justification = "Canonical WPF formatter ABI has no Obsolete attribute; the compiler warning is scoped to the required inherited formatter call.")]
public class ValueUnavailableException : SystemException
{
    /// <summary>Initializes a new instance of the <see cref="ValueUnavailableException"/> class.</summary>
    public ValueUnavailableException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ValueUnavailableException"/> class with a message.</summary>
    /// <param name="message">The diagnostic message.</param>
    public ValueUnavailableException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ValueUnavailableException"/> class with a message and cause.</summary>
    /// <param name="message">The diagnostic message.</param>
    /// <param name="innerException">The underlying exception.</param>
    public ValueUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ValueUnavailableException"/> class from formatter data.</summary>
    /// <param name="info">The serialized exception information.</param>
    /// <param name="context">The serialization context.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "StyleSharp",
        "SST1489",
        Justification = "The protected formatter constructor is required by the independently audited WPF public/protected contract.")]
#pragma warning disable SYSLIB0051
    protected ValueUnavailableException(System.Runtime.Serialization.SerializationInfo info, System.Runtime.Serialization.StreamingContext context)
        : base(info, context)
    {
    }
#pragma warning restore SYSLIB0051
}
