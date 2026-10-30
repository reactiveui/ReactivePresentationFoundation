// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Serialization;

namespace System.Security.RightsManagement;

#nullable disable
/// <summary>The exception thrown when a Rights Management operation cannot be completed.</summary>
[Serializable]
public class RightsManagementException : Exception
{
    /// <summary>The serialization name of the failure code.</summary>
    private const string FailureCodeSerializationName = "FailureCode";

    /// <summary>The failure code that describes the reason for the exception.</summary>
    private readonly RightsManagementFailureCode _failureCode;

    /// <summary>Initializes a new instance of the <see cref="RightsManagementException"/> class with a generic message.</summary>
    public RightsManagementException()
        : base(RightsManagementMessages.GenericMessage)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RightsManagementException"/> class with a message.</summary>
    /// <param name="message">The message that describes the error.</param>
    public RightsManagementException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RightsManagementException"/> class with a message and an inner exception.</summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that caused the current exception.</param>
    public RightsManagementException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RightsManagementException"/> class with a failure code and its standard message.</summary>
    /// <param name="failureCode">The failure code that describes the reason for the exception.</param>
    public RightsManagementException(RightsManagementFailureCode failureCode)
        : base(RightsManagementMessages.ForFailureCode(failureCode) ?? RightsManagementMessages.GenericMessage)
    {
        // The failure code is not range checked because the service can report HRESULTs outside the enumeration.
        _failureCode = failureCode;
    }

    /// <summary>Initializes a new instance of the <see cref="RightsManagementException"/> class with a failure code and a message.</summary>
    /// <param name="failureCode">The failure code that describes the reason for the exception.</param>
    /// <param name="message">The message that describes the error.</param>
    public RightsManagementException(RightsManagementFailureCode failureCode, string message)
        : base(message)
    {
        _failureCode = failureCode;
    }

    /// <summary>Initializes a new instance of the <see cref="RightsManagementException"/> class with a failure code, its standard message and an inner exception.</summary>
    /// <param name="failureCode">The failure code that describes the reason for the exception.</param>
    /// <param name="innerException">The exception that caused the current exception.</param>
    public RightsManagementException(RightsManagementFailureCode failureCode, Exception innerException)
        : base(RightsManagementMessages.ForFailureCode(failureCode) ?? RightsManagementMessages.GenericMessage, innerException)
    {
        _failureCode = failureCode;
    }

    /// <summary>Initializes a new instance of the <see cref="RightsManagementException"/> class with a failure code, a message and an inner exception.</summary>
    /// <param name="failureCode">The failure code that describes the reason for the exception.</param>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that caused the current exception.</param>
    public RightsManagementException(RightsManagementFailureCode failureCode, string message, Exception innerException)
        : base(message, innerException)
    {
        _failureCode = failureCode;
    }

    /// <summary>Initializes a new instance of the <see cref="RightsManagementException"/> class with serialized data.</summary>
    /// <param name="info">The object that holds the serialized exception data.</param>
    /// <param name="context">The contextual information about the source or destination.</param>
    [SuppressMessage("Style", "SST1426", Justification = "The canonical WPF serialization constructor requires an obsolete warning suppression without adding Obsolete metadata.")]
    [SuppressMessage("Style", "SST1489", Justification = "The protected serialization constructor is required by the canonical WPF public and protected contract.")]
#pragma warning disable SYSLIB0051
    protected RightsManagementException(SerializationInfo info, StreamingContext context)
        : base(info, context)
#pragma warning restore SYSLIB0051
    {
        _failureCode = (RightsManagementFailureCode)info.GetInt32(FailureCodeSerializationName);
    }

    /// <summary>Gets the failure code that identifies the reason for the exception.</summary>
    public RightsManagementFailureCode FailureCode => _failureCode;

    /// <summary>Sets the serialization data, including the failure code.</summary>
    /// <param name="info">The object that receives the serialized exception data.</param>
    /// <param name="context">The contextual information about the source or destination.</param>
    /// <exception cref="ArgumentNullException"><paramref name="info"/> is <see langword="null"/>.</exception>
    [SuppressMessage("Style", "SST1426", Justification = "The canonical WPF serialization override requires obsolete warning suppressions without adding Obsolete metadata.")]
    [SuppressMessage("Style", "SST1489", Justification = "The override is required by the canonical WPF public contract.")]
#pragma warning disable CS0672, SYSLIB0051
    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        ArgumentNullException.ThrowIfNull(info);

        base.GetObjectData(info, context);
        info.AddValue(FailureCodeSerializationName, (int)_failureCode);
    }
#pragma warning restore CS0672, SYSLIB0051
}
