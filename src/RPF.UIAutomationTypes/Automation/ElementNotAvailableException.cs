// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.Serialization;

namespace System.Windows.Automation;

/// <summary>The exception thrown when an automation client acts on an element that is no longer available.</summary>
[Serializable]
public class ElementNotAvailableException : SystemException
{
    /// <summary>Initializes a new instance of the <see cref="ElementNotAvailableException"/> class.</summary>
    public ElementNotAvailableException()
        : base("The element is not available.")
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ElementNotAvailableException"/> class.</summary>
    /// <param name="message">The error message.</param>
    public ElementNotAvailableException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ElementNotAvailableException"/> class.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public ElementNotAvailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ElementNotAvailableException"/> class.</summary>
    /// <param name="innerException">The exception that caused this one.</param>
    public ElementNotAvailableException(Exception innerException)
        : base("The element is not available.", innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ElementNotAvailableException"/> class from serialized exception data.</summary>
    /// <param name="info">The serialized exception data.</param>
    /// <param name="context">The serialization context.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1426", Justification = "Compiler obsolete warnings require pragma suppression to preserve the canonical serialization signature.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1489", Justification = "The protected constructor is required by the canonical public and protected contract.")]
#pragma warning disable SYSLIB0051 // Preserve the canonical protected serialization constructor.
    protected ElementNotAvailableException(SerializationInfo info, StreamingContext context)
        : base(info, context)
#pragma warning restore SYSLIB0051
    {
    }

    /// <summary>Writes the exception data for serialization.</summary>
    /// <param name="info">The serialization record to populate.</param>
    /// <param name="context">The serialization context.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1426", Justification = "Compiler obsolete warnings require pragma suppression to preserve the canonical serialization signature.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1489", Justification = "The override is required by the canonical public contract.")]
#pragma warning disable CS0672 // The canonical override does not declare an Obsolete attribute.
    public override void GetObjectData(SerializationInfo info, StreamingContext context)
#pragma warning restore CS0672
    {
#pragma warning disable SYSLIB0051 // Preserve the canonical serialization contract without adding public attributes.
        base.GetObjectData(info, context);
#pragma warning restore SYSLIB0051
    }
}
