// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.Serialization;

namespace System.Xaml;

/// <summary>Represents an internal XAML processing error.</summary>
#nullable disable annotations
public class XamlInternalException : XamlException
{
    /// <summary>The prefix applied to internal processing errors.</summary>
    private const string MessagePrefix = "Internal XAML system error: ";

    /// <summary>Initializes a new instance of the <see cref="XamlInternalException"/> class.</summary>
    public XamlInternalException()
        : base(MessagePrefix)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlInternalException"/> class with an error message.</summary>
    /// <param name="message">The error message.</param>
    public XamlInternalException(string message)
        : base($"{MessagePrefix}{message}")
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlInternalException"/> class with an error message and cause.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The exception that caused the internal error.</param>
    public XamlInternalException(string message, Exception innerException)
        : base($"{MessagePrefix}{message}", innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlInternalException"/> class from serialized exception data.</summary>
    /// <param name="info">The serialized exception data.</param>
    /// <param name="context">The serialization context.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1489", Justification = "The protected constructor is required by the canonical public and protected contract.")]
    protected XamlInternalException(SerializationInfo info, StreamingContext context)
        : base(info, context)
    {
    }
}
#nullable restore annotations
