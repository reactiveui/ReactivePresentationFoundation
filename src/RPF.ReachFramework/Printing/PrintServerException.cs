// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/PrintSystemExceptions/PrintSystemException.cs.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Serialization;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents a failure reported for a print server.</summary>
[Serializable]
public class PrintServerException : PrintSystemException
{
    /// <summary>Initializes a new instance of the <see cref="PrintServerException"/> class with the generic print server message.</summary>
    public PrintServerException()
        : base(PrintSystemMessages.PrintServerGeneric)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintServerException"/> class for an error code and a server.</summary>
    /// <param name="errorCode">The HRESULT of the failure.</param>
    /// <param name="message">The resource key of the message.</param>
    /// <param name="serverName">The name of the print server that failed.</param>
    public PrintServerException(int errorCode, string message, string serverName)
        : base(errorCode, message) =>
        ServerName = serverName;

    /// <summary>Initializes a new instance of the <see cref="PrintServerException"/> class for an error code, a server and an underlying exception.</summary>
    /// <param name="errorCode">The HRESULT of the failure.</param>
    /// <param name="message">The resource key of the message.</param>
    /// <param name="serverName">The name of the print server that failed.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public PrintServerException(int errorCode, string message, string serverName, Exception innerException)
        : base(errorCode, message, innerException) =>
        ServerName = serverName;

    /// <summary>Initializes a new instance of the <see cref="PrintServerException"/> class with the generic error code.</summary>
    /// <param name="message">The resource key of the message.</param>
    public PrintServerException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintServerException"/> class with the generic error code and an underlying exception.</summary>
    /// <param name="message">The resource key of the message.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public PrintServerException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintServerException"/> class from serialized data.</summary>
    /// <param name="info">The serialized exception data.</param>
    /// <param name="context">The source of the serialized data.</param>
    [SuppressMessage("Style", "SST1426", Justification = "Compiler obsolete warnings require pragma suppression to preserve the canonical serialization signature.")]
    [SuppressMessage("Style", "SST1489", Justification = "The protected constructor is required by the canonical public and protected contract.")]
#pragma warning disable SYSLIB0051 // Preserve the canonical protected serialization constructor.
    protected PrintServerException(SerializationInfo info, StreamingContext context)
        : base(info, context) =>
#pragma warning restore SYSLIB0051
        ServerName = (string)info.GetValue(nameof(ServerName), typeof(string));

    /// <summary>Gets the name of the print server that failed.</summary>
    public string ServerName { get; }

    /// <summary>Writes the exception state and the server name to serialization data.</summary>
    /// <param name="info">The object that receives the serialized exception data.</param>
    /// <param name="context">The destination of the serialized data.</param>
    [SuppressMessage("Style", "SST1426", Justification = "The canonical WPF serialization override requires obsolete warning suppressions without adding Obsolete.")]
    [SuppressMessage("Style", "SST1489", Justification = "The override is required by the canonical WPF public contract.")]
#pragma warning disable CS0672, SYSLIB0051
    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        info?.AddValue(nameof(ServerName), ServerName);
        base.GetObjectData(info, context);
    }
#pragma warning restore CS0672, SYSLIB0051
}
