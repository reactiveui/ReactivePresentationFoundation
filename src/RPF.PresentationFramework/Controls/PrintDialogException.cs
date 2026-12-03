// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.0; retained source and provenance:
// validation/COHORTS.md (cohort PrintDialogExceptionParityV1040); license: third-party/dotnet-wpf/LICENSE.TXT.
namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Represents an exception associated with a print dialog.</summary>
[Serializable]
public class PrintDialogException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="PrintDialogException"/> class.</summary>
    public PrintDialogException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintDialogException"/> class with a diagnostic message.</summary>
    /// <param name="message">The diagnostic message.</param>
    public PrintDialogException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintDialogException"/> class with a message and underlying exception.</summary>
    /// <param name="message">The diagnostic message.</param>
    /// <param name="innerException">The underlying exception.</param>
    public PrintDialogException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintDialogException"/> class from legacy serialization data.</summary>
    /// <param name="info">The serialized exception information.</param>
    /// <param name="context">The serialization context.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1426", Justification = "Compiler obsolete warnings require pragma suppression to preserve the canonical serialization signature.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1489", Justification = "The protected constructor is required by the canonical public and protected contract.")]
#pragma warning disable SYSLIB0051 // WPF exposes this protected serialization constructor without Obsolete.
    protected PrintDialogException(System.Runtime.Serialization.SerializationInfo info, System.Runtime.Serialization.StreamingContext context)
        : base(info, context)
#pragma warning restore SYSLIB0051
    {
    }
}
