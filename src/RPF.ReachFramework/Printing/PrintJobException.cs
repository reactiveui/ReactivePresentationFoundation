// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Serialization;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents the print job exception.</summary>
public class PrintJobException : PrintSystemException
{
    /// <summary>Initializes a new instance of the <see cref="PrintJobException"/> class.</summary>
    public PrintJobException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintJobException"/> class.</summary>
    /// <param name="errorCode">The error code.</param>
    /// <param name="message">The message.</param>
    public PrintJobException(int errorCode, string message)
        : base(errorCode, message, default(string)!)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintJobException"/> class.</summary>
    /// <param name="errorCode">The error code.</param>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The inner exception.</param>
    public PrintJobException(int errorCode, string message, Exception innerException)
        : base(errorCode, message, default(string)!)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintJobException"/> class.</summary>
    /// <param name="errorCode">The error code.</param>
    /// <param name="message">The message.</param>
    /// <param name="printQueueName">The print queue name.</param>
    /// <param name="jobName">The job name.</param>
    /// <param name="jobId">The job id.</param>
    public PrintJobException(int errorCode, string message, string printQueueName, string jobName, int jobId)
        : base(errorCode, message, printQueueName)
    {
        JobName = jobName;
        JobId = jobId;
    }

    /// <summary>Initializes a new instance of the <see cref="PrintJobException"/> class.</summary>
    /// <param name="errorCode">The error code.</param>
    /// <param name="message">The message.</param>
    /// <param name="printQueueName">The print queue name.</param>
    /// <param name="jobName">The job name.</param>
    /// <param name="jobId">The job id.</param>
    /// <param name="innerException">The inner exception.</param>
    public PrintJobException(int errorCode, string message, string printQueueName, string jobName, int jobId, Exception innerException)
        : base(errorCode, message, printQueueName)
    {
        JobName = jobName;
        JobId = jobId;
    }

    /// <summary>Initializes a new instance of the <see cref="PrintJobException"/> class.</summary>
    /// <param name="message">The message.</param>
    public PrintJobException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintJobException"/> class.</summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The inner exception.</param>
    public PrintJobException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintJobException"/> class.</summary>
    /// <param name="info">The info.</param>
    /// <param name="context">The context.</param>
    [SuppressMessage("Style", "SST1426", Justification = "Compiler obsolete warnings require pragma suppression to preserve the canonical serialization signature.")]
    [SuppressMessage("Style", "SST1489", Justification = "The protected constructor is required by the canonical public and protected contract.")]
#pragma warning disable SYSLIB0051 // Preserve the canonical protected serialization constructor.
    protected PrintJobException(SerializationInfo info, StreamingContext context)
        : base(info, context)
#pragma warning restore SYSLIB0051
    {
    }

    /// <summary>Gets the job id.</summary>
    public int JobId { get; }

    /// <summary>Gets the job name.</summary>
    public string JobName { get; }

    /// <summary>Gets the print queue name.</summary>
    public string PrintQueueName { get; }
}
