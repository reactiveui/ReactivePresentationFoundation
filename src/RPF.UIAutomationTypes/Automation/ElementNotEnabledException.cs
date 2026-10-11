// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.Serialization;

namespace System.Windows.Automation;

/// <summary>The exception thrown when an automation client acts on an element that is disabled.</summary>
[Serializable]
public class ElementNotEnabledException : InvalidOperationException
{
    /// <summary>Initializes a new instance of the <see cref="ElementNotEnabledException"/> class.</summary>
    public ElementNotEnabledException()
        : base("The element is not enabled.")
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ElementNotEnabledException"/> class.</summary>
    /// <param name="message">The error message.</param>
    public ElementNotEnabledException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ElementNotEnabledException"/> class.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public ElementNotEnabledException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ElementNotEnabledException"/> class from serialized exception data.</summary>
    /// <param name="info">The serialized exception data.</param>
    /// <param name="context">The serialization context.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1426", Justification = "Compiler obsolete warnings require pragma suppression to preserve the canonical serialization signature.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1489", Justification = "The protected constructor is required by the canonical public and protected contract.")]
#pragma warning disable SYSLIB0051 // Preserve the canonical protected serialization constructor.
    protected ElementNotEnabledException(SerializationInfo info, StreamingContext context)
        : base(info, context)
#pragma warning restore SYSLIB0051
    {
    }
}
