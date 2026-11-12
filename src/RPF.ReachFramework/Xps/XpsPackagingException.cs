// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Serialization;

namespace System.Windows.Xps;

#nullable disable annotations

/// <summary>Represents the xps packaging exception.</summary>
public class XpsPackagingException : XpsException
{
    /// <summary>Initializes a new instance of the <see cref="XpsPackagingException"/> class.</summary>
    public XpsPackagingException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XpsPackagingException"/> class.</summary>
    /// <param name="message">The message.</param>
    public XpsPackagingException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XpsPackagingException"/> class.</summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The inner exception.</param>
    public XpsPackagingException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XpsPackagingException"/> class.</summary>
    /// <param name="info">The info.</param>
    /// <param name="context">The context.</param>
    [SuppressMessage("Style", "SST1426", Justification = "Compiler obsolete warnings require pragma suppression to preserve the canonical serialization signature.")]
    [SuppressMessage("Style", "SST1489", Justification = "The protected constructor is required by the canonical public and protected contract.")]
#pragma warning disable SYSLIB0051 // Preserve the canonical protected serialization constructor.
    protected XpsPackagingException(SerializationInfo info, StreamingContext context)
        : base(info, context)
#pragma warning restore SYSLIB0051
    {
    }
}
