// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/PrintSystemExceptions/PrintSystemException.cs.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Serialization;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents the cancellation of a print job.</summary>
[Serializable]
public class PrintingCanceledException : PrintJobException
{
    /// <summary>Initializes a new instance of the <see cref="PrintingCanceledException"/> class with the canceled printing message.</summary>
    public PrintingCanceledException()
        : base(PrinterHResult.CancelledError, PrintSystemMessages.PrintingCancelled)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintingCanceledException"/> class for an error code.</summary>
    /// <param name="errorCode">The HRESULT of the failure.</param>
    /// <param name="message">The resource key of the message.</param>
    public PrintingCanceledException(int errorCode, string message)
        : base(errorCode, message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintingCanceledException"/> class for an error code and an underlying exception.</summary>
    /// <param name="errorCode">The HRESULT of the failure.</param>
    /// <param name="message">The resource key of the message.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public PrintingCanceledException(int errorCode, string message, Exception innerException)
        : base(errorCode, message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintingCanceledException"/> class for an error code and a job.</summary>
    /// <param name="errorCode">The HRESULT of the failure.</param>
    /// <param name="message">The resource key of the message.</param>
    /// <param name="printQueueName">The name of the print queue that holds the job.</param>
    /// <param name="jobName">The name of the job.</param>
    /// <param name="jobId">The identifier of the job.</param>
    public PrintingCanceledException(int errorCode, string message, string printQueueName, string jobName, int jobId)
        : base(errorCode, message, printQueueName, jobName, jobId)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintingCanceledException"/> class for an error code, a job and an underlying exception.</summary>
    /// <param name="errorCode">The HRESULT of the failure.</param>
    /// <param name="message">The resource key of the message.</param>
    /// <param name="printQueueName">The name of the print queue that holds the job.</param>
    /// <param name="jobName">The name of the job.</param>
    /// <param name="jobId">The identifier of the job.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public PrintingCanceledException(int errorCode, string message, string printQueueName, string jobName, int jobId, Exception innerException)
        : base(errorCode, message, printQueueName, jobName, jobId, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintingCanceledException"/> class with the generic error code.</summary>
    /// <param name="message">The resource key of the message.</param>
    public PrintingCanceledException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintingCanceledException"/> class with the generic error code and an underlying exception.</summary>
    /// <param name="message">The resource key of the message.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public PrintingCanceledException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintingCanceledException"/> class from serialized data.</summary>
    /// <param name="info">The serialized exception data.</param>
    /// <param name="context">The source of the serialized data.</param>
    [SuppressMessage("Style", "SST1426", Justification = "Compiler obsolete warnings require pragma suppression to preserve the canonical serialization signature.")]
    [SuppressMessage("Style", "SST1489", Justification = "The protected constructor is required by the canonical public and protected contract.")]
#pragma warning disable SYSLIB0051 // Preserve the canonical protected serialization constructor.
    protected PrintingCanceledException(SerializationInfo info, StreamingContext context)
        : base(info, context)
#pragma warning restore SYSLIB0051
    {
    }
}
