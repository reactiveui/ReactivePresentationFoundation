// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Serialization;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents the print commit attributes exception.</summary>
public class PrintCommitAttributesException : PrintSystemException
{
    /// <summary>Initializes a new instance of the <see cref="PrintCommitAttributesException"/> class.</summary>
    public PrintCommitAttributesException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintCommitAttributesException"/> class.</summary>
    /// <param name="errorCode">The error code.</param>
    /// <param name="attributesSuccessList">The attributes success list.</param>
    /// <param name="attributesFailList">The attributes fail list.</param>
    public PrintCommitAttributesException(int errorCode, Collection<string> attributesSuccessList, Collection<string> attributesFailList)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintCommitAttributesException"/> class.</summary>
    /// <param name="errorCode">The error code.</param>
    /// <param name="message">The message.</param>
    /// <param name="attributesSuccessList">The attributes success list.</param>
    /// <param name="attributesFailList">The attributes fail list.</param>
    /// <param name="objectName">The object name.</param>
    public PrintCommitAttributesException(int errorCode, string message, Collection<string> attributesSuccessList, Collection<string> attributesFailList, string objectName)
        : base(errorCode, message, objectName)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintCommitAttributesException"/> class.</summary>
    /// <param name="message">The message.</param>
    public PrintCommitAttributesException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintCommitAttributesException"/> class.</summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The inner exception.</param>
    public PrintCommitAttributesException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintCommitAttributesException"/> class.</summary>
    /// <param name="info">The info.</param>
    /// <param name="context">The context.</param>
    [SuppressMessage("Style", "SST1426", Justification = "Compiler obsolete warnings require pragma suppression to preserve the canonical serialization signature.")]
    [SuppressMessage("Style", "SST1489", Justification = "The protected constructor is required by the canonical public and protected contract.")]
#pragma warning disable SYSLIB0051 // Preserve the canonical protected serialization constructor.
    protected PrintCommitAttributesException(SerializationInfo info, StreamingContext context)
        : base(info, context)
#pragma warning restore SYSLIB0051
    {
    }

    /// <summary>Gets the committed attributes collection.</summary>
    public Collection<string> CommittedAttributesCollection { get; } = new();

    /// <summary>Gets the failed attributes collection.</summary>
    public Collection<string> FailedAttributesCollection { get; } = new();

    /// <summary>Gets the print object name.</summary>
    public string PrintObjectName { get; }
}
