// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/PrintSystemExceptions/PrintSystemException.cs.
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Serialization;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents a failure to commit the attributes of a print system object.</summary>
[Serializable]
public class PrintCommitAttributesException : PrintSystemException
{
    /// <summary>The serialization name of the committed attributes.</summary>
    private const string CommittedAttributesName = "CommittedAttributes";

    /// <summary>The serialization name of the attributes that failed to commit.</summary>
    private const string FailedAttributesName = "FailedAttributes";

    /// <summary>The serialization name of the object name.</summary>
    private const string ObjectNameName = "ObjectName";

    /// <summary>Initializes a new instance of the <see cref="PrintCommitAttributesException"/> class with the commit failure message.</summary>
    public PrintCommitAttributesException()
        : base(PrintSystemMessages.CommitAttributes)
    {
        CommittedAttributesCollection = [];
        FailedAttributesCollection = [];
    }

    /// <summary>Initializes a new instance of the <see cref="PrintCommitAttributesException"/> class for an error code.</summary>
    /// <param name="errorCode">The HRESULT of the failure.</param>
    /// <param name="attributesSuccessList">The attributes that were committed.</param>
    /// <param name="attributesFailList">The attributes that failed to commit.</param>
    public PrintCommitAttributesException(int errorCode, Collection<string> attributesSuccessList, Collection<string> attributesFailList)
        : base(errorCode, PrintSystemMessages.CommitAttributes)
    {
        CommittedAttributesCollection = attributesSuccessList;
        FailedAttributesCollection = attributesFailList;
    }

    /// <summary>Initializes a new instance of the <see cref="PrintCommitAttributesException"/> class for an error code and a message.</summary>
    /// <param name="errorCode">The HRESULT of the failure.</param>
    /// <param name="message">The resource key of the message.</param>
    /// <param name="attributesSuccessList">The attributes that were committed.</param>
    /// <param name="attributesFailList">The attributes that failed to commit.</param>
    /// <param name="objectName">The name of the object. WPF does not store it, so <see cref="PrintObjectName"/> stays null.</param>
    public PrintCommitAttributesException(int errorCode, string message, Collection<string> attributesSuccessList, Collection<string> attributesFailList, string objectName)
        : base(errorCode, message)
    {
        _ = objectName;
        CommittedAttributesCollection = attributesSuccessList;
        FailedAttributesCollection = attributesFailList;
    }

    /// <summary>Initializes a new instance of the <see cref="PrintCommitAttributesException"/> class with the generic error code.</summary>
    /// <param name="message">The resource key of the message.</param>
    public PrintCommitAttributesException(string message)
        : base(message)
    {
        CommittedAttributesCollection = [];
        FailedAttributesCollection = [];
    }

    /// <summary>Initializes a new instance of the <see cref="PrintCommitAttributesException"/> class with the generic error code and an underlying exception.</summary>
    /// <param name="message">The resource key of the message.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public PrintCommitAttributesException(string message, Exception innerException)
        : base(message, innerException)
    {
        CommittedAttributesCollection = [];
        FailedAttributesCollection = [];
    }

    /// <summary>Initializes a new instance of the <see cref="PrintCommitAttributesException"/> class from serialized data.</summary>
    /// <param name="info">The serialized exception data.</param>
    /// <param name="context">The source of the serialized data.</param>
    [SuppressMessage("Style", "SST1426", Justification = "Compiler obsolete warnings require pragma suppression to preserve the canonical serialization signature.")]
    [SuppressMessage("Style", "SST1489", Justification = "The protected constructor is required by the canonical public and protected contract.")]
#pragma warning disable SYSLIB0051 // Preserve the canonical protected serialization constructor.
    protected PrintCommitAttributesException(SerializationInfo info, StreamingContext context)
        : base(info, context)
#pragma warning restore SYSLIB0051
    {
        CommittedAttributesCollection = (Collection<string>)info.GetValue(CommittedAttributesName, typeof(Collection<string>));
        FailedAttributesCollection = (Collection<string>)info.GetValue(FailedAttributesName, typeof(Collection<string>));
        PrintObjectName = (string)info.GetValue(ObjectNameName, typeof(string));
    }

    /// <summary>Gets the attributes that were committed before the failure.</summary>
    public Collection<string> CommittedAttributesCollection { get; }

    /// <summary>Gets the attributes that failed to commit.</summary>
    public Collection<string> FailedAttributesCollection { get; }

    /// <summary>Gets the name of the object whose attributes failed to commit.</summary>
    public string PrintObjectName { get; }

    /// <summary>Writes the exception state, the attribute lists and the object name to serialization data.</summary>
    /// <param name="info">The object that receives the serialized exception data.</param>
    /// <param name="context">The destination of the serialized data.</param>
    [SuppressMessage("Style", "SST1426", Justification = "The canonical WPF serialization override requires obsolete warning suppressions without adding Obsolete.")]
    [SuppressMessage("Style", "SST1489", Justification = "The override is required by the canonical WPF public contract.")]
#pragma warning disable CS0672, SYSLIB0051
    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        if (info is not null)
        {
            info.AddValue(CommittedAttributesName, CommittedAttributesCollection);
            info.AddValue(FailedAttributesName, FailedAttributesCollection);
            info.AddValue(ObjectNameName, PrintObjectName);
        }

        base.GetObjectData(info, context);
    }
#pragma warning restore CS0672, SYSLIB0051
}
