// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/PrintSystemExceptions/PrintSystemException.cs.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Serialization;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents a failure reported by the print system.</summary>
/// <remarks>
/// As in WPF, the message argument is the key of a print system resource string. The resource text is completed with a
/// description of the error code. WPF fails for text that is not a resource key; RPF uses that text as the message.
/// </remarks>
[Serializable]
public class PrintSystemException : SystemException
{
    /// <summary>Initializes a new instance of the <see cref="PrintSystemException"/> class with the generic print system message.</summary>
    public PrintSystemException()
        : base(PrintSystemMessages.Get(PrintSystemMessages.Generic)) =>
        HResult = PrinterHResult.GenericError;

    /// <summary>Initializes a new instance of the <see cref="PrintSystemException"/> class for an error code.</summary>
    /// <param name="errorCode">The HRESULT of the failure.</param>
    /// <param name="message">The resource key of the message.</param>
    public PrintSystemException(int errorCode, string message)
        : base(PrintSystemMessages.Get(errorCode, message)) =>
        HResult = errorCode;

    /// <summary>Initializes a new instance of the <see cref="PrintSystemException"/> class for an error code and an underlying exception.</summary>
    /// <param name="errorCode">The HRESULT of the failure.</param>
    /// <param name="message">The resource key of the message.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public PrintSystemException(int errorCode, string message, Exception innerException)
        : base(PrintSystemMessages.Get(errorCode, message), innerException) =>
        HResult = errorCode;

    /// <summary>Initializes a new instance of the <see cref="PrintSystemException"/> class for an error code with text reported by the printer.</summary>
    /// <param name="errorCode">The HRESULT of the failure.</param>
    /// <param name="message">The resource key of the message.</param>
    /// <param name="printerMessage">The text reported by the printer, appended to the message.</param>
    public PrintSystemException(int errorCode, string message, string printerMessage)
        : base(PrintSystemMessages.Get(errorCode, message) + printerMessage) =>
        HResult = errorCode;

    /// <summary>Initializes a new instance of the <see cref="PrintSystemException"/> class with the generic error code.</summary>
    /// <param name="message">The resource key of the message.</param>
    public PrintSystemException(string message)
        : base(PrintSystemMessages.Get(PrinterHResult.GenericError, message)) =>
        HResult = PrinterHResult.GenericError;

    /// <summary>Initializes a new instance of the <see cref="PrintSystemException"/> class with the generic error code and an underlying exception.</summary>
    /// <param name="message">The resource key of the message.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public PrintSystemException(string message, Exception innerException)
        : base(PrintSystemMessages.Get(PrinterHResult.GenericError, message), innerException) =>
        HResult = PrinterHResult.GenericError;

    /// <summary>Initializes a new instance of the <see cref="PrintSystemException"/> class from serialized data.</summary>
    /// <param name="info">The serialized exception data.</param>
    /// <param name="context">The source of the serialized data.</param>
    [SuppressMessage("Style", "SST1426", Justification = "Compiler obsolete warnings require pragma suppression to preserve the canonical serialization signature.")]
    [SuppressMessage("Style", "SST1489", Justification = "The protected constructor is required by the canonical public and protected contract.")]
#pragma warning disable SYSLIB0051 // Preserve the canonical protected serialization constructor.
    protected PrintSystemException(SerializationInfo info, StreamingContext context)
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
