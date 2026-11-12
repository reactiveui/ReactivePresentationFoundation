// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Serialization;

namespace System.Windows.Xps;

#nullable disable annotations

/// <summary>Represents the xps serialization exception.</summary>
public class XpsSerializationException : XpsException
{
    /// <summary>Initializes a new instance of the <see cref="XpsSerializationException"/> class.</summary>
    public XpsSerializationException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XpsSerializationException"/> class.</summary>
    /// <param name="message">The message.</param>
    public XpsSerializationException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XpsSerializationException"/> class.</summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The inner exception.</param>
    public XpsSerializationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XpsSerializationException"/> class.</summary>
    /// <param name="info">The info.</param>
    /// <param name="context">The context.</param>
    [SuppressMessage("Style", "SST1426", Justification = "Compiler obsolete warnings require pragma suppression to preserve the canonical serialization signature.")]
    [SuppressMessage("Style", "SST1489", Justification = "The protected constructor is required by the canonical public and protected contract.")]
#pragma warning disable SYSLIB0051 // Preserve the canonical protected serialization constructor.
    protected XpsSerializationException(SerializationInfo info, StreamingContext context)
        : base(info, context)
#pragma warning restore SYSLIB0051
    {
    }
}
