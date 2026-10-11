// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/PrintSystemExceptions/PrintSystemException.cs.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Serialization;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents a request for printing where printing is not supported.</summary>
[Serializable]
public class PrintingNotSupportedException : PrintSystemException
{
    /// <summary>Initializes a new instance of the <see cref="PrintingNotSupportedException"/> class with the generic print system message.</summary>
    public PrintingNotSupportedException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintingNotSupportedException"/> class.</summary>
    /// <param name="message">Ignored, as in WPF: the generic print system message is always used.</param>
    public PrintingNotSupportedException(string message)
        : base(PrintSystemMessages.Generic) =>
        _ = message;

    /// <summary>Initializes a new instance of the <see cref="PrintingNotSupportedException"/> class with an underlying exception.</summary>
    /// <param name="message">Ignored, as in WPF: the generic print system message is always used.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public PrintingNotSupportedException(string message, Exception innerException)
        : base(PrintSystemMessages.Generic, innerException) =>
        _ = message;

    /// <summary>Initializes a new instance of the <see cref="PrintingNotSupportedException"/> class from serialized data.</summary>
    /// <param name="info">The serialized exception data.</param>
    /// <param name="context">The source of the serialized data.</param>
    [SuppressMessage("Style", "SST1426", Justification = "Compiler obsolete warnings require pragma suppression to preserve the canonical serialization signature.")]
    [SuppressMessage("Style", "SST1489", Justification = "The protected constructor is required by the canonical public and protected contract.")]
#pragma warning disable SYSLIB0051 // Preserve the canonical protected serialization constructor.
    protected PrintingNotSupportedException(SerializationInfo info, StreamingContext context)
        : base(info, context)
#pragma warning restore SYSLIB0051
    {
    }

    /// <summary>Writes the exception state to serialization data.</summary>
    /// <param name="info">The object that receives the serialized exception data.</param>
    /// <param name="context">The destination of the serialized data.</param>
    [SuppressMessage("Style", "SST1426", Justification = "The canonical WPF serialization override requires obsolete warning suppressions without adding Obsolete.")]
    [SuppressMessage("Style", "SST1489", Justification = "The override is required by the canonical WPF public contract.")]
#pragma warning disable CS0672, SYSLIB0051
    public override void GetObjectData(SerializationInfo info, StreamingContext context) => base.GetObjectData(info, context);
#pragma warning restore CS0672, SYSLIB0051
}
